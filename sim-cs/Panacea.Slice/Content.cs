using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Panacea.Slice;

public sealed class CastDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>"he", "she" or "they".</summary>
    public string Sex { get; init; } = "she";
    public required string Cut { get; init; }
    /// <summary>What ails them: teething, cough, pain, nerves, consumption, tired, stomach, none.</summary>
    public string Complaint { get; init; } = "none";
    /// <summary>infant, frail or grown: how much of anything they can stand.</summary>
    public string Frame { get; init; } = "grown";
    /// <summary>The bottle is for somebody else (a mother buys for her child).</summary>
    public string? For { get; init; }
    public string Audience { get; init; } = "everyone";
    /// <summary>The year they are first met.</summary>
    public int Year { get; init; } = 1885;
    /// <summary>How a death notice names them.</summary>
    public string Notice { get; init; } = "";
}

public sealed class ChoiceDef
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public string Note { get; init; } = "";
    public string? When { get; init; }
    public List<string> Do { get; init; } = new();
    public string Reply { get; init; } = "";
    /// <summary>Stops to ask: the scene goes on with <see cref="Then"/>, and the last in the queue may not wait.</summary>
    public bool Ask { get; init; }
    public string? Then { get; init; }
}

public sealed class SceneDef
{
    public required string Id { get; init; }
    public required string Who { get; init; }
    /// <summary>A caller who comes once: their own name and picture, in place of the cast's.</summary>
    public string? Name { get; init; }
    public string? Cut { get; init; }
    /// <summary>"he" or "she", where the cast's is anybody.</summary>
    public string? Sex { get; init; }
    public string When { get; init; } = "";
    public int Year { get; init; } = 1885;
    /// <summary>Not at the counter at all, but behind this door of the round.</summary>
    public string? Door { get; init; }
    /// <summary>Only reached by asking.</summary>
    public bool Follow { get; init; }
    /// <summary>False, if what the scene comes of isn't a thing that whoever's here would know: then nobody's reminded of it.</summary>
    public bool Recalls { get; init; } = true;
    /// <summary>Must be seen this month, before anybody else.</summary>
    public bool Must { get; init; }
    public required string Text { get; init; }
    /// <summary>A line of plain description above the words.</summary>
    public string Stage { get; init; } = "";
    /// <summary>What's the matter with them this once, for the card, if it isn't what it usually is; and how they are. Whatever it is, there's no bottle that's the right one for it.</summary>
    public string Ails { get; init; } = "";
    public string State { get; init; } = "";
    public List<string> Do { get; init; } = new();
    /// <summary>Offer the shelf: a choice for each remedy.</summary>
    public bool Sell { get; init; }
    public string SellReply { get; init; } = "";
    public List<string> SellDo { get; init; } = new();
    public List<ChoiceDef> Choices { get; init; } = new();
}

public sealed class LineDef
{
    public required string Id { get; init; }
    /// <summary>headline, claim or quote.</summary>
    public required string Kind { get; init; }
    public required string Text { get; init; }
    public string Audience { get; init; } = "";
    /// <summary>How much it promises: 0 plain, 3 a cure.</summary>
    public int Bold { get; init; }
    /// <summary>When the line is not true, as a condition on the bottle ("laudanum", "narcotic", "always", "never", ...).</summary>
    public string Lie { get; init; } = "never";
    public string? By { get; init; }
    public string Signed { get; init; } = "";
    /// <summary>The month the type founder's boy brings it, if it isn't earned at the counter.</summary>
    public int Month { get; init; }
    public string When { get; init; } = "";
    /// <summary>After 1885, the months of the calendar in which it is worth saying, and the last month in which anybody would know what it was about.</summary>
    public List<int> Season { get; init; } = new();
    public int Until { get; init; }
    /// <summary>To be printed where nobody has seen the shop: the only lines there are for 1887, and only then.</summary>
    public bool Mail { get; init; }
    /// <summary>After 1885, a condition on the shop: when it stops holding, the line goes out of the case.</summary>
    public string While { get; init; } = "";
    /// <summary>What the copy desk says of it.</summary>
    public string Aside { get; init; } = "";
}

public sealed class NewsDef
{
    public required string Id { get; init; }
    public string Head { get; init; } = "";
    public string Deck { get; init; } = "";
    public required string Body { get; init; }
    /// <summary>Higher leads the page.</summary>
    public int Weight { get; init; }
    public string? Cut { get; init; }
}

public sealed class Content
{
    public required List<CastDef> Cast { get; init; }
    public required List<SceneDef> Scenes { get; init; }
    public required List<LineDef> Lines { get; init; }
    public required List<NewsDef> News { get; init; }
    public required Dictionary<string, List<string>> Copy { get; init; }
    public required List<DoorDef> Doors { get; init; }
    public required List<BuyDef> Buys { get; init; }
    public required List<LetterDef> Letters { get; init; }
    public required List<FormDef> Forms { get; init; }
    public required List<AnswerDef> Answers { get; init; }

    [JsonIgnore] public Dictionary<string, CastDef> CastBy { get; private set; } = new();
    [JsonIgnore] public Dictionary<string, SceneDef> SceneBy { get; private set; } = new();
    [JsonIgnore] public Dictionary<string, LineDef> LineBy { get; private set; } = new();
    [JsonIgnore] public Dictionary<string, NewsDef> NewsBy { get; private set; } = new();

