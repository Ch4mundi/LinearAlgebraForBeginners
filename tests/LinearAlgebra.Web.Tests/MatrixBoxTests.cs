using System.Net;
using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Interop;
using LinearAlgebra.Web.Client.Localization;
using LinearAlgebra.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace LinearAlgebra.Web.Tests;

/// <summary>What the boxes accept, what they show and say, and what becomes of the matrix when somebody types.</summary>
public class MatrixBoxTests
{
    private static readonly Matrix2D Example = Matrix2D.FromRows(2, -1, 0.5, 1.5);

    [TestCase("0", 0)]
    [TestCase("2", 2)]
    [TestCase("1.5", 1.5)]
    [TestCase("1,5", 1.5)]
    [TestCase("-1", -1)]
    [TestCase("−1", -1)] // the real minus sign, as it is shown
    [TestCase("–1", -1)] // what an iPhone makes of two hyphens
    [TestCase("- 1", -1)]
    [TestCase("+1", 1)]
    [TestCase(" 1.5 ", 1.5)]
    [TestCase("1,", 1)] // on the way to 1,5
    [TestCase(",5", 0.5)]
    [TestCase("-.5", -0.5)]
    [TestCase("007", 7)]
    [TestCase("0.333", 0.33)] // field and plane have to say the same
    [TestCase("-0", 0)]
    public void ANumberCanBeTypedInBothWays(string text, double expected)
    {
        Assert.That(NumberEntry.Read(text, -10, 10, out double number), Is.EqualTo(Reading.Number));
        Assert.That(number, Is.EqualTo(expected));
        Assert.That(double.IsNegative(number), Is.EqualTo(expected < 0), "never -0");
    }

    [TestCase("", Reading.Unfinished)]
    [TestCase(" ", Reading.Unfinished)]
    [TestCase("-", Reading.Unfinished)]
    [TestCase("−", Reading.Unfinished)]
    [TestCase("-,", Reading.Unfinished)]
    [TestCase("abc", Reading.NotANumber)]
    [TestCase("1.5x", Reading.NotANumber)]
    [TestCase("1,5,2", Reading.NotANumber)]
    [TestCase("1.000,5", Reading.NotANumber)]
    [TestCase("1 5", Reading.NotANumber)]
    [TestCase("--1", Reading.NotANumber)]
    [TestCase("1e3", Reading.NotANumber)]
    [TestCase("NaN", Reading.NotANumber)]
    [TestCase("∞", Reading.NotANumber)]
    [TestCase("1/2", Reading.NotANumber)]
    [TestCase("٣", Reading.NotANumber)] // a digit, too, but not one that is shown here
    [TestCase("10.01", Reading.OutOfRange)]
    [TestCase("-11", Reading.OutOfRange)]
    public void EverythingElseIsRefused(string text, Reading expected) =>
        Assert.That(NumberEntry.Read(text, -10, 10, out _), Is.EqualTo(expected));

    [Test]
    public void WithoutLimitsAnEndlessNumberIsRefused() =>
        Assert.That(NumberEntry.Read(new string('9', 400), double.NegativeInfinity, double.PositiveInfinity, out _), Is.Not.EqualTo(Reading.Number));

    [Test]
    public void NothingIsRewrittenWhileSomebodyIsTyping()
    {
        var entry = new NumberEntry();
        entry.Show("2");
        entry.Enter();
        List<double?> numbers = [];
        foreach (string text in new[] { "", "-", "-1", "-1,", "-1,5" })
        {
            numbers.Add(entry.Type(text, -4, 4));
            entry.Show("another number"); // from an arrow that somebody else drags
            Assert.That(entry.Text, Is.EqualTo(text));
        }

        Assert.That(numbers, Is.EqualTo(new double?[] { null, null, -1, -1, -1.5 }));
        entry.Leave("−1.5");
        Assert.That(entry.Text, Is.EqualTo("−1.5"));
        entry.Show("3");
        Assert.That(entry.Text, Is.EqualTo("3"));
    }

