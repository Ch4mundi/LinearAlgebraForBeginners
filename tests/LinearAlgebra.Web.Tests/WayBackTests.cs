using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 7: what its experiments allow and say, and what its text claims about them, tried with every choice, every place and every pixel. Whether everything
/// is connected to the right buttons is tried by tools/try/way-back.mjs.
/// </summary>
public class WayBackTests
{
    // ---- Bring the F home ----

    // What the moves do to a place, written down once more without a matrix.
    private static readonly Dictionary<Move, Func<Vector2D, Vector2D>> s_does = new()
    {
        [Moves.Turn] = place => new(0 - place.Y, place.X),
        [Moves.Slant] = place => new(place.X + place.Y, place.Y),
        [Moves.Mirror] = place => new(0 - place.X, place.Y),
        [Moves.Widen] = place => new(2 * place.X, place.Y),
        [Moves.TurnBack] = place => new(place.Y, 0 - place.X),
        [Moves.SlantBack] = place => new(place.X - place.Y, place.Y),
        [Moves.Narrow] = place => new(place.X / 2, place.Y),
        [Moves.Nothing] = place => place,
    };

    private static readonly Move[][] s_happened = [[Moves.Turn], [Moves.Slant, Moves.Widen], [Moves.Turn, Moves.Slant], [Moves.Mirror, Moves.Turn]];

    private static readonly (Move First, Move Then)[][] s_solutions =
    [
        [(Moves.TurnBack, Moves.Nothing), (Moves.Nothing, Moves.TurnBack)],
        [(Moves.Narrow, Moves.SlantBack)],
        [(Moves.SlantBack, Moves.TurnBack)],
        [(Moves.TurnBack, Moves.Mirror)],
    ];

    private static IEnumerable<Undo> EveryWay =>
        from task in Enumerable.Range(0, 4) from first in Undo.Choices from then in Undo.Choices select Undo.Beginning.Choose(task).Choose(first, then);

    [Test]
    public void EveryTaskHasExactlyItsSolution()
    {
        Assert.That(Undo.Tasks, Is.EqualTo(s_happened));
        Assert.That(Undo.Choices, Is.EquivalentTo(new[] { Moves.TurnBack, Moves.SlantBack, Moves.Narrow, Moves.Mirror, Moves.Nothing }));
        Vector2D[] corners = [new(1, 0), new(0, 1), .. Figure.F];
        foreach (Undo undo in EveryWay)
        {
            Vector2D[] away = [.. corners.Select(corner => s_happened[undo.Task].Aggregate(corner, (place, move) => s_does[move](place)))];
            Vector2D[] end = [.. away.Select(place => s_does[undo.Then](s_does[undo.First](place)))];
            Assert.That(corners.Select((corner, i) => (undo.Happened * corner - away[i]).Length + (undo.End * corner - end[i]).Length), Is.All.LessThan(1e-12), $"{undo}");

            bool isSolution = s_solutions[undo.Task].Contains((undo.First, undo.Then));
            Assert.That(corners.Zip(end).All(pair => (pair.First - pair.Second).Length < 1e-12), Is.EqualTo(isSolution), $"{undo}");
            Assert.That((undo.IsHome, undo.Go().Solved.Count), Is.EqualTo((isSolution, isSolution ? 1 : 0)), $"{undo}");
            Assert.That(undo.IsOnlyTheOrderWrong, Is.EqualTo(!isSolution && s_solutions[undo.Task].Contains((undo.Then, undo.First))), $"{undo}");
        }

        Assert.That(EveryWay.Count(undo => undo.IsOnlyTheOrderWrong), Is.EqualTo(3), "all tasks with two moves");
    }

