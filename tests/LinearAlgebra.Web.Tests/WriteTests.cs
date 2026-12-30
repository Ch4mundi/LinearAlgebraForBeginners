using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Numbers, places and calculations as they stand in the text. "_" stands for a space that keeps a line together. After "|", that needs
/// an invisible character as well, or "(2 |" would stand at the end of a line and "3)" on the next one.
/// </summary>
public class WriteTests
{
    [TestCase(0, "0", "0")]
    [TestCase(1, "1", "1")]
    [TestCase(-1, "−1", "−1")]
    [TestCase(0.5, "0.5", "0,5")]
    [TestCase(-0.004, "0", "0")]
    [TestCase(-0.0, "0", "0")]
    [TestCase(-0.005, "−0.01", "−0,01")]
    [TestCase(0.575, "0.58", "0,58")] // as a double, it is a little less
    [TestCase(-1.005, "−1.01", "−1,01")]
    [TestCase(12.274999999999999, "12.28", "12,28")] // a sum of doubles that should be 12.275
    [TestCase(0.5749, "0.57", "0,57")]
    [TestCase(1.0 / 3, "0.33", "0,33")]
    [TestCase(2.999, "3", "3")]
    [TestCase(1000, "1000", "1000")]
    [TestCase(-12345.5, "−12,345.5", "−12.345,5")]
    public void ANumberHasARealMinusSignAndAtMostTwoDecimals(double value, string english, string german)
    {
        Assert.That(Write.Number(Lang.En, value), Is.EqualTo(english));
        Assert.That(Write.Number(Lang.De, value), Is.EqualTo(german));
    }

    [TestCase(-0.0, "0.00")]
    [TestCase(-0.004, "0.00")]
    [TestCase(-0.05, "−0.05")]
    [TestCase(1.5, "1.50")]
    public async Task ASliderKeepsItsDecimalsButHasNoMinusZero(double value, string text)
    {
        await using LiveRenderer page = await LiveRenderer.ShowAsync<Slider>(new()
        {
            ["Lang"] = Lang.En, ["Label"] = "a", ["Min"] = -2.0, ["Max"] = 2.0, ["Step"] = 0.05, ["Format"] = "0.00", ["Value"] = value,
        });
        string html = await page.HtmlAsync();
        Assert.That(Regex.Match(html, "<span[^>]*>(.*?)</span>").Groups[1].Value, Is.EqualTo(text));
        Assert.That(html, Does.Contain($"aria-valuetext=\"{text}\""));
    }

    [TestCase(2, 3, "(2,_3)", "(2_|_3)")]
    [TestCase(2.5, -1, "(2.5,_−1)", "(2,5_|_−1)")]
    [TestCase(-0.001, 0, "(0,_0)", "(0_|_0)")]
    public void APlaceHasABarInGerman(double x, double y, string english, string german)
    {
        Assert.That(Write.Place(Lang.En, new Vector2D(x, y)), Is.EqualTo(Keep(english)));
        Assert.That(Write.Place(Lang.De, new Vector2D(x, y)), Is.EqualTo(Keep(german)));
    }

    [TestCase(0, 0, "0")]
    [TestCase(-0.001, 0, "0")]
    [TestCase(0, 2, "(0,_2)")]
    public void WhereTheAxesCrossThePlaceIsCalled0(double x, double y, string english) =>
        Assert.That(Write.PlaceOrZero(Lang.En, new Vector2D(x, y)), Is.EqualTo(Keep(english)));

    [TestCase(3, -2, "3 to the right and 2 down", "3 nach rechts und 2 nach unten")]
    [TestCase(-0.5, 0, "0.5 to the left", "0,5 nach links")]
    [TestCase(0, 1, "1 up", "1 nach oben")]
    [TestCase(0, 0, "", "")]
    public void InASentenceAWayLeavesOutWhatIsNotGone(double x, double y, string english, string german)
    {
        Assert.That(Write.Steps(Lang.En, new Vector2D(x, y)), Is.EqualTo(english));
        Assert.That(Write.Steps(Lang.De, new Vector2D(x, y)), Is.EqualTo(german));
    }

    [TestCase(2, 1, "2 to the right, 1 up", "2 nach rechts, 1 nach oben")]
    [TestCase(-0.5, -1.25, "0.5 to the left, 1.25 down", "0,5 nach links, 1,25 nach unten")]
    public void AWayIsSaidInWords(double x, double y, string english, string german)
    {
        Assert.That(Write.Way(Lang.En, new Vector2D(x, y)), Is.EqualTo(english));
        Assert.That(Write.Way(Lang.De, new Vector2D(x, y)), Is.EqualTo(german));
    }