    [Test]
    public void ARefusedTextIsWrongOnlyUntilTheFieldIsLeft()
    {
        var entry = new NumberEntry();
        entry.Enter();
        Assert.That(entry.Type("-", -4, 4), Is.Null);
        Assert.That(entry.IsWrong, Is.False, "whoever begins with a minus sign has done nothing wrong");
        Assert.That(entry.Type("5", -4, 4), Is.Null);
        Assert.That(entry.IsWrong, Is.True);
        entry.Leave("2");
        Assert.That((entry.IsWrong, entry.Text, entry.Refused), Is.EqualTo((false, "2", "5")));
    }

    [Test]
    public async Task ToReadItSaysWhereTheArrowsLead([Values] Lang lang)
    {
        string html = await Show<MatrixBox>(lang, new() { [nameof(MatrixBox.Value)] = Example });

        Assert.That(html, Does.Not.Contain("<input"));
        Assert.That(html, Does.Contain(lang.Pick(
            "aria-label=\"Matrix. first arrow: 2 to the right, 0.5 up. second arrow: 1 to the left, 1.5 up.\"",
            "aria-label=\"Matrix. erster Pfeil: 2 nach rechts, 0,5 nach oben. zweiter Pfeil: 1 nach links, 1,5 nach oben.\"")));
        Assert.That(Regex.Matches(html, "<span class=\"number\"[^>]*>(.*?)</span>").Select(match => match.Groups[1].Value),
            Is.EqualTo(lang.Pick(new[] { "2", "0.5", "−1", "1.5" }, ["2", "0,5", "−1", "1,5"])), "column by column");
    }

    [Test]
    public async Task AMatrixInSpaceHasThreeNumbersInEachOfItsThreeColumns([Values] Lang lang)
    {
        string html = await Show<MatrixBox3D>(lang, new() { [nameof(MatrixBox3D.Label)] = "B", [nameof(MatrixBox3D.Value)] = new Matrix3D(new(1, 2, 3), new(-4, 5, -6), new(0, -8, 9)) });

        Assert.That(html, Does.Contain(lang.Pick(
            "aria-label=\"B. a: 1 to the right, 2 up, 3 away from you. b: 4 to the left, 5 up, 6 towards you. c: 0 to the right, 8 down, 9 away from you.\"",
            "aria-label=\"B. a: 1 nach rechts, 2 nach oben, 3 von dir weg. b: 4 nach links, 5 nach oben, 6 zu dir hin. c: 0 nach rechts, 8 nach unten, 9 von dir weg.\"")));
        Assert.That(Regex.Matches(html, "<span class=\"number\"[^>]*>(.*?)</span>").Select(match => match.Groups[1].Value),
            Is.EqualTo(new[] { "1", "2", "3", "−4", "5", "−6", "0", "−8", "9" }), "column by column");
        Assert.That(Regex.Matches(Regex.Match(html, "<div class=\"rows\".*?</div>", RegexOptions.Singleline).Value, "<span[^>]*>(.*?)</span>").Select(match => match.Groups[1].Value),
            Is.EqualTo(lang.Pick(new[] { "to the right", "up", "away from you" }, ["nach rechts", "nach oben", "von dir weg"])), "beside the rows, from top to bottom");
        Assert.That(html, Does.Contain("--count: 3; --rows: 3"));
        Assert.That(Regex.Matches(html, @"--number: var\((.*?)\)").Select(match => match.Groups[1].Value), Is.EqualTo(new[] { "--first", "--second", "--chalk" }));
    }

