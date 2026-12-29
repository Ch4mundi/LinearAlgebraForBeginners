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

    // ---- The same move again and again ----

    private static readonly Vector2D[] s_starts = [.. from x in Enumerable.Range(-2, 5) from y in Enumerable.Range(-2, 5) where (x, y) != (0, 0) select new Vector2D(x / 2.0, y / 2.0)];

    private static Again AgainFrom(Vector2D start, int times = 0, bool areParts = false)
    {
        Again again = Again.Beginning.Take(start) with { AreParts = areParts };
        for (int i = 0; i < times; i++)
        {
            Assert.That(again.CanGoOn, $"{again}");
            again = again.Once();
        }

        return again;
    }

    private static Again ToTheEnd(Vector2D start)
    {
        Again again = AgainFrom(start);
        while (again.CanGoOn)
        {
            again = again.Once();
        }

        return again;
    }

    [Test]
    public void EveryStartWithAllItsStepsInWholeNumbers()
    {
        Assert.That((Again.Limits, Again.Snap, s_starts.Length), Is.EqualTo((new Area(-1, -1, 1, 1), 0.5, 24)), "these are all places that the ring can reach, but 0");
        foreach (Vector2D start in s_starts)
        {
            // Twice the matrix is (2, 1), (1, 2). So after n moves, these numbers are 2 to the power of n + 1 times too large.
            (int x, int y, int size, int times) = ((int)(2 * start.X), (int)(2 * start.Y), 2, 0);
            Again again = AgainFrom(start);
            while (true)
            {
                Assert.That((again.Times, again.End), Is.EqualTo((times, new Vector2D((double)x / size, (double)y / size))), $"{again}");

                // One part is on each line, and together they are the arrow. Their numbers without the sizes: x = grows + shrinks, y = grows - shrinks.
                (int grows, int shrinks) = (x + y, x - y);
                Assert.That(again.GrowingPart, Is.EqualTo(new Vector2D(grows / 2.0 / size, grows / 2.0 / size)), $"{again}");
                Assert.That(again.ShrinkingPart, Is.EqualTo(new Vector2D(shrinks / 2.0 / size, -shrinks / 2.0 / size)), $"{again}");
                Assert.That(again.GrowingPart + again.ShrinkingPart, Is.EqualTo(again.End));
                Assert.That(again.Beside, Is.EqualTo(double.RadiansToDegrees(Math.Atan2(Math.Abs(shrinks), Math.Abs(grows)))).Within(1e-9));

                (int nextX, int nextY, int nextSize) = (2 * x + y, x + 2 * y, 2 * size);
                bool canGoOn = times < 6 && Math.Abs(nextX) <= 4 * nextSize && 2 * Math.Abs(nextY) <= 7 * nextSize;
                Assert.That(again.CanGoOn, Is.EqualTo(canGoOn), $"{again}");
                Again next = again.Once();
                if (!canGoOn)
                {
                    Assert.That(next, Is.EqualTo(again), "a surplus press changes nothing");
                    break;
                }

                Assert.That(next.GrowingPart, Is.EqualTo(1.5 * again.GrowingPart), "one part grows");
                Assert.That(next.ShrinkingPart, Is.EqualTo(0.5 * again.ShrinkingPart), "and the other one shrinks");
                (x, y, size, times, again) = (nextX, nextY, nextSize, times + 1, next);
            }
        }
    }

    [Test]
    public void NearlyEveryStartEndsBesideTheGrowingLine()
    {
        Vector2D[] exceptions = [.. s_starts.Where(start => ToTheEnd(start).Beside >= 1)];
        Assert.That(exceptions, Is.EquivalentTo(new Vector2D[] { new(1, -1), new(0.5, -0.5), new(-0.5, 0.5), new(-1, 1) }));
        Assert.That(exceptions.Select(start => ToTheEnd(start).Beside), Is.All.EqualTo(90));
        Assert.That(s_starts.Select(start => ToTheEnd(start).Times), Is.All.InRange(3, 6));
        Assert.That(ToTheEnd(Again.Beginning.Start).Times, Is.EqualTo(6), "the first arrow that the visitor sees goes as far as possible");
    }

    [Test]
    public void AnotherArrowOrBeginAgainForgetsTheSteps()
    {
        Again again = AgainFrom(new(0.5, 0), times: 3, areParts: true);
        Assert.That(again.Take(new(0, 1)), Is.EqualTo(new Again(new(0, 1), 0, true)), "the switch stays as it was");
        Assert.That(again.BeginAgain(), Is.EqualTo(new Again(new(0.5, 0), 0, true)));
        Assert.That(again.ToggleParts(), Is.EqualTo(again with { AreParts = false }));
        Again nothing = again.Take(Vector2D.Zero);
        Assert.That((nothing.CanGoOn, nothing.Once()), Is.EqualTo((false, nothing)));
    }

    [Test]
    public void TheTwoLinesAreThoseOfTheMatrix()
    {
        OwnDirections own = Again.Matrix.OwnDirections();
        Assert.That(own.Kind, Is.EqualTo(OwnKind.Two));
        Assert.That(own.Lines.Select(line => line.Factor), Is.EqualTo(new[] { 1.5, 0.5 }).Within(1e-12));
        Assert.That(AreOnOneLine(own.Lines[0].Direction, Again.Growing) && AreOnOneLine(own.Lines[1].Direction, Again.Shrinking));
        Assert.That((Again.Matrix * Again.Growing, Again.Matrix * Again.Shrinking), Is.EqualTo((1.5 * Again.Growing, 0.5 * Again.Shrinking)));
    }

    [Test]
    public void TheEndIsNeverOnTheNameOfALine()
    {
        foreach (Again again in s_starts.Select(ToTheEnd))
        {
            foreach (Vector2D line in new[] { Again.Growing, Again.Shrinking })
            {
                Vector2D place = again.NamePlace(line);
                Assert.That(AreOnOneLine(place, line));
                Assert.That(Enumerable.Range(0, again.Times + 1).Select(times => (again.EndAfter(times) - place).Length), Is.All.GreaterThan(0.9), $"{again}");
            }

            // Farther away from the upright axis than the line itself
            Assert.That(again.SideOf(Again.Growing), Is.EqualTo(again.NamePlace(Again.Growing).X < 0 ? LabelAt.Left : LabelAt.Right));
            Assert.That(again.SideOf(Again.Shrinking), Is.EqualTo(LabelAt.Left));
        }
    }

    [Test]
    public void TheSentencesAboutTheSteps()
    {
        AssertSentences(AgainFrom(new(1, -0.5)).Sentences, "v leads to (1, −0.5). Angle to the line “times 1.5”: about 72°.", "v führt zu (1 | −0,5). Winkel zur Geraden „mal 1,5“: etwa 72°.");
        AssertSentences(AgainFrom(new(1, 0), areParts: true).Sentences,
            "v leads to (1, 0). Angle to the line “times 1.5”: 45°. v is made of two parts, one along each line.",
            "v führt zu (1 | 0). Winkel zur Geraden „mal 1,5“: 45°. v besteht aus zwei Teilen, einem entlang jeder Geraden.");
        AssertSentences(AgainFrom(new(1, 1)).Sentences, "v leads to (1, 1) and lies on the line “times 1.5”.", "v führt zu (1 | 1) und liegt auf der Geraden „mal 1,5“.");
        AssertSentences(AgainFrom(new(-1, 1), areParts: true).Sentences,
            "v leads to (−1, 1) and lies on the line “times ½”. So it has no part along the other line.",
            "v führt zu (−1 | 1) und liegt auf der Geraden „mal ½“. Also hat v keinen Teil entlang der anderen Geraden.");
        AssertSentences(AgainFrom(new(1, -0.5), times: 1).Sentences,
            "After 1 move, w leads to (0.75, 0). Angle to the line “times 1.5”: 45°.",
            "Nach 1 Bewegung führt w zu (0,75 | 0). Winkel zur Geraden „mal 1,5“: 45°.");
        AssertSentences(AgainFrom(new(1, -0.5), times: 2, areParts: true).Sentences,
            "After 2 moves, w leads to about (0.75, 0.38). Angle to the line “times 1.5”: about 18°. Each move makes one part 1.5 times as long and the other half as long.",
            "Nach 2 Bewegungen führt w zu etwa (0,75 | 0,38). Winkel zur Geraden „mal 1,5“: etwa 18°. Jede Bewegung macht einen Teil 1,5\u2011mal so lang und den anderen halb so lang.");
        AssertSentences(AgainFrom(new(1, -0.5), times: 6).Sentences,
            "After 6 moves, w leads to about (2.86, 2.84). Angle to the line “times 1.5”: less than 1°. Hardly anything is left of the part along the other line.",
            "Nach 6 Bewegungen führt w zu etwa (2,86 | 2,84). Winkel zur Geraden „mal 1,5“: weniger als 1°. Vom Teil entlang der anderen Geraden ist kaum noch etwas da.");
        AssertSentences(AgainFrom(new(1, 1), times: 3).Sentences,
            "After 3 moves, w leads to about (3.38, 3.38). It stays on the line “times 1.5” and gets longer each time.",
            "Nach 3 Bewegungen führt w zu etwa (3,38 | 3,38). Es bleibt auf der Geraden „mal 1,5“ und wird jedes Mal länger.");
        AssertSentences(AgainFrom(new(1, -1), times: 2).Sentences,
            "After 2 moves, w leads to (0.25, −0.25). It stays on the line “times ½” and only gets shorter. v had no part along the other line, so nothing grows.",
            "Nach 2 Bewegungen führt w zu (0,25 | −0,25). Es bleibt auf der Geraden „mal ½“ und wird nur kürzer. v hatte keinen Teil entlang der anderen Geraden, also wächst nichts.");
        AssertSentences(AgainFrom(Vector2D.Zero).Sentences,
            "Now v has no length. 0 keeps its place in every move, so nothing happens here.",
            "Jetzt hat v keine Länge. 0 behält bei jeder Bewegung seinen Platz, also passiert hier nichts.");
    }

    [Test]
    public void TheHintSaysWhyTheButtonIsOff()
    {
        Assert.That((ToTheEnd(new(1, -0.5)).Hint(Lang.En), ToTheEnd(new(1, -0.5)).Hint(Lang.De)), Is.EqualTo(("Six moves are enough to see it.", "Sechs Bewegungen genügen, um es zu sehen.")));
        Assert.That((ToTheEnd(new(1, 0)).Hint(Lang.En), ToTheEnd(new(1, 0)).Hint(Lang.De)), Is.EqualTo(("The next arrow does not fit into the picture.", "Der nächste Pfeil passt nicht mehr ins Bild.")));
        foreach (Again again in s_starts.Select(start => ToTheEnd(start)))
        {
            Assert.That(again.Hint(Lang.En), Is.Not.Empty);
            Assert.That((again.BeginAgain().Hint(Lang.En), again.Take(Vector2D.Zero).Hint(Lang.En)), Is.EqualTo(("", "")), "it is gone with the reason for it");
        }
    }

    // ---- Rabbits ----

    private static readonly (int Adults, int Young)[] s_rabbits = [.. from adults in Enumerable.Range(0, 4) from young in Enumerable.Range(0, 4) where (adults, young) != (0, 0) select (adults, young)];

    private static Rabbits RabbitsAfter(int months, int adults = 0, int young = 1) => Rabbits.Beginning.Begin(adults, young) with { Month = months };

    [Test]
    public void AYearOfRabbitsCountedOneByOne()
    {
        Assert.That((Rabbits.Most, Rabbits.LastMonth, s_rabbits.Length), Is.EqualTo((3, 12, 15)));
        foreach ((int firstAdults, int firstYoung) in s_rabbits)
        {
            (int adults, int young) = (firstAdults, firstYoung);
            Rabbits rabbits = Rabbits.Beginning.Begin(adults, young);
            for (int month = 0; ; month++)
            {
                Assert.That((rabbits.Month, rabbits.Now), Is.EqualTo((month, new Vector2D(adults, young))), $"{rabbits}");
                Assert.That(rabbits.Pairs, Has.Count.EqualTo(month + 1));
                Assert.That(rabbits.CanGoOn, Is.EqualTo(month < 12));
                if (month == 12)
                {
                    break;
                }

                rabbits = rabbits.Wait();

                // Every pair that was there is an adult one now, and each that was adult already has a young one.
                (int grownUp, int born) = (young, adults);
                (adults, young) = (adults + grownUp, born);
            }

            Assert.That(rabbits.Wait(), Is.EqualTo(rabbits), "a surplus press changes nothing");
            Assert.That((adults / (double)young), Is.EqualTo((1 + Math.Sqrt(5)) / 2).Within(0.00006), $"{rabbits}");
            Assert.That((Rabbits.WriteQuotient(Lang.En, rabbits.Now), Rabbits.WriteQuotient(Lang.De, rabbits.Now)), Is.EqualTo(("1.618", "1,618")));
            Assert.That(adults <= 1131 && young <= 699, "as many digits as the table has room for");
        }
    }

    [Test]
    public void TheNumbersOfTheChapter()
    {
        Assert.That(RabbitsAfter(12).Pairs, Is.EqualTo(new Vector2D[] { new(0, 1), new(1, 0), new(1, 1), new(2, 1), new(3, 2), new(5, 3), new(8, 5), new(13, 8), new(21, 13), new(34, 21), new(55, 34), new(89, 55), new(144, 89) }));
        Assert.That(RabbitsAfter(12).Pairs.Select(pairs => Rabbits.WriteQuotient(Lang.En, pairs)),
            Is.EqualTo(new[] { "0.000", "–", "1.000", "2.000", "1.500", "1.667", "1.600", "1.625", "1.615", "1.619", "1.618", "1.618", "1.618" }));
        Assert.That(RabbitsAfter(12, 3, 3).Now, Is.EqualTo(new Vector2D(1131, 699)));
        Assert.That(Rabbits.Quotient(new Vector2D(1, 0)), Is.Null);
    }

    [Test]
    public void TheDirectionJumpsToTheOtherSideAndComesCloser()
    {
        double goal = Rabbits.Matrix.OwnDirections().Lines[0].Direction.Direction!.Value;
        Assert.That(goal, Is.EqualTo(31.717).Within(0.001));
        foreach ((int adults, int young) in s_rabbits)
        {
            double[] beside = [.. RabbitsAfter(12, adults, young).Pairs.Select(pairs => pairs.Direction!.Value - goal)];
            for (int month = 1; month < beside.Length; month++)
            {
                Assert.That(Math.Sign(beside[month]), Is.EqualTo(-Math.Sign(beside[month - 1])), $"{adults} {young}, month {month}");
                Assert.That(Math.Abs(beside[month]), Is.LessThan(Math.Abs(beside[month - 1])));
            }
        }
    }

    [Test]
    public void OnceTheDirectionHasSettledItStaysSo()
    {
        foreach ((int adults, int young) in s_rabbits)
        {
            bool[] settled = [.. Enumerable.Range(0, 13).Select(month => RabbitsAfter(month, adults, young).IsSettled)];
            Assert.That(settled[12], $"{adults} {young}");
            Assert.That(settled, Is.Ordered, "never back to false");
            for (int month = Array.IndexOf(settled, true); month < 12; month++)
            {
                // "About 1.618 times as many" is true for the pairs together and for each kind.
                (Vector2D now, Vector2D next) = (RabbitsAfter(month, adults, young).Now, RabbitsAfter(month + 1, adults, young).Now);
                double[] factors = [next.X / now.X, next.Y / now.Y, (next.X + next.Y) / (now.X + now.Y)];
                Assert.That(factors.Select(factor => Math.Round(factor, 3)), Is.All.EqualTo(1.618));
                Assert.That(Rabbits.WriteQuotient(Lang.En, now), Is.EqualTo("1.618"));
            }
        }

        Assert.That((RabbitsAfter(10).IsSettled, RabbitsAfter(11).IsSettled), Is.EqualTo((false, true)));
    }

    [Test]
    public void OtherRabbitsOrBeginAgainForgetTheMonths()
    {
        Assert.That(RabbitsAfter(5).Begin(2, 3), Is.EqualTo(new Rabbits(2, 3, 0)));
        Assert.That(RabbitsAfter(5, 2, 1).BeginAgain(), Is.EqualTo(new Rabbits(2, 1, 0)));
        Rabbits none = Rabbits.Beginning.Begin(0, 0);
        Assert.That((none.CanGoOn, none.Wait(), none.IsSettled), Is.EqualTo((false, none, false)));
        Assert.That(Rabbits.WriteQuotient(Lang.En, none.Now), Is.EqualTo("–"));
    }

    [Test]
    public void TheSentencesAboutTheRabbits()
    {
        AssertSentences(RabbitsAfter(0).Sentences, "At the beginning: 0 adult pairs and 1 young pair. Direction of the arrow: 90°.", "Am Anfang: 0 erwachsene Paare und 1 junges Paar. Richtung des Pfeils: 90°.");
        AssertSentences(RabbitsAfter(1).Sentences,
            "After 1 month: 1 adult pair and 0 young pairs. Direction of the arrow: 0°. A month before, it was 90°.",
            "Nach 1 Monat: 1 erwachsenes Paar und 0 junge Paare. Richtung des Pfeils: 0°. Einen Monat vorher war sie 90°.");
        AssertSentences(RabbitsAfter(5).Sentences,
            "After 5 months: 5 adult pairs and 3 young pairs. Direction of the arrow: about 31.0°. A month before, it was about 33.7°.",
            "Nach 5 Monaten: 5 erwachsene Paare und 3 junge Paare. Richtung des Pfeils: etwa 31,0°. Einen Monat vorher war sie etwa 33,7°.");
        AssertSentences(RabbitsAfter(12).Sentences,
            "After 12 months: 144 adult pairs and 89 young pairs. Direction of the arrow: about 31.7°. It hardly changes any more. Each month, there are about 1.618 times as many.",
            "Nach 12 Monaten: 144 erwachsene Paare und 89 junge Paare. Richtung des Pfeils: etwa 31,7°. Sie ändert sich kaum noch. Jeden Monat sind es etwa 1,618\u2011mal so viele.");
        AssertSentences(RabbitsAfter(0, 0, 0).Sentences, "No rabbits at all: then there are none next month either.", "Gar keine Kaninchen: Dann gibt es auch nächsten Monat keine.");
    }

    private static bool AreOnOneLine(Vector2D one, Vector2D other) => Math.Abs(one.X * other.Y - one.Y * other.X) < 1e-9;

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
