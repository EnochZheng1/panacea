using System.Text;
using Panacea.Slice;

namespace Panacea.Slice.Play;

/// <summary>
/// Everything in the game that is there to be read, in English: what's in the content, and every string in the code
/// that is given to Lang.T, Lang.F or Lang.N. It's the list that a translation is made from, and tested against.
/// </summary>
public static class Keys
{
    /// <summary>The root of the repository, from wherever this is run.</summary>
    public static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "sim-cs"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("run this from inside the repository");
    }

    /// <summary>Each string once, with the file that it's first in and where in it.</summary>
    public static List<(string File, string Where, string Text)> All()
    {
        var all = new List<(string, string, string)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in Content.Strings()) if (seen.Add(s.Text)) all.Add(s);
        var root = Root();
        foreach (var dir in new[] { "godot/scripts/Year", "godot/scripts/Stage", "sim-cs/Panacea.Slice" })
            foreach (var f in Directory.GetFiles(Path.Combine(root, dir), "*.cs").OrderBy(f => f, StringComparer.Ordinal))
                foreach (var (line, text) in InCode(File.ReadAllText(f)))
                    if (seen.Add(text)) all.Add(("code", $"{Path.GetFileName(f)}:{line}", text));
        // the notes for whoever plays from the keyboard
        foreach (var (line, text) in InCode(File.ReadAllText(Path.Combine(root, "godot/scripts/UI/KeyboardAid.cs"))))
            if (seen.Add(text)) all.Add(("code", $"KeyboardAid.cs:{line}", text));
        // the names of the sizes of type, which the older half of the game has as well
        foreach (var n in new[] { "REGULAR", "LARGE", "LARGER" }) if (seen.Add(n)) all.Add(("code", "LargePrint.cs", n));
        return all;
    }

    /// <summary>The first argument of every T("…"), N("…") and F($"…") in a piece of C#, as the translator is asked for it.</summary>
    public static IEnumerable<(int Line, string Text)> InCode(string src)
    {
        for (var i = 1; i < src.Length - 3; i++)
        {
            if (src[i] is not ('T' or 'N' or 'F') || src[i + 1] != '(' || char.IsLetterOrDigit(src[i - 1]) || src[i - 1] is '_' or '.' or '>') continue;
            var gaps = src[i] == 'F';
            var at = i + 2;
            if (gaps) { if (src[at] != '$') continue; at++; }
            if (src[at] != '"') continue;
            yield return (src.AsSpan(0, i).Count('\n') + 1, Literal(src, at + 1, gaps));
        }
    }

    private static string Literal(string s, int i, bool gaps)
    {
        var o = new StringBuilder();
        var n = 0;
        while (s[i] != '"')
        {
            if (s[i] == '\\') { o.Append(s[i + 1] switch { 'n' => '\n', 't' => '\t', var c => c }); i += 2; continue; }
            if (gaps && s[i] == '{' && s[i + 1] == '{') { o.Append("{{"); i += 2; continue; }
            if (gaps && s[i] == '{')
            {
                var start = ++i;
                var depth = 0;
                var format = -1;
                // to the brace that ends the gap, over any strings and brackets in it
                for (; depth > 0 || s[i] != '}'; i++)
                {
                    if (s[i] == '"') { i = Over(s, i); continue; }
                    if (s[i] is '{' or '(' or '[') depth++;
                    else if (s[i] is '}' or ')' or ']') depth--;
                    else if (s[i] == ':' && depth == 0 && format < 0) format = i;
                }
                o.Append('{').Append(n++).Append(format < 0 ? "" : s[format..i]).Append('}');
                i++;
                continue;
            }
            o.Append(s[i++]);
        }
        return o.ToString();
    }

    /// <summary>From the quote that opens a string to the one that shuts it, over the gaps in it and the strings in those.</summary>
    private static int Over(string s, int i)
    {
        var gaps = s[i - 1] == '$';
        for (i++; s[i] != '"'; i++)
        {
            if (s[i] == '\\') { i++; continue; }
            if (!gaps || s[i] != '{') continue;
            for (var depth = 0; ; i++)
            {
                if (s[i] == '"') { i = Over(s, i); continue; }
                if (s[i] == '{') depth++;
                else if (s[i] == '}' && --depth == 0) break;
            }
        }
        return i;
    }
}
