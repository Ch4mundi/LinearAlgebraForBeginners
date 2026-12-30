using System.Globalization;
using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Chapter 10: what the second and the third experiment allow and say, tried with every position of their sliders. The first one has tests of its own, see
/// <see cref="QuarterTurnsTests"/>. Whether everything is connected to the right buttons is tried by tools/try/space.mjs.
/// </summary>
public class IntoSpaceTests
{
    // ---- Draw it on the window pane ----

    private static readonly Window[] s_windows =
    [
        .. from distance in Enumerable.Range(3, 8) from side in (double[])[-0.5, 0, 0.5] from isDividing in (bool[])[false, true] select new Window(distance, side, isDividing),
    ];

    [Test]
    public void EveryCornerIsWhereTheFractionsSay()
    {
        Assert.That((Window.Nearest, Window.Farthest, Window.FarthestAside), Is.EqualTo((3, 10, 0.5)), "these are all positions of the sliders");
        foreach (Window window in s_windows)
        {
            Vector3D[] corners = [.. window.NearSide.Take(4), .. window.FarSide.Take(4)];
            Assert.That(corners, Is.EquivalentTo(
                from right in (int[])[-1, 1] from up in (int[])[-1, 1] from forward in (int[])[-1, 1] select new Vector3D(window.Side + right, up, window.Distance + forward)));
            foreach (Vector3D corner in corners)
            {
                // With whole numbers only: twice the first number, the second one, and what they are divided by.
                (int twiceX, int y, int divisor) = ((int)(2 * corner.X), (int)corner.Y, window.IsDividing ? (int)corner.Z : 1);
                Vector2D place = Window.At(corner, window.Share);

                Assert.That(place.X, Is.EqualTo(twiceX / (2.0 * divisor)).Within(1e-15), $"{window}, {corner}");
                Assert.That(place.Y, Is.EqualTo(y / (double)divisor).Within(1e-15), $"{window}, {corner}");
                Assert.That(place.X, Is.InRange(Window.Pane.XMin + 0.1, Window.Pane.XMax - 0.1), "it stays on the pane, with room for its dot");
                Assert.That(place.Y, Is.InRange(Window.Pane.YMin + 0.1, Window.Pane.YMax - 0.1), "it stays on the pane, with room for its dot");
            }
        }
    }

    [Test]
    public void TheTwoDotsLieOnOneEdge()
    {
        foreach (Window window in s_windows)
        {
            Assert.That(window.NearCorner, Is.EqualTo(new Vector3D(window.Side + 1, 1, window.Distance - 1)));
            Assert.That(window.FarCorner, Is.EqualTo(new Vector3D(window.Side + 1, 1, window.Distance + 1)));
            Assert.That(window.EdgesBetween, Has.Count.EqualTo(4).And.Contain((window.NearCorner, window.FarCorner)));
            Assert.That(window.EdgesBetween, Has.All.Matches<(Vector3D Near, Vector3D Far)>(edge => edge.Far - edge.Near == new Vector3D(0, 0, 2)));
        }

        Assert.That((Window.At(new(1, 1, 2), 1), Window.At(new(1, 1, 4), 1)), Is.EqualTo((new Vector2D(0.5, 0.5), new Vector2D(0.25, 0.25))), "the example of the text");
    }

    // They never meet in space, and on the pane they all run towards the place straight ahead of the eye.
    [Test]
    public void EdgesThatLeadAwayRunTowardsOnePlace()
    {
        (Vector3D Near, Vector3D Far)[] floor = [.. Window.FloorAway.Chunk(2).Select(line => line[0].Z < line[1].Z ? (line[0], line[1]) : (line[1], line[0]))];
        Assert.That(floor.Select(line => line.Near.X), Is.EqualTo(Enumerable.Range(-8, 17)));
        foreach ((Vector3D near, Vector3D far) in s_windows.SelectMany(window => window.EdgesBetween).Concat(floor))
        {
            Assert.That((near.X, near.Y), Is.EqualTo((far.X, far.Y)), "it leads straight away");
            (Vector2D begin, Vector2D end) = (Window.At(near, 1), Window.At(far, 1));
            Assert.That(begin.X * end.Y - begin.Y * end.X, Is.Zero.Within(1e-15), "0 lies on the same line");
            Assert.That(end.Length, Is.LessThan(begin.Length), "and it runs towards it");
        }
    }