    [Test]
    public void ASumHasBracketsWhereTwoSignsWouldMeet()
    {
        Assert.That(Write.Sum(Lang.En, 2, 1), Is.EqualTo(Keep("2_+ 1 =_3")));
        Assert.That(Write.Sum(Lang.En, 2, -1), Is.EqualTo(Keep("2_+ (−1) =_1")));
        Assert.That(Write.Sum(Lang.De, -2, -1.5, 0), Is.EqualTo(Keep("−2_+ (−1,5)_+ 0 =_−3,5")));
    }

    [Test]
    public void ADeterminantIsWrittenCrosswise()
    {
        Assert.That(Write.Determinant(Lang.En, Matrix2D.FromRows(2, -1, 1, 1)), Is.EqualTo(Keep("2_·_1_− 1_·_(−1) =_3")));
        Assert.That(Write.Determinant(Lang.De, Matrix2D.FromRows(-0.5, 3, -2, 1.5)), Is.EqualTo(Keep("−0,5_·_1,5_− (−2)_·_3 =_5,25")));
        Assert.That(Write.Determinant(Lang.En, Matrix2D.FromRows(-2, -1.6, -1.5, -1.2)), Is.EqualTo(Keep("−2_·_(−1.2)_− (−1.5)_·_(−1.6) =_0")), "never -0");
        Assert.That(Write.Determinant(Lang.En, Matrix2D.FromRows(1.0 / 3, 0, 0, 1.0 / 3)), Is.EqualTo(Keep("0.33_·_0.33_− 0_·_0 ≈_0.11")));
    }

    [Test]
    public void ProductsHaveBracketsWhereASignFollowsAnotherOne()
    {
        Assert.That(Write.Products(Lang.En, (2, 3), (1, 4)), Is.EqualTo(Keep("2_·_3_+ 1_·_4 =_10")));
        Assert.That(Write.Products(Lang.De, (-2, 3), (-1, -0.5)), Is.EqualTo(Keep("−2_·_3_+ (−1)_·_(−0,5) =_−5,5")));
    }

    // 0.33 · 0.33 is 0.1089. Whoever checks 0.33 · 3 = 1 on paper would find a mistake, if it said "=".
    [Test]
    public void AResultThatWasRoundedDoesNotClaimToBeEqual()
    {
        Assert.That(Write.Products(Lang.En, (0.33, 0.33)), Is.EqualTo(Keep("0.33_·_0.33 ≈_0.11")));
        Assert.That(Write.Products(Lang.En, (1.0 / 3, 3)), Is.EqualTo(Keep("0.33_·_3 ≈_1")));
        Assert.That(Write.Sum(Lang.En, 0.1, 0.2), Is.EqualTo(Keep("0.1_+ 0.2 =_0.3")));
    }

    [TestCase(1, -2, "1_·_a_+ (−2)_·_b", "1_·_a_+ (−2)_·_b")]
    [TestCase(-1.25, 0, "−1.25_·_a_+ 0_·_b", "−1,25_·_a_+ 0_·_b")]
    [TestCase(1.0 / 3, 1, "≈_0.33_·_a_+ 1_·_b", "≈_0,33_·_a_+ 1_·_b")]
    [TestCase(1, 0.999, "≈_1_·_a_+ 1_·_b", "≈_1_·_a_+ 1_·_b")]
    [TestCase(1.4999999999999998, -1e-16, "1.5_·_a_+ 0_·_b", "1,5_·_a_+ 0_·_b")] // what doubles make of 1.5 and 0
    public void AMixSaysIfItsNumbersHaveBeenRounded(double ofA, double ofB, string english, string german)
    {
        Assert.That(Write.Mix(Lang.En, ofA, ofB), Is.EqualTo(Keep(english)));
        Assert.That(Write.Mix(Lang.De, ofA, ofB), Is.EqualTo(Keep(german)));
    }

    [TestCase(2, "2", "2")]
    [TestCase(-0.5, "−0.5", "−0,5")]
    [TestCase(2.8284271247461903, "≈_2.83", "≈_2,83")]
    [TestCase(3.5980762113533160, "≈_3.6", "≈_3,6")]
    [TestCase(1.0000000000000002, "1", "1")] // what doubles make of half of 2
    [TestCase(0, "0", "0")]
    public void ANumberSaysIfItHasBeenRounded(double value, string english, string german)
    {
        Assert.That(Write.Rounded(Lang.En, value), Is.EqualTo(Keep(english)));
        Assert.That(Write.Rounded(Lang.De, value), Is.EqualTo(Keep(german)));
    }

    private static string Keep(string text) => text.Replace("|", "|\u2060").Replace('_', '\u00A0');
}
