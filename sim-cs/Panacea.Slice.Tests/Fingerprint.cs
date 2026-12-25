using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Panacea.Slice;

/// <summary>Everything that a game did, step by step, in sixteen letters: two games with the same print are the same game.</summary>
public sealed class Fingerprint
{
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private void Put(string s) => _hash.AppendData(Encoding.UTF8.GetBytes(s + "\n"));

    /// <summary>The figures, the people, who's waiting, what can be done, and what the paper said, in English.</summary>
    public void Step(Game g)
    {
        var s = g.S;
        Put(string.Create(CultureInfo.InvariantCulture, $"{s.Month} {s.Phase} {s.Cash} {s.Debt} {s.Rent} {s.PutBy} {s.Due} {s.Talk:R} {s.GoodName:R} {s.Lamp} {s.Capacity} {s.At} {g.Actions}"));
        Put(string.Join(",", s.Queue) + g.Scene?.Id + s.Reading);
        foreach (var o in g.Options()) Put(o.Id + o.Label + o.Note + o.Warning);
        foreach (var p in s.People.Values) Put(string.Create(CultureInfo.InvariantCulture, $"{p.Id} {p.Alive} {p.Gone} {p.Trust} {p.Harm} {p.Habit:R} {p.Tolerance:R} {p.Bottles}"));
        if (s.Phase == Phase.Paper && g.Paper is { } e) Put(string.Join("/", new[] { e.Head, e.Deck, e.Body, e.Feeney, e.City }.Concat(e.Items.Select(i => i.Head + i.Body)).Concat(e.Dead).Concat(e.Till)));
    }

    public string End(Game g)
    {
        var s = g.S;
        Put(string.Join(",", s.Flags.OrderBy(f => f, StringComparer.Ordinal)));
        Put(string.Join(",", s.Deaths) + string.Join(",", s.Far) + string.Join(",", g.Ledger) + g.FarDead + g.AllSold);
        Put(g.TheEnd().Head + g.TheEnd().Body + g.LastLine());
        return Convert.ToHexString(_hash.GetHashAndReset())[..16];
    }
}
