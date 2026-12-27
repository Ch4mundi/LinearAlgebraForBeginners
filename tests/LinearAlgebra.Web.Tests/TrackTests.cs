using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Where a handle goes when the visitor drags it or presses a key, how arrows on top of each other are arranged, and the course of a
/// movement. The rest of the plane is tested in the browser.
/// </summary>
public class TrackTests
{
    private static readonly Area Visible = new(-4.25, -3, 4.25, 3);

    [Test]
    public void AFreeHandleFollowsThePointerAndStopsAtTheEdge()
    {
        Track track = Track.Free();

        Assert.That(track.Nearest(new Vector2D(1.2345, -2.5), Visible), Is.EqualTo(new Vector2D(1.2345, -2.5)));
        Assert.That(track.Nearest(new Vector2D(9, -9), Visible), Is.EqualTo(new Vector2D(4.25, -3)));
    }

    [TestCase(1.4, 2.6, 1, 3)]
    [TestCase(-0.4, -1.6, 0, -2)]
    [TestCase(9, 9, 4, 3, TestName = "The last whole number that can be seen, not 4.25")]
    [TestCase(-4.25, 0, -4, 0, TestName = "The same on the left")]
    public void WithSnapThereAreOnlyWholeNumbers(double x, double y, double expectedX, double expectedY) =>
        Assert.That(Track.Free(snap: 1).Nearest(new Vector2D(x, y), Visible), Is.EqualTo(new Vector2D(expectedX, expectedY)));

    [Test]
    public void HundredthsAreExact()
    {
        Vector2D place = Track.Free(snap: 0.01).Nearest(new Vector2D(0.2949, 1.1051), Visible);

        // The same doubles that a person would type, not 0.28999999999999998.
        Assert.That(place, Is.EqualTo(new Vector2D(0.29, 1.11)));
    }

    [TestCase(1, 0, 2.1, 1.04)]
    [TestCase(-1, 0, 1.9, 1.04)]
    [TestCase(0, 1, 2.04, 1.1)]
    [TestCase(0, -10, 2.04, 0)]
    [TestCase(10, 0, 3, 1.04)]
    public void AKeyLeadsToTheNextTenthAndLeavesTheOtherPartAlone(int right, int up, double expectedX, double expectedY)
    {
        Vector2D place = Track.Free().Step(new Vector2D(2.04, 1.04), right, up, Visible);

        Assert.That((place - new Vector2D(expectedX, expectedY)).Length, Is.LessThan(1e-12));
    }

    [Test]
    public void AmongPlacesTheHandleTakesTheNearestAndAKeyTheNext()
    {
        Vector2D[] places = [new(-1, 0), new(0, 1), new(2, 0)];
        Track track = Track.Among(places);

        Assert.That(track.HasTwoDirections, Is.False);
        Assert.That(track.Nearest(new Vector2D(-0.6, 0.3), Visible), Is.EqualTo(places[0]));
        Assert.That(track.Nearest(new Vector2D(0.4, 0.6), Visible), Is.EqualTo(places[1]));
        Assert.That(track.Step(places[0], 1, 0, Visible), Is.EqualTo(places[1]));
        Assert.That(track.Step(places[1], 0, 1, Visible), Is.EqualTo(places[2]));
        Assert.That(track.Step(places[1], -1, 0, Visible), Is.EqualTo(places[0]));
        Assert.That(track.Step(places[2], 10, 0, Visible), Is.EqualTo(places[2]), "there is nothing behind the last one");
        Assert.That(track.Step(places[0], 0, -1, Visible), Is.EqualTo(places[0]));
    }

    [Test]
    public void AKeyNeverMovesBackwards()
    {
        // The edge is at 4.25, and the last tenth before it at 4.2.
        Assert.That(Track.Free().Step(new Vector2D(4.23, 0), 1, 0, Visible).X, Is.EqualTo(4.23));
        Assert.That(Track.Free().Step(new Vector2D(4.23, 0), -1, 0, Visible).X, Is.EqualTo(4.1));
    }

