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

    /// <summary>A string, in the language of the day.</summary>
    public static string T(string english)
    {
        if (_table == null || english.Length == 0) return english;
        if (_table.TryGetValue(english, out var t)) return t;
        if (Watching) lock (Missing) Missing.Add(english);
        return english;
    }

    /// <summary>A string with figures in it: the English, with its gaps numbered, is what is looked up.</summary>
    public static string F(FormattableString english) => string.Format(CultureInfo.InvariantCulture, T(english.Format), english.GetArguments());
}
