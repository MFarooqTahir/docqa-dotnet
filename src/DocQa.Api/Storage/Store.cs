using Npgsql;
using System.Globalization;

public class Store(string doc, IEmbed model, int size)
{
    const string Connection = "Host=127.0.0.1;Port=55462;Username=postgres;Database=postgres;Include Error Detail=false";
    readonly string config = model.Key + "-" + size;
    static string Vector(float[] v) => v.Length == 512 && v.All(float.IsFinite) && v.Any(x => x != 0)
        ? "[" + string.Join(",", v.Select(x => x.ToString(CultureInfo.InvariantCulture))) + "]" : throw new InvalidDataException();
    public async Task<string[]> Import(string source, CancellationToken ct = default)
    {
        await using var db = new NpgsqlConnection(Connection);
        await db.OpenAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        async Task Run(string sql, params object[] args)
        {
            await using var cmd = new NpgsqlCommand(sql, db, tx);
            foreach (var value in args) cmd.Parameters.AddWithValue(value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await Run("select pg_advisory_xact_lock(hashtext($1))", doc);
        await Run("create extension if not exists vector; create table if not exists passages_v1(doc text, config text,id text,revision text,section text,a int,b int,excerpt text,embedding vector(512),primary key(doc,config,id))");
        var rows = Parser.Split(source, size, config).ToArray();
        var vectors = new List<string>();
        foreach (var row in rows) vectors.Add(Vector(await model.Embed(row.Excerpt, ct)));
        await Run("delete from passages_v1 where doc=$1 and (config=$2 or revision<>$3)", doc, config, rows[0].Revision);
        int i = 0;
        foreach (var p in rows)
            await Run("insert into passages_v1 values($1,$2,$3,$4,$5,$6,$7,$8,$9::vector)", doc, config, p.Id, p.Revision, p.Section, p.Start, p.End, p.Excerpt, vectors[i++]);
        await tx.CommitAsync(ct);
        return rows.Select(x => x.Id).ToArray();
    }
    public async Task<List<Passage>> Find(string question, int k, CancellationToken ct = default)
    {
        var vector = Vector(await model.Embed(question, ct));
        await using var db = new NpgsqlConnection(Connection);
        await db.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand("select id,revision,section,a,b,excerpt,1-(embedding <=> $3::vector) as score from passages_v1 where doc=$1 and config=$2 order by score desc,id limit $4", db);
        foreach (var v in new object[] { doc, config, vector, k }) cmd.Parameters.AddWithValue(v);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var results = new List<Passage>();
        while (await r.ReadAsync(ct)) results.Add(new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetInt32(4), r.GetString(5), r.GetDouble(6)));
        return results;
    }
}
