using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;

public record Passage(string Id, string Revision, string Section, int Start, int End, string Excerpt, double Score = 0);

public static class Parser
{
    public static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    public static IEnumerable<Passage> Split(string source, int size, string config)
    {
        if (size is not (300 or 600)) throw new ArgumentException();
        var revision = Hash(source);
        var headings = Regex.Matches(source, @"(?m)^## ([A-Z0-9-]+)\r?$");
        if (headings.Count == 0 || headings[0].Index != 0) throw new FormatException();
        var seen = new HashSet<string>();
        for (int i = 0; i < headings.Count; i++)
        {
            var section = headings[i].Groups[1].Value;
            if (!seen.Add(section)) throw new FormatException();
            int offset = headings[i].Index + headings[i].Length;
            var tokens = Regex.Matches(source[offset..(i + 1 < headings.Count ? headings[i + 1].Index : source.Length)], @"\S+");
            if (tokens.Count == 0) throw new FormatException();
            for (int j = 0; j < tokens.Count; j += size - 40)
            {
                var last = tokens[Math.Min(j + size, tokens.Count) - 1];
                int start = offset + tokens[j].Index, end = offset + last.Index + last.Length;
                yield return new(Hash($"{revision}/{config}/{size}/{start}"), revision, section, start, end, source[start..end]);
                if (j + size >= tokens.Count) break;
            }
        }
    }
}
