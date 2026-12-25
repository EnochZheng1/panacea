using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

/// <summary>Something that a choice has just done, and by how much: <c>cash</c> (in cents), <c>talk</c>, <c>name</c>, <c>trust</c>, <c>line</c>, <c>leaves</c>.</summary>
public readonly record struct Told(string What, double By, string Words = "")
{
	/// <summary>
	/// Said once for each thing that has changed, and where on the page it came from, at the moment that it should be seen to
	/// go: whoever keeps the figures along the top has it fly there. Nobody need listen.
	/// </summary>
	public static event Action<Told, Vector2>? Flew;
	public static void Send(Told t, Vector2 from) => Flew?.Invoke(t, from);

	/// <summary>The figures as they stood before.</summary>
	public sealed record Was(int Cash, double Talk, double Name, int Trust, int Lines)
	{
		public static Was Now(Game g, string who) => new(g.S.Cash, g.S.Talk, g.S.GoodName, g.S.People.TryGetValue(who, out var p) ? p.Trust : 0, g.S.Lines.Count);
		/// <summary>What's different now.</summary>
		public IEnumerable<Told> Since(Game g, string who)
		{
			var n = Now(g, who);
			if (n.Cash != Cash) yield return new("cash", n.Cash - Cash, (n.Cash > Cash ? "+" : "") + Game.Money(n.Cash - Cash));
			if (Math.Abs(n.Talk - Talk) > 0.01) yield return new("talk", n.Talk - Talk);
			if (Math.Abs(n.Name - Name) > 0.01) yield return new("name", n.Name - Name);
			if (n.Trust != Trust) yield return new("trust", n.Trust - Trust);
			if (n.Lines > Lines) yield return new("line", n.Lines - Lines);
			if (g.LeftQueue != null) yield return new("leaves", -1, g.LeftQueue);
		}
	}
}

