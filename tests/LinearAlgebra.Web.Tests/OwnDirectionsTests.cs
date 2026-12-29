using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 9: what its experiments allow and say, and what its text claims about them, tried with every place of the rings, every answer and every step.
/// Whether everything is connected to the right buttons is tried by tools/try/own-directions.mjs.
/// </summary>
public class OwnDirectionsTests
{
    // ---- Which arrows stay on their line? ----

    // The moves once more, without a matrix: what they make of an arrow, and by what they multiply it if it stays on its line.
    private static readonly (Func<double, double, Vector2D> Does, Func<double, double, double?> Factor, OwnKind Kind)[] s_moves =
    [
        ((x, y) => new(1.5 * x + y, 0.5 * x + y), (x, y) => x == 2 * y ? 2 : x == -y ? 0.5 : null, OwnKind.Two),
        ((x, y) => new(0 - x, y), (x, y) => y == 0 ? -1 : x == 0 ? 1 : null, OwnKind.Two),
        ((x, y) => new(x + y, y), (_, y) => y == 0 ? 1 : null, OwnKind.One),
        ((x, y) => new(0 - y, x), (_, _) => null, OwnKind.None),
        ((x, y) => new(2 * x, 2 * y), (_, _) => 2, OwnKind.Every),
    ];

    private static readonly Vector2D[] s_places = [.. from x in Enumerable.Range(-4, 9) from y in Enumerable.Range(-3, 7) select new Vector2D(x / 2.0, y / 2.0)];

    private static Hunt HuntWith(int move) => Hunt.Beginning.Choose(move);

    [Test]
    public void EveryPlaceOfTheRingAgainstEveryMove()
    {
        Assert.That((Hunt.Limits, Hunt.Snap, s_places.Length), Is.EqualTo((new Area(-2, -1.5, 2, 1.5), 0.5, 63)), "these are all places that the ring can reach");
        Assert.That(Hunt.Moves, Has.Count.EqualTo(s_moves.Length));
        for (int move = 0; move < s_moves.Length; move++)
        {
            Assert.That(HuntWith(move).Kind, Is.EqualTo(s_moves[move].Kind));
            foreach (Vector2D v in s_places)
            {
                Hunt hunt = HuntWith(move).Take(v);
                double? factor = v == Vector2D.Zero ? null : s_moves[move].Factor(v.X, v.Y);
                Assert.That((hunt.W, hunt.Factor), Is.EqualTo((s_moves[move].Does(v.X, v.Y), factor)), $"{hunt}");
                Assert.That(hunt.W.X, Is.InRange(Hunt.Area.XMin + 0.5, Hunt.Area.XMax - 0.5), "with room for its name");
                Assert.That(hunt.W.Y, Is.InRange(Hunt.Area.YMin + 0.9, Hunt.Area.YMax - 0.9), "with room for its name");
                Assert.That(hunt.Found.Contains(v), Is.EqualTo(factor is not null && !HuntWith(move).Found.Any(found => found != v && AreOnOneLine(found, v))), $"{hunt}");
                if (v != Vector2D.Zero && factor is null)
                {
                    double swing = (hunt.W.Direction!.Value - v.Direction!.Value + 540) % 360 - 180;
                    Assert.That(hunt.Swing, Is.EqualTo(swing).Within(1e-9), $"{hunt}");
                    Assert.That(Math.Abs(Math.Round(swing)), Is.InRange(1, 179), "0° or 180° would look like an arrow on its line");
                }
            }
        }
    }

    [Test]
    public void OnlyTheLastMoveBeginsWithALine()
    {
        Assert.That(Enumerable.Range(0, 5).Select(move => HuntWith(move).Found.Count), Is.EqualTo(new[] { 0, 0, 0, 0, 1 }));
        Assert.That(Hunt.Beginning, Is.EqualTo(HuntWith(0) with { Found = Hunt.Beginning.Found, Solved = Hunt.Beginning.Solved }));
        Assert.That((Hunt.Beginning.V, Hunt.Beginning.Answer, Hunt.Beginning.IsMoved), Is.EqualTo((new Vector2D(1, 1), (OwnKind?)null, false)));
    }

