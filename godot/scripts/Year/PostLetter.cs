using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Panacea.Slice;
using Panacea.UI;
using static Panacea.Slice.Lang;

namespace Year1885;

// a letter, opened, and what's done about it
public partial class PostScreen
{
	/// <summary>Where the envelope was that has just been opened, for the letter to come out of; null when it's been open a while.</summary>
	private Rect2? _from;

	/// <summary>A thumb under the flap.</summary>
	private void Open(LetterDef l, Envelope from)
	{
		var was = G.IsOpen(l.Id);
		var at = new Rect2(from.Position, from.Size);
		if (!G.OpenLetter(l.Id)) return;
		Sfx.Play("slit");
		_from = at;
		_shut = !was;
		_main.Save();
		Draw(null);
		_main.Sound();
	}
	/// <summary>Whether it hadn't been opened before: there's a quarter in it.</summary>
	private bool _shut;

	/// <summary>A letter, open on the table, with the lamp on it.</summary>
	private void Reading()
	{
		var l = G.Letter!;
		var sheet = Kit.Column(14);
		sheet.AddChild(Kit.Italic(l.Place, 21, HorizontalAlignment.Right));
		var text = G.Fill(l.Text);
		var body = Print.Body(System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]", "[u]$1[/u]"), Wide(text) > 260 ? 25 : 28, justify: false);
		sheet.AddChild(body);
		sheet.AddChild(Kit.Italic(G.Fill(l.Signed), 25, HorizontalAlignment.Right));
		if (l.Shown().Any())
		{
			sheet.AddChild(Print.Rule(1.4f, 0));
			sheet.AddChild(Kit.Italic(F($"A sorter would stop at: {string.Join(T(", "), l.Shown())}."), 18));
		}
		var paper = Kit.Slip(sheet, l.Hand == "black" ? 14 : 2, 34, Kit.White);
		paper.RotationDegrees = -0.7f;
		// what it came in lies by, for the hand it was addressed in
		var cover = new Envelope(G, l, () => { }) { Disabled = true, FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Ignore };
		cover.RemoveMeta("card");
		_body.AddChild(Kit.At(cover, 70, 612, 292, 166));
		cover.PivotOffset = new Vector2(146, 83);
		cover.RotationDegrees = 4;
		_body.AddChild(Kit.At(paper, 40, 78, 700));
		Aloud(l, System.Text.RegularExpressions.Regex.Replace(text, @"[\[\]]", ""), paper, body, sheet.GetChildren().OfType<Control>().SkipWhile(x => x != body).Skip(1).ToList());
		var may = G.CanWrite ? G.Answers().ToList() : new();
		var v = Kit.Column(10);
		v.AddChild(OnBlack(Kit.Wood(G.CanWrite ? T("What do you write?") : T("The lamp’s gone out"), 28, color: Print.Paper)));
		v.AddChild(OnBlack(Kit.Italic(G.CanWrite ? T("It would take the evening.") : T("There’s no oil left to answer it by."), 20, color: Print.Paper)));
		_body.AddChild(Kit.At(v, 792, 68, 464));
		var y = 148f;
		Button? first = null;
		// (there are never more than three; and everything that it does is on it, with the words no smaller than they need be)
		foreach (var c in may)
		{
			var id = c.Id;
			var b = Kit.Choice(G.Fill(c.Label), G.Fill(c.Note), 464, 138, () => Write(id), titleSize: 20, chips: G.Chips(G.ForecastLetter(id)));
			_body.AddChild(Kit.At(b, 792, y, 464, 138));
			first ??= b;
			y += 150;
		}
		var h = G.S.Rest.Length > 0 || G.Order().Any(o => o.Word.Length > 0 && l.Words().Contains(o.Word)) ? G.Falls(l) : null;
		var goes = h == null || h.Answer.Length == 0 ? T("It’ll go wherever the rack sends it, like the others. There’s nothing on the rack yet.")
			: h.Word.Length == 0 ? F($"It’ll go in the last hole, with whatever’s left over. As the rack stands, that’s: {G.Printed1(h.Answer).Label}.")
			: F($"It’ll drop in {T(h.Word)}, with the others. As the rack stands, that’s: {G.Printed1(h.Answer).Label}.");
		var back = Kit.Choice(T("Lay it back with the rest"), goes, 464, 122, () => { G.AnswerLetter(""); _main.Save(); Sfx.Play("paper_fold"); Draw(null); _main.Sound(); }, titleSize: 20, chips: G.Chips(G.ForecastLetter("")));
		_body.AddChild(Kit.At(back, 792, Math.Max(y + 14, 600), 464, 122));
		YearMain.Start(first ?? back);
	}