    // "What came last has to be undone first": whoever keeps to the order of the task never gets the F home.
    [Test]
    public void TheSameOrderIsWrong()
    {
        Dictionary<Move, Move> back = new() { [Moves.Turn] = Moves.TurnBack, [Moves.Slant] = Moves.SlantBack, [Moves.Widen] = Moves.Narrow, [Moves.Mirror] = Moves.Mirror };
        foreach (KeyValuePair<Move, Move> pair in back)
        {
            Assert.That(pair.Value.Matrix * pair.Key.Matrix, Is.EqualTo(Matrix2D.Resting));
        }

        for (int task = 1; task < 4; task++)
        {
            (Move first, Move then) = (back[s_happened[task][0]], back[s_happened[task][1]]);
            Assert.That(Undo.Beginning.Choose(task).Choose(first, then).IsHome, Is.False);
            Assert.That(Undo.Beginning.Choose(task).Choose(then, first).IsHome);
        }
    }

    [Test]
    public void OnTheWayEverythingCanBeSeenAndTheEndIsExact()
    {
        foreach (Undo undo in EveryWay.Where(undo => !undo.IsEmpty))
        {
            for (int step = 0; step <= 200; step++)
            {
                Matrix2D way = undo.Way(step / 200.0);
                foreach (Vector2D corner in Moved.Square(way))
                {
                    Assert.That(corner.X, Is.InRange(Undo.Area.XMin + 0.1, Undo.Area.XMax - 0.1), $"{undo}");
                    Assert.That(corner.Y, Is.InRange(Undo.Area.YMin + 0.1, Undo.Area.YMax - 0.1), $"{undo}");
                }
            }

            Assert.That((undo.Way(0), undo.Way(1)), Is.EqualTo((undo.Happened, undo.End)));
            bool isOne = undo.First == Moves.Nothing || undo.Then == Moves.Nothing;
            Assert.That(undo.Seconds, Is.EqualTo(isOne ? Moves.SecondsForOne : Moves.SecondsForTwo), "Nobody waits for nothing.");
            if (!isOne)
            {
                Assert.That(undo.Way(0.5), Is.EqualTo(undo.First.Matrix * undo.Happened), "a moment of rest between the two moves");
            }
        }
    }

    [Test]
    public void WhatIsSolvedStaysSolvedAndEverythingElseBeginsAgain()
    {
        Undo state = Undo.Beginning;
        Assert.That(state.Go(), Is.EqualTo(state), "Without a move, nothing happens.");
        foreach (int task in new[] { 2, 0, 3, 1 })
        {
            (Move first, Move then) = s_solutions[task][0];
            state = state.Choose(task);
            Assert.That((state.First, state.Then, state.IsDone), Is.EqualTo((Moves.Nothing, Moves.Nothing, false)));
            state = state.Choose(first, then);
            Assert.That(state.Solved, Does.Not.Contain(task), "not before the plane has made the moves");
            state = state.Go().Go();
            Assert.That((state.IsDone, state.Solved.Count(solved => solved == task)), Is.EqualTo((true, 1)));
            Assert.That(state.Choose(Moves.Mirror, then).IsDone, Is.False);
        }

        Assert.That(state.Solved, Is.EqualTo(new[] { 2, 0, 3, 1 }));
    }

