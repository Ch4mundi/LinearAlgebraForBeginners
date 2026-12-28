using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>The rules of the experiments in chapter 3, "Shadows".</summary>
[TestFixture]
public class ShadowsTests
{
    private const double Tolerance = 1e-12;

    private static readonly Slope[] Slopes = Enum.GetValues<Slope>();

    /// <summary>All places that a ring can reach.</summary>
    private static IEnumerable<Vector2D> Places(Area area, double snap)
    {
        for (double x = area.XMin; x <= area.XMax; x += snap)
        {
            for (double y = area.YMin; y <= area.YMax; y += snap)
            {
                yield return new Vector2D(x, y);
            }
        }
    }

    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");

    private static Shadow At(double x, double y, double degrees) => Shadow.Beginning.Drag(new Vector2D(x, y)).Turn(degrees);

    // ---- The shadow ----

    [TestCase(2, 2, 0, ShadowKind.Along, false, 2, 0)]
    [TestCase(2, 2, 45, ShadowKind.Along, true, 2, 2)]
    [TestCase(2, 2, 90, ShadowKind.Along, false, 0, 2)]
    [TestCase(2, 2, 135, ShadowKind.Dot, false, 0, 0)]
    [TestCase(2, 2, 180, ShadowKind.Against, false, 2, 0)]
    [TestCase(2, 2, 225, ShadowKind.Against, true, 2, 2)]
    [TestCase(2, 2, 315, ShadowKind.Dot, false, 0, 0)]
    [TestCase(-3, 0, 180, ShadowKind.Along, true, -3, 0)]
    [TestCase(-3, 0, 0, ShadowKind.Against, true, -3, 0)]
    [TestCase(0, 1.5, 0, ShadowKind.Dot, false, 0, 0)]
    [TestCase(0, 0, 30, ShadowKind.Missing, false, 0, 0)]
    public void AShadowHasAKindAndAnEnd(double x, double y, double degrees, ShadowKind kind, bool isLongest, double endX, double endY)
    {
        Shadow shadow = At(x, y, degrees);

        Assert.Multiple(() =>
        {
            Assert.That(shadow.Kind, Is.EqualTo(kind));
            Assert.That(shadow.IsLongest, Is.EqualTo(isLongest));
            Assert.That(shadow.End.X, Is.EqualTo(endX).Within(Tolerance));
            Assert.That(shadow.End.Y, Is.EqualTo(endY).Within(Tolerance));
        });
    }

    /// <summary>
    /// 117 arrows a times 24 directions. In steps of 15°, only an arrow on an axis or a diagonal can lie on the line or stand upright on it.
    /// This is known without calculating with rounded numbers, so it can be compared.
    /// </summary>
    [Test]
    public void OnlyATrueHitIsCalledADotOrTheLongestShadow()
    {
        int dots = 0, longest = 0;
        Assert.Multiple(() =>
        {
            foreach (Vector2D a in Places(Shadow.Limits, Shadow.Snap).Where(a => a != Vector2D.Zero))
            {
                // The direction in whole degrees, if it is a multiple of 45°, and otherwise none that can be hit.
                int? direction = a.X == 0 || a.Y == 0 || Math.Abs(a.X) == Math.Abs(a.Y) ? (int)Math.Round(a.Direction!.Value) : null;
                for (int degrees = 0; degrees < 360; degrees += (int)Shadow.Step)
                {
                    Shadow shadow = At(a.X, a.Y, degrees);
                    int? between = direction is null ? null : (direction - degrees + 360) % 360;
                    Assert.That(shadow.Kind == ShadowKind.Dot, Is.EqualTo(between is 90 or 270), $"{a}, {degrees}°: a dot");
                    Assert.That(shadow.IsLongest, Is.EqualTo(between is 0 or 180), $"{a}, {degrees}°: the longest");
                    Assert.That(shadow.Sentences(Lang.En)[1].Contains("as long as a itself"), Is.EqualTo(shadow.IsLongest), $"{a}, {degrees}°: the sentence");
                    dots += shadow.Kind == ShadowKind.Dot ? 1 : 0;
                    longest += shadow.IsLongest ? 1 : 0;
                }
            }
        });
        Assert.That((dots, longest), Is.EqualTo((72, 72)));
    }

