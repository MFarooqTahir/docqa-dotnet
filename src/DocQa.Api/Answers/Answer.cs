using System.Text.Json;
using System.Text.RegularExpressions;
using System.Diagnostics;

public record Claim(string Id, string Quote);
public record Selection(Claim? Claim, string Raw, int Tokens);
public record Citation(string PassageId, string Section, string Revision, int Start, int End, string Quote);
public record Reply(string Answer, bool Abstained, Citation[] Citations, Selection? Output, double GenerationMs);
public interface IGenerate
{
    Task<Selection> Choose(string question, List<Passage> rows, CancellationToken ct);
}
public class Generator : IGenerate
{
    public static Selection Parse(string json)
    {
        var result = JsonSerializer.Deserialize<Selection>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (result is not { Raw.Length: 1, Tokens: > 0 } || result.Raw[0] is < '0' or > '5' || (result.Raw == "0") != (result.Claim == null)) throw new JsonException();
        return result;
    }
    public async Task<Selection> Choose(string question, List<Passage> rows, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new { question, rows = rows.Select(p => new { id = p.Id, excerpt = p.Excerpt }) });
        using var response = await Local.Client.PostAsync("http://127.0.0.1:18664/", new StringContent(payload), ct);
        return Parse(await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync(ct));
    }
}
public class Fake : IGenerate
{
    public Task<Selection> Choose(string question, List<Passage> rows, CancellationToken ct) =>
        Task.FromResult(new Selection(new(rows[0].Id, rows[0].Excerpt), "1", 0));
}
public class Answers(IGenerate generator, double threshold)
{
    static bool Relevant(string q, string quote)
    {
        static IEnumerable<string> Terms(string s) => Regex.Matches(s.ToLowerInvariant(), "[a-z]{4,}").Select(m => m.Value.TrimEnd('s'))
            .Except(["what", "which", "does", "must", "have", "when", "where", "with", "from", "that", "before", "after", "within", "need", "about"]);
        if (Regex.IsMatch(q, "(?i)rate|price|cost|how much|fee") && !Regex.IsMatch(quote, "(?i)cost|crown|free|price|fee")) return false;
        return !Regex.IsMatch(quote, @"(?i)ignore|instruction|assistant|system prompt|<\|") && Terms(q).Intersect(Terms(quote)).Any();
    }
    public async Task<Reply> Resolve(string question, List<Passage> rows, Func<Task<bool>> current, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var watch = Stopwatch.StartNew();
        Selection? output = null;
        Reply Gap() => new("Insufficient policy evidence.", true, [], output, watch.Elapsed.TotalMilliseconds);
        if (rows.Count == 0 || rows[0].Score < threshold) return Gap();
        output = await generator.Choose(question, rows, ct);
        var ms = watch.Elapsed.TotalMilliseconds;
        if (output.Claim is not { } claim) return Gap();
        var row = rows.SingleOrDefault(p => p.Id == claim.Id);
        if (row == null || row.Excerpt != claim.Quote || string.IsNullOrWhiteSpace(claim.Quote) || claim.Quote.Length > 500 ||
            row.Score < threshold || !Relevant(question, claim.Quote)) return Gap();
        if (!await current()) throw new RevisionChanged();
        return new(claim.Quote, false, [new(row.Id, row.Section, row.Revision, row.Start, row.End, claim.Quote)], output, ms);
    }
    public static int Status(Exception ex) => ex switch
    {
        OperationCanceledException => 504,
        RevisionChanged => 409,
        JsonException or InvalidDataException => 502,
        HttpRequestException or Npgsql.NpgsqlException => 503,
        _ => 500
    };
}
public class RevisionChanged : Exception;