    [Test]
    public void TheSentencesOfTheFirstExperiment()
    {
        AssertSentences(Undo.Beginning.Sentences,
            "The dashed F is at home. Which moves bring the other one there?",
            "Das gestrichelte F ist zu Hause. Welche Bewegungen bringen das andere dorthin?");
        Undo second = Undo.Beginning.Choose(1);
        AssertSentences(second.Choose(Moves.SlantBack, Moves.Narrow).Sentences,
            "First slant back, then narrow. Press “Go”, and watch the F.",
            "Erst gerade ziehen, dann schmaler machen. Drück auf „Los“ und achte auf das F.");
        AssertSentences(second.Choose(Moves.SlantBack, Moves.Narrow).Go().Sentences,
            "First slant back, then narrow: both moves are right, but their order is not.",
            "Erst gerade ziehen, dann schmaler machen: Beide Bewegungen stimmen, aber ihre Reihenfolge nicht.");
        AssertSentences(second.Choose(Moves.Narrow, Moves.SlantBack).Go().Sentences,
            "First narrow, then slant back: the F is home.",
            "Erst schmaler machen, dann gerade ziehen: Das F ist zu Hause.");
        AssertSentences(second.Choose(Moves.TurnBack, Moves.TurnBack).Go().Sentences,
            "First turn back, then turn back again: the F is not home yet.",
            "Erst zurückdrehen, dann noch einmal: Das F ist noch nicht zu Hause.");
        AssertSentences(Undo.Beginning.Choose(Moves.Nothing, Moves.Mirror).Go().Sentences,
            "Mirror: the square lies right, but the F does not.",
            "Spiegeln: Das Quadrat liegt richtig, das F aber nicht.");
        AssertSentences((Undo.Beginning with { Solved = [1, 2, 3] }).Choose(Moves.TurnBack, Moves.Nothing).Go().Sentences,
            "Turn back: the F is home. All four tasks are solved.",
            "Zurückdrehen: Das F ist zu Hause. Alle vier Aufgaben sind gelöst.");

        Assert.That(Enumerable.Range(0, 4).Select(task => Undo.Beginning.Choose(task).Story(Lang.En)), Is.EqualTo(new[]
        {
            "This is what happened: turn.", "This is what happened: first slant, then widen.", "This is what happened: first turn, then slant.", "This is what happened: first mirror, then turn.",
        }));
        Assert.That(Enumerable.Range(0, 4).Select(task => Undo.Beginning.Choose(task).Story(Lang.De)), Is.EqualTo(new[]
        {
            "Das ist passiert: drehen.", "Das ist passiert: erst schräg ziehen, dann breiter machen.", "Das ist passiert: erst drehen, dann schräg ziehen.", "Das ist passiert: erst spiegeln, dann drehen.",
        }));
    }

    // The sentence must be true: the outline of the square says nothing about what is inside.
    [Test]
    public void OnlyTheSquareLiesRight()
    {
        HashSet<Vector2D> home = [.. Moved.Square(Matrix2D.Resting)];
        foreach (Undo undo in EveryWay.Where(undo => !undo.IsEmpty))
        {
            string sentence = Text(undo.Go().Sentences(Lang.En));
            bool isSquareRight = home.SetEquals(Moved.Square(undo.End));
            Assert.That(sentence.Contains("the square lies right"), Is.EqualTo(isSquareRight && !undo.IsHome && !undo.IsOnlyTheOrderWrong), $"{undo}");
            Assert.That(sentence.Contains("F is home"), Is.EqualTo(undo.IsHome));
        }
    }

    // ---- Where did it come from? ----

    private static readonly Vector2D[] s_places = [.. from x in Enumerable.Range(-3, 7) from y in Enumerable.Range(-2, 5) select new Vector2D(x, y)];

    private static readonly (Vector2D A, Vector2D B) s_moved = (new(1.5, 0.5), new(-1, 1)), s_flat = (new(1, 0.5), new(2, 1));

    [Test]
    public void EveryPlaceComesFromItsAddress()
    {
        Assert.That((CameFrom.Slanted, CameFrom.Flat), Is.EqualTo((new Matrix2D(s_moved.A, s_moved.B), new Matrix2D(s_flat.A, s_flat.B))));
        Assert.That((CameFrom.Limits, CameFrom.Snap), Is.EqualTo((new Area(-3, -2, 3, 2), 1.0)), "these are all places that the ring can reach");
        foreach (Vector2D place in s_places)
        {
            CameFrom state = CameFrom.Beginning.Ask(place);
            Vector2D origin = state.Origin!.Value;
            Assert.That((origin.X * s_moved.A + origin.Y * s_moved.B - place).Length, Is.LessThan(1e-12), $"{place}");
            Assert.That((origin.X * 100 % 1, origin.Y * 100 % 1), Is.EqualTo((0.0, 0.0)), "at most two decimals, so that nothing has to be rounded");
            Assert.That(Math.Abs(origin.X) <= 2.5 && Math.Abs(origin.Y) <= 2.25, $"{place} comes from outside the picture");
            Assert.That(state.Examples, Is.Empty);
        }

        Assert.That(s_places, Has.Length.EqualTo(35));
        Assert.That(CameFrom.Beginning.Ask(new(1, 0)).Origin, Is.EqualTo(new Vector2D(0.5, -0.25)));
        Assert.That(CameFrom.Beginning.Ask(new(0, 1)).Origin, Is.EqualTo(new Vector2D(0.5, 0.75)));
    }