	/// <summary>
	/// It comes out of the envelope, and unfolds; the quarter rolls away to the dish; and it's read, in the voice of whoever wrote it, with the ink
	/// coming up as it's said. Whatever's to be done about it can be done from the first.
	/// </summary>
	private void Aloud(LetterDef l, string text, Control paper, RichTextLabel body, List<Control> after)
	{
		var from = _from;
		_from = null;
		if (Motion.Now == Motion.Level.None) return;
		var c = Cues.On(_body);
		var may = 0.1f;
		if (from is { } at && Motion.Now == Motion.Level.All)
		{
			// (its place is its own corner, till it's as large as it will be)
			var home = new Vector2(40, 78);
			paper.PivotOffset = Vector2.Zero;
			c.Sound(0.16f, "unfold");
			void Lay(float f, float g)
			{
				if (!IsInstanceValid(paper)) return;
				paper.Scale = new Vector2(Mathf.Lerp(0.38f, 1, f), Mathf.Lerp(0.38f, 1, f) * Mathf.Lerp(0.34f, 1, g));
				paper.Position = at.Position.Lerp(home, f) - new Vector2(0, 46 * MathF.Sin(f * MathF.PI));
				paper.RotationDegrees = Mathf.Lerp(-6, -0.7f, f);
			}
			Lay(0, 0);
			c.Over(0.02f, 0.2f, f => Lay(f, 0)).Over(0.2f, 0.2f, f => Lay(1, f), Ease.Back);
			if (_shut)
			{
				var coin = new Coin { Position = at.GetCenter() };
				_body.AddChild(coin);
				var floor = PostTable.Dish.Y - 14;
				c.Over(0.1f, 0.3f, f => { coin.Position = new Vector2(Mathf.Lerp(at.GetCenter().X, at.GetCenter().X + 30, f), Mathf.Lerp(at.GetCenter().Y, floor, f)); coin.Turn = f; }, Ease.In);
				c.Sound(0.38f, "coin");
				c.Over(0.4f, 0.55f, f => { coin.Position = new Vector2(Mathf.Lerp(at.GetCenter().X + 30, PostTable.Dish.X, f), floor - 16 * Math.Abs(MathF.Sin(f * 8)) * (1 - f)); coin.Turn = f * 3; });
				c.At(0.96f, () => { coin.QueueFree(); _table.Quarters(G.S.Sack.Count(G.IsOpen)); });
			}
			may = 0.42f;
		}
		_shut = false;
		body.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
		body.VisibleCharacters = 0;
		foreach (var x in after) x.Modulate = Colors.Transparent;
		var (who, how) = (PostVoice.Of(l), PostVoice.How(l));
		var line = System.Threading.Tasks.Task.Run(() => PostVoice.Read(text, who, how));
		var begun = false;
		void All() { if (!IsInstanceValid(body)) return; body.VisibleCharacters = -1; foreach (var x in after) x.Modulate = Colors.White; }
		c.Until(may, t =>
		{
			if (!IsInstanceValid(body)) return true;
			if (!line.IsCompleted) return false;
			var said = line.Result;
			if (!begun) { begun = true; Voice.Begin(said); }
			var now = Voice.Now;
			if (now < 0) return true;
			var n = body.VisibleCharacters;
			while (n < said.At.Length && said.At[n] <= now) n++;
			body.VisibleCharacters = n;
			return n >= said.At.Length;
		}, () => { if (!begun || Voice.Now >= 0 && IsInstanceValid(body) && body.VisibleCharacters < text.Length) Voice.Stop(); All(); });
		c.Go();
	}