    [Test]
    public void WhoeverVisitsAllPlacesFindsEveryLineOnce()
    {
        // Of all 63 places, 31 pairs lie opposite each other, and several of them share a line.
        int[] lines = [.. Enumerable.Range(0, 5).Select(move => s_places.Aggregate(HuntWith(move), (hunt, v) => hunt.Take(v)).Found.Count)];
        Assert.That(lines[..4], Is.EqualTo(new[] { 2, 2, 1, 0 }));
        Assert.That(lines[4], Is.EqualTo(s_places.Where(v => v != Vector2D.Zero).Select(v => Math.Round((v.Direction!.Value % 180), 6)).Distinct().Count()));

        for (int move = 0; move < 5; move++)
        {
            foreach (Vector2D v in s_places)
            {
                Hunt once = HuntWith(move).Take(v);
                Hunt again = once.Take(new Vector2D(0.5, 1.5)).Take(v);
                Assert.That(again.Found.Count(found => AreOnOneLine(found, v) || v == Vector2D.Zero), Is.LessThanOrEqualTo(v == Vector2D.Zero ? again.Found.Count : 1), $"{again}");
                Assert.That(again.IsNew, Is.False, "it was there before");
                Assert.That(once.Take(-v).IsNew, Is.False, "the opposite arrow is on the same line");
            }
        }
    }

    [Test]
    public void AnArrowWithoutLengthCountsForNothing()
    {
        for (int move = 0; move < 5; move++)
        {
            Hunt before = HuntWith(move);
            Hunt hunt = before.Take(Vector2D.Zero);
            Assert.That((hunt.Found.Count, hunt.IsNew, hunt.Factor), Is.EqualTo((before.Found.Count, false, (double?)null)));
            AssertSentences(hunt.Sentences,
                "Now v has no length, and neither has w. Such an arrow lies on every line through 0, so it does not count.",
                "Jetzt hat v keine Länge, und w auch nicht. So ein Pfeil liegt auf jeder Geraden durch 0, also zählt er nicht.");
        }
    }

    [Test]
    public void AnotherMoveTakesLinesAnswerAndHintAway()
    {
        Hunt hunt = Hunt.Beginning.Take(new(2, 1)).Say(OwnKind.Every).Toggle();
        Assert.That((hunt.Found.Count, hunt.IsMoved, hunt.Hint(Lang.En)), Is.Not.EqualTo((0, false, "")));
        for (int move = 0; move < 5; move++)
        {
            Hunt next = hunt.Choose(move);
            Assert.That((next.Answer, next.IsMoved, next.Hint(Lang.En), next.Found.Count), Is.EqualTo(((OwnKind?)null, false, "", move == 4 ? 1 : 0)));
        }
    }

    [Test]
    public void EveryChangeButTheButtonPutsThePlaneToRest()
    {
        Hunt moved = Hunt.Beginning.Toggle();
        Assert.That(moved.IsMoved);
        Assert.That(moved.Toggle().IsMoved, Is.False);
        Assert.That(moved.Take(new(1, 0)).IsMoved, Is.False);
        Assert.That(moved.Say(OwnKind.Two).IsMoved, Is.False);
        Assert.That(moved.Choose(0).IsMoved, Is.False);
    }

    /// <summary>"The lines that you have found are still where they were": at the end of the move, and on the way there as well.</summary>
    [Test]
    public void OnTheWayTheLinesKeepTheirPlaceAndEverythingEndsExactly()
    {
        foreach (int move in Enumerable.Range(0, 5))
        {
            Hunt all = s_places.Aggregate(HuntWith(move), (hunt, v) => hunt.Take(v));
            for (int step = 0; step <= 100; step++)
            {
                Matrix2D way = all.Move.Way(step / 100.0);
                Assert.That(all.Found.Select(line => Math.Abs(new Matrix2D(line, way * line).Determinant)), Is.All.LessThan(1e-12), $"{all.Move.NameEn} at {step} %");
                Assert.That(way.IsFlat, Is.EqualTo(move == 1 && step == 50), "only a mirror flattens the plane on its way");
            }

            Assert.That((all.Move.Way(0), all.Move.Way(1)), Is.EqualTo((Matrix2D.Resting, all.Move.Matrix)));
        }
    }