    [Test]
    public void OnTheFlatPlaneNoPlaceHasExactlyOneOrigin()
    {
        var onTheLine = new List<Vector2D>();
        foreach (Vector2D place in s_places)
        {
            CameFrom state = CameFrom.Beginning.Ask(place).Choose(isFlat: true);
            Assert.That(state.Origin, Is.Null, $"{place}");
            if (place.X != 2 * place.Y)
            {
                Assert.That(state.Examples, Is.Empty, $"{place}");
                Assert.That(Text(state.Sentences(Lang.En)), Does.StartWith("No place has ended at "));
                continue;
            }

            onTheLine.Add(place);
            Assert.That(state.Examples, Has.Count.EqualTo(2).And.Unique);
            foreach (Vector2D origin in state.Examples.SelectMany(example => new[] { example, example + CameFrom.AlongOrigins, example - 0.3 * CameFrom.AlongOrigins }))
            {
                Assert.That((origin.X * s_flat.A + origin.Y * s_flat.B - place).Length, Is.LessThan(1e-12), $"{place}: {origin} is on the white line, too");
            }

            Assert.That(state.Examples, Has.All.Matches<Vector2D>(origin => Math.Abs(origin.X) < 3 && Math.Abs(origin.Y) < 2.5), "both can be seen");
        }

        Assert.That(onTheLine, Is.EqualTo(new Vector2D[] { new(-2, -1), new(0, 0), new(2, 1) }));
    }

    [Test]
    public void TheWayBackIsFilledByAskingBothPlaces()
    {
        CameFrom state = CameFrom.Beginning;
        Assert.That((state.First, state.Second), Is.EqualTo(((Vector2D?)null, (Vector2D?)null)));
        foreach (Vector2D place in s_places.Where(place => place.Length != 1 || place.X < 0 || place.Y < 0))
        {
            state = state.Ask(place);
        }

        Assert.That((state.First, state.Second), Is.EqualTo(((Vector2D?)null, (Vector2D?)null)), "no other place says it");
        state = state.Ask(new(0, 1));
        Assert.That((state.First, state.Second), Is.EqualTo(((Vector2D?)null, (Vector2D?)new Vector2D(0.5, 0.75))));
        state = state.Ask(new(1, 0)).Ask(new(3, 2));
        Assert.That((state.First, state.Second), Is.EqualTo(((Vector2D?)new Vector2D(0.5, -0.25), (Vector2D?)new Vector2D(0.5, 0.75))), "Found is found.");
        Assert.That((state.Choose(isFlat: true).First, state.Choose(isFlat: true).Second), Is.EqualTo(((Vector2D?)null, (Vector2D?)null)), "There is nothing to find.");
        Assert.That((state.Choose(isFlat: true).Choose(isFlat: false).First, state.Second), Is.EqualTo((state.First, state.Second)));

        CameFrom flat = CameFrom.Beginning.Choose(isFlat: true).Ask(new(1, 0)).Ask(new(0, 1));
        Assert.That((flat.HasFirst, flat.HasSecond), Is.EqualTo((false, false)), "The flat plane has not answered.");
        Assert.That(flat.Choose(isFlat: false).Second, Is.EqualTo(new Vector2D(0.5, 0.75)), "But now the ring asks the other plane.");
    }