    // The only matrix of this kind in the text of chapter 10 is the same with rows and columns exchanged, so nobody would notice it there.
    [Test]
    public async Task AMatrixForSpaceInTheTextStandsInThreeColumns([Values] Lang lang)
    {
        string html = await Show<ThreeColumns>(lang, new()
        {
            [nameof(ThreeColumns.First)] = new Vector3D(1, 2, 3), [nameof(ThreeColumns.Second)] = new Vector3D(-4, 0.5, -6), [nameof(ThreeColumns.Third)] = new Vector3D(7, 8, 9),
        });

        Assert.That(html, Does.Contain(lang.Pick(
            "aria-label=\"Matrix. First column: 1, 2 and 3. Second column: −4, 0.5 and −6. Third column: 7, 8 and 9.\"",
            "aria-label=\"Matrix. Erste Spalte: 1, 2 und 3. Zweite Spalte: −4, 0,5 und −6. Dritte Spalte: 7, 8 und 9.\"")));
        Assert.That(Regex.Matches(html, "<mtr>(.*?)</mtr>").Select(row => string.Join(" ", Regex.Matches(row.Value, "<mtd>(.*?)</mtd>").Select(number => Regex.Replace(number.Value, "<[^>]*>", "")))),
            Is.EqualTo(lang.Pick(new[] { "1 −4 7", "2 0.5 8", "3 −6 9" }, ["1 −4 7", "2 0,5 8", "3 −6 9"])), "row by row");
    }

    [Test]
    public async Task ABoxInThePlaneKeepsNoRoomForAThirdNumber([Values] Lang lang)
    {
        string html = await Show<RowsColumnsDemo>(lang, []);

        Assert.That(Regex.Matches(html, "class=\"columns\""), Has.Count.EqualTo(3));
        Assert.That(html, Does.Not.Contain("--rows"));
    }