    /// <summary>Two things make it a shadow: it lies on the line of b, and the light from the tip of a meets this line at a right angle.</summary>
    [Test]
    public void TheShadowLiesOnTheLineAndTheLightIsAtARightAngleToIt()
    {
        Assert.Multiple(() =>
        {
            foreach (Vector2D a in Places(Shadow.Limits, Shadow.Snap))
            {
                for (double degrees = 0; degrees < 360; degrees += Shadow.Step)
                {
                    Shadow shadow = At(a.X, a.Y, degrees);
                    Vector2D light = a - shadow.End;
                    Assert.That(shadow.End.X * shadow.B.Y - shadow.End.Y * shadow.B.X, Is.EqualTo(0).Within(1e-9), $"{a}, {degrees}°: on the line");
                    Assert.That(light.X * shadow.B.X + light.Y * shadow.B.Y, Is.EqualTo(0).Within(1e-9), $"{a}, {degrees}°: the light");
                    Assert.That(shadow.End.X * shadow.B.X + shadow.End.Y * shadow.B.Y, shadow.Kind switch
                    {
                        ShadowKind.Along => Is.GreaterThan(1e-3),
                        ShadowKind.Against => Is.LessThan(-1e-3),
                        _ => Is.Zero,
                    }, $"{a}, {degrees}°: along or against");
                }
            }
        });
    }

    [Test]
    public void WithALevelLineTheUpperNumberIsTheShadow()
    {
        Assert.Multiple(() =>
        {
            for (double y = Shadow.Limits.YMin; y <= Shadow.Limits.YMax; y += Shadow.Snap)
            {
                Assert.That(At(2, y, 0).End, Is.EqualTo(new Vector2D(2, 0)), $"{y} up");
                Assert.That(At(2, y, 0).Sentences(Lang.En)[0], Is.EqualTo("Length of the shadow: 2."), $"{y} up");
            }
        });
    }