    // Seen on a phone, where the names need the most room: there the white dot lay half below the name of a, already at the beginning.
    [Test]
    public void ANameLeavesTheRoomToTheRingAndTheDot()
    {
        Assert.That(Crowded(Matrix2D.Resting.First), Is.SupersetOf(new Vector2D[] { new(2, 1), new(2, 2), new(3, 1), new(3, 2) }).And.Not.Contain(new Vector2D(0, 1)));
        Assert.That(Crowded(Matrix2D.Resting.Second), Is.SupersetOf(new Vector2D[] { new(-2, 2), new(-1, 2) }).And.Not.Contain(new Vector2D(-1, 0)));
        Assert.That(s_places.All(place => CameFrom.Beginning.Ask(place).IsPointCrowded(new(1, 0)) == CameFrom.Beginning.Ask(place).Toggle().IsPointCrowded(new(1, 0))), "The name does not jump on the way.");

        static Vector2D[] Crowded(Vector2D atRest) => [.. s_places.Where(place => CameFrom.Beginning.Ask(place).IsPointCrowded(atRest))];
    }

    [Test]
    public void OnlyAPlaneThatIsNotFlatGoesBack()
    {
        CameFrom back = CameFrom.Beginning.Toggle();
        Assert.That((back.IsBack, back.Toggle().IsBack), Is.EqualTo((true, false)));
        Assert.That(back.Choose(isFlat: true).IsBack, Is.False);
        Assert.That(CameFrom.Beginning.Choose(isFlat: true).Toggle().IsBack, Is.False);
        Assert.That((CameFrom.Beginning.Hint(Lang.En), back.Hint(Lang.En)), Is.EqualTo(("", "Press “Move”, and you can drag the ring again.")));
    }

    [Test]
    public void TheSentencesOfTheSecondExperiment()
    {
        AssertSentences(CameFrom.Beginning.Sentences,
            "The address of (2, 2) in the moved grid is 2 · a + 1 · b. So this place came from (2, 1).",
            "Die Adresse von (2 | 2) im bewegten Gitter ist 2 · a + 1 · b. Dieser Ort kommt also von (2 | 1).");
        AssertSentences(CameFrom.Beginning.Ask(new(1, 0)).Sentences,
            "The address of (1, 0) in the moved grid is 0.5 · a + (−0.25) · b. So this place came from (0.5, −0.25). That is the first column of the way back.",
            "Die Adresse von (1 | 0) im bewegten Gitter ist 0,5 · a + (−0,25) · b. Dieser Ort kommt also von (0,5 | −0,25). Das ist die erste Spalte des Wegs zurück.");
        AssertSentences(CameFrom.Beginning.Ask(new(0, 1)).Sentences,
            "The address of (0, 1) in the moved grid is 0.5 · a + 0.75 · b. So this place came from (0.5, 0.75). That is the second column of the way back.",
            "Die Adresse von (0 | 1) im bewegten Gitter ist 0,5 · a + 0,75 · b. Dieser Ort kommt also von (0,5 | 0,75). Das ist die zweite Spalte des Wegs zurück.");
        AssertSentences(CameFrom.Beginning.Ask(new(0, 0)).Sentences,
            "The address of 0 in the moved grid is 0 · a + 0 · b. So 0 has stayed where it was.",
            "Die Adresse von 0 im bewegten Gitter ist 0 · a + 0 · b. 0 ist also geblieben, wo es war.");
        AssertSentences(CameFrom.Beginning.Toggle().Sentences,
            "The plane is back at rest. The place that was at (2, 2) has gone back to (2, 1).",
            "Die Ebene ist wieder in Ruhe. Der Ort, der bei (2 | 2) war, ist wieder bei (2 | 1).");
        AssertSentences(CameFrom.Beginning.Choose(isFlat: true).Ask(new(2, 1)).Sentences,
            "Endlessly many places have ended at (2, 1): all those on the white line. Two of them are (2, 0) and (0, 1).",
            "Bei (2 | 1) sind unendlich viele Orte gelandet: alle auf der weißen Linie. Zwei davon sind (2 | 0) und (0 | 1).");
        AssertSentences(CameFrom.Beginning.Choose(isFlat: true).Ask(new(0, 0)).Sentences,
            "Endlessly many places have ended at 0: all those on the white line. Two of them are 0 and (−2, 1).",
            "Bei 0 sind unendlich viele Orte gelandet: alle auf der weißen Linie. Zwei davon sind 0 und (−2 | 1).");
        AssertSentences(CameFrom.Beginning.Choose(isFlat: true).Ask(new(1, 2)).Sentences,
            "No place has ended at (1, 2). The whole plane lies on one line now.",
            "Bei (1 | 2) ist kein Ort gelandet. Die ganze Ebene liegt jetzt auf einer Geraden.");
    }

