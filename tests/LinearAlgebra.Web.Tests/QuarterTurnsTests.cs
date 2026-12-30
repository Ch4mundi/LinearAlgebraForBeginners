using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

public class QuarterTurnsTests
{
    private const Turning Tip = Turning.TipBackwards;
    private const Turning Spin = Turning.Spin;
    private const Turning Roll = Turning.Roll;

    // Every way of up to four turns: 1 + 3 + 9 + 27 + 81.
    private static readonly Turning[][] Ways = [.. Enumerable.Range(0, 5).SelectMany(WaysWith)];

    private static IEnumerable<Turning[]> WaysWith(int count) =>
        count == 0 ? [[]] : WaysWith(count - 1).SelectMany(way => Enum.GetValues<Turning>(), (way, turn) => (Turning[])[.. way, turn]);

    // The rules worked out without a matrix: each turn takes six directions to six directions.
    private static string Take(Turning turn, string direction) => (turn, direction) switch
    {
        (Tip, "up") => "forward", (Tip, "forward") => "down", (Tip, "down") => "back", (Tip, "back") => "up",
        (Spin, "forward") => "right", (Spin, "right") => "back", (Spin, "back") => "left", (Spin, "left") => "forward",
        (Roll, "right") => "up", (Roll, "up") => "left", (Roll, "left") => "down", (Roll, "down") => "right",
        _ => direction,
    };

    private static Vector3D Arrow(string direction) => direction switch
    {
        "right" => new(1, 0, 0),
        "left" => new(-1, 0, 0),
        "up" => new(0, 1, 0),
        "down" => new(0, -1, 0),
        "forward" => new(0, 0, 1),
        _ => new(0, 0, -1),
    };

    [Test]
    public void EveryWayLeadsWhereItsTurnsLead()
    {
        Assert.That(Ways, Has.Length.EqualTo(121));
        Assert.Multiple(() =>
        {
            foreach (Turning[] way in Ways)
            {
                QuarterTurns turns = way.Aggregate(QuarterTurns.Beginning, (before, turn) => before.Turn(turn));
                string[] ends = [.. ((string[])["right", "up", "forward"]).Select(start => way.Aggregate(start, (direction, turn) => Take(turn, direction)))];

                Assert.That(turns.Matrix, Is.EqualTo(new Matrix3D(Arrow(ends[0]), Arrow(ends[1]), Arrow(ends[2]))), string.Join(", ", way));
                Assert.That(turns.Done, Is.EqualTo(way));
                Assert.That(way.Aggregate(turns, (after, _) => after.Back()).Matrix, Is.EqualTo(Matrix3D.Resting));
            }
        });
    }

    // Worked out by hand with a real cube.
    [TestCase(0, 2, "in front", "down")]
    [TestCase(1, 2, "on top", "to the right")]
    [TestCase(2, 3, "on the left", "down")]
    public void EveryGoalIsReachedByTheF(int goal, int least, string side, string end)
    {
        QuarterTurns start = QuarterTurns.Beginning.Choose(goal);
        Turning[][] there = [.. Ways.Where(way => way.Aggregate(start, (before, turn) => before.Turn(turn)).IsThere)];

        Assert.That(QuarterTurns.Stand(Lang.En, start.Wanted), Is.EqualTo($"the F is {side}, and its upper end points {end}"));
        Assert.That(there.Min(way => way.Length), Is.EqualTo(least));
        Assert.That(QuarterTurns.Ways[goal], Has.Count.EqualTo(least));
        Assert.That(there, Has.Some.EqualTo(QuarterTurns.Ways[goal]));
        foreach (Turning[] way in there)
        {
            Assert.That(Take("back", way), Is.EqualTo(Take("back", QuarterTurns.Ways[goal])), "the side with the F");
            Assert.That(Take("up", way), Is.EqualTo(Take("up", QuarterTurns.Ways[goal])), "the upper end of the F");
        }

        static string Take(string start, IEnumerable<Turning> way) => way.Aggregate(start, (direction, turn) => QuarterTurnsTests.Take(turn, direction));
    }

    // From the upper left in front, one sees the front, the left side and the top.
    [Test]
    public void TheFOfEveryGoalCanBeSeen() => Assert.That(QuarterTurns.Ways.Select(way => -QuarterTurns.After(way).Third),
        Is.EquivalentTo(new Vector3D[] { new(0, 0, -1), new(-1, 0, 0), new(0, 1, 0) }));

