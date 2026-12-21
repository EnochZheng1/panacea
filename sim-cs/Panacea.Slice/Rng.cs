namespace Panacea.Slice;

/// <summary>A small seeded generator (splitmix64), so a game is its seed and what was done.</summary>
public sealed class Rng
{
    private ulong _s;
    public Rng(string seed)
    {
        _s = 14695981039346656037UL;
        foreach (var c in seed) { _s ^= c; _s *= 1099511628211UL; }
    }
    public double Next()
    {
        _s += 0x9E3779B97F4A7C15UL;
        var z = _s;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (z >> 11) * (1.0 / (1UL << 53));
    }
    public int Below(int n) => (int)(Next() * n);
    /// <summary>A whole number whose average is <paramref name="x"/>.</summary>
    public int Round(double x) { var f = Math.Floor(x); return (int)f + (Next() < x - f ? 1 : 0); }
}