/// <summary>What the command line says about how much is to move, for the tests and the driver, before the first set goes up.</summary>
public static partial class Rehearsal
{
	private static bool _done;
	/// <summary>Reads <c>--motion all|less|none</c>; with <c>--driver</c> and without it, nothing moves. <c>--act "1:Enter;2.5:press NEXT"</c> has somebody play it, for the film.</summary>
	public static void Begin(Node on)
	{
		if (_done) return;
		_done = true;
		var args = OS.GetCmdlineUserArgs();
		string? Arg(string name) { for (var i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1]; return null; }
		if (Arg("--motion") is { } m) Motion.Now = m switch { "none" => Motion.Level.None, "less" => Motion.Level.Less, _ => Motion.Level.All };
		else if (args.Contains("--driver")) Motion.Now = Motion.Level.None;
		if (Arg("--act") is { } act) on.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Actor(act));
		if (args.Contains("--try-talk")) on.CallDeferred(Node.MethodName.AddChild, new Fits());
		if (args.Contains("--clocked")) on.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Clocked());
	}

	/// <summary>
	/// Plays the game from a list, so that it can be filmed: <c>SECONDS:WHAT</c>, separated by semicolons, where WHAT is
	/// <c>press WORDS</c> (a button by some of its words), <c>key NAME</c>, <c>down NAME</c>, <c>up NAME</c>, <c>type LETTERS</c>, <c>hold X,Y</c>, <c>let X,Y</c>, <c>move X,Y</c>, or <c>click X,Y</c>.
	/// </summary>
	private sealed partial class Actor : Node
	{
		private readonly List<(float At, string What)> _list = new();
		private double _t;
		public Actor(string act)
		{
			foreach (var a in act.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
				_list.Add((float.Parse(a[..a.IndexOf(':')], System.Globalization.CultureInfo.InvariantCulture), a[(a.IndexOf(':') + 1)..].Trim()));
		}
		public override void _Process(double delta)
		{
			_t += delta;
			while (_list.Count > 0 && _t >= _list[0].At) { var w = _list[0].What; _list.RemoveAt(0); Do(w); }
		}
		private static Vector2 P(string s) { var p = s.Split(','); return new(float.Parse(p[0]), float.Parse(p[1])); }
		private void Do(string what)
		{
			var word = what.Split(' ')[0]; var rest = what[Math.Min(what.Length, word.Length + 1)..];
			void Key(string n, bool down) { var k = OS.FindKeycodeFromString(n); Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down }); }
			void Move(Vector2 at) => Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = Vector2.One });
			void Mouse(Vector2 at, bool down) { Move(at); Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at, ButtonMask = down ? MouseButtonMask.Left : 0 }); }
			switch (word)
			{
				case "key": Key(rest, true); Key(rest, false); break;
				case "down": Key(rest, true); break;
				case "up": Key(rest, false); break;
				case "type": foreach (var ch in rest) Input.ParseInputEvent(new InputEventKey { Keycode = OS.FindKeycodeFromString(ch.ToString().ToUpperInvariant()), Unicode = ch, Pressed = true }); break;
				case "move": Move(P(rest)); break;
				case "hold": Mouse(P(rest), true); break;
				case "let": Mouse(P(rest), false); break;
				case "click": Mouse(P(rest), true); Mouse(P(rest), false); break;
				case "press":
					var b = Print.Descendants<Button>(GetTree().Root).LastOrDefault(b => b.IsVisibleInTree() && !b.Disabled && (b.HasMeta("card") ? b.GetMeta("card").AsString() : b.Text).Contains(rest, StringComparison.OrdinalIgnoreCase));
					if (b == null) { GD.Print($"ACT: no button like {rest} at {_t:0.0}"); break; }
					var at = b.GetGlobalRect().GetCenter();
					Mouse(at, true); Mouse(at, false);
					break;
				default: GD.Print("ACT: what's " + what); break;
			}
		}
	}

	/// <summary><c>--try-talk</c>: sets everything that anybody ever says, in the size of type and the language it was started in, and says what didn't fit.</summary>
	private sealed partial class Fits : Control
	{
		public override void _Ready()
		{
			var g = new Game("fits", "Merriweather");
			int n = 0, wide = 0, bad = 0; var types = new SortedDictionary<int, int>();
			void Try(string id, string name, string stage, string text)
			{
				if (text.Length == 0) return;
				var t = new Talk(name, stage, text, null);
				AddChild(t);
				n++; if (t.Broad) wide++;
				var size = t.TypeSize; types[size] = types.GetValueOrDefault(size) + 1;
				if (t.Slip.Position.Y < Talk.Top - 0.5f || t.Slip.End.Y > Talk.Foot + 0.5f) { bad++; GD.Print($"FITS {id}: {t.Slip} at {size}"); }
				RemoveChild(t); t.Free();
			}
			foreach (var s in g.C.Scenes)
			{
				var name = s.Name ?? g.C.CastBy[s.Who].Name;
				Try(s.Id, name, g.Fill(s.Stage), g.Fill(s.Text));
				Try(s.Id + ".sell", name, "", g.Fill(s.SellReply));
				foreach (var c in s.Choices) Try(s.Id + "." + c.Id, name, "", g.Fill(c.Reply));
			}
			GD.Print($"FITS {n} said, {wide} on the wide slip, {bad} that didn't fit; type: {string.Join(", ", types.Select(t => $"{t.Key}px {t.Value}"))}");
		}
	}

	/// <summary><c>--clocked</c>: says each two seconds how long a frame takes, and what's in one.</summary>
	private sealed partial class Clocked : Node
	{
		private double _t; private int _n; private ulong _at;
		public override void _Process(double delta)
		{
			_t += delta; _n++;
			if (_t < 2) return;
			var now = Time.GetTicksUsec();
			GD.Print($"CLOCK {(_at == 0 ? 0 : (now - _at) / 1000.0 / _n):0.0} ms a frame; process {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.00} ms; {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws; {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed) / 1048576} MB of pictures; {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes");
			_t = 0; _n = 0; _at = now;
		}
	}
}