    [Test]
    public void KeysReachEveryWholeNumber() =>
        Assert.That(Track.Free(snap: 1).Step(new Vector2D(2, 1), 1, 0, Visible), Is.EqualTo(new Vector2D(3, 1)));

    [Test]
    public void OnACircleOnlyTheDirectionCounts()
    {
        var centre = new Vector2D(1, -0.5);
        Track track = Track.Circle(centre, 2);

        Vector2D place = track.Nearest(centre + new Vector2D(30, 30), Visible);

        Assert.That((place - centre).Length, Is.EqualTo(2).Within(1e-12));
        Assert.That((place - centre).Direction, Is.EqualTo(45).Within(1e-10));
        Assert.That(track.HasTwoDirections, Is.False);
        Assert.That(track.Describe(Lang.En, place), Is.EqualTo("45°"));
    }

    [Test]
    public void QuarterTurnsAreExact()
    {
        Track track = Track.Circle(Vector2D.Zero, 1, snapInDegrees: 15);

        Assert.That(track.Nearest(new Vector2D(0.05, 3), Visible), Is.EqualTo(new Vector2D(0, 1)));
        Assert.That(track.Nearest(new Vector2D(-3, -0.05), Visible), Is.EqualTo(new Vector2D(-1, 0)));
    }

    // Also over the place where the direction jumps from 359 to 0 degrees.
    [TestCase(1, 0)]
    [TestCase(0, 1)]
    [TestCase(-1, 0)]
    [TestCase(0, -1)]
    public void AKeyLeadsAllTheWayAroundACircle(int right, int up)
    {
        Track track = Track.Circle(Vector2D.Zero, 1);
        var place = new Vector2D(1, 0);
        double turned = 0;
        for (int i = 0; i < 360; i++)
        {
            Vector2D next = track.Step(place, right, up, Visible);
            turned += Math.IEEERemainder(next.Direction!.Value - place.Direction!.Value, 360);
            place = next;
        }

        Assert.That(turned, Is.EqualTo((right + up) * 360).Within(1e-7));
        Assert.That((place - new Vector2D(1, 0)).Length, Is.LessThan(1e-9));
    }

    [Test]
    public void ALineHasTwoEnds()
    {
        Track track = Track.Line(new Vector2D(-3, 0), new Vector2D(3, 0), snap: 1);

        Assert.That(track.Nearest(new Vector2D(1.4, 2), Visible), Is.EqualTo(new Vector2D(1, 0)));
        Assert.That(track.Nearest(new Vector2D(9, 2), Visible), Is.EqualTo(new Vector2D(3, 0)));
        Assert.That(track.Nearest(new Vector2D(-9, 2), Visible), Is.EqualTo(new Vector2D(-3, 0)));
        Assert.That(track.Step(new Vector2D(1, 0), 0, 1, Visible), Is.EqualTo(new Vector2D(2, 0)));
        Assert.That(track.Step(new Vector2D(1, 0), -10, 0, Visible), Is.EqualTo(new Vector2D(-3, 0)));
    }

    [Test]
    public void ALineMayBeSlanted()
    {
        Vector2D place = Track.Line(Vector2D.Zero, new Vector2D(2, 2)).Nearest(new Vector2D(0, 2), Visible);

        Assert.That((place - new Vector2D(1, 1)).Length, Is.LessThan(1e-12));
    }

    [Test]
    public void AnAreaKeepsTheHandleInside()
    {
        Track track = Track.Free(snap: 0.5, within: new Area(-2.5, -2, 2.5, 2));

        Assert.That(track.Nearest(new Vector2D(4, -4), Visible), Is.EqualTo(new Vector2D(2.5, -2)));
        Assert.That(track.Step(new Vector2D(2.5, 2), 1, 1, Visible), Is.EqualTo(new Vector2D(2.5, 2)));
        Assert.That(track.Step(new Vector2D(2.5, 2), -1, 0, Visible), Is.EqualTo(new Vector2D(2, 2)));
    }

