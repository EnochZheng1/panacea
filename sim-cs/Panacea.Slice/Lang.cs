using System.Globalization;
using System.Text.Json;

namespace Panacea.Slice;

/// <summary>
/// The language that the game is read in. Everything is written in English, and the English is the key: a
/// translation is a table from each English string to another. Whatever isn't in the table is shown in English.
/// Nothing in the rules looks at what a string says, so a game is the same game in every language.
/// </summary>
public static class Lang
{
    public const string English = "en";
    /// <summary>The languages there are, each by its own name for itself.</summary>
    public static readonly (string Code, string Name)[] All = { (English, "English"), ("zh", "简体中文") };

    public static string Code { get; private set; } = English;
    public static bool IsEnglish => Code == English;
    private static Dictionary<string, string>? _table;
    /// <summary>What was asked for and wasn't in the table, for the test that nothing has been left out.</summary>
    public static HashSet<string> Missing { get; } = new(StringComparer.Ordinal);
    public static bool Watching { get; set; }

    public static void Set(string code)
    {
        if (code == Code) return;
        Code = All.Any(l => l.Code == code) ? code : English;
        _table = Code == English ? null : Read(Code);
    }

    /// <summary>The next language round.</summary>
    public static string Next => All[(Array.FindIndex(All, l => l.Code == Code) + 1) % All.Length].Code;

    private static Dictionary<string, string> Read(string code)
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in typeof(Lang).Assembly.GetManifestResourceNames().Where(n => n.StartsWith($"{code}-", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
        {
            using var s = typeof(Lang).Assembly.GetManifestResourceStream(name)!;
            foreach (var (k, v) in JsonSerializer.Deserialize<Dictionary<string, string>>(s)!) if (v.Length > 0) all[k] = v;
        }
        return all;
    }

    /// <summary>Everything that's printed in this language, for a check that there's type for it.</summary>
    public static IEnumerable<string> Printed => _table?.Values ?? Enumerable.Empty<string>();

    /// <summary>Marks a string that will be put through T later, where it's shown.</summary>
    public static string N(string english) => english;

    /// <summary>A string, in the language of the day.</summary>
    public static string T(string english)
    {
        if (_table == null || english.Length == 0) return english;
        if (_table.TryGetValue(english, out var t)) return t;
        if (Watching) lock (Missing) Missing.Add(english);
        return english;
    }

    /// <summary>A string with figures in it: the English, with its gaps numbered, is what is looked up.</summary>
    public static string F(FormattableString english) => Tidy(string.Format(CultureInfo.InvariantCulture, T(english.Format), english.GetArguments()));

    /// <summary>What goes between two sentences, and after the last word of one.</summary>
    public static string Space => Code == "zh" ? "" : " ";
    public static string Dot => Code == "zh" ? "。" : ".";

    /// <summary>A number in words, for a language that isn't English: in Chinese, as it's said before a measure word; in any other, in figures.</summary>
    public static string Count(int n)
    {
        if (Code != "zh" || n is < 0 or >= 1000) return n.ToString("#,0", CultureInfo.InvariantCulture);
        const string d = "零一二三四五六七八九";
        if (n == 2) return "两";
        if (n < 10) return d[n].ToString();
        if (n < 100) return (n < 20 ? "" : d[n / 10].ToString()) + "十" + (n % 10 > 0 ? d[n % 10].ToString() : "");
        var rest = n % 100;
        return (n / 100 == 2 ? "两" : d[n / 100].ToString()) + "百" + (rest == 0 ? "" : rest < 10 ? "零" + d[rest] : d[rest / 10] + "十" + (rest % 10 > 0 ? d[rest % 10].ToString() : ""));
    }

    /// <summary>How wide a line sets, in letters: a Chinese character takes the room of two.</summary>
    public static int Wide(string s) => s.Sum(c => c >= 0x2E80 ? 2 : 1);

    /// <summary>What a number does to the word before it.</summary>
    public static string Tidy(string s) => Code == "zh" ? s.Replace("第两", "第二", StringComparison.Ordinal) : s;
}
