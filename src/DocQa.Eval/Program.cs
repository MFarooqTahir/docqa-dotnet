using System.Text.Json;
using System.Diagnostics;

var destination = Environment.GetEnvironmentVariable("DOCQA_OUTPUT") ?? ".local";
Directory.CreateDirectory(destination);
var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
bool holdout = args.Contains("holdout");
bool search = args.Contains("search");
var split = holdout ? "holdout" : "dev";
var cases = File.ReadLines($"eval/{split}.jsonl").Select(line => JsonSerializer.Deserialize<Case>(line, options)!).ToList();
foreach (int size in holdout ? [300] : new[] { 300, 600 })
{
    var store = new Store("matrix", new Local(), size);
    var source = File.ReadAllText("corpus/handbook.md");
    var ids = await store.Import(source);
    if (!Enumerable.SequenceEqual(ids, await store.Import(source))) throw new InvalidDataException();
    foreach (int k in holdout ? [3] : new[] { 3, 5 })
    {
        int hits = 0;
        using var output = new StreamWriter($"{destination}/{(search ? "search" : split)}-{size}-{k}.jsonl");
        foreach (var item in cases)
        {
            var timer = Stopwatch.StartNew();
            List<Passage> ranks = [];
            double retrievalMs = 0;
            bool hit = false;
            try
            {
                ranks = await store.Find(item.Question, k);
                retrievalMs = timer.Elapsed.TotalMilliseconds;
                hit = ranks.Any(r => item.Sections.Contains(r.Section));
                if (hit) hits++;
                Reply? reply = null;
                if (!search)
                {
                    var answers = new Answers(new Generator(), holdout ? 0.83 : -1);
                    reply = await answers.Resolve(item.Question, ranks, async () => (await store.Find(item.Question, k)).FirstOrDefault()?.Revision == ranks[0].Revision, default);
                }
                output.WriteLine(JsonSerializer.Serialize(new { item.Id, hit, retrievalMs, ranks, reply }, options));
            }
            catch (Exception ex)
            {
                output.WriteLine(JsonSerializer.Serialize(new { item.Id, hit, retrievalMs, ranks, error = Answers.Status(ex), elapsed = timer.Elapsed.TotalMilliseconds }, options));
            }
            output.Flush();
        }
        Console.WriteLine($"{size}/{k} passages={ids.Length} hits={hits}");
    }
}
record Case(int Id, string Question, string[] Facts, string[] Sections, bool Abstain);