    [Test]
    public void TheTickComesWithTheRightAnswerAndEveryLine()
    {
        Hunt pulled = Hunt.Beginning.Say(OwnKind.Two);
        Assert.That(pulled.Solved, Is.Empty, "the lines are missing");
        Assert.That(pulled.Take(new(2, 1)).Solved, Is.Empty, "one of them is missing");
        Assert.That(pulled.Take(new(2, 1)).Take(new(-1, 1)).Solved, Is.EqualTo(new[] { 0 }));
        Hunt found = Hunt.Beginning.Take(new(2, 1)).Take(new(-1, 1));
        Assert.That(found.Solved, Is.Empty, "the answer is missing");
        Assert.That(found.Say(OwnKind.One).Solved, Is.Empty, "the answer is wrong");
        Hunt done = found.Say(OwnKind.One).Say(OwnKind.Two).Say(OwnKind.Two);
        Assert.That(done.Solved, Is.EqualTo(new[] { 0 }), "only once");
        done = done.Choose(3).Say(OwnKind.None).Choose(4).Say(OwnKind.Every).Choose(2).Take(new(-1, 0)).Say(OwnKind.One).Choose(1).Say(OwnKind.Two).Take(new(0, 1)).Take(new(1, 0));
        Assert.That(done.Solved, Is.EqualTo(new[] { 0, 3, 4, 2, 1 }));
        Assert.That(done.Say(OwnKind.None).Solved, Has.Count.EqualTo(5), "whoever tries another answer afterwards loses nothing");
    }

    /// <summary>Every answer with every number of lines found, at every place of the ring: a hint never contradicts what can be seen.</summary>
    [Test]
    public void EveryHintFitsWhatCanBeSeen()
    {
        foreach (int move in Enumerable.Range(0, 5))
        {
            foreach (OwnKind answer in Hunt.Answers)
            {
                foreach (Hunt before in new[] { HuntWith(move), HuntWith(move).Take(new(1, 0)), HuntWith(move).Take(new(0, 1)).Take(new(1, 0)).Take(new(2, 1)).Take(new(1, -1)) })
                {
                    foreach (Vector2D v in s_places)
                    {
                        Hunt hunt = before.Say(answer).Take(v);
                        string hint = hunt.Hint(Lang.En);
                        bool isRight = answer == s_moves[move].Kind;
                        bool isMissing = isRight && answer is (OwnKind.One or OwnKind.Two) && hunt.Found.Count < (int)answer;
                        bool swings = v != Vector2D.Zero && s_moves[move].Factor(v.X, v.Y) is null;
                        Assert.That(hint, Is.Not.Empty);
                        Assert.That(hint.StartsWith("Right"), Is.EqualTo(isRight), $"{hunt}: {hint}");
                        Assert.That(hunt.Hint(Lang.De).StartsWith("Stimmt"), Is.EqualTo(isRight), $"{hunt}: {hint}");
                        Assert.That(hint.Contains("Can you find"), Is.EqualTo(isMissing), $"{hunt}: {hint}");
                        Assert.That(hint.Contains("right now it does"), Is.EqualTo(answer == OwnKind.Every && !isRight && swings), $"{hunt}: {hint}");
                        Assert.That(hint.Contains("already"), Is.EqualTo(!isRight && answer != OwnKind.Every && hunt.Found.Count > (int)answer), $"{hunt}: {hint}");
                    }
                }
            }
        }
    }

