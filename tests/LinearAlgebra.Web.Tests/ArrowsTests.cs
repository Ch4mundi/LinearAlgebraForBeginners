using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 1: what its experiments allow, what they say, and what its text claims about them, tried with every place that the rings can
/// reach. Whether rings and buttons are connected to the right numbers is tried by tools/try/arrows.mjs.
/// </summary>
public class ArrowsTests
{
    // ---- The same arrow somewhere else ----

    [Test]
    public void TheArrowKeepsItsNumbersAndBothEndsStayInThePicture()
    {
        foreach (Vector2D from in Places(OneArrow.Area)) // also every corner
        {
            foreach (Vector2D to in Places(OneArrow.Area))
            {
                OneArrow arrow = new OneArrow(from, Vector2D.Zero).EndAt(to);
                Assert.That((arrow.From, arrow.To), Is.EqualTo((from, to)), "the end goes where it is dragged, and the beginning stays");

                foreach (Vector2D pointer in new Vector2D[] { new(-9, -9), new(9, 9), new(-9, 9), new(9, -9), new(0.2, -0.3) })
                {
                    OneArrow moved = arrow.BeginAt(pointer);
                    if (moved.Way != arrow.Way || !IsInside(moved.From) || !IsInside(moved.To) || moved.From.X % OneArrow.Snap != 0 || moved.From.Y % OneArrow.Snap != 0)
                    {
                        Assert.Fail($"{arrow}, dragged to {pointer}: {moved}");
                    }

                    OneArrow bent = arrow.EndAt(pointer);
                    if (bent.From != arrow.From || !IsInside(bent.To))
                    {
                        Assert.Fail($"{arrow}, its end dragged to {pointer}: {bent}");
                    }
                }
            }
        }
    }

    [TestCase(9, 9, 1, 3)] // 3 to the right: the end is at the right edge
    [TestCase(-9, -9, -4, -1)] // 2 down: the end is at the lower edge
    public void AtTheEdgeTheWholeArrowStops(double x, double y, double fromX, double fromY) =>
        Assert.That(OneArrow.Beginning.BeginAt(new Vector2D(x, y)).From, Is.EqualTo(new Vector2D(fromX, fromY)));

    [TestCase(-4, -3, 0, 0, 8, 6)]
    [TestCase(4, -3, -8, 0, 0, 6)]
    [TestCase(4, 3, -8, -6, 0, 0)]
    [TestCase(-4, 3, 0, -6, 8, 0)]
    [TestCase(-2, 1, -2, -4, 6, 2)]
    public void OnlyNumbersThatKeepTheEndInThePictureCanBeTyped(double fromX, double fromY, double xMin, double yMin, double xMax, double yMax) =>
        Assert.That(new OneArrow(new Vector2D(fromX, fromY), Vector2D.Zero).WaysFromHere, Is.EqualTo(new Area(xMin, yMin, xMax, yMax)));

    // Typed numbers can be any hundredths. Even then the beginning stays on halves, and nothing leaves the picture.
    [TestCase(7.99, 5.99)]
    [TestCase(-7.99, 0.01)]
    [TestCase(1.25, -3.33)]
    public void ATypedArrowCanBeMovedAsWell(double x, double y)
    {
        foreach (Vector2D pointer in Places(OneArrow.Area))
        {
            OneArrow moved = new OneArrow(Vector2D.Zero, new Vector2D(x, y)).BeginAt(pointer);
            Assert.That(IsInside(moved.From) && IsInside(moved.To), Is.True, $"{moved}");
            Assert.That((moved.From.X % OneArrow.Snap, moved.From.Y % OneArrow.Snap), Is.EqualTo((0.0, 0.0)));
        }
    }

    [Test]
    public void TheArrowsOfTheTextFitAtEveryButton()
    {
        foreach (Vector2D way in new[] { OneArrow.Beginning.Way, new Vector2D(-3, 1), Vector2D.Zero })
        {
            Assert.That(OneArrow.Places.Select(new OneArrow(Vector2D.Zero, way).FitsFrom), Has.All.True, $"{way}");
        }

        Assert.That(OneArrow.Places, Has.Member(Vector2D.Zero).And.No.Member(OneArrow.Beginning.From));
        Assert.That(new OneArrow(new Vector2D(-4, 0), new Vector2D(5, 0)).FitsFrom(Vector2D.Zero), Is.False);
        Assert.That(new OneArrow(new Vector2D(0, -3), new Vector2D(0, 3.01)).FitsFrom(Vector2D.Zero), Is.False);
    }

