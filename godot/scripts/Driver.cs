using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;

namespace Panacea;

/// <summary>
/// Dev tool for scripted playtesting (reviewers, smoke tests): with <c>-- --driver PORT</c> the
/// game listens on 127.0.0.1:PORT for one JSON object per line and answers each with one JSON
/// line. Input is synthesised through Godot's own input pipeline, so it exercises the real UI.
///
/// Actions: {"click":[x,y]} {"rclick":[x,y]} {"move":[x,y]} {"scroll":[x,y,steps]} (negative = up)
/// {"key":"Escape"} {"type":"some text"} {"wait":ms} {"shot":"/abs/path.png"}
/// Modifiers: a key or a click may be made with "shift", "ctrl", "alt" or "meta" held:
/// {"key":"Tab","shift":true}, or in the key's name {"key":"Shift+Enter"}; {"click":[x,y],"shift":true}.
/// The reply to a key names the key and the modifiers it was sent with.
/// {"focus":true} where the keyboard focus is.
/// {"targets":true} clickable things on screen: buttons, paper items, jars (text, tooltip, rect)
/// {"read":true} visible text on screen with positions; {"state":true} the game as the player sees it.
/// {"orphans":true} nodes made and never freed, by kind (what the log would call leaked at exit).
/// </summary>
public partial class Driver : Node
{
	private TcpListener? _listener;
	private TcpClient? _client;
	private StreamReader? _in;
	private StreamWriter? _out;
	private readonly Queue<string> _pending = new();
	private ulong _waitUntil;
	private int _framesLeft = -1;
	private string? _shotPath;
	private Func<JsonObject>? _state;

	public static Driver? Start(Node parent, int port, Func<JsonObject> state)
	{
		var d = new Driver { _state = state };
		parent.AddChild(d);
		try
		{
			d._listener = new TcpListener(IPAddress.Loopback, port);
			d._listener.Start();
		}
		catch (Exception e)
		{
			d._listener = null;
			GD.PrintErr($"DRIVER could not listen on {port}: {e.Message}");
			return d;
		}
		GD.Print($"DRIVER listening on 127.0.0.1:{port}");
		return d;
	}

	public override void _ExitTree()
	{
		_listener?.Stop();
		_client?.Close();
	}

	public override void _Process(double delta)
	{
		if (_listener == null) return;
		// one reviewer at a time: a new connection replaces the old one (whose end may be gone)
		if (_listener.Pending())
		{
			if (_client != null && _pending.Count == 0 && _waitUntil == 0 && _framesLeft < 0) Drop();
		}
		if (_client == null && _listener.Pending())
		{
			_client = _listener.AcceptTcpClient();
			var s = _client.GetStream();
			_in = new StreamReader(s, new UTF8Encoding(false));
			_out = new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
		}
		if (_client == null) return;
		try
		{
			while (_client.Available > 0 && _in!.Peek() >= 0)
			{
				var line = _in.ReadLine();
				if (!string.IsNullOrWhiteSpace(line)) _pending.Enqueue(line);
			}
		}
		catch (Exception) { Drop(); return; }
		if (!_client.Connected) { Drop(); return; }

		// a screenshot waits a couple of drawn frames so the input has been laid out and painted
		if (_framesLeft > 0) { _framesLeft--; return; }
		if (_framesLeft == 0)
		{
			_framesLeft = -1;
			var img = GetViewport().GetTexture().GetImage();
			var err = img.SavePng(_shotPath!);
			Reply(new JsonObject { ["ok"] = err == Error.Ok, ["shot"] = _shotPath, ["error"] = err == Error.Ok ? null : err.ToString() });
			return;
		}
		if (_waitUntil > Time.GetTicksMsec()) return;
		if (_waitUntil != 0) { _waitUntil = 0; Reply(new JsonObject { ["ok"] = true }); return; }
		if (_pending.Count == 0) return;
		Run(_pending.Dequeue());
	}

	private void Drop()
	{
		_client?.Close();
		_client = null;
		_pending.Clear();
	}

	private void Reply(JsonObject o)
	{
		try { _out?.WriteLine(o.ToJsonString()); } catch (Exception) { Drop(); }
	}