    [Test]
    public void TheHints()
    {
        Hunt pulled = Hunt.Beginning, one = pulled.Take(new(2, 1)), both = one.Take(new(1, -1)), slanted = HuntWith(2), turned = HuntWith(3), larger = HuntWith(4);
        AssertHint(pulled.Say(OwnKind.None), "There is at least one. Drag v halfway around 0: on the way, it passes every line once.", "Mindestens eine gibt es. Zieh v halb um 0 herum: Dabei kommt es an jeder Geraden einmal vorbei.");
        AssertHint(one.Say(OwnKind.None), "But you have already found one.", "Aber eine hast du schon gefunden.");
        AssertHint(one.Say(OwnKind.One), "There are more. Drag v halfway around 0: on the way, it passes every line once.", "Es gibt mehr. Zieh v halb um 0 herum: Dabei kommt es an jeder Geraden einmal vorbei.");
        AssertHint(both.Say(OwnKind.One), "But you have already found two.", "Aber du hast schon zwei gefunden.");
        AssertHint(pulled.Say(OwnKind.Two), "Right, there are two. Can you find them?", "Stimmt, es gibt zwei. Findest du sie?");
        AssertHint(one.Say(OwnKind.Two), "Right, there are two. Can you find the other one as well?", "Stimmt, es gibt zwei. Findest du die andere auch noch?");
        AssertHint(both.Say(OwnKind.Two), "Right, there are these two and no others.", "Stimmt, es gibt diese beiden und keine andere.");
        AssertHint(pulled.Say(OwnKind.Every), "Then v would never swing round. But look: right now it does.", "Dann würde v nie herumschwenken. Aber sieh hin: Gerade tut es das.");
        AssertHint(one.Say(OwnKind.Every), "Then v would never swing round. Try some other directions.", "Dann würde v nie herumschwenken. Probier ein paar andere Richtungen aus.");
        AssertHint(slanted.Say(OwnKind.One), "Right, there is one. Can you find it?", "Stimmt, es gibt eine. Findest du sie?");
        AssertHint(slanted.Take(new(1, 0)).Say(OwnKind.One), "Right, there is only this one.", "Stimmt, es gibt nur diese eine.");
        AssertHint(slanted.Say(OwnKind.Two),
            "There are not so many. If v points up, its tip slides to the right, and if down, to the left. And in between?",
            "So viele nicht. Zeigt v nach oben, rutscht es nach rechts, zeigt es nach unten, nach links. Und dazwischen?");
        AssertHint(turned.Say(OwnKind.One), "Watch the angle: by how much does v swing round, wherever you drag it?", "Achte auf den Winkel: Um wie viel schwenkt v herum, egal, wohin du es ziehst?");
        AssertHint(turned.Say(OwnKind.None), "Right: every arrow swings round by the same angle, so none can stay on its line.", "Stimmt: Jeder Pfeil schwenkt um denselben Winkel herum, also kann keiner auf seiner Geraden bleiben.");
        AssertHint(larger.Say(OwnKind.Two), "There are more. Is there any direction in which v swings round?", "Es gibt mehr. Gibt es überhaupt eine Richtung, in der v herumschwenkt?");
        AssertHint(larger.Take(new(1, 0)).Take(new(0, 1)).Take(new(2, 1)).Say(OwnKind.Two), "But you have already found 4.", "Aber du hast schon 4 gefunden.");
        AssertHint(larger.Say(OwnKind.Every), "Right: wherever v points, w points in the same direction.", "Stimmt: Wohin v auch zeigt, w zeigt in dieselbe Richtung.");

        // What the hint for "two" says about the slanted plane
        foreach (Vector2D v in s_places)
        {
            Assert.That(Math.Sign(slanted.Take(v).W.X - v.X), Is.EqualTo(Math.Sign(v.Y)));
        }

        static void AssertHint(Hunt hunt, string english, string german) => AssertSentences(lang => [hunt.Hint(lang)], english, german);
    }

    [Test]
    public void TheSentencesOfTheFirstExperiment()
    {
        AssertSentences(Hunt.Beginning.Take(new(1, 0)).Sentences,
            "v leads to (1, 0), and w to (1.5, 0.5). So v swings round by about 18° to the left.",
            "v führt zu (1 | 0) und w zu (1,5 | 0,5). Also schwenkt v um etwa 18° nach links herum.");
        AssertSentences(Hunt.Beginning.Sentences,
            "v leads to (1, 1), and w to (2.5, 1.5). So v swings round by about 14° to the right.",
            "v führt zu (1 | 1) und w zu (2,5 | 1,5). Also schwenkt v um etwa 14° nach rechts herum.");
        AssertSentences(HuntWith(3).Take(new(-2, 0.5)).Sentences,
            "v leads to (−2, 0.5), and w to (−0.5, −2). So v swings round by 90° to the left.",
            "v führt zu (−2 | 0,5) und w zu (−0,5 | −2). Also schwenkt v um 90° nach links herum.");
        AssertSentences(Hunt.Beginning.Take(new(2, 1)).Sentences,
            "v leads to (2, 1), and w to (4, 2). w lies on the same line and is twice as long: factor 2. Found: this line keeps its place!",
            "v führt zu (2 | 1) und w zu (4 | 2). w liegt auf derselben Geraden und ist doppelt so lang: Faktor 2. Gefunden: Diese Gerade behält ihren Platz!");
        AssertSentences(Hunt.Beginning.Take(new(2, 1)).Take(new(-1, -0.5)).Sentences,
            "v leads to (−1, −0.5), and w to (−2, −1). w lies on the same line and is twice as long: factor 2. You already have this line, with every arrow on it.",
            "v führt zu (−1 | −0,5) und w zu (−2 | −1). w liegt auf derselben Geraden und ist doppelt so lang: Faktor 2. Diese Gerade hast du schon, mit jedem Pfeil darauf.");
        AssertSentences(Hunt.Beginning.Take(new(1, -1)).Sentences,
            "v leads to (1, −1), and w to (0.5, −0.5). w lies on the same line and is half as long: factor ½. Found: this line keeps its place!",
            "v führt zu (1 | −1) und w zu (0,5 | −0,5). w liegt auf derselben Geraden und ist halb so lang: Faktor ½. Gefunden: Diese Gerade behält ihren Platz!");
        AssertSentences(HuntWith(1).Take(new(1.5, 0)).Sentences,
            "v leads to (1.5, 0), and w to (−1.5, 0). w lies on the same line, but turned around: factor −1. Found: this line keeps its place!",
            "v führt zu (1,5 | 0) und w zu (−1,5 | 0). w liegt auf derselben Geraden, aber umgedreht: Faktor −1. Gefunden: Diese Gerade behält ihren Platz!");
        AssertSentences(HuntWith(2).Take(new(-1, 0)).Sentences,
            "v leads to (−1, 0), and w to (−1, 0). w is the same arrow: factor 1. Found: this line keeps its place!",
            "v führt zu (−1 | 0) und w zu (−1 | 0). w ist derselbe Pfeil: Faktor 1. Gefunden: Diese Gerade behält ihren Platz!");
        Hunt none = Hunt.Beginning.Toggle(), one = Hunt.Beginning.Take(new(1, -1)).Toggle(), two = Hunt.Beginning.Take(new(1, -1)).Take(new(2, 1)).Toggle();
        AssertSentences(none.Sentences,
            "The whole plane has moved. You have not found a line through 0 that kept its place.",
            "Die ganze Ebene hat sich bewegt. Du hast keine Gerade durch 0 gefunden, die ihren Platz behalten hat.");
        AssertSentences(one.Sentences, "The whole plane has moved. The line that you have found is still where it was.", "Die ganze Ebene hat sich bewegt. Die Gerade, die du gefunden hast, ist noch da, wo sie war.");
        AssertSentences(two.Sentences, "The whole plane has moved. The lines that you have found are still where they were.", "Die ganze Ebene hat sich bewegt. Die Geraden, die du gefunden hast, sind noch da, wo sie waren.");
    }