    [Test]
    public void AnAreaThatIsLargerThanThePictureDoesNotLeadOutOfIt() =>
        Assert.That(Track.Free(snap: 0.5, within: new Area(-9, -9, 9, 9)).Nearest(new Vector2D(8, 8), Visible), Is.EqualTo(new Vector2D(4, 3)));

    [Test]
    public void ALineWithoutALengthIsOnePlace()
    {
        var place = new Vector2D(1, 2);
        Track track = Track.Line(place, place);

        Assert.That(track.Nearest(new Vector2D(-3, 0), Visible), Is.EqualTo(place));
        Assert.That(track.Step(place, 1, 0, Visible), Is.EqualTo(place));
    }

    [Test]
    public void NoPlaceHasAMinusInFrontOfZero()
    {
        Vector2D place = Track.Free(snap: 0.1).Nearest(new Vector2D(-0.02, -0.04), Visible);

        Assert.That(double.IsNegative(place.X) || double.IsNegative(place.Y), Is.False);
    }

    [TestCase(2, 1, "2 to the right, 1 up", "2 nach rechts, 1 nach oben")]
    [TestCase(-0.5, -1.256, "0.5 to the left, 1.26 down", "0,5 nach links, 1,26 nach unten")]
    [TestCase(0, 0, "0 to the right, 0 up", "0 nach rechts, 0 nach oben")]
    public void APlaceIsSaidInWords(double x, double y, string english, string german)
    {
        Assert.That(Track.Free().Describe(Lang.En, new Vector2D(x, y)), Is.EqualTo(english));
        Assert.That(Track.Free().Describe(Lang.De, new Vector2D(x, y)), Is.EqualTo(german));
    }

    [Test]
    public void ADirectionIsNever360()
    {
        Track track = Track.Circle(Vector2D.Zero, 1);

        Assert.That(track.Describe(Lang.En, Vector2D.At(359.7)), Is.EqualTo("0°"));
        Assert.That(track.Describe(Lang.En, Vector2D.At(-90)), Is.EqualTo("270°"));
    }

    [Test]
    public void ArrowsWithTheSameEndShareOneName()
    {
        var arrows = NamedArrow.Arrange(
            new("a", new Vector2D(1, 0), Colour.First), new("b", new Vector2D(0, 2), Colour.Second), new("a + b", new Vector2D(1e-17, 2), Colour.Result));

        Assert.That(arrows.Select(arrow => arrow.Label), Is.EqualTo(new[] { "", "b = a + b", "a" }), "the longest first, and the name at the upper one");
        Assert.That(arrows.Any(arrow => arrow.IsBeside), Is.False);
    }

    [TestCase(2, 0, true)]
    [TestCase(2, 0.3, true)]
    [TestCase(2, 1, false)]
    [TestCase(-2, 0, false)]
    [TestCase(0.5, 0, false)]
    [TestCase(0, 0, false)]
    public void ANameDoesNotStandOnALongerArrow(double x, double y, bool expected)
    {
        var arrows = NamedArrow.Arrange(new("a", new Vector2D(1, 0), Colour.First), new("b", new Vector2D(x, y), Colour.Second));

        Assert.That(arrows.Single(arrow => arrow.Label == "a").IsBeside, Is.EqualTo(expected));
    }

    [Test]
    public void AMovementStartsAndEndsGentlyAndNeverGoesBack()
    {
        double[] course = [.. Enumerable.Range(0, 101).Select(i => Motion.Course(i / 100.0))];

        Assert.That(course[0], Is.Zero);
        Assert.That(course[^1], Is.EqualTo(1));
        Assert.That(course, Is.Ordered);
        Assert.That(Motion.Course(0.5), Is.EqualTo(0.5).Within(1e-12));
        Assert.That(course[5], Is.LessThan(0.01));
        Assert.That(course[95], Is.GreaterThan(0.99));
        Assert.That(Motion.Course(-1), Is.Zero);
        Assert.That(Motion.Course(7), Is.EqualTo(1));
    }
}