    // The second goal shows what the experiment is about: the same two turns in the other order lead somewhere else.
    [Test]
    public void TheSecondGoalNeedsTheRightOrder()
    {
        QuarterTurns start = QuarterTurns.Beginning.Choose(1);

        Assert.That(start.Turn(Tip).Turn(Spin).IsThere, Is.True);
        Assert.That(start.Turn(Spin).Turn(Tip).IsThere, Is.False);
    }

    [Test]
    public void TwoTurnsNeverLeadToTheSameInBothOrders()
    {
        Assert.That(QuarterTurns.Pairs, Has.Count.EqualTo(3).And.Unique);
        foreach (TwoTurns pair in QuarterTurns.Pairs)
        {
            Assert.That(pair.First, Is.Not.EqualTo(pair.Second));
            Assert.That(pair.OneWay, Is.EqualTo(QuarterTurns.After([pair.First, pair.Second])));
            Assert.That(pair.OtherWay, Is.EqualTo(QuarterTurns.After([pair.Second, pair.First])));
            Assert.That(pair.OneWay, Is.Not.EqualTo(pair.OtherWay));
        }
    }

    [Test]
    public void AGoalKeepsItsTickAndIsCountedOnce()
    {
        QuarterTurns turns = QuarterTurns.Beginning.Turn(Roll).Turn(Roll);
        Assert.That(turns.Reached, Is.EqualTo(new[] { 0 }));

        turns = turns.Back().Turn(Roll);
        Assert.That(turns.Reached, Is.EqualTo(new[] { 0 }));

        turns = turns.Choose(1);
        Assert.That((turns.Done.Count, turns.Goal, turns.IsThere), Is.EqualTo((0, 1, false)));
        Assert.That(turns.Turn(Tip).Turn(Spin).Reached, Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public void TheOwnCubeWaitsWhileTwoOrdersAreShown()
    {
        QuarterTurns turns = QuarterTurns.Beginning.Turn(Tip);
        QuarterTurns shown = turns.Compare(QuarterTurns.Pairs[1]).Compare(QuarterTurns.Pairs[2]);

        Assert.That(shown.Compared, Is.EqualTo(QuarterTurns.Pairs[2]));
        Assert.That(shown.StopComparing(), Is.EqualTo(turns));
        Assert.That(shown.Choose(2).Compared, Is.Null);
        Assert.That(QuarterTurns.Beginning.Back().Done, Is.Empty, "there is nothing to take back");
    }

    [Test]
    public void TheSentencesFitWhatHasBeenDone()
    {
        QuarterTurns start = QuarterTurns.Beginning;
        Check(start,
            "Turn your cube until it stands like the goal. There, the F is in front, and its upper end points down.",
            "Dreh deinen Würfel, bis er so steht wie das Ziel. Dort ist das F vorn, und sein oberes Ende zeigt nach unten.");
        Check(start.Turn(Tip).Turn(Spin),
            "So far: tipped, spun. The F is on top, and its upper end points to the right.",
            "Bisher: gekippt, gedreht. Das F ist oben, und sein oberes Ende zeigt nach rechts.");
        Check(start.Turn(Roll),
            "So far: rolled. The F is in front, and its upper end points to the left. The side is right, but in the goal the F is turned differently.",
            "Bisher: gerollt. Das F ist vorn, und sein oberes Ende zeigt nach links. Die Seite stimmt, aber im Ziel ist das F anders gedreht.");
        Check(start.Turn(Roll).Turn(Roll),
            "So far: rolled, rolled. This is the goal, after 2 turns.",
            "Bisher: gerollt, gerollt. Das ist das Ziel, nach 2 Drehungen.");
        Check(Turn(start, Spin, Spin, Tip, Tip),
            "So far: spun, spun, tipped, tipped. This is the goal. It took you 4 turns, and 2 are enough.",
            "Bisher: gedreht, gedreht, gekippt, gekippt. Das ist das Ziel. Du hast 4 Drehungen gebraucht, 2 genügen.");
        Check(Turn(start, Tip, Tip, Tip, Spin, Tip, Tip, Tip),
            "7 turns so far, the last ones: tipped, tipped, spun, tipped, tipped, tipped. The F is at the back, and its upper end points to the left.",
            "Bisher 7 Drehungen, zuletzt: gekippt, gekippt, gedreht, gekippt, gekippt, gekippt. Das F ist hinten, und sein oberes Ende zeigt nach links.");
        Check(Turn(Turn(Turn(start, Roll, Roll).Choose(1), Tip, Spin).Choose(2), Tip, Roll, Tip),
            "So far: tipped, rolled, tipped. This is the goal, after 3 turns. You have reached all three goals.",
            "Bisher: gekippt, gerollt, gekippt. Das ist das Ziel, nach 3 Drehungen. Damit hast du alle drei Ziele erreicht.");
        Check(start.Compare(QuarterTurns.Pairs[0]),
            "Left, first tipped, then spun: F on top, upper end to the right. Right, first spun, then tipped: F on the left, upper end away from you. So in space, the order matters.",
            "Links, erst gekippt, dann gedreht: F oben, oberes Ende nach rechts. Rechts, erst gedreht, dann gekippt: F links, oberes Ende von dir weg. Die Reihenfolge zählt.");

        static QuarterTurns Turn(QuarterTurns turns, params Turning[] more) => more.Aggregate(turns, (before, turn) => before.Turn(turn));

        static void Check(QuarterTurns turns, string english, string german)
        {
            Assert.That(string.Join(' ', turns.Sentences(Lang.En)), Is.EqualTo(english));
            Assert.That(string.Join(' ', turns.Sentences(Lang.De)), Is.EqualTo(german));
        }
    }

    // As long as the cubes move, nothing says how it ends.
    [Test]
    public void TheResultOfTwoOrdersIsNotSaidBeforeItCanBeSeen()
    {
        QuarterTurns shown = QuarterTurns.Beginning.Compare(QuarterTurns.Pairs[0]);

        Assert.That(shown.Sentences(Lang.En, isMoving: true), Is.EqualTo(new[] { "First the left cube turns, then the right one.", "Watch where the F goes." }));
        Assert.That(shown.Sentences(Lang.De, isMoving: true), Is.EqualTo(new[] { "Erst dreht sich der linke Würfel, dann der rechte.", "Achte darauf, wohin das F wandert." }));
    }

    [Test]
    public void AScreenReaderHearsHowBothCubesStand()
    {
        Assert.That(QuarterTurns.Beginning.Turn(Spin).Description(Lang.En), Is.EqualTo(
            "A cube with a letter F on one side and three arrows a, b and c: the F is on the left, and its upper end points up. Beside it the goal: the F is in front, and its upper end points down."));
        Assert.That(QuarterTurns.Beginning.Turn(Tip).Turn(Tip).Description(Lang.De), Is.EqualTo(
            "Ein Würfel mit einem Buchstaben F auf einer Seite und drei Pfeilen a, b und c: Das F ist hinten, und sein oberes Ende zeigt nach unten. Daneben das Ziel: Das F ist vorn, und sein oberes Ende zeigt nach unten."));
        Assert.That(QuarterTurns.Beginning.Compare(QuarterTurns.Pairs[1]).Description(Lang.De), Is.EqualTo(
            "Zwei Würfel. Beim linken ist das F unten, und sein oberes Ende zeigt nach links. Beim rechten ist das F links, und sein oberes Ende zeigt von dir weg."));
    }

    [Test]
    public void ThreeNumbersAreSpokenAsAWay()
    {
        Assert.That(Write.Way(Lang.En, new Vector3D(1, -2, 3)), Is.EqualTo("1 to the right, 2 down, 3 away from you"));
        Assert.That(Write.Way(Lang.En, new Vector3D(0, 0, -1.5)), Is.EqualTo("0 to the right, 0 up, 1.5 towards you"));
        Assert.That(Write.Way(Lang.De, new Vector3D(-1, 0, 0)), Is.EqualTo("1 nach links, 0 nach oben, 0 von dir weg"));
        Assert.That(Write.Way(Lang.De, new Vector3D(0, 1, -1)), Is.EqualTo("0 nach rechts, 1 nach oben, 1 zu dir hin"));
    }

    // ---- The way that the picture goes ----

    [Test]
    public void ThePictureGoesThroughOneTurnAfterTheOther()
    {
        TurningWay way = TurningWay.Of(Tip, Spin);

        Assert.That(way.Length, Is.EqualTo(2));
        Assert.That(way.At(0), Is.EqualTo(Matrix3D.Resting));
        AssertClose(way.At(0.5), Matrix3D.Turn(Tip, 45));
        AssertClose(way.At(1), Matrix3D.Turn(Tip, 90));
        AssertClose(way.At(1.5), Matrix3D.Turn(Spin, 45) * Matrix3D.Turn(Tip, 90));
    }

    // The last picture of a movement may come exactly when it ends, and rounding may leave a hair before or beyond it.
    [Test]
    public void AtItsEndAWayIsWhereItsLastTurnEnds()
    {
        TurningWay two = TurningWay.Of(Tip, Spin);
        TurningWay rest = TurningWay.Of(Roll).After(0.6).Then(Matrix3D.Turn(Roll, 90), Tip);
        TurningWay back = TurningWay.Of(Roll).After(0.3).Back(Matrix3D.Resting, Roll);

        foreach ((TurningWay way, Matrix3D end) in ((TurningWay, Matrix3D)[])[(two, Matrix3D.Turn(Spin, 90) * Matrix3D.Turn(Tip, 90)),
            (rest, Matrix3D.Turn(Tip, 90) * Matrix3D.Turn(Roll, 90)), (back, Matrix3D.Resting)])
        {
            AssertClose(way.At(Math.BitDecrement(way.Length)), end);
            AssertClose(way.At(way.Length), end);
            AssertClose(way.At(Math.BitIncrement(way.Length)), end);
        }
    }

    [Test]
    public void ANewTurnBeginsWhereTheLastOneEndsAndThePictureDoesNotJump()
    {
        TurningWay way = TurningWay.Of(Roll);
        TurningWay longer = way.After(0.3).Then(Matrix3D.Turn(Roll, 90), Tip);

        Assert.That(longer.Length, Is.EqualTo(1.7).Within(1e-12));
        AssertClose(longer.At(0), way.At(0.3));
        AssertClose(longer.At(1.2), Matrix3D.Turn(Tip, 45) * Matrix3D.Turn(Roll, 90));
    }

    [Test]
    public void BackInTheMiddleOfATurnGoesBackFromThere()
    {
        TurningWay way = TurningWay.Of(Roll);
        TurningWay back = way.After(0.3).Back(Matrix3D.Resting, Roll);

        Assert.That(back.Length, Is.EqualTo(0.3).Within(1e-12));
        AssertClose(back.At(0), way.At(0.3));
        AssertClose(back.At(0.2), way.At(0.1));

        // A turn that has not begun yet does not even begin, and one that is over is taken back completely.
        Assert.That(TurningWay.Of(Roll, Tip).After(0.3).Back(Matrix3D.Turn(Roll, 90), Tip).Length, Is.EqualTo(0.7).Within(1e-12));
        TurningWay whole = TurningWay.None.Back(Matrix3D.Turn(Roll, 90), Tip);
        Assert.That(whole.Length, Is.EqualTo(1));
        AssertClose(whole.At(0), Matrix3D.Turn(Tip, 90) * Matrix3D.Turn(Roll, 90));
        AssertClose(whole.At(0.75), Matrix3D.Turn(Tip, 22.5) * Matrix3D.Turn(Roll, 90));
    }

    // Any presses at any time: the picture never jumps, and it ends where the numbers are.
    [Test]
    public void WhateverIsPressedInTheMiddleThePictureFollows()
    {
        var random = new Random(7);
        for (int visitor = 0; visitor < 200; visitor++)
        {
            (QuarterTurns turns, TurningWay way) = (QuarterTurns.Beginning, TurningWay.None);
            Matrix3D shown = Matrix3D.Resting;
            for (int press = 0; press < 12; press++)
            {
                TurningWay rest = way;
                if (turns.Done is [.., var last] && random.Next(3) == 0)
                {
                    turns = turns.Back();
                    way = rest.Back(turns.Matrix, last);
                }
                else
                {
                    Turning turn = (Turning)random.Next(3);
                    way = rest.Then(turns.Matrix, turn);
                    turns = turns.Turn(turn);
                }

                if (way.Length > 0)
                {
                    AssertClose(way.At(0), shown);
                    AssertClose(way.At(way.Length - 1e-9), turns.Matrix, 1e-7);
                }

                double distance = random.Next(4) == 0 ? way.Length : random.NextDouble() * way.Length;
                shown = distance < way.Length ? way.At(distance) : turns.Matrix;
                way = way.After(distance);
            }
        }
    }

    private static void AssertClose(Matrix3D actual, Matrix3D expected, double tolerance = 1e-12)
    {
        double[] distances = [(actual.First - expected.First).Length, (actual.Second - expected.Second).Length, (actual.Third - expected.Third).Length];
        Assert.That(distances.Max(), Is.LessThan(tolerance), $"{actual} instead of {expected}");
    }
}