    [JsonIgnore] public Dictionary<string, DoorDef> DoorBy { get; private set; } = new();
    [JsonIgnore] public Dictionary<string, LetterDef> LetterBy { get; private set; } = new();
    [JsonIgnore] public Dictionary<string, AnswerDef> AnswerBy { get; private set; } = new();

    private static readonly Dictionary<string, Content> Loaded = new();

    /// <summary>The properties of the content that are read by the player, and so are translated. Everything else is for the rules.</summary>
    private static readonly HashSet<string> ToBeRead = new() { "ails", "aside", "asked", "asks", "body", "corner", "deck", "head", "is", "label", "name", "note", "notice", "outside", "place", "prints", "reply", "sellReply", "signed", "stage", "state", "street", "text", "to" };

    /// <summary>Goes over everything in a piece of the content that is there to be read, and puts what "put" gives back in its place.</summary>
    private static void Each(JsonNode? node, bool copy, string where, Func<string, string, string> put)
    {
        void Go(JsonNode? n, string at, bool read, Action<JsonNode> set)
        {
            if (n is JsonObject o)
            {
                var id = o["id"]?.GetValue<string>() ?? at;
                // a sorter goes by the English words, whatever language the letter is read in
                if (o["outside"] != null && o["text"] is { } t) o["marks"] = new JsonArray(LetterDef.Marked(t.GetValue<string>()).Select(w => (JsonNode)w).ToArray());
                foreach (var k in o.Select(x => x.Key).ToList()) Go(o[k], copy ? k : $"{id}.{k}", copy || ToBeRead.Contains(k), v => o[k] = v);
            }
            else if (n is JsonArray a) for (var i = 0; i < a.Count; i++) { var j = i; Go(a[i], at, read, v => a[j] = v); }
            else if (read && n is JsonValue s && s.TryGetValue<string>(out var text) && text.Length > 0)
            {
                if (!copy) { set(put(at, text)!); return; }
                // "condition :: Heading|What is said"
                var i = text.IndexOf("::", StringComparison.Ordinal);
                var (when, say) = i < 0 ? ("", text) : (text[..i] + ":: ", text[(i + 2)..].Trim());
                set(when + string.Join('|', say.Split('|', 2).Select(p => p.Length == 0 ? p : put(at, p))));
            }
        }
        Go(node, where, false, _ => { });
    }

    private static readonly JsonDocumentOptions Loose = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private static Stream Open(string name) => typeof(Content).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"missing {name}");

    /// <summary>Every string in the content that is there to be read, with where it is, in the order it's written in.</summary>
    public static IEnumerable<(string File, string Where, string Text)> Strings()
    {
        foreach (var name in typeof(Content).Assembly.GetManifestResourceNames().Where(n => n.EndsWith(".json", StringComparison.Ordinal) && !Lang.All.Any(l => n.StartsWith(l.Code + "-", StringComparison.Ordinal))).OrderBy(n => n, StringComparer.Ordinal))
        {
            var all = new List<(string, string, string)>();
            using var s = Open(name);
            Each(JsonNode.Parse(s, null, Loose), name.StartsWith("copy", StringComparison.Ordinal), "", (at, t) => { all.Add((name, at, t)); return t; });
            foreach (var x in all) yield return x;
        }
    }

    /// <summary>The content, in the language of the day.</summary>
    public static Content Load()
    {
        lock (Loaded) return Loaded.TryGetValue(Lang.Code, out var was) ? was : Loaded[Lang.Code] = Build();
    }

    private static Content Build()
    {
        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        T Read<T>(string name)
        {
            using var s = Open(name);
            if (Lang.IsEnglish) return JsonSerializer.Deserialize<T>(s, opt)!;
            var node = JsonNode.Parse(s, null, Loose);
            Each(node, name.StartsWith("copy", StringComparison.Ordinal), "", (_, t) => Lang.T(t));
            return node.Deserialize<T>(opt)!;
        }
        var scenes = typeof(Content).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("scenes-", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal).SelectMany(Read<List<SceneDef>>).ToList();
        var c = new Content { Cast = Read<List<CastDef>>("cast.json"), Scenes = scenes, Lines = Read<List<LineDef>>("lines.json").Concat(Read<List<LineDef>>("lines-87.json")).ToList(), News = Read<List<NewsDef>>("news.json").Concat(Read<List<NewsDef>>("news-86.json")).Concat(Read<List<NewsDef>>("news-87.json")).ToList(), Copy = Read<Dictionary<string, List<string>>>("copy.json"), Doors = Read<List<DoorDef>>("doors.json"), Buys = Read<List<BuyDef>>("buys.json").Concat(Read<List<BuyDef>>("buys-87.json")).ToList(), Letters = Read<List<LetterDef>>("letters.json"), Forms = Read<List<FormDef>>("label.json"), Answers = Read<List<AnswerDef>>("answers.json") };
        foreach (var more in new[] { "copy-86.json", "copy-87.json", "copy-06.json" })
            foreach (var (k, v) in Read<Dictionary<string, List<string>>>(more)) c.Copy.Add(k, v);
        c.LetterBy = c.Letters.ToDictionary(x => x.Id);
        c.AnswerBy = c.Answers.ToDictionary(x => x.Id);
        c.DoorBy = c.Doors.ToDictionary(x => x.Id);
        c.CastBy = c.Cast.ToDictionary(x => x.Id);
        c.SceneBy = c.Scenes.ToDictionary(x => x.Id);
        c.LineBy = c.Lines.ToDictionary(x => x.Id);
        c.NewsBy = c.News.ToDictionary(x => x.Id);
        return c;
    }
}