    // ---- Who asks whom? ----

    private static Pixels Done(bool isTurn, bool isAsking)
    {
        Pixels state = Pixels.Beginning.Choose(isTurn, isAsking);
        return state with { Rows = state.AllRows };
    }

    [TestCase(false, 144, 0, 432, 576)]
    [TestCase(true, 136, 8, 16, 144)]
    public void HowManyPixelsAreHitAndHowManyAnswer(bool isTurn, int hit, int twice, int holes, int answers)
    {
        Pixels forwards = Done(isTurn, isAsking: false);
        List<Square> landed = [.. Pixels.Squares(Pixels.OldSize, Pixels.OldSize).Select(forwards.SentTo)];
        IGrouping<Square, Square>[] squares = [.. landed.GroupBy(square => square)];

        Assert.That((landed.Count, squares.Length, squares.Count(square => square.Count() == 2), squares.Max(square => square.Count())), Is.EqualTo((144, hit, twice, isTurn ? 2 : 1)));
        Assert.That(landed, Has.All.Matches<Square>(square => square is { Row: >= 0 and < 24, Column: >= 0 and < 24 }), "The raster is large enough.");
        Assert.That(forwards.Holes, Has.Count.EqualTo(holes));
        Assert.That(Pixels.Squares(24, 24).Count(square => forwards.AskedBy(square) is not null), Is.EqualTo(answers));
        Assert.That(forwards.Holes, Is.EqualTo(Pixels.Squares(24, 24).Except(landed).Where(square => forwards.AskedBy(square) is not null)));
        Assert.That(Done(isTurn, isAsking: true).Holes, Is.Empty);
    }

    // Worked out once more, with 30 digits instead of 16, and without a matrix.
    [Test]
    public void TheTurnSendsEveryPixelToTheRightSquare()
    {
        const decimal Cosine = 0.866025403784438646763723170753m, Sine = 0.5m;
        Pixels turn = Done(isTurn: true, isAsking: false);
        decimal closest = 1;
        foreach (Square old in Pixels.Squares(12, 12))
        {
            (decimal x, decimal y) = (old.Column - 5.5m, 5.5m - old.Row);
            Assert.That(turn.SentTo(old), Is.EqualTo(Landed(x * Cosine - y * Sine, x * Sine + y * Cosine, 12)), $"{old}");
        }

        foreach (Square square in Pixels.Squares(24, 24))
        {
            (decimal x, decimal y) = (square.Column - 11.5m, 11.5m - square.Row);
            Square old = Landed(x * Cosine + y * Sine, y * Cosine - x * Sine, 6);
            Assert.That(turn.AskedBy(square), Is.EqualTo(old is { Row: >= 0 and < 12, Column: >= 0 and < 12 } ? old : (Square?)null), $"{square}");
        }

        Assert.That(closest, Is.EqualTo(0.013m).Within(0.0005m), "Rounding cannot take a pixel into another square.");

        Square Landed(decimal x, decimal y, int half)
        {
            closest = new[] { x, y }.Select(value => Math.Abs(value - Math.Round(value))).Append(closest).Min();
            return new Square(half - 1 - (int)Math.Floor(y), half + (int)Math.Floor(x));
        }
    }

