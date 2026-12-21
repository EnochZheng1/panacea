using System.Globalization;

namespace Panacea.Slice;

/// <summary>
/// The content's conditions: ORs of ANDs, e.g. "month>=3 & thomas.harm>=2 | f.boiled". A term is a
/// value ("f.boiled", "thomas.alive"), its negation with "!", or a comparison with a number.
/// </summary>
public static class Conditions
{
    private static readonly string[] Ops = { ">=", "<=", "!=", "=", ">", "<" };

    public static bool Holds(string? when, Func<string, double> value)
    {
        if (string.IsNullOrWhiteSpace(when)) return true;
        return when.Split('|').Any(or => or.Split('&').All(t => Term(t.Trim(), value)));
    }

    public static IEnumerable<string> Names(string? when) =>
        string.IsNullOrWhiteSpace(when) ? [] : when.Split('|', '&').Select(t => Split(t.Trim()).Name);

    private static (string Name, string Op, double N) Split(string t)
    {
        foreach (var op in Ops)
        {
            var i = t.IndexOf(op, StringComparison.Ordinal);
            if (i > 0) return (t[..i].Trim(), op, double.Parse(t[(i + op.Length)..].Trim(), CultureInfo.InvariantCulture));
        }
        return (t.TrimStart('!').Trim(), "", 0);
    }

    private static bool Term(string t, Func<string, double> value)
    {
        var (name, op, n) = Split(t);
        var v = value(name);
        return op switch
        {
            ">=" => v >= n, "<=" => v <= n, "!=" => v != n, "=" => v == n, ">" => v > n, "<" => v < n,
            _ => t.StartsWith('!') ? v == 0 : v != 0,
        };
    }
}
