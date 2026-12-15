using Xunit;

public class Tests
{
    [Fact]
    public async Task Atomic()
    {
        Store Open() => new("test", new Fixture(), 300);
        string source = "## A\nfirst";
        var ids = await Open().Import(source);
        Assert.Equal(ids, await Open().Import(source));
        await Assert.ThrowsAsync<FormatException>(() => Open().Import(source + "\n" + source));
        Assert.Equal("first", Assert.Single(await Open().Find("first", 3)).Excerpt);
        await Open().Import("## B\nsecond");
        Assert.Equal("second", Assert.Single(await Open().Find("first", 3)).Excerpt);
    }

    [Fact]
    public void Boundaries()
    {
        var s = "## ABC\n" + string.Join(" ", Enumerable.Range(0, 601)) + "\n## DEF\nend";
        var rows = Parser.Split(s, 300, "unit").ToList();
        Assert.Equal(4, rows.Count);
        Assert.StartsWith("260 ", rows[1].Excerpt);
        Assert.All(rows, p => Assert.Equal(p.Excerpt, s[p.Start..p.End]));
    }

    class Broken : IEmbed
    {
        public string Key => "fixture";
        public Task<float[]> Embed(string input, CancellationToken ct) => Task.FromResult(new float[5]);
    }

    [Fact]
    public async Task FailedEmbeddingKeepsOriginal()
    {
        var db = new Store("failure", new Fixture(), 300);
        await db.Import("## A\noriginal");
        await Assert.ThrowsAsync<InvalidDataException>(() => new Store("failure", new Broken(), 300).Import("## B\nreplacement"));
        Assert.Equal("original", Assert.Single(await db.Find("original", 3)).Excerpt);
    }

    [Fact]
    public async Task ConcurrentUpdates()
    {
        var db = new Store("writers", new Fixture(), 300);
        await Task.WhenAll(db.Import("## ONE\na\n## TWO\nb"), db.Import("## THREE\nc\n## FOUR\nd"));
        var rows = await db.Find("a", 3);
        Assert.Equal(2, rows.Count);
        Assert.Single(rows.Select(p => p.Revision).Distinct());
    }
}
