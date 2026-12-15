var fixture=Environment.GetEnvironmentVariable("DOCQA_MODE")=="fixture";
IEmbed model=fixture?new Fixture():new Local();
var store=new Store(fixture?"demo":"live",model,300);
if(args is ["import",var path])
{
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(await store.Import(File.ReadAllText(path))));
    return;
}
var builder=WebApplication.CreateBuilder();
builder.WebHost.ConfigureKestrel(o=>{o.Listen(System.Net.IPAddress.Loopback,18663);o.Limits.MaxRequestBodySize=4096;});
var app=builder.Build();
app.MapGet("/live",()=>Results.Ok());
app.MapGet("/ready",async (CancellationToken ct)=>(await store.Find("ready",3,ct)).Count>0?Results.Ok():Results.StatusCode(503));
app.MapPost("/search",async (Query q,CancellationToken ct)=>q.Valid?Results.Ok(await store.Find(q.Question,q.K,ct)):Results.BadRequest());
app.Run();