    [Test]
    public void TwiceAsLargeEveryPixelBecomesFour()
    {
        char[,] asked = Done(isTurn: false, isAsking: true).New, sent = Done(isTurn: false, isAsking: false).New;
        foreach (Square square in Pixels.Squares(24, 24))
        {
            Assert.That(asked[square.Row, square.Column], Is.EqualTo(Pixels.Old[square.Row / 2][square.Column / 2]), $"{square}");
            bool isHit = square.Row % 2 == 0 && square.Column % 2 == 1; // above and to the right of its middle
            Assert.That(sent[square.Row, square.Column], Is.EqualTo(isHit ? Pixels.Old[square.Row / 2][square.Column / 2] : default), $"{square}");
        }
    }

    [Test]
    public void ThePictureIsDrawnRowByRow([Values] bool isTurn, [Values] bool isAsking)
    {
        Pixels end = Done(isTurn, isAsking);
        var drawn = new HashSet<Square>();
        Assert.That(end.AllRows, Is.EqualTo(isAsking ? 24 : 12));
        for (int rows = 0; rows <= end.AllRows; rows++)
        {
            Pixels state = end with { Rows = rows };
            char[,] picture = state.New;
            HashSet<Square> now = [.. Pixels.Squares(24, 24).Where(square => picture[square.Row, square.Column] != default)];
            Assert.That(now.IsSupersetOf(drawn), "Nothing disappears again.");
            Assert.That(state.IsDone || state.Holes.Count == 0, "Nobody can tell yet what stays a hole.");
            Assert.That(!isAsking || now.All(square => square.Row < rows));
            drawn = now;
        }

        Assert.That(end.Choose(isTurn, isAsking).Rows, Is.Zero);
    }

    [Test]
    public void TheOldPictureIsAsItIsDescribed()
    {
        Assert.That(Pixels.Old, Has.Count.EqualTo(12).And.All.Length.EqualTo(12));
        Assert.That(string.Concat(Pixels.Old).Distinct(), Is.EquivalentTo(Pixels.Colours.Keys));
        Assert.That(Pixels.Colours.Values, Is.Unique);
        Assert.That(Pixels.Old.Select(row => string.Concat(row.Reverse())), Is.Not.EqualTo(Pixels.Old), "A mirrored one would be noticed.");
        Assert.That(Pixels.Old.Reverse(), Is.Not.EqualTo(Pixels.Old));
    }

    [Test]
    public void EverySquareIsOnePieceOfThePath()
    {
        Square[] squares = [new(0, 0), new(2, 23)];
        Assert.That(Pixels.Path(squares), Is.EqualTo("M0 0h1v1h-1zM23 2h1v1h-1z"), "to the right first, then down");
        Assert.That(Pixels.Path([]), Is.Empty);

        // Every line of the hatching stays in its square.
        foreach (Match line in Regex.Matches(Pixels.Hatching(squares[1..]), @"M(\S+) ([^l]+)l(\S+) ([^M]+)"))
        {
            double[] numbers = [.. line.Groups.Values.Skip(1).Select(group => double.Parse(group.Value, System.Globalization.CultureInfo.InvariantCulture))];
            Assert.That(new[] { numbers[0], numbers[0] + numbers[2] }, Has.All.InRange(23, 24));
            Assert.That(new[] { numbers[1], numbers[1] + numbers[3] }, Has.All.InRange(2, 3));
        }

        Assert.That(Regex.Count(Pixels.Hatching(squares), "M"), Is.EqualTo(6));
    }