    [TestCase(2, 2, 0, "Length of the shadow: 2. It points along b.", "Länge des Schattens: 2. Er zeigt in die Richtung von b.")]
    [TestCase(2, 2, 15, "Length of the shadow: ≈ 2.45. It points along b.", "Länge des Schattens: ≈ 2,45. Er zeigt in die Richtung von b.")]
    [TestCase(2, 2, 45, "Length of the shadow: ≈ 2.83. It is as long as a itself and points along b.", "Länge des Schattens: ≈ 2,83. Er ist so lang wie a selbst und zeigt in die Richtung von b.")]
    [TestCase(2, 2, 135, "Length of the shadow: 0. It is only a dot.", "Länge des Schattens: 0. Er ist nur ein Punkt.")]
    [TestCase(2, 2, 150, "Length of the shadow: ≈ 0.73. It points against b.", "Länge des Schattens: ≈ 0,73. Er zeigt gegen die Richtung von b.")]
    [TestCase(2, 2, 225, "Length of the shadow: ≈ 2.83. It is as long as a itself and points against b.", "Länge des Schattens: ≈ 2,83. Er ist so lang wie a selbst und zeigt gegen die Richtung von b.")]
    [TestCase(2, 0, 60, "Length of the shadow: 1. It points along b.", "Länge des Schattens: 1. Er zeigt in die Richtung von b.")]
    [TestCase(0, 0, 60, "The arrow a has no length, so it casts no shadow.", "Der Pfeil a hat keine Länge, also wirft er keinen Schatten.")]
    public void TheShadowInWords(double x, double y, double degrees, string english, string german)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Text(At(x, y, degrees).Sentences(Lang.En)), Is.EqualTo(english));
            Assert.That(Text(At(x, y, degrees).Sentences(Lang.De)), Is.EqualTo(german));
        });
    }

    [Test]
    public void TheThreeFindsStayFound()
    {
        Shadow shadow = Shadow.Beginning;
        Assert.That(shadow.Found, Is.EqualTo(default(Finds)));
        Assert.That(shadow.Found.Progress(Lang.En), Is.EqualTo("Still to find: the longest shadow, a dot and a shadow against b."));
        Assert.That(shadow.Found.Progress(Lang.De), Is.EqualTo("Noch zu finden: der längste Schatten, ein Punkt und ein Schatten gegen b."));

        shadow = shadow.Turn(45);
        Assert.That(shadow.Found, Is.EqualTo(new Finds(Longest: true, Dot: false, Backwards: false)));
        Assert.That(shadow.Found.Progress(Lang.En), Is.EqualTo("Still to find: a dot and a shadow against b."));
        Assert.That(shadow.Found.Progress(Lang.De), Is.EqualTo("Noch zu finden: ein Punkt und ein Schatten gegen b."));

        shadow = shadow.Turn(90).Turn(135);
        Assert.That(shadow.Found, Is.EqualTo(new Finds(Longest: true, Dot: true, Backwards: false)));
        Assert.That(shadow.Found.Progress(Lang.En), Is.EqualTo("Still to find: a shadow against b."));
        Assert.That(shadow.Found.Progress(Lang.De), Is.EqualTo("Noch zu finden: ein Schatten gegen b."));

        shadow = shadow.Turn(150).Turn(0);
        Assert.That(shadow.Found, Is.EqualTo(new Finds(Longest: true, Dot: true, Backwards: true)));
        Assert.That(shadow.Found.Progress(Lang.En), Is.EqualTo("You have found all three."));
        Assert.That(shadow.Found.Progress(Lang.De), Is.EqualTo("Du hast alle drei gefunden."));
    }

    [TestCase(0, 0)]
    [TestCase(7, 0)]
    [TestCase(8, 15)]
    [TestCase(350, 345)]
    [TestCase(353, 0)]
    [TestCase(360, 0)]
    [TestCase(-15, 345)]
    public void BTurnsInStepsOf15Degrees(double degrees, double expected) =>
        Assert.That(Shadow.Beginning.Turn(degrees).Degrees, Is.EqualTo(expected));

    [TestCase(2, 2, 0, LabelAt.Right)]
    [TestCase(2, -2, 0, LabelAt.Left)]
    [TestCase(2, 2, 165, LabelAt.Right)]
    [TestCase(2, 2, 330, LabelAt.Right)]
    [TestCase(-2, -2, 0, LabelAt.Right)]
    [TestCase(2, 2, 135, LabelAt.Beyond)]
    public void TheNameOfTheShadowStandsWhereAIsNot(double x, double y, double degrees, LabelAt expected) =>
        Assert.That(At(x, y, degrees).NameAt, Is.EqualTo(expected));

    // ---- Two parts, two shadows ----

    [TestCase(Slope.Level, 2, 0)]
    [TestCase(Slope.Uphill, 1.6, 0.6)]
    [TestCase(Slope.Downhill, 1.6, -0.6)]
    [TestCase(Slope.Steep, 1.2, 0.8)]
    public void TheArrowOfTheTextCastsTheseShadows(Slope slope, double toTheRight, double up)
    {
        Parts parts = new(new Vector2D(2, 1), slope);
        Assert.Multiple(() =>
        {
            Assert.That(parts.ShadowToTheSide, Is.EqualTo(toTheRight).Within(Tolerance));
            Assert.That(parts.ShadowUp, Is.EqualTo(up).Within(Tolerance));
        });
    }

    /// <summary>A step to the right casts the upper number, and a step up the lower one. The whole chapter is built on this.</summary>
    [Test]
    public void OneStepCastsOneNumberOfB()
    {
        Assert.Multiple(() =>
        {
            foreach (Slope slope in Slopes)
            {
                Vector2D b = Parts.ArrowOf(slope);
                Assert.That(b.Length, Is.EqualTo(1).Within(Tolerance), $"{slope}: the length of b");
                Assert.That((new Vector2D(1, 0).ShadowOn(b)!.Value - b.X * b).Length, Is.LessThan(Tolerance), $"{slope}: one step to the right");
                Assert.That((new Vector2D(0, 1).ShadowOn(b)!.Value - b.Y * b).Length, Is.LessThan(Tolerance), $"{slope}: one step up");
            }
        });
    }

    /// <summary>All 35 arrows a on all four slopes: the two shadows follow each other, and the last one ends where the shadow of a ends.</summary>
    [Test]
    public void BothShadowsTogetherAreTheShadowOfA()
    {
        int count = 0;
        Assert.Multiple(() =>
        {
            foreach (Slope slope in Slopes)
            {
                foreach (Vector2D a in Places(Parts.Limits, Parts.Snap))
                {
                    Parts parts = new(a, slope);
                    (Parts.Piece side, Parts.Piece up) = parts.PiecesOn(parts.B);
                    string what = $"{a}, {slope}";
                    Assert.That((side.To - parts.Corner.ShadowOn(parts.B)!.Value).Length, Is.LessThan(Tolerance), $"{what}: the steps to the side");
                    Assert.That((up.To - a.ShadowOn(parts.B)!.Value).Length, Is.LessThan(Tolerance), $"{what}: the whole arrow");
                    Assert.That((side.From, up.From), Is.EqualTo((Vector2D.Zero, side.To)), $"{what}: one after the other");
                    Assert.That((side.Length, up.Length), Is.EqualTo((parts.ShadowToTheSide, parts.ShadowUp)), $"{what}: the numbers");
                    Assert.That((side.To - side.From - side.Length * parts.B).Length, Is.LessThan(Tolerance), $"{what}: the first is as long as its number says");
                    Assert.That((up.To - up.From - up.Length * parts.B).Length, Is.LessThan(Tolerance), $"{what}: the second is as long as its number says");
                    count++;
                }
            }
        });
        Assert.That(count, Is.EqualTo(4 * 35));
    }

    /// <summary>A shadow that leads back would lie on the first one. It goes to the side of the line where a is not, so no ray crosses it.</summary>
    [Test]
    public void AShadowThatLeadsBackLiesBesideTheLine()
    {
        int back = 0;
        Assert.Multiple(() =>
        {
            foreach (Slope slope in Slopes)
            {
                foreach (Vector2D a in Places(Parts.Limits, Parts.Snap))
                {
                    Parts parts = new(a, slope);
                    (Parts.Piece side, Parts.Piece up) = parts.PiecesOn(parts.B);
                    bool isBack = side.Length * up.Length < 0;
                    Assert.That(side.Aside, Is.EqualTo(Vector2D.Zero), $"{a}, {slope}: the first one");
                    Assert.That(up.Aside.Length, Is.EqualTo(isBack ? 0.4 : 0).Within(Tolerance), $"{a}, {slope}: how far");
                    if (isBack)
                    {
                        back++;
                        Assert.That(up.Aside.Dot(parts.B), Is.EqualTo(0).Within(Tolerance), $"{a}, {slope}: straight aside");
                        Assert.That(up.Aside.Dot(a), Is.LessThan(0), $"{a}, {slope}: away from a");
                        Assert.That(up.Aside.Dot(parts.Corner), Is.LessThan(0), $"{a}, {slope}: away from the corner");
                    }
                }
            }
        });
        Assert.That(back, Is.EqualTo(3 * 12)); // half of the 24 arrows that lead to the side and up, on three slopes
    }

    /// <summary>
    /// Where a is not, there is room for the numbers. But if the second shadow leads back, it lies there, and the number of the first one
    /// gives way to it. Left and right are meant as seen along each shadow.
    /// </summary>
    [TestCase(2, 1, Slope.Uphill, LabelAt.Left, LabelAt.Left)]
    [TestCase(-2, 1, Slope.Steep, LabelAt.Right, LabelAt.Right)]
    [TestCase(1, 2, Slope.Uphill, LabelAt.Left, LabelAt.Right)]
    [TestCase(2, 1, Slope.Downhill, LabelAt.Left, LabelAt.Left)]
    [TestCase(-2, 2, Slope.Uphill, LabelAt.Right, LabelAt.Right)]
    public void TheNumbersGiveWayToAAndToTheOtherShadow(double x, double y, Slope slope, LabelAt first, LabelAt second)
    {
        Parts parts = new(new Vector2D(x, y), slope);
        (Parts.Piece side, Parts.Piece up) = parts.PiecesOn(parts.B);
        Assert.That((side.NameAt, up.NameAt), Is.EqualTo((first, second)));
    }

    [TestCase(2, 1, Slope.Uphill, "Shadow of 2 to the right: 1.6. Shadow of 1 up: 0.6. Together: 2 · 0.8 + 1 · 0.6 = 2.2.", "Schatten von 2 nach rechts: 1,6. Schatten von 1 nach oben: 0,6. Zusammen: 2 · 0,8 + 1 · 0,6 = 2,2.")]
    [TestCase(2, 1, Slope.Downhill, "Shadow of 2 to the right: 1.6. Shadow of 1 up: −0.6. Together: 2 · 0.8 + 1 · (−0.6) = 1.", "Schatten von 2 nach rechts: 1,6. Schatten von 1 nach oben: −0,6. Zusammen: 2 · 0,8 + 1 · (−0,6) = 1.")]
    [TestCase(-3, -2, Slope.Steep, "Shadow of 3 to the left: −1.8. Shadow of 2 down: −1.6. Together: −3 · 0.6 + (−2) · 0.8 = −3.4.", "Schatten von 3 nach links: −1,8. Schatten von 2 nach unten: −1,6. Zusammen: −3 · 0,6 + (−2) · 0,8 = −3,4.")]
    [TestCase(1, 0, Slope.Uphill, "Shadow of 1 to the right: 0.8. Together: 1 · 0.8 + 0 · 0.6 = 0.8.", "Schatten von 1 nach rechts: 0,8. Zusammen: 1 · 0,8 + 0 · 0,6 = 0,8.")]
    [TestCase(0, 1, Slope.Level, "Shadow of 1 up: 0. Together: 0 · 1 + 1 · 0 = 0.", "Schatten von 1 nach oben: 0. Zusammen: 0 · 1 + 1 · 0 = 0.")]
    [TestCase(0, 0, Slope.Steep, "The arrow a has no length, so it casts no shadow.", "Der Pfeil a hat keine Länge, also wirft er keinen Schatten.")]
    public void BothShadowsInWords(double x, double y, Slope slope, string english, string german)
    {
        Parts parts = new(new Vector2D(x, y), slope);
        Assert.Multiple(() =>
        {
            Assert.That(Text(parts.Sentences(Lang.En)), Is.EqualTo(english));
            Assert.That(Text(parts.Sentences(Lang.De)), Is.EqualTo(german));
        });
    }

    // ---- Find the right angle ----

    /// <summary>
    /// All 63 places. The angle is found out in another way than with the dot product: b turned by a quarter would lie on the line of a.
    /// </summary>
    [Test]
    public void ThereAreExactlyTwoRightAngles()
    {
        List<Vector2D> right = [], missing = [];
        int along = 0, against = 0;
        Assert.Multiple(() =>
        {
            foreach (Vector2D b in Places(RightAngle.Limits, RightAngle.Snap))
            {
                AngleKind kind = RightAngle.Beginning.Try(b).Kind;
                double between = b == Vector2D.Zero ? double.NaN : Math.Abs(b.Direction!.Value - RightAngle.A.Direction!.Value);
                between = between > 180 ? 360 - between : between;
                Assert.That(kind, Is.EqualTo(double.IsNaN(between) ? AngleKind.Missing : Math.Abs(between - 90) < 1e-9 ? AngleKind.Right : between < 90 ? AngleKind.Along : AngleKind.Against), $"{b}");
                (kind switch { AngleKind.Right => right, AngleKind.Missing => missing, _ => [] }).Add(b);
                along += kind == AngleKind.Along ? 1 : 0;
                against += kind == AngleKind.Against ? 1 : 0;
            }
        });
        Assert.Multiple(() =>
        {
            Assert.That(right, Is.EqualTo(new[] { new Vector2D(-2, 3), new Vector2D(2, -3) }));
            Assert.That(right, Has.Count.EqualTo(RightAngle.All));
            Assert.That(missing, Is.EqualTo(new[] { Vector2D.Zero }));
            Assert.That((along, against), Is.EqualTo((30, 30)));
        });
    }

    [Test]
    public void EveryRightAngleCountsOnce()
    {
        RightAngle angle = RightAngle.Beginning;
        Assert.That(angle.Progress(Lang.En), Is.EqualTo("You have not found a right angle yet."));
        Assert.That(angle.Progress(Lang.De), Is.EqualTo("Du hast noch keinen rechten Winkel gefunden."));

        angle = angle.Try(Vector2D.Zero);
        Assert.That(angle.Found, Is.Empty, "b without a length");

        angle = angle.Try(new Vector2D(-2, 3)).Try(new Vector2D(1, 1)).Try(new Vector2D(-2, 3));
        Assert.That(angle.Found, Is.EqualTo(new[] { new Vector2D(-2, 3) }));
        Assert.That(angle.Progress(Lang.En), Is.EqualTo("You have found one right angle. There is another one."));
        Assert.That(angle.Progress(Lang.De), Is.EqualTo("Du hast einen rechten Winkel gefunden. Es gibt noch einen."));

        angle = angle.Try(new Vector2D(2, -3));
        Assert.That(angle.Found, Is.EqualTo(new[] { new Vector2D(-2, 3), new Vector2D(2, -3) }));
        Assert.That(angle.Progress(Lang.En), Is.EqualTo("You have found both. The red dots show where b ended."));
        Assert.That(angle.Progress(Lang.De), Is.EqualTo("Du hast beide gefunden. Die roten Punkte zeigen, wo b geendet hat."));
    }

    [TestCase(1, 3, "3 · 1 + 2 · 3 = 9. More than 0: b points rather in the direction of a.", "3 · 1 + 2 · 3 = 9. Mehr als 0: b zeigt eher in die Richtung von a.")]
    [TestCase(-4, -3, "3 · (−4) + 2 · (−3) = −18. Less than 0: b points rather against a.", "3 · (−4) + 2 · (−3) = −18. Weniger als 0: b zeigt eher gegen die Richtung von a.")]
    [TestCase(-2, 3, "3 · (−2) + 2 · 3 = 0. Exactly 0: b stands at a right angle to a.", "3 · (−2) + 2 · 3 = 0. Genau 0: b steht im rechten Winkel zu a.")]
    [TestCase(0, 0, "3 · 0 + 2 · 0 = 0. This is 0 too, but it does not count: without a length, b has no direction, and so there is no angle.", "3 · 0 + 2 · 0 = 0. Das ist auch 0, zählt aber nicht: Ohne Länge hat b keine Richtung, und dann gibt es keinen Winkel.")]
    public void TheAngleInWords(double x, double y, string english, string german)
    {
        RightAngle angle = RightAngle.Beginning.Try(new Vector2D(x, y));
        Assert.Multiple(() =>
        {
            Assert.That(Text(angle.Sentences(Lang.En)), Is.EqualTo(english));
            Assert.That(Text(angle.Sentences(Lang.De)), Is.EqualTo(german));
        });
    }

    /// <summary>The mark is a square between the two arrows: one corner on each of them, and the third one in the middle.</summary>
    [TestCase(-2, 3)]
    [TestCase(2, -3)]
    public void TheMarkIsASquareBetweenTheArrows(double x, double y)
    {
        Vector2D b = new(x, y);
        Vector2D[] mark = RightAngle.Beginning.Try(b).Mark;
        Assert.Multiple(() =>
        {
            Assert.That(mark, Has.Length.EqualTo(3));
            Assert.That((mark[0].ShadowOn(RightAngle.A)!.Value - mark[0]).Length, Is.LessThan(Tolerance), "on a");
            Assert.That((mark[2].ShadowOn(b)!.Value - mark[2]).Length, Is.LessThan(Tolerance), "on b");
            Assert.That((mark[0] + mark[2] - mark[1]).Length, Is.LessThan(Tolerance), "between them");
            Assert.That((mark[0].Length, mark[2].Length), Is.EqualTo((0.4, 0.4)).Using<double>((one, other) => Math.Abs(one - other) < Tolerance));
        });
    }

    // ---- For all three ----

    [Test]
    public void NothingCastsAShadowOnALineWithoutADirection()
    {
        Assert.That(new Vector2D(2, 1).ShadowOn(Vector2D.Zero), Is.Null);
        Assert.That(Vector2D.Zero.ShadowOn(new Vector2D(2, 1)), Is.EqualTo(Vector2D.Zero));
    }

    [Test]
    public void EveryRingStaysInThePicture()
    {
        foreach ((Area area, Area limits) in new[] { (Shadow.Area, Shadow.Limits), (Parts.Area, Parts.Limits), (RightAngle.Area, RightAngle.Limits) })
        {
            Assert.That(area.XMin < limits.XMin && area.YMin < limits.YMin && area.XMax > limits.XMax && area.YMax > limits.YMax, $"{limits} in {area}");
        }

        Assert.That(Shadow.LengthOfB, Is.LessThan(Math.Min(Shadow.Area.XMax, Shadow.Area.YMax)));
    }
}