	private void Run(string line)
	{
		JsonObject a;
		try { a = JsonNode.Parse(line)!.AsObject(); }
		catch (Exception e) { Reply(new JsonObject { ["ok"] = false, ["error"] = "bad json: " + e.Message }); return; }
		try
		{
			if (a["click"] is JsonArray c) { Click(P(c), MouseButton.Left, Modifiers(a)); Reply(Ok()); }
			else if (a["rclick"] is JsonArray rc) { Click(P(rc), MouseButton.Right, Modifiers(a)); Reply(Ok()); }
			else if (a["move"] is JsonArray m) { Move(P(m)); Reply(Ok()); }
			else if (a["scroll"] is JsonArray sc)
			{
				var at = P(sc);
				var steps = sc.Count > 2 ? sc[2]!.GetValue<int>() : 3;
				Move(at);
				for (var i = 0; i < Math.Abs(steps); i++)
				{
					var btn = steps > 0 ? MouseButton.WheelDown : MouseButton.WheelUp;
					Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = btn, Pressed = true, Position = at, GlobalPosition = at, Factor = 1 });
					Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = btn, Pressed = false, Position = at, GlobalPosition = at, Factor = 1 });
				}
				Reply(Ok());
			}
			else if (a["focus"] is not null)
			{
				// where the keyboard is: the focused control's kind, text and rectangle
				var f = GetViewport().GuiGetFocusOwner();
				var text = f switch { Button bt => Caption(bt), Label lb => lb.Text, _ => f?.Name.ToString() ?? "" };
				var r = f?.GetGlobalRect() ?? new Rect2();
				Reply(new JsonObject { ["ok"] = true, ["focus"] = f?.GetClass() ?? "none", ["text"] = text, ["rect"] = new JsonArray((int)r.Position.X, (int)r.Position.Y, (int)r.Size.X, (int)r.Size.Y) });
			}
			else if (a["key"] is JsonNode k)
			{
				// "Shift+Tab" in the key's own name, or the modifiers as fields: {"key":"Tab","shift":true}
				var name = k.GetValue<string>();
				var (shift, ctrl, alt, meta) = Modifiers(a);
				var parts = name.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
				if (parts.Length > 1)
				{
					foreach (var mod in parts[..^1])
						switch (mod.ToLowerInvariant())
						{
							case "shift": shift = true; break;
							case "ctrl" or "control": ctrl = true; break;
							case "alt": alt = true; break;
							case "meta" or "cmd" or "super": meta = true; break;
							default: throw new ArgumentException($"unknown modifier: {mod}");
						}
					name = parts[^1];
				}
				var code = OS.FindKeycodeFromString(name);
				if (code == Key.None) throw new ArgumentException($"unknown key: {name}");
				var held = Hold(shift, ctrl, alt, meta);
				Input.ParseInputEvent(With(new InputEventKey { Keycode = code, PhysicalKeycode = code, Pressed = true }, shift, ctrl, alt, meta));
				Input.ParseInputEvent(With(new InputEventKey { Keycode = code, PhysicalKeycode = code, Pressed = false }, shift, ctrl, alt, meta));
				Release(held);
				Reply(new JsonObject { ["ok"] = true, ["key"] = OS.GetKeycodeString(code), ["shift"] = shift, ["ctrl"] = ctrl, ["alt"] = alt, ["meta"] = meta });
			}
			else if (a["type"] is JsonNode t)
			{
				foreach (var ch in t.GetValue<string>())
				{
					Input.ParseInputEvent(new InputEventKey { Unicode = ch, Pressed = true, Keycode = Key.None });
					Input.ParseInputEvent(new InputEventKey { Unicode = ch, Pressed = false, Keycode = Key.None });
				}
				Reply(Ok());
			}
			else if (a["wait"] is JsonNode w) _waitUntil = Time.GetTicksMsec() + (ulong)Math.Max(1, w.GetValue<int>());
			else if (a["shot"] is JsonNode sp) { _shotPath = sp.GetValue<string>(); _framesLeft = 3; }
			else if (a.ContainsKey("targets")) Reply(new JsonObject { ["ok"] = true, ["targets"] = Targets() });
			else if (a.ContainsKey("read")) Reply(new JsonObject { ["ok"] = true, ["text"] = ReadText() });
			else if (a.ContainsKey("state")) Reply(new JsonObject { ["ok"] = true, ["state"] = _state?.Invoke() });
			else if (a.ContainsKey("orphans")) Reply(new JsonObject { ["ok"] = true, ["orphans"] = Orphans() });
			else Reply(new JsonObject { ["ok"] = false, ["error"] = "unknown action: " + line });
		}
		catch (Exception e) { Reply(new JsonObject { ["ok"] = false, ["error"] = e.Message }); }
	}

	private static JsonObject Ok() => new() { ["ok"] = true };
	private static Vector2 P(JsonArray a) => new(a[0]!.GetValue<float>(), a[1]!.GetValue<float>());

	/// <summary>With nothing drawn there's no window to speak of, and what's sent goes to the page itself, in the page's own points.</summary>
	private static void Send(InputEvent e)
	{
		if (DisplayServer.GetName() == "headless") ((SceneTree)Engine.GetMainLoop()).Root.PushInput(e, true);
		else Input.ParseInputEvent(e);
	}

	private static void Move(Vector2 at)
	{
		Input.WarpMouse(at);
		Send(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = new Vector2(1, 1) });
	}

	private static void Click(Vector2 at, MouseButton b, (bool Shift, bool Ctrl, bool Alt, bool Meta) mods = default)
	{
		Move(at);
		var held = Hold(mods.Shift, mods.Ctrl, mods.Alt, mods.Meta);
		Send(With(new InputEventMouseButton { ButtonIndex = b, Pressed = true, Position = at, GlobalPosition = at }, mods.Shift, mods.Ctrl, mods.Alt, mods.Meta));
		Send(With(new InputEventMouseButton { ButtonIndex = b, Pressed = false, Position = at, GlobalPosition = at }, mods.Shift, mods.Ctrl, mods.Alt, mods.Meta));
		Release(held);
	}

	// ---------- modifier keys: {"key":"Tab","shift":true}, {"key":"Shift+Enter"}, {"click":[x,y],"shift":true} ----------

	/// <summary>The modifiers an action asks to be held: "shift", "ctrl", "alt", "meta", each true or absent.</summary>
	private static (bool Shift, bool Ctrl, bool Alt, bool Meta) Modifiers(JsonObject a)
	{
		bool Held(string mod) => a[mod] is JsonValue v && v.TryGetValue<bool>(out var on) && on;
		return (Held("shift"), Held("ctrl"), Held("alt"), Held("meta"));
	}

	/// <summary>Marks an event as made with the modifiers held, as the keyboard would.</summary>
	private static T With<T>(T e, bool shift, bool ctrl, bool alt, bool meta) where T : InputEventWithModifiers
	{
		e.ShiftPressed = shift;
		e.CtrlPressed = ctrl;
		e.AltPressed = alt;
		e.MetaPressed = meta;
		return e;
	}

	/// <summary>
	/// A held modifier is a key too: it goes down before the key or click it modifies and comes up
	/// after, as on a keyboard, so code that asks the keyboard itself (Input.IsKeyPressed) sees it
	/// as well as code that reads the event's own flags.
	/// </summary>
	private static List<Key> Hold(bool shift, bool ctrl, bool alt, bool meta)
	{
		var keys = new List<Key>();
		if (shift) keys.Add(Key.Shift);
		if (ctrl) keys.Add(Key.Ctrl);
		if (alt) keys.Add(Key.Alt);
		if (meta) keys.Add(Key.Meta);
		foreach (var key in keys) Input.ParseInputEvent(ModifierKey(key, true, keys));
		return keys;
	}

	private static void Release(List<Key> keys)
	{
		for (var i = keys.Count - 1; i >= 0; i--) Input.ParseInputEvent(ModifierKey(keys[i], false, keys.Take(i).ToList()));
	}

	private static InputEventKey ModifierKey(Key key, bool down, List<Key> held) =>
		With(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down },
			held.Contains(Key.Shift) && (down || key != Key.Shift), held.Contains(Key.Ctrl) && (down || key != Key.Ctrl),
			held.Contains(Key.Alt) && (down || key != Key.Alt), held.Contains(Key.Meta) && (down || key != Key.Meta));

	private IEnumerable<Control> Visible()
	{
		var screen = GetViewport().GetVisibleRect();
		var stack = new Stack<Node>();
		stack.Push(GetTree().Root);
		while (stack.Count > 0)
		{
			var n = stack.Pop();
			if (n is CanvasItem ci && !ci.Visible) continue;
			if (n is Control c)
			{
				var r = c.GetGlobalRect();
				if (r.Size.X > 1 && r.Size.Y > 1 && screen.Intersects(r)) yield return c;
			}
			foreach (var k in n.GetChildren()) stack.Push(k);
		}
	}

	private static JsonArray Rect(Rect2 r) => new((int)r.Position.X, (int)r.Position.Y, (int)r.Size.X, (int)r.Size.Y);

	private static string TextIn(Node n)
	{
		var parts = new List<string>();
		void Walk(Node x)
		{
			if (x is Label l && !string.IsNullOrWhiteSpace(l.Text)) parts.Add(l.Text);
			else if (x is RichTextLabel rt && !string.IsNullOrWhiteSpace(rt.GetParsedText())) parts.Add(rt.GetParsedText());
			foreach (var k in x.GetChildren()) Walk(k);
		}
		Walk(n);
		var s = string.Join(" | ", parts).Replace("\n", " ");
		return s.Length > 160 ? s[..160] + "…" : s;
	}

	/// <summary>A button's words: its own, or those of the card drawn on it.</summary>
	private static string Caption(Button b) => b.Text.Length > 0 || !b.HasMeta("card") ? b.Text : b.GetMeta("card").AsString();

	private JsonArray Targets()
	{
		var list = new JsonArray();
		foreach (var c in Visible())
		{
			if (c is Button b)
				list.Add(new JsonObject { ["kind"] = "button", ["text"] = Caption(b), ["disabled"] = b.Disabled, ["tooltip"] = b.TooltipText, ["rect"] = Rect(b.GetGlobalRect()) });
			else if (c.MouseDefaultCursorShape == Control.CursorShape.PointingHand)
				list.Add(new JsonObject { ["kind"] = "clickable", ["text"] = TextIn(c), ["tooltip"] = c.TooltipText, ["rect"] = Rect(c.GetGlobalRect()) });
			else if (c is LineEdit le)
				list.Add(new JsonObject { ["kind"] = "text field", ["text"] = le.Text, ["rect"] = Rect(le.GetGlobalRect()) });
		}
		return list;
	}

	/// <summary>
	/// Nodes made and never set in the tree (or taken out of it and not freed), by kind: what the log
	/// would close on as "ObjectDB instances were leaked at exit". A count that grows each time a
	/// screen is rebuilt is a leak; one that does not is something kept aside on purpose. (A debug
	/// build's own list: empty in an exported game.)
	/// </summary>
	private static JsonArray Orphans()
	{
		var kinds = new Dictionary<string, (int Count, string Sample)>();
		// (asked for by name: the typed call hands the ids back as 32-bit numbers, which they are not)
		foreach (var id in ClassDB.ClassCallStatic("Node", "get_orphan_node_ids").AsGodotArray())
		{
			if (GodotObject.InstanceFromId(id.AsUInt64()) is not Node n || n.IsQueuedForDeletion()) continue;
			// only the head of each orphaned branch: its children are orphans with it
			if (n.GetParent() != null) continue;
			var kind = n.GetType().Name;
			var text = n switch { Button b => b.Text, Label l => l.Text, LineEdit e => e.Text, _ => TextIn(n) };
			kinds[kind] = (kinds.TryGetValue(kind, out var k) ? k.Count + 1 : 1, text.Length > 60 ? text[..60] + "…" : text);
		}
		var list = new JsonArray();
		foreach (var (kind, v) in kinds.OrderByDescending(x => x.Value.Count))
			list.Add(new JsonObject { ["kind"] = kind, ["count"] = v.Count, ["text"] = v.Sample });
		return list;
	}

	private JsonArray ReadText()
	{
		var list = new JsonArray();
		foreach (var c in Visible())
		{
			var t = c switch { Label l => l.Text, RichTextLabel r => r.GetParsedText(), _ => null };
			if (!string.IsNullOrWhiteSpace(t)) list.Add(new JsonObject { ["text"] = t.Replace("\n", " "), ["rect"] = Rect(c.GetGlobalRect()) });
		}
		return list;
	}
}