    [Test]
    public void TheFloorIsMadeOfSquareTilesBelowTheCube()
    {
        Assert.That(Window.FloorAway.Concat(Window.FloorAcross), Has.All.Matches<Vector3D>(place => place.Y == -1 && place.Z >= 1), "nothing is divided by a number close to 0");
        Assert.That(Window.FloorAcross.Chunk(2).Select(line => line[0].Z), Is.EqualTo(Enumerable.Range(1, 12)));
        Assert.That(Window.FloorAcross.Chunk(2).All(line => line[0].Z == line[1].Z && Math.Abs(line[0].X - line[1].X) == 16), "each of them is as wide as the floor");
        foreach (IReadOnlyList<Vector3D> path in (IReadOnlyList<Vector3D>[])[Window.FloorAway, Window.FloorAcross])
        {
            // One path for all lines: from the end of each to the beginning of the next one it runs along the edge of the floor.
            Assert.That(path.Zip(path.Skip(1)), Has.All.Matches<(Vector3D From, Vector3D To)>(step => step.From.X == step.To.X || step.From.Z == step.To.Z));
        }

        Assert.That(s_windows.SelectMany(window => window.FarSide).Max(corner => corner.Z), Is.EqualTo(11), "the cube never stands beyond the floor");
    }

    [Test]
    public void WhatIsNearerIsNeverDrawnSmaller([Range(0, 1, 0.125)] double share)
    {
        double Width(IReadOnlyList<Vector3D> side) => Window.At(side[0], share).X - Window.At(side[1], share).X;

        foreach (Window window in s_windows)
        {
            (double near, double far) = (Width(window.NearSide), Width(window.FarSide));
            Assert.That(near, share == 0 ? Is.EqualTo(far) : Is.GreaterThan(far), $"{window}");
            Assert.That(Width((window with { Distance = window.Distance + 1 }).NearSide), share == 0 ? Is.EqualTo(near) : Is.LessThan(near), "farther away, it is smaller");
        }

        Assert.That(Width(new Window(3, 0, true).NearSide) / Width(new Window(3, 0, true).FarSide), Is.EqualTo(1 + 2 * share / (1 + share)).Within(1e-12), "in the end twice as large");
    }

    // On the way from one rule to the other, every picture is what an eye sees that has stepped back from the pane.
    [Test]
    public void EveryPictureOnTheWayIsARealOne([Values(0.1, 0.25, 0.5, 0.8, 1)] double share)
    {
        double back = 1 / share; // so far the eye is away from the pane
        foreach (Vector3D corner in s_windows.SelectMany(window => window.NearSide.Concat(window.FarSide)))
        {
            Vector2D place = Window.At(corner, share);
            double behindThePane = corner.Z - 1;
            Assert.That(place.X, Is.EqualTo(corner.X * back / (back + behindThePane)).Within(1e-12));
            Assert.That(place.Y, Is.EqualTo(corner.Y * back / (back + behindThePane)).Within(1e-12));
        }
    }

    [Test]
    public void TheSentencesSayWhereTheDotsLand()
    {
        Assert.That(Window.Beginning.Sentences(Lang.En), Is.EqualTo(new[]
        {
            "The near corner (1,\u00A01,\u00A02) and the far one, (1,\u00A01,\u00A04), both land at (1,\u00A01).",
            "The slider for the distance changes nothing in the picture: its number is the one that is left out.",
        }));
        Assert.That((Window.Beginning with { IsDividing = true }).Sentences(Lang.En), Is.EqualTo(new[]
        {
            "The near corner with a dot is (1,\u00A01,\u00A02). Divided by 2, it lands at (0.5,\u00A00.5).",
            "The far one is (1,\u00A01,\u00A04). Divided by 4, it lands at (0.25,\u00A00.25).",
        }));
        Assert.That(new Window(6, -0.5, true).Sentences(Lang.De).Select(sentence => sentence.Replace("\u00A0|\u2060\u00A0", " | ")), Is.EqualTo(new[]
        {
            "Die nahe Ecke mit Punkt ist (0,5 | 1 | 5). Durch 5 geteilt landet sie bei (0,1 | 0,2).",
            "Die ferne ist (0,5 | 1 | 7). Durch 7 geteilt landet sie etwa bei (0,07 | 0,14).",
        }));
    }