    [Test]
    public void TheNameOfALineIsAtTheEndWhereNoArrowIs()
    {
        for (int move = 0; move < 5; move++)
        {
            foreach (Vector2D line in s_places.Where(place => s_moves[move].Factor(place.X, place.Y) is not null && place != Vector2D.Zero))
            {
                foreach (Vector2D v in s_places)
                {
                    Hunt hunt = HuntWith(move).Take(line).Take(v);
                    Vector2D place = hunt.NamePlace(line);
                    Assert.That(AreOnOneLine(line, place) && Math.Abs(place.X) <= 4.1 + 1e-9 && Math.Abs(place.Y) <= 2.1 + 1e-9, $"{hunt}");
                    Assert.That(Math.Min((place - hunt.V).Length, (place - hunt.W).Length), Is.GreaterThan(1.1), $"{hunt} with a name at {place}");
                }
            }
        }

        // Above the line, and on the right of the upright axis, whichever arrow has found it
        Assert.That(new Vector2D[] { new(2, 1), new(1, -1), new(1, 0), new(0, -1) }.Select(Hunt.SideOf), Is.All.EqualTo(LabelAt.Left));
        Assert.That(new Vector2D[] { new(-2, -1), new(-1, 1), new(-1, 0), new(0, 1) }.Select(Hunt.SideOf), Is.All.EqualTo(LabelAt.Right));
    }

    [Test]
    public void EachFactorIsWrittenOnce()
    {
        Hunt pulled = Hunt.Beginning.Take(new(2, 1)).Take(new(1, -1));
        Assert.That(new[] { pulled.NameOf(Lang.En, 0), pulled.NameOf(Lang.En, 1), pulled.NameOf(Lang.De, 1) }, Is.EqualTo(new[] { "times 2", "times ½", "mal ½" }));
        Hunt mirrored = HuntWith(1).Take(new(1, 0)).Take(new(0, 1));
        Assert.That(new[] { mirrored.NameOf(Lang.De, 0), mirrored.NameOf(Lang.En, 1) }, Is.EqualTo(new[] { "mal −1", "times 1" }));
        Hunt larger = HuntWith(4).Take(new(1, 0)).Take(new(0, 1));
        Assert.That(Enumerable.Range(0, 3).Select(line => larger.NameOf(Lang.En, line)), Is.EqualTo(new[] { "", "", "times 2" }), "the newest line has the name");
    }

    private static bool AreOnOneLine(Vector2D one, Vector2D other) => Math.Abs(one.X * other.Y - one.Y * other.X) < 1e-9;

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
