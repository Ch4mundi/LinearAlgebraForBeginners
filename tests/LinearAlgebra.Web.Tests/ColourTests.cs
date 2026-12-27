using System.Globalization;
using System.Text.RegularExpressions;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Yellow means "first arrow, first column" in all chapters, and red means "second". That only helps those who can tell the colours
/// apart, so this calculates it from app.css, for both schemes, and also for people who confuse red and green, or blue and yellow.
/// </summary>
public class ColourTests
{
    private static readonly string[] Drawing = ["first", "second", "result", "chalk"];

    // How colours look with one kind of receptor missing in the eye: Machado, Oliveira and Fernandes 2009, for linear RGB.
    private static readonly Dictionary<string, double[,]> Eyes = new()
    {
        ["everybody"] = new[,] { { 1.0, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } },
        ["no red"] = new[,] { { 0.152286, 1.052583, -0.204868 }, { 0.114503, 0.786281, 0.099216 }, { -0.003882, -0.048116, 1.051998 } },
        ["no green"] = new[,] { { 0.367322, 0.860646, -0.227968 }, { 0.280085, 0.672501, 0.047413 }, { -0.011820, 0.042940, 0.968881 } },
        ["no blue"] = new[,] { { 1.255528, -0.076749, -0.178779 }, { -0.078411, 0.930809, 0.147602 }, { 0.004733, 0.691367, 0.303900 } },
    };

    private static readonly string[] Schemes = ["light", "dark"];

    // 15 units (OKLab times 100) are a clear difference, also for thin lines. 2 is about the smallest that can be seen at all.
    [Test]
    public void TheFourColoursOfDrawingsCanBeToldApart([ValueSource(nameof(Schemes))] string scheme, [Values("everybody", "no red", "no green", "no blue")] string eyes)
    {
        Dictionary<string, double[]> colours = Read(scheme);
        double[][] seen = [.. Drawing.Select(name => Lab(Multiply(Eyes[eyes], colours[name])))];

        Assert.Multiple(() =>
        {
            for (int i = 0; i < seen.Length; i++)
            {
                for (int j = i + 1; j < seen.Length; j++)
                {
                    double distance = 100 * Math.Sqrt(seen[i].Zip(seen[j], (a, b) => (a - b) * (a - b)).Sum());
                    Assert.That(distance, Is.GreaterThanOrEqualTo(15), $"{Drawing[i]} and {Drawing[j]}");
                }
            }
        });
    }

    [TestCaseSource(nameof(Schemes))]
    public void EverythingThatIsReadHasEnoughContrast(string scheme)
    {
        Dictionary<string, double[]> colours = Read(scheme);

        Assert.Multiple(() =>
        {
            foreach (string name in (string[])[.. Drawing, "chalk-soft"])
            {
                Assert.That(Contrast(colours[name], colours["board"]), Is.GreaterThanOrEqualTo(4.5), $"{name} on the board");
            }

            foreach (string name in (string[])["ink", "ink-soft", "link", "good", "bad"])
            {
                Assert.That(Contrast(colours[name], colours["paper"]), Is.GreaterThanOrEqualTo(4.5), $"{name} on paper");
            }

            Assert.That(Contrast(colours["board-grid-moved"], colours["board"]), Is.GreaterThanOrEqualTo(3), "the lines of the moved grid");
        });
    }

    /// <summary>All colours of app.css as linear RGB. The dark scheme names only what is different in it.</summary>
    private static Dictionary<string, double[]> Read(string scheme)
    {
        string[] blocks = [.. Regex.Matches(File.ReadAllText(StyleSheet()), @"(?s):root \{(.*?)\}").Select(match => match.Groups[1].Value)];
        Assert.That(blocks, Has.Length.EqualTo(2), "first the light scheme, then the dark one");

        var colours = new Dictionary<string, double[]>();
        foreach (Match match in blocks.Take(scheme == "dark" ? 2 : 1).SelectMany(block => Regex.Matches(block, @"--([a-z-]+): #([0-9a-f]{6});")))
        {
            colours[match.Groups[1].Value] = [.. match.Groups[2].Value.Chunk(2).Select(pair => Linear(int.Parse(pair, NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0))];
        }

        return colours;
    }

    private static string StyleSheet()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string file = Path.Combine(folder.FullName, "src", "LinearAlgebra.Web", "wwwroot", "app.css");
            if (File.Exists(file))
            {
                return file;
            }
        }

        throw new FileNotFoundException("app.css was not found above the folder of the tests.");
    }

    private static double Linear(double value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double Contrast(double[] a, double[] b)
    {
        double[] light = [Luminance(a), Luminance(b)];
        return (light.Max() + 0.05) / (light.Min() + 0.05);

        static double Luminance(double[] rgb) => 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2];
    }

    private static double[] Multiply(double[,] matrix, double[] rgb) =>
        [.. Enumerable.Range(0, 3).Select(row => Math.Clamp(matrix[row, 0] * rgb[0] + matrix[row, 1] * rgb[1] + matrix[row, 2] * rgb[2], 0, 1))];

    /// <summary>OKLab: a space in which equal distances look about equally large.</summary>
    private static double[] Lab(double[] rgb)
    {
        double l = Math.Cbrt(0.4122214708 * rgb[0] + 0.5363325363 * rgb[1] + 0.0514459929 * rgb[2]);
        double m = Math.Cbrt(0.2119034982 * rgb[0] + 0.6806995451 * rgb[1] + 0.1073969566 * rgb[2]);
        double s = Math.Cbrt(0.0883024619 * rgb[0] + 0.2817188376 * rgb[1] + 0.6299787005 * rgb[2]);
        return
        [
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s,
        ];
    }
}