    [TestCase(-2, 1, 3, -2, "From (−2, 1), you go 3 to the right and 2 down, and you arrive at (1, −1).", "Von (−2 | 1) aus gehst du 3 nach rechts und 2 nach unten und kommst bei (1 | −1) an.")]
    [TestCase(0, 0, -3, 1, "From 0, you go 3 to the left and 1 up, and you arrive at (−3, 1).", "Von 0 aus gehst du 3 nach links und 1 nach oben und kommst bei (−3 | 1) an.")]
    [TestCase(3, 0, -3, 0, "From (3, 0), you go 3 to the left, and you arrive at 0.", "Von (3 | 0) aus gehst du 3 nach links und kommst bei 0 an.")]
    [TestCase(1, 1.5, 0, -0.5, "From (1, 1.5), you go 0.5 down, and you arrive at (1, 1).", "Von (1 | 1,5) aus gehst du 0,5 nach unten und kommst bei (1 | 1) an.")]
    [TestCase(1, 1, 0, 0, "The arrow has no length: you stay where you are.", "Der Pfeil hat keine Länge: Du bleibst, wo du bist.")]
    public void TheArrowIsDescribedAsAWay(double fromX, double fromY, double x, double y, string english, string german)
    {
        var arrow = new OneArrow(new Vector2D(fromX, fromY), new Vector2D(x, y));

        Assert.That(Plain(arrow.Sentence(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(arrow.Sentence(Lang.De)), Is.EqualTo(german));
    }

    // ---- One after the other ----

    [Test]
    public void FromTheBeginningExactlyOneArrowLeadsToTheGoal()
    {
        Vector2D[] solutions = [.. Places(Walk.LimitsOfB).Where(b => (Walk.Beginning with { B = b }).IsAtGoal)];

        Assert.That(Walk.Beginning.A, Is.EqualTo(new Vector2D(2, 1)));
        Assert.That(Walk.Goal, Is.EqualTo(new Vector2D(-1, 3)));
        Assert.That(solutions, Is.EqualTo(new[] { new Vector2D(-3, 2) }));
        Assert.That(Walk.Beginning.IsAtGoal || Walk.Beginning.IsBack, Is.False, "there has to be something left to do");
    }

    [Test]
    public void WhoeverChangesTheFirstArrowMayReachTheGoalInAnotherWay() =>
        Assert.That(new Walk(new Vector2D(1.3, 2), new Vector2D(-2.3, 1)).IsAtGoal, Is.True, "1.3 − 2.3 is not exactly −1 in doubles");

    [Test]
    public void EveryEndCanBeSeenAndTheOrderDoesNotMatter()
    {
        foreach (Vector2D a in Places(Walk.LimitsOfA))
        {
            foreach (Vector2D b in Places(Walk.LimitsOfB))
            {
                Walk one = new(a, b), other = new(a, b, IsBFirst: true);
                Area area = Walk.Area;
                if (one.End != other.End || one.After(1) != one.End || other.After(1) != other.End
                    || one.End.X < area.XMin || one.End.X > area.XMax || one.End.Y < area.YMin || one.End.Y > area.YMax)
                {
                    Assert.Fail($"{one}, {other}");
                }

                Assert.That((one.IsAtGoal, one.IsBack), Is.EqualTo((a + b == Walk.Goal, a + b == Vector2D.Zero)));
            }
        }
    }

    [Test]
    public void EachRingChangesItsOwnArrowInBothOrders()
    {
        Walk one = Walk.Beginning, other = one with { IsBFirst = true };

        // First a, then b: b begins where a ends.
        Assert.That(one.EndAAt(new Vector2D(1, 2)), Is.EqualTo(one with { A = new Vector2D(1, 2) }));
        Assert.That(one.EndBAt(new Vector2D(-1, 3)), Is.EqualTo(one with { B = new Vector2D(-3, 2) }));
        // First b, then a: now a begins where b ends.
        Assert.That(other.EndBAt(new Vector2D(1, 2)), Is.EqualTo(other with { B = new Vector2D(1, 2) }));
        Assert.That(other.EndAAt(new Vector2D(0, 0)), Is.EqualTo(other with { A = new Vector2D(-1, 2) }));

        // Farther than an arrow may go.
        Assert.That(one.EndAAt(new Vector2D(9, -9)).A, Is.EqualTo(new Vector2D(2, -2)));
        Assert.That(one.EndBAt(new Vector2D(9, -9)).B, Is.EqualTo(new Vector2D(3, -2)));
    }

    [Test]
    public void TheDotGoesAlongBothArrowsAtTheSameSpeed()
    {
        var walk = new Walk(new Vector2D(2, 0), new Vector2D(0, -2));

        Assert.That(new[] { 0, 0.25, 0.5, 0.75, 1 }.Select(walk.After), Is.EqualTo(new Vector2D[] { new(0, 0), new(1, 0), new(2, 0), new(2, -1), new(2, -2) }));
        Assert.That((walk with { IsBFirst = true }).After(0.25), Is.EqualTo(new Vector2D(0, -1)));
        Assert.That(new Walk(new Vector2D(2, 0), Vector2D.Zero).After(0.5), Is.EqualTo(new Vector2D(1, 0)));
        Assert.That(new Walk(Vector2D.Zero, new Vector2D(2, 0)).After(0.5), Is.EqualTo(new Vector2D(1, 0)));
        Assert.That(new Walk(Vector2D.Zero, Vector2D.Zero).After(0.5), Is.EqualTo(Vector2D.Zero));
    }

    // Nobody but this test and the eye notices when an arrow has the name of the other one.
    [Test]
    public void EveryArrowHasItsNameAndColourAndBeginsWhereTheOneBeforeEnds()
    {
        (Vector2D a, Vector2D b, Vector2D end) = (new(2, 1), new(1, -2), new(3, -1));

        // It turns to the right at the end of a, so the triangle is on the right of a and b, and their names are on the left.
        Assert.That(new Walk(a, b).Pieces(), Is.EquivalentTo(new Walk.Piece[]
        {
            new("sum", Vector2D.Zero, end, Colour.Result, "a + b", LabelAt.Right),
            new("a", Vector2D.Zero, a, Colour.First, "a", LabelAt.Left),
            new("b", a, end, Colour.Second, "b", LabelAt.Left),
        }));
        Assert.That(new Walk(a, b, IsBFirst: true).Pieces(), Is.EquivalentTo(new Walk.Piece[]
        {
            new("a before", Vector2D.Zero, a, Colour.First, IsFaint: true),
            new("b before", a, end, Colour.Second, IsFaint: true),
            new("sum", Vector2D.Zero, end, Colour.Result, "a + b", LabelAt.Left),
            new("b", Vector2D.Zero, b, Colour.Second, "b", LabelAt.Right),
            new("a", b, end, Colour.First, "a", LabelAt.Right),
        }));
    }

    [TestCase(2, 1, -2, -1, LabelAt.Left)] // back on the other side of the same line
    [TestCase(1, 0, 2, 0, LabelAt.Right)]
    public void OnOneLineTheNamesOfBothPartsStandOnDifferentSides(double aX, double aY, double bX, double bY, LabelAt nameOfB)
    {
        ILookup<string, LabelAt> names = new Walk(new Vector2D(aX, aY), new Vector2D(bX, bY)).Pieces().ToLookup(piece => piece.Name, piece => piece.LabelAt);

        Assert.That(names["a"].Concat(names["b"]).Concat(names["sum"]), Is.EqualTo(new[] { LabelAt.Left, nameOfB, LabelAt.Beside }));
    }

    // On one line, a longer arrow would hide a shorter one: 1 to the right, and then 3 to the left.
    [Test]
    public void TheShorterArrowLiesOnTop()
    {
        Assert.That(new Walk(new Vector2D(1, 0), new Vector2D(-3, 0)).Pieces().Select(piece => piece.Name), Is.EqualTo(new[] { "b", "sum", "a" }));
        Assert.That(new Walk(new Vector2D(1, 0), new Vector2D(2, 0)).Pieces().Select(piece => piece.Name), Is.EqualTo(new[] { "sum", "b", "a" }));
    }

    [TestCase(2, 1, 1, -2, false, "To the right: 2 + 1 = 3. Up: 1 + (−2) = −1. You arrive at (3, −1).", "Nach rechts: 2 + 1 = 3. Nach oben: 1 + (−2) = −1. Du kommst bei (3 | −1) an.")]
    [TestCase(2, 1, 1, -2, true, "To the right: 1 + 2 = 3. Up: −2 + 1 = −1. You arrive at (3, −1).", "Nach rechts: 1 + 2 = 3. Nach oben: −2 + 1 = −1. Du kommst bei (3 | −1) an.")]
    [TestCase(2, 1, -3, 2, false, "To the right: 2 + (−3) = −1. Up: 1 + 2 = 3. You have reached the goal.", "Nach rechts: 2 + (−3) = −1. Nach oben: 1 + 2 = 3. Du bist am Ziel.")]
    [TestCase(2, 1, -2, -1, false, "To the right: 2 + (−2) = 0. Up: 1 + (−1) = 0. Arrow b is arrow a turned around, so you are back at 0.", "Nach rechts: 2 + (−2) = 0. Nach oben: 1 + (−1) = 0. Pfeil b ist Pfeil a, nur umgedreht: Du bist wieder bei 0.")]
    [TestCase(0, 0, 0, 0, false, "To the right: 0 + 0 = 0. Up: 0 + 0 = 0. Neither arrow has a length, so you stay at 0.", "Nach rechts: 0 + 0 = 0. Nach oben: 0 + 0 = 0. Beide Pfeile haben keine Länge, also bleibst du bei 0.")]
    public void BothSumsAreWrittenDownInTheOrderOfTheWalk(double aX, double aY, double bX, double bY, bool isBFirst, string english, string german)
    {
        var walk = new Walk(new Vector2D(aX, aY), new Vector2D(bX, bY), isBFirst);

        Assert.That(Plain(string.Join(" ", walk.Sentences(Lang.En))), Is.EqualTo(english));
        Assert.That(Plain(string.Join(" ", walk.Sentences(Lang.De))), Is.EqualTo(german));
    }

    // ---- Longer, shorter, turned around ----

    private static IEnumerable<double> Factors => Enumerable.Range(-8, 17).Select(i => i * Stretch.Step);

    [Test]
    public void OneFactorLeadsToTheFirstGoalAndNoneToTheSecond()
    {
        double[][] solutions = [.. Stretch.Goals.Select(goal => Factors.Where(factor => (Stretch.Beginning with { Factor = factor }).IsAt(goal)).ToArray())];

        Assert.That(Factors.Last(), Is.EqualTo(Stretch.Largest));
        Assert.That(Stretch.Beginning.A, Is.EqualTo(new Vector2D(2, 1)));
        Assert.That(Stretch.Goals, Is.EqualTo(new Vector2D[] { new(-3, -1.5), new(1, 2) }));
        Assert.That(solutions[0], Is.EqualTo(new[] { -1.5 }));
        Assert.That(solutions[1], Is.Empty);
        Assert.That(Stretch.Goals.Any(Stretch.Beginning.IsAt), Is.False, "there has to be something left to do");
    }

    // The text says: move the tip of a until its line runs through the second goal.
    [Test]
    public void WithAnotherArrowTheSecondGoalCanBeReached()
    {
        (Vector2D, double)[] solutions = [.. from a in Places(Stretch.Limits) from factor in Factors where new Stretch(a, factor).IsAt(Stretch.Goals[1]) select (a, factor)];

        Assert.That(solutions, Is.EquivalentTo(new[] { (new Vector2D(0.5, 1), 2.0), (new Vector2D(-0.5, -1), -2.0) }));
    }

    // "Every number on the page is exact" is only true if none of them has more decimals than are shown.
    [Test]
    public void EveryResultCanBeSeenAndIsWrittenExactly()
    {
        foreach (Vector2D a in Places(Stretch.Limits))
        {
            foreach (double factor in Factors)
            {
                Vector2D result = new Stretch(a, factor).Result;
                Assert.That(Math.Abs(result.X) <= Stretch.Area.XMax && Math.Abs(result.Y) <= Stretch.Area.YMax, Is.True);
                Assert.That((Math.Round(result.X, Stretch.Decimals), Math.Round(result.Y, Stretch.Decimals)), Is.EqualTo((result.X, result.Y)));
            }
        }
    }

    [TestCase(2, 1, -1.5, "−1.5 times 2 is −3, and −1.5 times 1 is −1.5. The arrow is one and a half times as long and points the other way.", "−1,5 mal 2 ist −3, und −1,5 mal 1 ist −1,5. Der Pfeil ist eineinhalbmal so lang und zeigt in die andere Richtung.")]
    [TestCase(2, 1, 2, "2 times 2 is 4, and 2 times 1 is 2. The arrow is twice as long and points the same way.", "2 mal 2 ist 4, und 2 mal 1 ist 2. Der Pfeil ist doppelt so lang und zeigt in dieselbe Richtung.")]
    [TestCase(2, 1, 1, "1 times 2 is 2, and 1 times 1 is 1. The arrow stays as it is.", "1 mal 2 ist 2, und 1 mal 1 ist 1. Der Pfeil bleibt, wie er ist.")]
    [TestCase(2, 1, -1, "−1 times 2 is −2, and −1 times 1 is −1. The arrow is just as long, but points the other way.", "−1 mal 2 ist −2, und −1 mal 1 ist −1. Der Pfeil ist genauso lang, zeigt aber in die andere Richtung.")]
    [TestCase(2, 1, 0, "0 times 2 is 0, and 0 times 1 is 0. Nothing is left of the arrow but a dot.", "0 mal 2 ist 0, und 0 mal 1 ist 0. Vom Pfeil bleibt nur ein Punkt.")]
    [TestCase(-0.5, 1.5, 0.25, "0.25 times −0.5 is −0.125, and 0.25 times 1.5 is 0.375. The arrow is a quarter as long and points the same way.", "0,25 mal −0,5 ist −0,125, und 0,25 mal 1,5 ist 0,375. Der Pfeil ist ein Viertel so lang und zeigt in dieselbe Richtung.")]
    [TestCase(0, 0, 2, "This arrow has no length. No number makes it longer, and you stay at 0.", "Dieser Pfeil hat keine Länge. Keine Zahl macht ihn länger, und du bleibst bei 0.")]
    public void BothProductsAndTheirEffectAreSaid(double x, double y, double factor, string english, string german)
    {
        var stretch = new Stretch(new Vector2D(x, y), factor);

        Assert.That(Plain(stretch.Sentence(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(stretch.Sentence(Lang.De)), Is.EqualTo(german));
    }

    [TestCase(0.5, "half as long", "halb so lang")]
    [TestCase(0.75, "three quarters as long", "drei Viertel so lang")]
    [TestCase(1.25, "one and a quarter times as long", "eineinviertelmal so lang")]
    [TestCase(1.75, "one and three quarter times as long", "eindreiviertelmal so lang")]
    public void EveryLengthHasItsWords(double factor, string english, string german)
    {
        foreach (double sign in new[] { 1, -1 })
        {
            var stretch = new Stretch(new Vector2D(2, 1), sign * factor);
            Assert.That(stretch.Sentence(Lang.En), Does.EndWith($"The arrow is {english} and points {(sign > 0 ? "the same way" : "the other way")}."));
            Assert.That(stretch.Sentence(Lang.De), Does.EndWith($"Der Pfeil ist {german} und zeigt in {(sign > 0 ? "dieselbe" : "die andere")} Richtung."));
        }
    }

    private static IEnumerable<Vector2D> Places(Area area) =>
        from x in Enumerable.Range(0, (int)((area.XMax - area.XMin) / 0.5) + 1)
        from y in Enumerable.Range(0, (int)((area.YMax - area.YMin) / 0.5) + 1)
        select new Vector2D(area.XMin + x * 0.5, area.YMin + y * 0.5);

    private static bool IsInside(Vector2D place) => Math.Abs(place.X) <= OneArrow.Area.XMax && Math.Abs(place.Y) <= OneArrow.Area.YMax;

    /// <summary>Without the characters that only keep a line together, see WriteTests.</summary>
    private static string Plain(string text) => text.Replace('\u00A0', ' ').Replace("\u2060", "");
}
