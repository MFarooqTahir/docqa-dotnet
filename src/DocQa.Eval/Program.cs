using System.Text.Json;
using System.Diagnostics;

var options=new JsonSerializerOptions(JsonSerializerDefaults.Web);
var cases=File.ReadLines("eval/dev.jsonl").Select(line=>JsonSerializer.Deserialize<Case>(line,options)!).ToList();
foreach(int size in new[]{300,600})
{
    var store=new Store("matrix",new Local(),size);
    var source=File.ReadAllText("corpus/handbook.md");
    var ids=await store.Import(source);
    if(!Enumerable.SequenceEqual(ids,await store.Import(source))) throw new InvalidDataException();
    foreach(int k in new[]{3,5})
    {
        int hits=0;
        using var output=new StreamWriter($"evidence/search-{size}-{k}.jsonl");
        foreach(var item in cases)
        {
            var timer=Stopwatch.StartNew();
            var ranks=await store.Find(item.Question,k);
            var retrievalMs=timer.Elapsed.TotalMilliseconds;
            bool hit=ranks.Any(r=>item.Sections.Contains(r.Section));
            if(hit) hits++;
            output.WriteLine(JsonSerializer.Serialize(new{item.Id,hit,retrievalMs,ranks},options));
        }
        Console.WriteLine($"{size}/{k} passages={ids.Length} hits={hits}");
    }
}
record Case(int Id,string Question,string[] Facts,string[] Sections,bool Abstain);