	private void Write(string id)
	{
		if (!G.AnswerLetter(id)) return;
		_main.Save();
		Voice.Stop();
		Sfx.Play("pen");
		Kit.Clear(_body);
		_table.Lay(Lies.Letter, G.Letters, G.S.Lamp, G.S.Sack.Count(G.IsOpen));
		var v = Kit.Column(16);
		var says = Kit.Roman(G.Reply ?? "", 27);
		v.AddChild(says);
		if (G.Taken is { } line) v.AddChild(Kit.Italic(F($"You copy a line out of it. It would look well in print: “{G.LineText(line)}”"), 21));
		var him = new Puppet("wc_postman", 560, new Vector2(236, 792)) { Halo = 4.5f };
		_body.AddChild(him);
		var slip = Kit.Slip(v, 3, 30, Kit.White);
		_body.AddChild(Kit.At(slip, 460, 210, 740));
		var on = Kit.Lever(T("PUT IT IN THE POST ☞"), 420, 60, () => Post(slip, him), 25, sound: "postmark");
		_body.AddChild(Kit.At(on, 836, 726, 420, 60));
		// (it's written as fast as he can write)
		if (Motion.Now != Motion.Level.None)
		{
			var c = Cues.On(_body);
			c.Idle = true;
			says.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
			says.VisibleRatio = 0;
			c.Over(0.05f, 0.75f, f => { if (IsInstanceValid(says)) says.VisibleRatio = f; }, Ease.Even);
			c.At(0.8f, () => { if (IsInstanceValid(him)) him.React(Mood.Thanks); });
			c.Go();
		}
		YearMain.Start(on);
	}

	/// <summary>It's stamped, and folded, and he has it. The table's there behind it already.</summary>
	private void Post(Control slip, Puppet him)
	{
		if (Motion.Now != Motion.Level.All) { Draw(null); _main.Sound(); return; }
		var at = slip.Position; var size = slip.Size;
		var bag = him.HandAt(false);
		foreach (var x in new Control[] { slip, him }) _body.RemoveChild(x);
		Draw(null);
		_main.Sound();
		var over = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
		AddChild(over);
		// (a slip lays out whatever's put in it: the stamp goes on a sheet with it)
		var card = new Control { Position = at, Size = size, PivotOffset = size / 2, MouseFilter = MouseFilterEnum.Ignore };
		over.AddChild(him); over.AddChild(card);
		card.AddChild(slip);
		slip.Position = Vector2.Zero;
		var mark = new PostMark { Position = new Vector2(size.X - 96, size.Y - 34) };
		card.AddChild(mark);
		var c = Cues.On(over);
		c.Idle = true;
		c.Over(0, 0.07f, f => mark.Scale = Vector2.One * (1.7f - 0.7f * f), Ease.In);
		c.Over(0.14f, 0.3f, f => { card.Scale = new Vector2(1 - 0.86f * f, 1 - 0.7f * f); card.Position = at.Lerp(bag - size / 2, f); card.RotationDegrees = -20 * f; }, Ease.In);
		c.At(0.44f, () => { card.Visible = false; him.Walk(new Vector2(-190, 792), 560, 0.45f); });
		c.At(0.92f, over.QueueFree);
		c.Go();
	}
}

/// <summary>The date, and where, in two rings, with lines after it.</summary>
public sealed partial class PostMark : Prop
{
	public override void _Draw()
	{
		DrawArc(Vector2.Zero, 44, 0, Mathf.Tau, 48, new Color(Print.Ink, 0.85f), 4, true);
		DrawArc(Vector2.Zero, 30, 0, Mathf.Tau, 40, new Color(Print.Ink, 0.7f), 2, true);
		DrawString(Print.Rye, new Vector2(-30, 6), "1887", HorizontalAlignment.Center, 60, 17, Print.Ink);
		for (var i = -2; i <= 2; i++) DrawPolyline(Enumerable.Range(0, 7).Select(k => new Vector2(46 + k * 9, i * 13 + (k % 2 == 0 ? 3 : -3))).ToArray(), new Color(Print.Ink, 0.75f), 2.6f, true);
	}
}