    [Test]
    public void WhatIsRoundedIsCalledSo([Values] Lang lang)
    {
        foreach (Window window in s_windows.Where(window => window.IsDividing))
        {
            foreach ((string sentence, Vector3D corner) in window.Sentences(lang).Zip([window.NearCorner, window.FarCorner]))
            {
                double[] numbers = NumbersIn(sentence); // three of the corner, what it is divided by, and two of the place
                double[] exact = [corner.X, corner.Y, corner.Z, corner.Z, corner.X / corner.Z, corner.Y / corner.Z];
                Assert.That(numbers, Is.EqualTo(exact).Within(0.005 + 1e-9), sentence);
                bool isExact = numbers.Zip(exact).All(pair => Math.Abs(pair.First - pair.Second) < 1e-9);
                Assert.That(sentence.Contains(lang.Pick("about", "etwa")), Is.EqualTo(!isExact), sentence);
            }
        }
    }

    // ---- Every colour has its place ----

    private static readonly Dictionary<ColourMove, Func<double, double, double, Vector3D>> s_moves = new()
    {
        [ColourMove.Nothing] = (red, green, blue) => new(red, green, blue),
        [ColourMove.RedAndBlueExchanged] = (red, green, blue) => new(blue, green, red),
        [ColourMove.Halved] = (red, green, blue) => new(red / 2, green / 2, blue / 2),
        [ColourMove.Grey] = (red, green, blue) => new((red + green + blue) / 3, (red + green + blue) / 3, (red + green + blue) / 3),
    };

    // Every position of the three sliders: 21 times 21 times 21.
    private static readonly Vector3D[] s_colours =
    [
        .. from red in Enumerable.Range(0, 21) from green in Enumerable.Range(0, 21) from blue in Enumerable.Range(0, 21) select new Vector3D(red / 20.0, green / 20.0, blue / 20.0),
    ];

    [Test]
    public void EveryDotLandsWhereItsNumbersSay([Values] ColourMove move)
    {
        Assert.That(ColourCube.Dots, Has.Count.EqualTo(125).And.Unique);
        Assert.That(ColourCube.Dots, Is.SupersetOf(ColourCube.Corners.Select(corner => corner.Place)));
        foreach (Vector3D colour in ColourCube.Dots.Concat(s_colours).Concat(ColourCube.Picture.Values))
        {
            Vector3D result = new ColourCube(colour, move).Result;
            Assert.That((result - s_moves[move](colour.X, colour.Y, colour.Z)).Length, Is.LessThan(1e-12), $"{colour}");
        }
    }

    [Test]
    public void NoColourLeavesTheCube([Values] ColourMove from, [Values] ColourMove to, [Range(0, 1, 0.125)] double share)
    {
        Matrix3D between = ColourCube.Between(ColourCube.MatrixOf(from), ColourCube.MatrixOf(to), share);
        foreach (Vector3D dot in ColourCube.Dots)
        {
            Vector3D place = between * dot;
            Assert.That((double[])[place.X, place.Y, place.Z], Is.All.InRange(0, 1 + 1e-12), $"{dot}");
            Vector3D straight = ColourCube.MatrixOf(from) * dot + share * (ColourCube.MatrixOf(to) * dot - ColourCube.MatrixOf(from) * dot);
            Assert.That((place - straight).Length, Is.LessThan(1e-12), "it goes straight");
        }
    }

    [Test]
    public void EveryGreyLiesBetweenBlackAndWhite()
    {
        Matrix3D grey = ColourCube.MatrixOf(ColourMove.Grey);
        Vector3D[] places = [.. ColourCube.Dots.Select(dot => grey * dot)];

        Assert.That(places, Has.All.Matches<Vector3D>(place => place.X == place.Y && place.Y == place.Z));
        Assert.That(places.Select(place => Math.Round(12 * place.X)).Distinct().Count(), Is.EqualTo(13), "125 colours have become 13");
        Assert.That(grey.IsFlat && !grey.TryInvert(out _), "nobody can calculate the colours of an old photo from its greys");
        Assert.That(ColourCube.Css(grey * new Vector3D(1, 0.5, 0)), Is.EqualTo("#808080"), "the example of the plan: a half of each");
        Assert.That(ColourCube.Css(grey * new Vector3D(1, 1, 1)), Is.EqualTo("#ffffff"), "white stays white");
    }

    [Test]
    public void TheSmallPictureHasTheColoursOfChapter7()
    {
        string css = File.ReadAllText(Repository.Find("src", "LinearAlgebra.Web.Client", "Demos", "PixelsDemo.razor.css"));

        Assert.That(ColourCube.Picture.Keys, Is.EquivalentTo(Pixels.Colours.Keys));
        foreach ((char letter, Vector3D colour) in ColourCube.Picture)
        {
            Assert.That(Regex.Match(css, $@"\.{Pixels.Colours[letter]} \{{\s*fill: (#\w{{6}});").Groups[1].Value, Is.EqualTo(ColourCube.Css(colour)), Pixels.Colours[letter]);
        }
    }

