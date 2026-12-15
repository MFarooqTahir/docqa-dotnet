var fixture = Environment.GetEnvironmentVariable("DOCQA_MODE") == "fixture";
IEmbed model = fixture ? new Fixture() : new Local();
var store = new Store(fixture ? "demo" : "live", model, 300);
if (args is ["import", var path])
{
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(await store.Import(File.ReadAllText(path))));
    return;
}
var builder = WebApplication.CreateBuilder();
builder.WebHost.ConfigureKestrel(o => { o.Listen(System.Net.IPAddress.Loopback, 18663); o.Limits.MaxRequestBodySize = 4096; });
var app = builder.Build();
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (Exception ex) when (!ctx.RequestAborted.IsCancellationRequested && !ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = Answers.Status(ex);
    }
});
var answers = new Answers(fixture ? new Fake() : new Generator(), fixture ? -1 : 0.83);
app.MapPost("/answer", async (Query q, CancellationToken ct) =>
{
    if (!q.Valid) return Results.BadRequest();
    var rows = await store.Find(q.Question, 3, ct);
    var reply = await answers.Resolve(q.Question, rows, async () => (await store.Find(q.Question, 3, ct)).FirstOrDefault()?.Revision == rows[0].Revision, ct);
    return Results.Ok(new { reply.Answer, reply.Abstained, reply.Citations });
});
app.MapGet("/live", () => Results.Ok());
app.MapGet("/ready", async (CancellationToken ct) => (await store.Find("ready", 3, ct)).Count > 0 ? Results.Ok() : Results.StatusCode(503));
app.MapPost("/search", async (Query q, CancellationToken ct) => q.Valid ? Results.Ok(await store.Find(q.Question, q.K, ct)) : Results.BadRequest());
app.Run();
