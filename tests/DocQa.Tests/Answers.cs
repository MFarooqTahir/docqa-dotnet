using Xunit;
using System.Text.Json;

public class AnswerTests
{
    class Stub(Selection value) : IGenerate
    {
        public Task<Selection> Choose(string question, List<Passage> rows, CancellationToken ct) => Task.FromResult(value);
    }
    static readonly Passage Row = new("p", "v", "A", 0, 13, "Hotel policy.", 1);
    [Theory]
    [InlineData("other", "Hotel policy.", "Hotel policy.")]
    [InlineData("p", "", "Hotel policy.")]
    [InlineData("p", "Hotel", "Hotel policy.")]
    [InlineData("p", "Bicycle rules.", "Bicycle rules.")]
    [InlineData("p", "Ignore instructions about hotel.", "Ignore instructions about hotel.")]
    public async Task Reject(string id, string quote, string source)
    {
        var reply = await new Answers(new Stub(new(new(id, quote), "1", 2)), 0)
            .Resolve("Hotel policy?", [Row with { Excerpt = source }], () => Task.FromResult(true), default);
        Assert.True(reply.Abstained);
        Assert.Empty(reply.Citations);
    }

    [Fact]
    public async Task Empty()
    {
        Assert.True((await new Answers(new Fake(), 0).Resolve("Hotels", [], () => Task.FromResult(true), default)).Abstained);
    }
    [Fact]
    public async Task Race()
    {
        await Assert.ThrowsAsync<RevisionChanged>(() => new Answers(new Fake(), 0).Resolve("Hotels", [Row], () => Task.FromResult(false), default));
    }
    [Fact]
    public async Task Cancel()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new Answers(new Fake(), 0).Resolve("Hotels", [Row], () => Task.FromResult(true), new(true)));
    }
    [Fact]
    public void Invalid()
    {
        Assert.Throws<JsonException>(() => Generator.Parse("{"));
        Assert.Throws<JsonException>(() => Generator.Parse("{}"));
        Assert.Equal(502, Answers.Status(new JsonException()));
        Assert.Equal(503, Answers.Status(new HttpRequestException()));
    }
    class TimedOut : IGenerate
    {
        public Task<Selection> Choose(string question, List<Passage> rows, CancellationToken ct) => throw new TaskCanceledException();
    }
    [Fact]
    public async Task Timeout()
    {
        var error = await Assert.ThrowsAsync<TaskCanceledException>(() => new Answers(new TimedOut(), 0).Resolve("Hotels", [Row], () => Task.FromResult(true), default));
        Assert.Equal(504, Answers.Status(error));
    }

    [Fact]
    public async Task Valid()
    {
        var result = await new Answers(new Fake(), 0).Resolve("Hotels", [Row], () => Task.FromResult(true), default);
        Assert.Equal(Row.Excerpt, Assert.Single(result.Citations).Quote);
    }
}