    [Test]
    public void TheSentencesOfTheThirdExperiment()
    {
        AssertSentences(Pixels.Beginning.Sentences,
            "The new picture is still empty. Press “Draw”.",
            "Das neue Bild ist noch leer. Drück auf „Zeichnen“.");
        AssertSentences(Done(isTurn: false, isAsking: false).Sentences,
            "144 pixels have been sent, and each has landed in a square of its own. The other 432 of the 576 squares are holes.",
            "144 Pixel wurden losgeschickt, und jedes ist in einem eigenen Kästchen gelandet. Die anderen 432 der 576 Kästchen sind Löcher.");
        AssertSentences(Done(isTurn: false, isAsking: true).Sentences,
            "All 576 new pixels have asked. Each of them has got a colour, and there are no holes.",
            "Alle 576 neuen Pixel haben gefragt. Jedes hat eine Farbe bekommen, und es gibt keine Löcher.");
        AssertSentences(Done(isTurn: true, isAsking: false).Sentences,
            "144 pixels have been sent, but only 136 squares have been hit, 8 of them twice. 16 holes are left inside the picture.",
            "144 Pixel wurden losgeschickt, aber nur 136 Kästchen getroffen, 8 davon doppelt. Im Bild bleiben 16 Löcher.");
        AssertSentences(Done(isTurn: true, isAsking: true).Sentences,
            "All 576 new pixels have asked. 144 have got a colour, and the others come from outside the old picture. There are no holes.",
            "Alle 576 neuen Pixel haben gefragt. 144 haben eine Farbe bekommen, die anderen kommen von außerhalb des alten Bildes. Es gibt keine Löcher.");
        Assert.That((Done(true, false) with { Rows = 1 }).Sentences(Lang.De), Is.EqualTo(Done(true, false).Sentences(Lang.De)), "the sentence of the end, all the time");
    }

    // ---- What the text says besides ----

    // The rule as the text gives it: exchange, change signs, divide by the determinant.
    [TestCase(1.5, 0.5, -1, 1, 2, 0.5, -0.25, 0.5, 0.75, TestName = "the example")]
    [TestCase(3, 1, 2, 1, 1, 1, -1, -2, 3, TestName = "the second question, and exercise 3 of chapter 5")]
    public void TheWayBackWithoutDrawing(double a1, double a2, double b1, double b2, double determinant, double c1, double c2, double d1, double d2)
    {
        Matrix2D matrix = new(new(a1, a2), new(b1, b2)), back = new(new(c1, c2), new(d1, d2));
        Assert.That(a1 * b2 - a2 * b1, Is.EqualTo(determinant));
        Assert.That((b2 / determinant, (0 - a2) / determinant, (0 - b1) / determinant, a1 / determinant), Is.EqualTo((c1, c2, d1, d2)));
        Assert.That(matrix.TryInvert(out Matrix2D inverse));
        Assert.That(inverse, Is.EqualTo(back));
        Assert.That((back * matrix, matrix * back), Is.EqualTo((Matrix2D.Resting, Matrix2D.Resting)), "in both orders");
    }

    [Test]
    public void ThePlaceOfChapter4CanBeCalculated()
    {
        Matrix2D matrix = new(new(1.5, 0.5), new(-0.5, 1)), beforeDividing = new(new(1, -0.5), new(0.5, 1.5));
        Assert.That(matrix, Is.EqualTo(WhereTo.Matrix), "the one from chapter 4");
        Assert.That((matrix.Determinant, beforeDividing * WhereTo.Goal, matrix * new Vector2D(2, 2)), Is.EqualTo((1.75, new Vector2D(3.5, 3.5), new Vector2D(2, 3))));
        Assert.That(3.5 / 1.75, Is.EqualTo(2));
    }

    [Test]
    public void TheMoveOfTheThirdQuestionIsFlat()
    {
        Matrix2D matrix = new(new(1, 2), new(3, 6));
        Assert.That((matrix.Second, matrix.Determinant, matrix.TryInvert(out _)), Is.EqualTo((3 * matrix.First, 0.0, false)));
    }

    private static void AssertSentences(Func<Lang, IReadOnlyList<string>> sentences, string english, string german) =>
        Assert.That((Text(sentences(Lang.En)), Text(sentences(Lang.De))), Is.EqualTo((english, german)));

    /// <summary>Without the characters that keep a calculation or a place on one line.</summary>
    private static string Text(IEnumerable<string> sentences) => string.Join(" ", sentences).Replace('\u00A0', ' ').Replace("\u2060", "");
}