    // The text says so: once brown and green, and then as good as equal.
    [Test]
    public void TheRoofAndTheTreeBecomeNearlyTheSameGrey()
    {
        double Grey(char letter) => 255 * new ColourCube(ColourCube.Picture[letter], ColourMove.Grey).Result.X;

        Assert.That(Math.Abs(Grey('r') - Grey('t')), Is.LessThan(1.1), "of 255");
        Assert.That(ColourCube.Picture.Keys.Except(['r', 't']), Has.All.Matches<char>(letter => Math.Abs(Grey(letter) - Grey('r')) > 20), "all others can be told apart from them");
    }

    [TestCase(1, 1, 0, "That is yellow.", "Das ist Gelb.")]
    [TestCase(0, 0, 0, "That is black.", "Das ist Schwarz.")]
    [TestCase(1, 1, 1, "That is white.", "Das ist Weiß.")]
    [TestCase(1, 0.85, 0.15, "That is almost yellow.", "Das ist fast Gelb.")]
    [TestCase(1, 0.8, 0.15, null, null)]
    [TestCase(0.5, 0.5, 0.5, "Three equal numbers are a grey.", "Drei gleiche Zahlen sind ein Grau.")]
    [TestCase(1, 0.5, 0, null, null)]
    public void AWordForWhoeverCannotTellTheColoursApart(double red, double green, double blue, string? en, string? de)
    {
        ColourCube cube = ColourCube.Beginning.Mix(red, green, blue);

        Assert.That(cube.Sentences(Lang.En).Skip(1), Is.EqualTo(en is null ? Array.Empty<string>() : [en]));
        Assert.That(cube.Sentences(Lang.De).Skip(1), Is.EqualTo(de is null ? Array.Empty<string>() : [de]));
    }

    [Test]
    public void EveryNumberInTheSentencesIsRight([Values] ColourMove move, [Values] Lang lang)
    {
        foreach (Vector3D colour in s_colours)
        {
            var cube = new ColourCube(colour, move);
            Vector3D result = cube.Result;
            string sentence = cube.Sentences(lang)[0];
            double[] numbers = NumbersIn(sentence);
            double[] exact = move == ColourMove.Nothing ? [colour.X, colour.Y, colour.Z] : [colour.X, colour.Y, colour.Z, result.X, result.Y, result.Z];

            Assert.That(numbers, Is.EqualTo(exact).Within(0.005), sentence);
            Assert.That(sentence.Contains(lang.Pick("about", "ungefähr")), Is.EqualTo(numbers.Zip(exact).Any(pair => Math.Abs(pair.First - pair.Second) > 1e-9)), sentence);
            Assert.That(NumbersIn(cube.Description(lang)).TakeLast(3), Is.EqualTo(numbers.TakeLast(3)), "a screen reader says the same");
        }
    }

    // An input of the browser adds up its steps, so 0.15 arrives as 0.15000000000000002.
    [Test]
    public void ASliderChangesOneNumberOnly()
    {
        for (int step = 0; step <= 20; step++)
        {
            double value = Enumerable.Repeat(0.05, step).Sum();
            Assert.That(ColourCube.Beginning.Mix(red: value).Mixed, Is.EqualTo(new Vector3D(step / 20.0, 0.5, 0)));
            Assert.That(ColourCube.Beginning.Mix(green: value).Mixed, Is.EqualTo(new Vector3D(1, step / 20.0, 0)));
            Assert.That(ColourCube.Beginning.Mix(blue: value).Mixed, Is.EqualTo(new Vector3D(1, 0.5, step / 20.0)));
        }

        Assert.That((ColourCube.Beginning with { Move = ColourMove.Grey }).Mix(red: 0).Move, Is.EqualTo(ColourMove.Grey));
        Assert.That((ColourCube.Css(ColourCube.Beginning.Mixed), ColourCube.Css(new(0, 0, 1)), ColourCube.Css(new(1, 1, 0))), Is.EqualTo(("#ff8000", "#0000ff", "#ffff00")));
    }

    // "−0,5" and "0.25" alike. A comma between two numbers of a place is followed by a space.
    private static double[] NumbersIn(string sentence) =>
        [.. Regex.Matches(sentence, @"−?\d+(?:[.,]\d+)?").Select(match => double.Parse(match.Value.Replace('−', '-').Replace(',', '.'), CultureInfo.InvariantCulture))];
}