    [Test]
    public async Task WithOneNameForAllOfItTheColumnsAreOnlySpoken([Values] Lang lang)
    {
        string html = await Show<MatrixBox>(lang, new() { [nameof(MatrixBox.Value)] = Example, [nameof(MatrixBox.Title)] = "B" });

        Assert.That(html, Does.Contain(lang.Pick(
            "aria-label=\"B. first column: 2 to the right, 0.5 up. second column: 1 to the left, 1.5 up.\"",
            "aria-label=\"B. erste Spalte: 2 nach rechts, 0,5 nach oben. zweite Spalte: 1 nach links, 1,5 nach oben.\"")));
        Assert.That(Regex.Replace(html, "<[^>]*>", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Is.EqualTo(lang.Pick(new[] { "B", "2", "0.5", "−1", "1.5" }, ["B", "2", "0,5", "−1", "1,5"])));
    }

    [Test]
    public async Task ToChangeItHasAFieldForEachNumberColumnByColumn([Values] Lang lang)
    {
        string html = await Show<MatrixBox>(lang, new() { [nameof(MatrixBox.Value)] = Example, [nameof(MatrixBox.ValueChanged)] = EventCallback.Factory.Create<Matrix2D>(this, _ => { }) });

        (string Name, string Value, string Colour)[] fields =
            [.. Regex.Matches(html, "<input[^>]*>").Select(match => (Attribute(match.Value, "aria-label"), Attribute(match.Value, "value"), Attribute(match.Value, "style")))];
        Assert.That(fields, Is.EqualTo(new[]
        {
            (lang.Pick("first arrow, to the right", "erster Pfeil, nach rechts"), "2", "--number: var(--first)"),
            (lang.Pick("first arrow, up", "erster Pfeil, nach oben"), lang.Pick("0.5", "0,5"), "--number: var(--first)"),
            (lang.Pick("second arrow, to the right", "zweiter Pfeil, nach rechts"), "−1", "--number: var(--second)"),
            (lang.Pick("second arrow, up", "zweiter Pfeil, nach oben"), lang.Pick("1.5", "1,5"), "--number: var(--second)"),
        }));
        Assert.That(html, Does.Not.Contain("inputmode"), "the number pad of an iPhone has no minus sign");
    }

    [Test]
    public async Task AColumnHasItsWordAndColour()
    {
        string html = await Show<ColumnBox>(Lang.En, new() { [nameof(ColumnBox.Word)] = "a + b", [nameof(ColumnBox.Colour)] = Colour.Result, [nameof(ColumnBox.Value)] = new Vector2D(3, -1) });

        Assert.That(html, Does.Contain("aria-label=\"a + b: 3 to the right, 1 down.\""));
        Assert.That(html, Does.Contain("--number: var(--result)"));
    }

    [Test]
    public async Task AColumnThatNobodyKnowsYetHasQuestionMarks([Values] Lang lang)
    {
        string html = await Show<Columns>(lang, new()
        {
            [nameof(Columns.Label)] = "B",
            [nameof(Columns.CanChange)] = false,
            [nameof(Columns.All)] = new Columns.Entry[] { new("a", Colour.First, null), new("b", Colour.Second, new Vector2D(0, 0.75)) },
        });

        Assert.That(html, Does.Contain(lang.Pick("aria-label=\"B. a: unknown. b: 0 to the right, 0.75 up.\"", "aria-label=\"B. a: unbekannt. b: 0 nach rechts, 0,75 nach oben.\"")));
        Assert.That(Regex.Matches(html, "<span class=\"number\"[^>]*>(.*?)</span>").Select(match => match.Groups[1].Value), Is.EqualTo(new[] { "?", "?", "0", lang.Pick("0.75", "0,75") }));
    }

    [TestCase("first arrow, to the right", 1.5, -1, 0.5, 1.5)]
    [TestCase("first arrow, up", 2, -1, 1.5, 1.5)]
    [TestCase("second arrow, to the right", 2, 1.5, 0.5, 1.5)]
    [TestCase("second arrow, up", 2, -1, 0.5, 1.25)]
    public async Task TypingChangesExactlyThisNumber(string field, double a, double b, double c, double d)
    {
        await using LiveRenderer page = await LiveRenderer.ShowAsync<Host>([]);
        await Type(page, field, field == "second arrow, up" ? "1,25" : "1,5");

        Assert.That(Host.Matrix, Is.EqualTo(Matrix2D.FromRows(a, b, c, d)));
    }

    [Test]
    public async Task TheBoxFollowsButNotWhereSomebodyIsTyping()
    {
        await using LiveRenderer page = await LiveRenderer.ShowAsync<Host>([]);
        await Type(page, "first arrow, to the right", "-1,");
        Assert.That(await Fields(page), Is.EqualTo(new[] { "-1,", "0.5", "−1", "1.5" }));

        await page.Dispatcher.InvokeAsync(() => Host.Current.Drag(Matrix2D.FromRows(3, 0, 1, 2)));
        Assert.That(await Fields(page), Is.EqualTo(new[] { "-1,", "1", "0", "2" }));

        await page.SendAsync("first arrow, to the right", "onblur", new FocusEventArgs());
        Assert.That(await Fields(page), Is.EqualTo(new[] { "3", "1", "0", "2" }), "now it is written properly");
    }

    [Test]
    public async Task WhatIsRefusedIsSaidInWordsAndChangesNothing()
    {
        await using LiveRenderer page = await LiveRenderer.ShowAsync<Host>([]);
        foreach ((string text, string words) in new[] { ("two", "“two” is not a number, so it is still −1."), ("5", "Only numbers from −4 to 4 fit here, so it is still −1."), ("-", "") })
        {
            await Type(page, "second arrow, to the right", text);
            Assert.That(await Refused(page), Is.EqualTo(words));
            Assert.That(Host.Matrix, Is.EqualTo(Example));
        }

        await Type(page, "second arrow, up", "3.5");
        Assert.That(await Refused(page), Is.EqualTo("Only numbers from −3 to 3 fit here, so it is still 1.5."), "up and down there is less room");
        await page.SendAsync("second arrow, up", "onblur", new FocusEventArgs());
        Assert.That(await Fields(page), Is.EqualTo(new[] { "2", "0.5", "-", "1.5" }));
        Assert.That(await Refused(page), Is.Not.Empty, "whoever looks up only now can still read it");

        await Type(page, "first arrow, up", "1");
        Assert.That(await Refused(page), Is.Empty);
    }

    [Test]
    public async Task AnAnswerCanBeMissingRightOrWrong([Values] Lang lang)
    {
        foreach ((double? value, bool? isRight, string shown, string sign, string invalid) in new (double?, bool?, string, string, string)[]
        {
            (null, null, "", "", ""), (-1.5, true, lang.Pick("−1.5", "−1,5"), "✓", ""), (0, false, "0", "✗", "true"),
        })
        {
            string html = await Show<AnswerField>(lang, new() { [nameof(AnswerField.Label)] = "x", [nameof(AnswerField.Colour)] = Colour.First, [nameof(AnswerField.Value)] = value, [nameof(AnswerField.IsRight)] = isRight });
            Assert.That((Attribute(html, "value"), Attribute(html, "aria-invalid")), Is.EqualTo((shown, invalid)));
            Assert.That(Regex.Match(html, "class=\"sign\"[^>]*>(.*?)<").Groups[1].Value, Is.EqualTo(sign));
        }
    }

    [Test]
    public async Task AnAnswerCanBeTypedChangedAndTakenBack()
    {
        List<double?> numbers = [];
        List<string?> refused = [];
        await using LiveRenderer page = await LiveRenderer.ShowAsync<AnswerField>(new()
        {
            [nameof(AnswerField.Lang)] = Lang.En,
            [nameof(AnswerField.Label)] = "Upper left",
            [nameof(AnswerField.Colour)] = Colour.First,
            [nameof(AnswerField.Value)] = 7.0,
            [nameof(AnswerField.ValueChanged)] = EventCallback.Factory.Create<double?>(this, numbers.Add),
            [nameof(AnswerField.Refused)] = EventCallback.Factory.Create<string?>(this, refused.Add),
        });
        foreach (string text in new[] { "-", "-2", "seventeen thousand", "100", "99", "" })
        {
            await Type(page, "Upper left", text);
        }

        Assert.That(numbers, Is.EqualTo(new double?[] { null, -2, null, null, 99, null }), "What is not a number is no answer.");
        Assert.That(refused, Is.EqualTo(new[] { null, null, "“seventeen th…” is not a number.", "Only numbers from −99 to 99 fit here.", null, null }));
    }

    private static async Task Type(LiveRenderer page, string field, string text)
    {
        await page.SendAsync(field, "onfocus", new FocusEventArgs());
        await page.SendAsync(field, "oninput", new ChangeEventArgs { Value = text });
    }

    private static async Task<string[]> Fields(LiveRenderer page) => [.. Regex.Matches(await page.HtmlAsync(), "<input[^>]*>").Select(match => Attribute(match.Value, "value"))];

    private static async Task<string> Refused(LiveRenderer page) => Regex.Match(await page.HtmlAsync(), "role=\"status\"[^>]*>(.*?)</p>").Groups[1].Value;

    /// <summary>An experiment around the box: what is typed changes the matrix, and an arrow can change it as well.</summary>
    private sealed class Host : ComponentBase
    {
        public static Host Current { get; private set; } = null!;

        public static Matrix2D Matrix => Current._matrix;

        private Matrix2D _matrix = Example;

        protected override void OnInitialized() => Current = this;

        public void Drag(Matrix2D matrix)
        {
            _matrix = matrix;
            StateHasChanged();
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<MatrixBox>(0);
            builder.AddComponentParameter(1, nameof(MatrixBox.Lang), Lang.En);
            builder.AddComponentParameter(2, nameof(MatrixBox.Value), _matrix);
            builder.AddComponentParameter(3, nameof(MatrixBox.ValueChanged), EventCallback.Factory.Create<Matrix2D>(this, matrix => _matrix = matrix));
            builder.AddComponentParameter(4, nameof(MatrixBox.Within), new Area(-4, -3, 4, 3));
            builder.CloseComponent();
        }
    }

    private static string Attribute(string element, string name) => Regex.Match(element, $" {name}=\"(.*?)\"").Groups[1].Value;

    private static async Task<string> Show<T>(Lang lang, Dictionary<string, object?> parameters) where T : IComponent
    {
        parameters["Lang"] = lang;
        await using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
            WebUtility.HtmlDecode((await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters))).ToHtmlString()));
    }
}
