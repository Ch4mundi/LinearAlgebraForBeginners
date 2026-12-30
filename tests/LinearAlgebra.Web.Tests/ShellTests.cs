using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client;
using LinearAlgebra.Web.Client.Demos;
using LinearAlgebra.Web.Client.Localization;
using LinearAlgebra.Web.Content;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// Runs the app as on the server, in the Production environment under /LinearAlgebra, and guards the two things that every page
/// depends on: the base path and the language in the address.
/// </summary>
public class ShellTests
{
    private static readonly string[] StartPages = ["/LinearAlgebra/en", "/LinearAlgebra/de"];

    private static readonly string[] ChapterPages =
    [
        .. Chapters.All.Where(chapter => chapter.IsPublished)
            .SelectMany(chapter => Enum.GetValues<Lang>().Select(lang => $"/LinearAlgebra/{chapter.Href(lang)}")),
    ];

    private static readonly string[] GlossaryPages = ["/LinearAlgebra/en/glossary", "/LinearAlgebra/de/glossary"];

    /// <summary>The pages that somebody may share.</summary>
    private static readonly string[] VisitorPages = [.. StartPages, .. ChapterPages, .. GlossaryPages];

    // Texts that need no translation: "220 px" and formulas such as "2 x + 3 y". They contain single letters, but no other words.
    private static readonly Regex Untranslatable = new(@"^(\b(px|ms)\b|(?<!\p{L})\p{L}(?!\p{L})|\P{L})*$");

    private WebApplicationFactory<Program> _app = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void StartApp()
    {
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseEnvironment("Production"));
        _client = _app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
    }

    [OneTimeTearDown]
    public void StopApp()
    {
        _client.Dispose();
        _app.Dispose();
    }

    [TestCase("de-DE,de;q=0.9,en;q=0.8", "de")]
    [TestCase("de-AT", "de")]
    [TestCase("en-GB,en;q=0.9,de;q=0.8", "en")]
    [TestCase("en;q=0.3,de;q=0.8", "de", TestName = "Redirect: the weight counts, not the order")]
    [TestCase("fr-FR,fr;q=0.9,de;q=0.5", "de", TestName = "Redirect: German before the default")]
    [TestCase("de;q=0,fr", "en", TestName = "Redirect: q=0 means \"not this one\"")]
    [TestCase("fr", "en")]
    [TestCase("*", "en")]
    [TestCase(null, "en")]
    public async Task BareAddressRedirectsToTheBrowsersLanguage(string? acceptLanguage, string expected)
    {
        using HttpResponseMessage response = await Get("/LinearAlgebra/", acceptLanguage);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Found));
        Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo($"/LinearAlgebra/{expected}"));
        Assert.That(response.Headers.Vary, Is.EqualTo(new[] { "Accept-Language" }));
    }

    [Test]
    public async Task AddressWithoutTheLastSlashRedirectsToo()
    {
        using HttpResponseMessage response = await Get("/LinearAlgebra");

        Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo("/LinearAlgebra/en"));
    }

    // "/LinearAlgebra/" with a slash at the end looks right, but then no address on the page would be.
    [TestCase("/LinearAlgebra/")]
    [TestCase("LinearAlgebra")]
    public void AWrongBasePathStopsTheAppAtOnce(string pathBase)
    {
        using WebApplicationFactory<Program> app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseSetting("PathBase", pathBase));

        Assert.That(() => app.CreateClient(), Throws.InstanceOf<OptionsValidationException>().With.Message.Contains("PathBase must be empty or look like"));
    }

    [TestCase("/LinearAlgebra/en", "en", "Two arrows lead, and the whole plane follows")]
    [TestCase("/LinearAlgebra/de", "de", "Zwei Pfeile gehen voran, und die ganze Ebene folgt")]
    [TestCase("/LinearAlgebra/DE", "de", "Zwei Pfeile gehen voran, und die ganze Ebene folgt")]
    public async Task StartPageHasItsLanguage(string address, string lang, string heading)
    {
        // The address decides, whatever the browser prefers.
        using HttpResponseMessage response = await Get(address, lang == "en" ? "de" : "en");
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(html, Does.Contain("<base href=\"/LinearAlgebra/\" />"));
        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { heading }));
    }

    [TestCase("/LinearAlgebra/fr", "de", "de")]
    [TestCase("/LinearAlgebra/fr", null, "en")]
    [TestCase("/LinearAlgebra/de/no-such-chapter", "en", "de")]
    [TestCase("/LinearAlgebra/en/no-such-chapter", "de", "en")]
    public async Task UnknownAddressIsNotFoundInTheRightLanguage(string address, string? acceptLanguage, string lang)
    {
        using HttpResponseMessage response = await Get(address, acceptLanguage);
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(html, Does.Contain(lang == "de" ? "Unter dieser Adresse" : "There is no page at this address"));
        Assert.That(html, Does.Not.Contain("hreflang=\"en\" href=\"http"), "no alternates for a page that does not exist");
    }

    [TestCaseSource(nameof(VisitorPages))]
    [TestCase("/LinearAlgebra/fr")]
    [TestCase("/LinearAlgebra/de/no-such-chapter")]
    public async Task NoLinkLeavesTheBasePath(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string withoutBase = Regex.Replace(html, "<base [^>]*>", "");

        // "/en/arrows" would leave /LinearAlgebra. "//server/..." is a complete address and handled below.
        string[] leaving = Matches(withoutBase, "(?:href|src|srcset|action)\\s*=\\s*[\"']?(/(?!/)[^\"'\\s>]*)");

        Assert.That(Matches(html, "<base [^>]*>"), Has.Length.EqualTo(1));
        Assert.That(Matches(withoutBase, "(?:href|src)=\"([^\"]+)\""), Is.Not.Empty);
        Assert.That(leaving, Is.Empty);
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task NothingIsLoadedFromAnotherServer(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        // Everything a browser loads by itself, which excludes <a> and the alternates for search engines.
        string[] loaded =
        [
            .. Matches(html, "<(?:script|img|iframe|source|audio|video)\\b[^>]*\\ssrc=\"([^\"]+)\""),
            .. Matches(html, "<link\\b(?![^>]*rel=\"alternate\")[^>]*\\shref=\"([^\"]+)\""),
        ];

        Assert.That(loaded, Is.Not.Empty);
        Assert.That(loaded.Where(url => url.Contains("//", StringComparison.Ordinal)), Is.Empty);
    }

    [TestCase("/LinearAlgebra/en", "de")]
    [TestCase("/LinearAlgebra/de", "en")]
    [TestCase("/LinearAlgebra/en/glossary", "de/glossary")]
    [TestCase("/LinearAlgebra/en/no-such-chapter", "de/no-such-chapter")]
    [TestCase("/LinearAlgebra/fr", "de")]
    public async Task LanguageSwitchStaysOnThePage(string address, string target)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        string link = Matches(html, "(<a class=\"language\"[^>]*>)").Single();

        Assert.That(link, Does.Contain($"href=\"{target}\""));
        Assert.That(link, Does.Contain("data-enhance-nav=\"false\""));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task AllOtherLinksLeadToPagesInTheSameLanguage(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string language = address.Split('/')[2];

        // "Reload" in the error message is no way to another page.
        string html = Regex.Replace(await ReadHtml(response), "<a (?:class=\"language\"|[^>]*class=\"reload\")[^>]*>", "");

        string[] links = [.. Matches(html, "<a\\b[^>]*\\shref=\"([^\"]*)\"")
            .Where(link => !link.StartsWith("https://", StringComparison.Ordinal))
            .Select(link => "/LinearAlgebra/" + link.Split('#')[0])
            .Distinct()];

        Assert.That(links, Is.Not.Empty);
        Assert.That(links, Is.SubsetOf(VisitorPages.Where(page => page.Split('/')[2] == language)));
    }

    [TestCaseSource(nameof(StartPages))]
    public async Task SearchEnginesFindBothLanguages(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        Assert.That(html, Does.Contain("<link rel=\"alternate\" hreflang=\"en\" href=\"https://localhost/LinearAlgebra/en\" />"));
        Assert.That(html, Does.Contain("<link rel=\"alternate\" hreflang=\"de\" href=\"https://localhost/LinearAlgebra/de\" />"));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task SearchEnginesMayIndexThePage(string address)
    {
        using HttpResponseMessage response = await Get(address);

        Assert.That(await ReadHtml(response), Does.Not.Contain("noindex"));
    }

    [TestCase("/LinearAlgebra/en/check", "en", "Self-check")]
    [TestCase("/LinearAlgebra/de/check", "de", "Selbsttest")]
    public async Task CheckPageHasItsLanguageAndStaysOutOfSearchEngines(string address, string lang, string heading)
    {
        using HttpResponseMessage response = await Get(address, lang == "en" ? "de" : "en");
        string html = await ReadHtml(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(html, Does.Contain($"<html lang=\"{lang}\">"));
        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { heading }));
        Assert.That(html, Does.Match("<meta name=\"robots\" content=\"noindex\" ?/?>"));
    }

    [Test]
    public async Task CheckPageShowsNoResultBeforeTheBrowserHasRunTheTest()
    {
        using HttpResponseMessage response = await Get("/LinearAlgebra/en/check");
        string html = await ReadHtml(response);

        Assert.That(Matches(html, "data-result=\"([^\"]*)\""), Is.EqualTo(new[] { "running" }));
        Assert.That(Matches(html, "data-check=\"([^\"]*)\""), Is.EqualTo(new[] { "numbers", "plane", "grid", "space", "way-back", "speed", "version" }));
        Assert.That(Matches(html, "data-state=\"([^\"]*)\""), Has.All.EqualTo("waiting"));
        Assert.That(Matches(html, "data-ready=\"([^\"]*)\""), Is.Not.Empty.And.All.EqualTo("false"));
    }

    [TestCaseSource(nameof(VisitorPages))]
    public async Task ASharedLinkHasAPreviewInTheLanguageOfThePage(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        bool isGerman = address.Split('/')[2] == "de";

        Assert.That(Property("title"), Is.EqualTo(Texts(html, "title").Single()));
        Assert.That(Property("description"), Is.EqualTo(Matches(html, "<meta name=\"description\" content=\"([^\"]*)\"").Single()).And.Length.InRange(50, 300));
        Assert.That(Property("locale"), Is.EqualTo(isGerman ? "de_DE" : "en_GB"));
        Assert.That(Property("site_name"), Is.EqualTo(isGerman ? "Lineare Algebra für Einsteiger" : "Linear Algebra for Beginners"));

        string Property(string name) => Matches(html, $"<meta property=\"og:{name}\" content=\"([^\"]*)\"").Single();
    }

    // The other tests take the chapters from the list, so without this one a missing chapter would go unnoticed.
    [Test]
    public void AllThirteenChaptersAreInTheList()
    {
        string[] slugs = [.. Chapters.All.Select(chapter => chapter.Slug)];

        Assert.That(slugs, Is.EqualTo(new[]
        {
            "arrows", "mixing", "shadows",
            "moving", "in-a-row", "area", "way-back", "equations",
            "own-directions", "space", "best-line", "layers",
            "lab",
        }));
        Assert.That(Chapters.All.GroupBy(chapter => chapter.Part).Select(part => (part.Key, part.Count())), Is.EqualTo(new[]
        {
            (Part.Arrows, 3), (Part.Matrices, 5), (Part.Further, 4), (Part.OwnPictures, 1),
        }));
        Assert.That(Chapters.Number("lab"), Is.EqualTo(13));
    }

    [TestCase(Lang.En, "coming soon")]
    [TestCase(Lang.De, "demnächst")]
    public async Task StartPageAndMenuListEveryChapterAndLinkOnlyPublishedOnes(Lang lang, string announcement)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}");
        string html = await ReadHtml(response);
        string menu = Matches(html, "(?s)<header[^>]*>(.*?)</header>").Single();
        string list = Matches(html, "(?s)<section class=\"chapters[^>]*>(.*?)</section>").Single();

        Assert.Multiple(() =>
        {
            foreach (Chapter chapter in Chapters.All)
            {
                Assert.That(list, Does.Contain(chapter.Summary(lang)));
                foreach (string place in new[] { menu, list })
                {
                    Assert.That(place, Does.Contain($">{chapter.Title(lang)}"));
                    Assert.That(place.Contains($"href=\"{chapter.Href(lang)}\"", StringComparison.Ordinal), Is.EqualTo(chapter.IsPublished), chapter.Slug);
                }
            }

            int announced = Chapters.All.Count(chapter => !chapter.IsPublished);
            Assert.That(Regex.Count(menu, announcement), Is.EqualTo(announced));
            Assert.That(Regex.Count(list, announcement), Is.EqualTo(announced));
        });
    }

    [Test]
    public async Task EveryPublishedChapterHasAPageInBothLanguages()
    {
        foreach (string address in ChapterPages)
        {
            using HttpResponseMessage response = await Get(address);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), address);
        }
    }

    // Nothing else notices when the rings of an experiment are mixed up, or when a slider changes the wrong number.
    [Test]
    public void EveryPublishedChapterHasABrowserTest()
    {
        string tests = Path.GetDirectoryName(Repository.Find("tools", "try", "try.mjs"))!;

        Assert.That(Chapters.All.Where(chapter => chapter.IsPublished).Select(chapter => Path.Combine(tests, $"{chapter.Slug}.mjs")), Has.All.Exist);
    }

    // The same order in every chapter: experiments, three questions with closed answers, a closed formula, and a short summary.
    [TestCaseSource(nameof(ChapterPages))]
    public async Task EveryChapterHasExperimentsQuestionsAndAClosedFormula(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        bool isGerman = address.Split('/')[2] == "de";
        Chapter chapter = Chapters.All.Single(chapter => address.EndsWith("/" + chapter.Slug, StringComparison.Ordinal));

        Assert.That(Texts(html, "h1"), Is.EqualTo(new[] { chapter.Title(isGerman ? Lang.De : Lang.En) }));

        string[] demos = Matches(html, "(<fieldset[^>]*data-demo[^>]*>)");
        Assert.That(demos, Is.Not.Empty);
        Assert.That(demos, Has.All.Contain("data-ready=\"false\"").And.All.Contain(" disabled"), "nothing works before WebAssembly has started");
        Assert.That(demos, Has.All.Match($"aria-label=\"Experiment: {(isGerman ? "[A-ZÄÖÜ]" : "[a-z]")}"));
        Assert.That(Matches(html, "(<noscript>)"), Has.Length.GreaterThanOrEqualTo(demos.Length));
        Assert.That(Matches(html, "(<p class=\"reading\" role=\"status\")"), Has.Length.EqualTo(demos.Length), "a screen reader hears the new sentence");

        string main = Matches(html, "(?s)<main[^>]*>(.*)</main>").Single();
        string questions = Matches(main, "(?s)<ol class=\"questions\">(.*?)</ol>").Single();
        Assert.That(Matches(questions, "(<li>)"), Has.Length.EqualTo(3));
        Assert.That(Texts(questions, "summary"), Is.EqualTo(Enumerable.Repeat(isGerman ? "Antwort" : "Answer", 3)));
        Assert.That(main, Does.Not.Match("<details[^>]*\\sopen"));

        string open = Regex.Replace(main, "(?s)<details.*?</details>", "");
        Assert.That(main, Does.Contain("<math display=\"block\""));
        Assert.That(open, Does.Not.Contain("<math display=\"block\""), "formulas are folded up");
        Assert.That(Texts(main, "h2")[^1], Is.EqualTo(isGerman ? "Kurz gesagt" : "In short"));
    }

    // Nothing in this course is a matter of course, and nothing is magic. And visitors read "experiment", never "demo".
    [TestCaseSource(nameof(VisitorPages))]
    public async Task NoTextMakesTheReaderFeelSmall(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string text = Regex.Replace(Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single(), "<[^>]*>", " ");

        Assert.That(text, Does.Not.Match(address.Split('/')[2] == "de"
            ? @"(?i)\b(einfach|natürlich|offensichtlich|selbstverständlich|bekanntlich|trivial|trick\w*|magi\w*|zauber\w*|demos?)\b"
            : @"(?i)\b(simply|obviously|of course|clearly|trivial|easy|tricks?|magic\w*|demos?)\b"));
    }

    [Test]
    public async Task EveryNewWordIsInTheGlossaryAndTheOtherWayRound()
    {
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            var explained = new List<string>();
            foreach (Chapter chapter in Chapters.All.Where(chapter => chapter.IsPublished))
            {
                using HttpResponseMessage response = await Get($"/LinearAlgebra/{chapter.Href(lang)}");
                string html = await ReadHtml(response);
                Assert.That(Regex.Count(html, "<dfn"), Is.EqualTo(Regex.Count(html, "<dfn id=\"[a-z-]+\">")), "every word has a name to link to");
                explained.AddRange(Matches(html, "<dfn id=\"([^\"]+)\"").Select(id => $"{chapter.Slug}#{id}"));
            }

            Assert.That(Glossary.All.Select(entry => $"{entry.Slug}#{entry.Id}"), Is.EquivalentTo(explained));
            Assert.That(Glossary.All.Select(entry => entry.Text(lang).Split(' ').Length), Has.All.InRange(8, 35));
        }
    }

    // "Vector" before the sentence that says what a vector is would leave a beginner behind.
    [Test]
    public async Task NoWordIsUsedBeforeItIsExplained()
    {
        foreach (Lang lang in Enum.GetValues<Lang>())
        {
            foreach (GlossaryEntry entry in Glossary.All)
            {
                using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}/{entry.Slug}");
                string main = Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single();
                string before = Regex.Replace(main[..main.IndexOf($"<dfn id=\"{entry.Id}\">", StringComparison.Ordinal)], "<[^>]*>", " ");

                Assert.That(before, Does.Not.Match($@"(?i)\b{Regex.Escape(entry.Word(lang))}"), $"{entry.Word(lang)} in {entry.Slug}, {lang}");
            }
        }
    }

    [Test]
    public void EveryPageAddressStartsWithTheLanguage()
    {
        string[] errorPages = ["/not-found", "/Error"];
        string[] addresses = typeof(Program).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
            .Select(route => route.Template)
            .Except(errorPages)
            .ToArray();

        Assert.That(addresses, Is.Not.Empty);
        Assert.That(addresses, Has.All.Match("^" + Regex.Escape("/{LangCode:regex(^(en|de)$)}") + "(/|$)"));
    }

    // A description says what the visitor does there, and nobody has to know the technical words before the chapter has explained them.
    [Test]
    public void NoDescriptionUsesAWordThatOnlyTheChapterExplains()
    {
        Assert.That(Chapters.All.Select(chapter => chapter.SummaryEn), Has.None.Match(@"(?i)vector|matri|determinant|invers|eigen|singular|\bSVD|dot product|perspective|least squares|dimension"));
        Assert.That(Chapters.All.Select(chapter => chapter.SummaryDe), Has.None.Match(@"(?i)vektor|matri|determinante|invers|eigen(?!es Foto)|singulär|\bSVD|skalarprodukt|perspektiv|kleinste\w* quadrat|dimension"));
    }

    [Test]
    public void ChapterAddressesAreUniqueAndSimple()
    {
        string[] slugs = Chapters.All.Select(chapter => chapter.Slug).ToArray();

        Assert.That(slugs, Is.Unique);
        Assert.That(slugs, Has.All.Match("^[a-z]+(-[a-z]+)*$"));
    }

    [Test]
    public void PreviousAndNextSkipUnpublishedChapters()
    {
        Chapter[] list = [Example("a", true), Example("b", false), Example("c", true), Example("d", false)];

        Assert.That(Chapters.Neighbour(list, "c", -1)?.Slug, Is.EqualTo("a"));
        Assert.That(Chapters.Neighbour(list, "a", +1)?.Slug, Is.EqualTo("c"));
        Assert.That(Chapters.Neighbour(list, "a", -1), Is.Null);
        Assert.That(Chapters.Neighbour(list, "c", +1), Is.Null);
        Assert.That(() => Chapters.Neighbour(list, "typo", +1), Throws.InvalidOperationException);

        static Chapter Example(string slug, bool isPublished) => new(slug, Part.Arrows, slug, slug, slug, slug, isPublished);
    }

    // An empty glossary would disappoint everybody who follows a link to it.
    [TestCaseSource(nameof(VisitorPages))]
    public async Task TheGlossaryIsLinkedAsSoonAsItHasWords(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);
        string link = $"href=\"{address.Split('/')[2]}/glossary\"";
        bool hasWords = Glossary.All.Count > 0;

        Assert.That(Matches(html, "(?s)<header[^>]*>(.*?)</header>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        Assert.That(Matches(html, "(?s)<footer[^>]*>(.*?)</footer>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        if (StartPages.Contains(address))
        {
            Assert.That(Matches(html, "(?s)<section class=\"chapters[^>]*>(.*?)</section>").Single().Contains(link, StringComparison.Ordinal), Is.EqualTo(hasWords));
        }
    }

    [Test]
    public async Task NoTextIsTheSameInBothLanguages()
    {
        // "Basis" is English and German, and so is "orthogonal", which is no noun and has a small letter in a sentence.
        string[] sameWords = [.. Glossary.All.Where(entry => entry.WordEn == entry.WordDe).SelectMany(entry => new[] { entry.WordEn, entry.WordEn.ToLowerInvariant() })];

        foreach (string page in VisitorPages.Where(address => address.Split('/')[2] == "en"))
        {
            string[] english = await ReadTexts(page);
            string[] german = await ReadTexts(page.Replace("/en", "/de"));

            Assert.That(english, Is.Not.Empty);
            Assert.That(german, Has.Length.EqualTo(english.Length), "every text exists in both languages");
            Assert.That(english.Intersect(german).Except(sameWords).Where(text => !Untranslatable.IsMatch(text)), Is.Empty, page);
            // Also a sentence in the middle of a text that is translated otherwise. One word, like "Experiment:", is no sentence.
            Assert.That(Sentences(english).Intersect(Sentences(german)).Where(text => !Untranslatable.IsMatch(text)), Is.Empty, page);
        }

        static IEnumerable<string> Sentences(string[] texts) => texts
            .SelectMany(text => Regex.Split(text, @"(?<=[.!?:])\s+")).Where(sentence => sentence.Contains(' '));

        async Task<string[]> ReadTexts(string address)
        {
            using HttpResponseMessage response = await Get(address);
            string html = Matches(await ReadHtml(response), "(?s)<main[^>]*>(.*)</main>").Single();
            html = Regex.Replace(html, "(?s)<span lang=\"en\"[^>]*>.*?</span>", ""); // the German glossary also names the English word
            string[] tags = ["h1", "h2", "h3", "p", "li", "dt", "dd", "summary", "label", "legend", "button", "figcaption", "strong", "small", "dfn"];
            return [.. tags.SelectMany(tag => Texts(html, tag)), .. Matches(html, "aria-(?:label|valuetext)=\"([^\"]*)\"")];
        }
    }

    // It is there at once because it needs nothing from WebAssembly, and it has to stay like that.
    [TestCaseSource(nameof(StartPages))]
    [TestCaseSource(nameof(GlossaryPages))]
    public async Task PagesWithoutAnExperimentNeedNoWebAssembly(string address)
    {
        using HttpResponseMessage response = await Get(address);

        Assert.That(await ReadHtml(response), Does.Not.Contain("<!--Blazor:{\"type\":\"webassembly\""));
    }

    // The picture is the promise of the whole course: the columns of the matrix say where the two arrows go. So numbers, drawing and
    // sentence have to agree, whatever matrix is shown.
    [TestCase(Lang.En)]
    [TestCase(Lang.De)]
    public async Task ThePictureOnTheStartPageShowsWhatItsMatrixSays(Lang lang)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}");
        string html = await ReadHtml(response);
        string matrix = Matches(html, "(?s)<div class=\"matrix\"[^>]*>(.*?)</div>").Single();
        Vector2D first = Column("first"), second = Column("second");
        string[] pictures = Matches(html, "(?s)<svg viewBox=.*?</svg>");
        string caption = Texts(html, "figcaption").Single();

        Assert.That(pictures, Has.Length.EqualTo(2));
        Assert.That(first, Is.Not.EqualTo(new Vector2D(1, 0)), "the picture has to show a movement");
        Assert.That((Tip(pictures[0], "first"), Tip(pictures[0], "second")), Is.EqualTo((new Vector2D(1, 0), new Vector2D(0, 1))));
        Assert.That((Tip(pictures[1], "first"), Tip(pictures[1], "second")), Is.EqualTo((first, second)));

        // Every corner of the house and both ends of every line of the grid are where the matrix takes them. Below the moved grid lies
        // the resting one.
        Vector2D[] resting = Places(pictures[0], "house"), moved = Places(pictures[1], "house");
        string[] grids = Matches(pictures[1], "(<path class=\"grid\"[^>]*>)");
        Assert.That(grids, Has.Length.EqualTo(2));
        Assert.That(Places(grids[0], "grid"), Is.EqualTo(Places(pictures[0], "grid")));
        AssertMoved(resting, moved);
        AssertMoved(Places(pictures[0], "grid"), Places(grids[1], "grid"));

        // The houses lie inside the frame, with some room around them.
        double[] frame = [.. Matches(pictures[1], "<svg viewBox=\"([^\"]*)\"").Single().Split(' ').Select(Number)];

        Assert.That(Matches(pictures[0], "<svg viewBox=\"([^\"]*)\""), Is.EqualTo(Matches(pictures[1], "<svg viewBox=\"([^\"]*)\"")), "a step has the same length in both");
        Assert.That(resting.Concat(moved).Select(place => place.X), Has.All.InRange(frame[0] + 0.3, frame[0] + frame[2] - 0.3));
        Assert.That(resting.Concat(moved).Select(place => -place.Y), Has.All.InRange(frame[1] + 0.3, frame[1] + frame[3] - 0.3));

        Assert.That(caption, Does.Contain(Way(first)).And.Contain(Way(second)));
        Assert.That(caption.IndexOf(Way(first), StringComparison.Ordinal), Is.LessThan(caption.IndexOf(Way(second), StringComparison.Ordinal)), "yellow comes first");

        void AssertMoved(Vector2D[] from, Vector2D[] to)
        {
            Assert.That(to, Has.Length.EqualTo(from.Length).And.Length.GreaterThan(8));
            Assert.That(from.Zip(to, (a, b) => (b - new Matrix2D(first, second) * a).Length), Has.All.LessThan(0.01));
        }

        // Both numbers of a column stand below each other, so row by row this is first, second, first, second.
        Vector2D Column(string name)
        {
            Assert.That(Matches(matrix, "<span class=\"([^\"]*)\""), Is.EqualTo(new[] { "first", "second", "first", "second" }));
            double[] numbers = [.. Matches(matrix, $"<span class=\"{name}\"[^>]*>([^<]*)</span>").Select(number => double.Parse(number, lang.Culture()))];
            return new Vector2D(numbers[0], numbers[1]);
        }

        string Way(Vector2D arrow) => lang.Pick(
            $"{Size(arrow.X)} to the {(arrow.X < 0 ? "left" : "right")} and {Size(arrow.Y)} {(arrow.Y < 0 ? "down" : "up")}",
            $"{Size(arrow.X)} nach {(arrow.X < 0 ? "links" : "rechts")} und {Size(arrow.Y)} nach {(arrow.Y < 0 ? "unten" : "oben")}");

        string Size(double value) => lang.Format(Math.Abs(value));

        static Vector2D Tip(string picture, string name) => Places(picture, $"arrow {name}")[1];

        // "M0 0L1.5 -0.5": in an SVG, y goes down.
        static Vector2D[] Places(string picture, string name) =>
            [.. Matches(Matches(picture, $"<path class=\"{name}\"[^>]* d=\"([^\"]*)\"").Single(), "[ML]([^MLZ]+)")
                .Select(place => place.Split(' ')).Select(place => new Vector2D(Number(place[0]), 0 - Number(place[1])))];

        static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }

    // It moves once from rest to its place. The style sheet starts it with the way back, so the two together must change nothing.
    [Test]
    public async Task TheMovementOnTheStartPageBeginsAtRest()
    {
        using HttpResponseMessage response = await Get("/LinearAlgebra/en");
        string html = await ReadHtml(response);
        double[] back = [.. Matches(html, "--rest:matrix\\(([^)]*)\\)").Single().Split(',').Select(number => double.Parse(number, CultureInfo.InvariantCulture))];
        string[] numbers = Matches(html, "<span class=\"(?:first|second)\"[^>]*>([^<]*)</span>");
        double[] matrix = [.. numbers.Select(number => double.Parse(number, Lang.En.Culture()))];

        // The matrix of a style sheet is written column by column, and y goes down.
        var wayBack = new Matrix2D(new Vector2D(back[0], 0 - back[1]), new Vector2D(0 - back[2], back[3]));
        Matrix2D start = wayBack * Matrix2D.FromRows(matrix[0], matrix[1], matrix[2], matrix[3]);

        Assert.That((start.First - Matrix2D.Resting.First).Length, Is.LessThan(0.001));
        Assert.That((start.Second - Matrix2D.Resting.Second).Length, Is.LessThan(0.001));
        Assert.That(back[4..], Is.EqualTo(new double[] { 0, 0 }));
        Assert.That(html, Has.Length.LessThan(40_000), "the lines of the grids are most of the page");
    }

    // Columns or rows: whoever exchanges them gets another move, and nothing else on the page would notice.
    [Test]
    public async Task TheMatricesInTheTextStandInColumns([Values("moving", "in-a-row", "area", "way-back", "equations", "own-directions", "space")] string slug, [Values] Lang lang)
    {
        string html = await ReadHtml(await Get($"/LinearAlgebra/{Chapters.All.Single(chapter => chapter.Slug == slug).Href(lang)}"));

        string[] matrices = [.. Regex.Matches(html, @"<math aria-label=""Matrix\.([^""]*)""(.*?)</math>", RegexOptions.Singleline).Select(match =>
        {
            string[] rows = Matches(match.Groups[2].Value, "<mtr>(.*?)</mtr>");
            string[][] numbers = [.. rows.Select(row => Matches(row, "<mtd>(.*?)</mtd>").Select(number => Regex.Replace(number, "<[^>]*>", "")).ToArray())];
            string shown = string.Join(" | ", numbers[0].Select((_, column) => string.Join(" ", numbers.Select(row => row[column]))));
            string spoken = Regex.Replace(match.Groups[1].Value, @"\p{L}+(?: \p{L}+)*:| (and|und)|[.,](?!\d)", "").Trim();
            Assert.That(Regex.Replace(spoken, @"\s+", " "), Is.EqualTo(shown.Replace(" | ", " ")), "A screen reader says the same.");
            return shown.Replace(',', '.');
        })];

        string[] expected = slug == "area" ? ["3 1 | 1 2"] // the first question
        : slug == "equations" ? ["1 −1 | −1 2"] // from the right side back to the two prices
        : slug == "own-directions" ?
        [
            "1 0.5 | 0.5 1", // again and again
            "1 1 | 1 0", // rabbits: first an adult pair, then a young one
            "3 0 | 0 2", // the first two questions
            "2 1 | 1 2",
            "1.5 0.5 | −0.5 1", // goal 5 of chapter 4, which has no such line
        ]
        : slug == "space" ? ["0 0 1 | 0 1 0 | 1 0 0"] // the third question: red and blue change places
        : slug == "way-back" ?
        [
            "0.5 −0.25 | 0.5 0.75", // read off in the experiment
            "1.5 0.5 | −1 1", // the example of the rule, and what comes out
            "0.5 −0.25 | 0.5 0.75",
            "1.5 0.5 | −0.5 1", // goal 5 of chapter 4, and its way back before the division
            "1 −0.5 | 0.5 1.5",
            "3 1 | 2 1", // the second question with its answer, and the third one
            "1 −1 | −2 3",
            "1 2 | 3 6",
        ]
        : slug == "moving" ?
        [
            "1.5 0.5 | −0.5 1", // goal 5
            "1 0 | 0 1", // at rest
            "1 1 | 0 2", // the three questions, the second one with its answer
            "0 −1 | 1 0",
            "2 1 | 4 2",
            "0 1 | −1 0", // the quarter turn in the formula
        ]
        :
        [
            "0 1 | −1 1", // first slant, then turn
            "1 1 | −1 1", // B, turn and enlarge
            "1 0 | 1 1", // A, the slant
            "−1 0 | 1 1", // the answers to the first two questions
            "0 1 | −1 0",
        ];
        Assert.That(matrices, Is.EqualTo(expected));
    }

    // In space, an arrow has three numbers in the text. What a screen reader says must be the same three, in the same order.
    [Test]
    public async Task TheArrowsInSpaceSayWhatTheyShow([Values("space", "best-line")] string slug, [Values] Lang lang)
    {
        string html = await ReadHtml(await Get($"/LinearAlgebra/{lang.Code()}/{slug}"));

        string[] arrows = [.. Regex.Matches(html, @"<math aria-label=""(?!Matrix)([^""]*)""(.*?)</math>", RegexOptions.Singleline).Select(match =>
        {
            string[] numbers = [.. Matches(match.Groups[2].Value, "<mtd>(.*?)</mtd>").Select(number => Regex.Replace(number, "<[^>]*>", ""))];
            string up = numbers[1].StartsWith('−') ? lang.Pick("down", "nach unten") : lang.Pick("up", "nach oben");
            Assert.That(match.Groups[1].Value, Is.EqualTo(lang.Pick(
                $"{numbers[0]} to the right, {numbers[1].TrimStart('−')} {up}, {numbers[2]} away from you",
                $"{numbers[0]} nach rechts, {numbers[1].TrimStart('−')} {up}, {numbers[2]} von dir weg")));
            return string.Join(" ", numbers).Replace(',', '.');
        })];

        Assert.That(arrows, Is.EqualTo(slug == "best-line" ?
        [
            "0 1 2", "1 1 1", "1.5 2 5.5", // the three measurements in columns
            "0.5 −1 0.5", // the three mistakes of the best line
            "0 1 0", // the goal of the first question
        ]
        : new[]
        {
            "3 2 4", // the way to the lamp
            "1 2 3", "2 0 1", "3 2 4", // adding
            "1 2 3", "2 4 6", // stretching
            "1 2 3", "2 0 1", // the dot product
            "0 0 1", // the middle of the plane, in the formulas
        }));
    }

    // A wrong number in the middle of a sentence would be noticed by nobody but a visitor who calculates.
    [Test]
    public async Task ThePlacesInTheTextOfChapter10AreRight([Values] Lang lang)
    {
        string html = await ReadHtml(await Get($"/LinearAlgebra/{lang.Code()}/space"));
        string text = Regex.Replace(Regex.Replace(html, @"<fieldset class=""experiment.*?<p class=""reading"".*?</fieldset>|<[^>]*>", "", RegexOptions.Singleline), "[\u2060\u00A0 ]", "");
        double[][] places = [.. Regex.Matches(text, lang.Pick(@"\(([\d.]+(?:,[\d.]+)+)\)", @"\(([\d,]+(?:\|[\d,]+)+)\)")).Select(match =>
            match.Groups[1].Value.Split(lang.Pick(',', '|')).Select(number => double.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray())];

        Assert.That(places.Select(place => place.Length), Is.EqualTo(new[] { 3, 3, 3, 3, 2 }), "the solution, a corner, the same corner on the pane, and the first question with its answer");
        foreach (Equation equation in (Equation[])[ThreeUnknowns.First, ThreeUnknowns.Second, ThreeUnknowns.Thirds[0]])
        {
            Assert.That(equation.OfX * places[0][0] + equation.OfY * places[0][1] + equation.OfZ * places[0][2], Is.EqualTo(equation.Right), "the solution of chapter 8");
        }

        Assert.That(text, Does.Contain("x+y+z=6"), "the first equation of chapter 8");
        Assert.That(places[2], Is.EqualTo(places[1].Select(number => number / places[1][2])), "all three numbers divided by the third one");
        Assert.That(places[4], Is.EqualTo(new[] { places[3][0] / places[3][2], places[3][1] / places[3][2] }), "the answer to the first question");
    }

    // Every number of the plant and of the first question, calculated once more.
    [Test]
    public async Task TheNumbersInTheTextOfChapter11AreRight([Values] Lang lang)
    {
        string html = await ReadHtml(await Get($"/LinearAlgebra/{lang.Code()}/best-line"));
        string text = Regex.Replace(Regex.Replace(html, @"<fieldset class=""experiment.*?<p class=""reading"".*?</fieldset>|<[^>]*>", "", RegexOptions.Singleline), "[\u2060\u00A0\\s]", "");
        BestLine best = BestLine.Through([new(0, Foot.Goal.X), new(1, Foot.Goal.Y), new(2, Foot.Goal.Z)])!;
        var foot = new Foot(Math.Round(best.Slope, 9), Math.Round(best.AtZero, 9));
        string Number(double value) => lang.Format(value).Replace('-', '−');
        string Place(params double[] numbers) => $"({string.Join(lang.Pick(",", "|"), numbers.Select(Number))})";
        string Both(double ofM, double ofN, double right) => $"{Number(ofM)}m+{Number(ofN)}n={Number(right)}";
        void Says(string what) => Assert.That(text, Does.Contain(what));

        // The three measurements, and what the first two say about the third one.
        Says($"{Place(0, Foot.Goal.X)},{Place(1, Foot.Goal.Y)}{lang.Pick("and", "und")}{Place(2, Foot.Goal.Z)}");
        Says($"{Place(Foot.Goal.X, Foot.Goal.Y, Foot.Goal.Z)}.");
        foreach ((double weeks, double height) in ((double, double)[])[(Foot.A.X, Foot.Goal.X), (Foot.A.Y, Foot.Goal.Y), (Foot.A.Z, Foot.Goal.Z)])
        {
            Says($"{Number(weeks)}·m+1·n={Number(height)}");
        }

        (double n, double m) = (Foot.Goal.X, Foot.Goal.Y - Foot.Goal.X);
        Says(lang.Pick($"n={Number(n)},andthenthesecondonesaysm={Number(m)}.", $"n={Number(n)}unddannausderzweitenm={Number(m)}."));
        Says(lang.Pick($"thethirdonegives{Number(2 * m + n)}andnot{Number(Foot.Goal.Z)}.", $"ergibtdiedritteaber{Number(2 * m + n)}undnicht{Number(Foot.Goal.Z)}."));
        Vector3D first = new Foot(1, 1).End;
        Says(lang.Pick($"{Number(first.X)},{Number(first.Y)}and{Number(first.Z)},sothislineistheplace{Place(first.X, first.Y, first.Z)}.", $"{Number(first.X)},{Number(first.Y)}und{Number(first.Z)},alsoistdieseGeradederOrt{Place(first.X, first.Y, first.Z)}."));

        // Why squares: a mistake above the line and one below it, and a mistake that is twice as large.
        Says(lang.Pick("Amistakeof1abovethelineandoneof−1belowitwouldaddupto0,", "EinFehlervon1überderGeradenundeinervon−1darunterergäbenzusammen0,"));
        Says(lang.Pick($"Theirsquaresaddupto{1 * 1 + -1 * -1}.", $"IhreQuadrateergebenzusammen{1 * 1 + -1 * -1}."));
        Says(lang.Pick($"amistakeof1adds{1 * 1}tothesum,butamistakeof2adds{2 * 2}.", $"EinFehlervon1machtdieSummeum{1 * 1}größer,einFehlervon2schonum{2 * 2}."));

        // The best line: its mistakes, and the two equations that lead to it.
        Assert.That((foot.M, foot.N, foot.IsFoot), Is.EqualTo((2, 1, true)));
        Says($"{Number(foot.Way.X * foot.Way.X)}+{Number(foot.Way.Y * foot.Way.Y)}+{Number(foot.Way.Z * foot.Way.Z)}={Number(foot.Sum)}");
        (double aa, double ab, double bb, double ac, double bc) = (Foot.A.Dot(Foot.A), Foot.A.Dot(Foot.B), Foot.B.Dot(Foot.B), Foot.A.Dot(Foot.Goal), Foot.B.Dot(Foot.Goal));
        Says($"a·a={Number(aa)}{lang.Pick("and", "und")}a·b={Number(ab)},");
        Says($"b·a={Number(ab)}{lang.Pick("and", "und")}b·b={Number(bb)},");
        Says($"0·{Number(Foot.Goal.X)}+1·{Number(Foot.Goal.Y)}+2·{Number(Foot.Goal.Z)}={Number(ac)}.");
        Says($"{Number(Foot.Goal.X)}+{Number(Foot.Goal.Y)}+{Number(Foot.Goal.Z)}={Number(bc)}.");
        Says(Both(aa, ab, ac));
        Says(Both(ab, bb, bc));
        Says(lang.Pick($"{Number(aa - ab)}m={Number(ac - bc)},som={Number(foot.M)},andthenn={Number(foot.N)}.", $"{Number(aa - ab)}m={Number(ac - bc)},alsoistm={Number(foot.M)}unddamitn={Number(foot.N)}."));
        Says(lang.Pick($"about{Number(foot.M)}cmaweek", $"etwa{Number(foot.M)}cmproWoche"));

        // The first question has the same arrows and another goal.
        var goal = new Vector3D(0, 1, 0);
        Says($"{Place(0, goal.X)},{Place(1, goal.Y)}{lang.Pick("and", "und")}{Place(2, goal.Z)}");
        BestLine level = BestLine.Through([new(0, goal.X), new(1, goal.Y), new(2, goal.Z)])!;
        Assert.That((level.Slope, 3 * level.AtZero), Is.EqualTo((0d, 1d)).Within(1e-9), "level, at a height of ⅓");
        Says($"{Both(aa, ab, Foot.A.Dot(goal))}{lang.Pick("and", "und")}{Both(ab, bb, Foot.B.Dot(goal))}.");
        Says(lang.Pick("m=0andn=⅓.", "m=0undn=⅓."));

        // The matrices of the formulas, row by row: A, its transpose, and the two equations with their right side.
        string formulas = Matches(html, "(?s)<details.*?</details>")[^1];
        string[] matrices = [.. Matches(formulas, "(?s)<mtable[^>]*>(.*?)</mtable>").Select(matrix =>
            string.Join(" | ", Matches(matrix, "(?s)<mtr>(.*?)</mtr>").Select(row => string.Join(" ", Matches(row, "(?s)<mtd>(.*?)</mtd>").Select(number => Regex.Replace(number, "<[^>]*>", ""))))))];
        string unknowns = "m | n";
        Assert.That(matrices, Is.EqualTo(new[]
        {
            $"{Foot.A.X} {Foot.B.X} | {Foot.A.Y} {Foot.B.Y} | {Foot.A.Z} {Foot.B.Z}", $"{Foot.A.X} {Foot.A.Y} {Foot.A.Z} | {Foot.B.X} {Foot.B.Y} {Foot.B.Z}",
            unknowns, "0 | 0", unknowns, $"{aa} {ab} | {ab} {bb}", unknowns, $"{ac} | {bc}",
        }));
    }

    // The price of the rule: the text names a line that is level after the last point has been dragged to 0.
    [Test]
    public void OnePointFarAwayMakesTheLineLevel()
    {
        LineFit fit = LineFit.Beginning.Choose(LineFitMode.Points);

        Assert.That(fit.Picture.Slope, Is.GreaterThan(0));
        Assert.That(fit.DragPoint(LineFit.Measured.Count - 1, 0).Picture.Slope, Is.Zero);
    }

    // The colour cube shows a colour and a picture twice. The browser test looks at the colours, and here it is about the words above them.
    [Test]
    public async Task BeforeStandsAboveTheOldColoursAndAfterAboveTheNewOnes([Values] Lang lang)
    {
        string html = await ReadHtml(await Get($"/LinearAlgebra/{lang.Code()}/space"));

        Assert.That(Regex.Matches(html, @"<figcaption[^>]*>([^<]*)</figcaption>\s*<div class=""mixed (\w+)""[^>]*></div>\s*<svg class=""(\w+)""").Select(match => string.Join(" ", match.Groups.Values.Skip(1).Select(group => group.Value))),
            Is.EqualTo(lang.Pick(new[] { "Before before before", "After after after" }, ["Vorher before before", "Nachher after after"])));
    }

    // The reason for the rule in chapter 3 hangs on this picture: fold it along the dashed line, and everything changes places.
    [TestCase(Lang.En, "0.8")]
    [TestCase(Lang.De, "0,8")]
    public async Task ThePictureInChapter3IsTheSameAfterFolding(Lang lang, string length)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}/shadows");
        string picture = Matches(await ReadHtml(response), "(?s)<svg viewBox=.*?</svg>").Single();
        (Vector2D From, Vector2D To)[] shadows = Lines("shadow"), light = Lines("ray");
        (Vector2D step, Vector2D b, Vector2D middle) = (Lines("arrow step")[0].To, Lines("arrow b")[0].To, Lines("fold")[0].To);

        Assert.Multiple(() =>
        {
            Assert.That(light, Has.Length.EqualTo(2));
            Assert.That(shadows.Select(shadow => shadow.From), Is.All.EqualTo(Vector2D.Zero));
            Assert.That((Folded(step) - b).Length, Is.LessThan(0.1), "the arrows");
            Assert.That((Folded(shadows[0].To) - shadows[1].To).Length, Is.LessThan(0.1), "the shadows");
            Assert.That((light[0].From, light[0].To, light[1].From, light[1].To), Is.EqualTo((b, shadows[0].To, step, shadows[1].To)), "the light goes from each tip to the end of its shadow");
            Assert.That((b - shadows[0].To).Dot(step), Is.EqualTo(0).Within(0.1), "at a right angle");
            Assert.That(Matches(picture, "<text class=\"shadow\"[^>]*>([^<]*)</text>"), Is.EqualTo(new[] { length, length }));
            Assert.That(shadows[0].To.Length, Is.EqualTo(0.8 * step.Length).Within(0.1), "as long as the number says");
        });

        Vector2D Folded(Vector2D place) => 2 * place.ShadowOn(middle)!.Value - place;

        (Vector2D From, Vector2D To)[] Lines(string name) =>
            [.. Matches(Matches(picture, $"<path class=\"{name}\"[^>]* d=\"([^\"]*)\"").First(), "(M[^M]+)")
                .Select(line => Matches(line, "(-?[\\d.]+)").Select(number => double.Parse(number, CultureInfo.InvariantCulture)).ToArray())
                .Select(line => (new Vector2D(line[0], 0 - line[1]), new Vector2D(line[2], 0 - line[3])))];
    }

    // "Taking away without losing anything" hangs on this picture: each time another white line, but always the same crossing.
    // A screen reader hears whole equations, not their parts: these stand below each other in columns.
    [Test]
    public async Task TheRowsOfEquationsInChapter8AreReadAsAWhole([Values] Lang lang)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}/equations");
        string html = (await ReadHtml(response)).Replace('\u00A0', ' ');
        string[] rows = Matches(html, "<div class=\"row[^\"]*\" role=\"img\" aria-label=\"([^\"]*)\"");
        string name = lang.Pick("Equation", "Gleichung");

        Assert.That(rows, Is.EqualTo(new[]
        {
            $"{name} 1: x + y + z = 6", $"{name} 2: 2x + 3y + z = 11", $"{name} 3: x + 2y + 3z = 14", $"{lang.Pick("New equation", "Neue Gleichung")}: 2x + 3y + z = 11",
        }));
    }

    [Test]
    public async Task ThePictureInChapter8TurnsTheLineAroundTheCrossing([Values] Lang lang)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}/equations");
        string html = await ReadHtml(response);
        string picture = Matches(html, "(?s)<div class=\"planes\"(.*?)</figure>").Single();
        string[] planes = Matches(picture, "(?s)<svg viewBox=(.*?</p>)");
        Func<Vector2D, double>[] beside = [place => 2 * place.X + place.Y - 5, place => place.X - 2, place => place.Y - 1]; // 0 on the line

        Assert.That(planes, Has.Length.EqualTo(3));
        for (int i = 0; i < 3; i++)
        {
            (Vector2D From, Vector2D To) turns = Line("turns"), stays = Line("stays");
            Vector2D dot = new(Number(Matches(planes[i], "<circle cx=\"([^\"]*)\"").Single()), -Number(Matches(planes[i], "<circle [^>]*cy=\"([^\"]*)\"").Single()));
            Assert.Multiple(() =>
            {
                Assert.That((beside[i](turns.From), beside[i](turns.To)), Is.EqualTo((0.0, 0.0)).Within(0.01));
                Assert.That((stays.From.X + stays.From.Y, stays.To.X + stays.To.Y), Is.EqualTo((3.0, 3.0)).Within(0.01), "the line of x + y = 3");
                Assert.That(dot, Is.EqualTo(new Vector2D(40, 20)), "at (2, 1), and a step is 20 long");
                Assert.That((turns.To - turns.From).Length, Is.GreaterThan(12), "from edge to edge");
            });

            (Vector2D, Vector2D) Line(string name)
            {
                double[] numbers = [.. Matches(Matches(planes[i], $"<path class=\"{name}\"[^>]* d=\"([^\"]*)\"").Single(), "(-?[\\d.]+)").Select(number => Number(number) / 20)];
                return (new(numbers[0], -numbers[1]), new(numbers[2], -numbers[3]));
            }
        }

        Assert.That(Matches(picture, "<strong[^>]*>([^<]*)<").Select(text => text.Replace('\u00A0', ' ')), Is.EqualTo(new[] { "2x + y = 5", "x = 2", "−y = −1" }));
        // The name and its number stay on one line, also in the narrow column of a phone
        Assert.That(Matches(picture, "<span[^>]*>([^<]*)<"), Is.EqualTo(lang.Pick(
            new[] { "equation\u00A01", "equation\u00A02 taken away once", "equation\u00A02 taken away twice" },
            ["Gleichung\u00A01", "Gleichung\u00A02 einmal abgezogen", "Gleichung\u00A02 zweimal abgezogen"])));

        static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }

    // "Crosswise" hangs on this picture: which two numbers lie in which frame, and what comes out of them.
    [Test]
    public async Task ThePictureInChapter6TiesTheRightNumbersTogether([Values] Lang lang)
    {
        using HttpResponseMessage response = await Get($"/LinearAlgebra/{lang.Code()}/area");
        string picture = Matches(await ReadHtml(response), "(?s)<svg viewBox=.*?</svg>").Single();
        (Vector2D At, string Text)[] numbers = [.. Regex.Matches(picture, "<text class=\"[ab]\" x=\"([^\"]*)\" y=\"([^\"]*)\"[^>]*>([^<]*)<")
            .Select(match => (new Vector2D(Number(match.Groups[1].Value), Number(match.Groups[2].Value) - 4), match.Groups[3].Value.Replace(',', '.')))]; // the letters stand 4 below their middle

        Assert.That(numbers.OrderBy(number => number.At.Y).ThenBy(number => number.At.X).Select(number => number.Text), Is.EqualTo(new[] { "2", "1", "1.5", "2" }), "row by row");
        Assert.That(InFrame("falling"), Is.EqualTo(new[] { "2", "2" }));
        Assert.That(InFrame("rising"), Is.EqualTo(new[] { "1.5", "1" }));
        Assert.That(Matches(picture, "<text class=\"small\"[^>]*>([^<]*)<").Select(text => text.Replace('\u00A0', ' ')), Is.EqualTo(lang.Pick(
            new[] { "2 · 2 = 4", "1.5 · 1 = 1.5", "4 − 1.5 = 2.5" }, ["2 · 2 = 4", "1,5 · 1 = 1,5", "4 − 1,5 = 2,5"])));

        // Both ends of the frame's middle line are close to a number.
        string[] InFrame(string name)
        {
            string frame = Matches(picture, $"(<rect class=\"{name}\"[^>]*>)").Single();
            double[] place = [.. Matches(frame, "transform=\"([^\"]*)\"").Single().Split([' ', '(', ')'], StringSplitOptions.RemoveEmptyEntries).Where(part => !char.IsLetter(part[0])).Select(Number)];
            double half = Number(Matches(frame, " width=\"([^\"]*)\"").Single()) / 2;
            Vector2D way = Vector2D.At(place[2], half);
            return [.. numbers.Where(number => new[] { -1, 1 }.Any(side => (new Vector2D(place[0], place[1]) + side * way - number.At).Length < 15)).OrderBy(number => number.At.X).Select(number => number.Text)];
        }

        static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }

    [TestCase("js/menu.js")]
    [TestCase("js/fold.js")]
    public async Task ScriptsAreServedUnderTheAddressInTheImportMap(string file)
    {
        using HttpResponseMessage page = await Get("/LinearAlgebra/en");
        string html = await ReadHtml(page);

        // "./js/menu.js": "./js/menu.abc123.js". The browser looks here when C# or a script asks for the file.
        string address = Matches(html, $"\"\\./{Regex.Escape(file)}\":\\s*\"\\./([^\"]+)\"").Single();
        using HttpResponseMessage script = await Get($"/LinearAlgebra/{address}");

        Assert.That(address, Is.Not.EqualTo(file), "the name contains the hash, so that an update reaches every browser");
        Assert.That(script.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(script.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/javascript"));
        Assert.That(await script.Content.ReadAsStringAsync(), Does.Not.Match("(?:from|import)\\s*\\(?[\"']https?:"));
    }

    // The menu opens without any script. The script only adds how it closes, so it must neither be missing nor hold up the page.
    [TestCaseSource(nameof(VisitorPages))]
    public async Task EveryPageHasTheMenuAndTheScriptsForMenuAndFolds(string address)
    {
        using HttpResponseMessage response = await Get(address);
        string html = await ReadHtml(response);

        Assert.That(Matches(html, "(?s)<header[^>]*>.*?<details[^>]*>\\s*<summary[^>]*>[^<]+</summary>\\s*(<nav)"), Has.Length.EqualTo(1));
        Assert.That(Matches(html, "<script type=\"module\" src=\"(js/menu\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
        Assert.That(Matches(html, "<script type=\"module\" src=\"(js/fold\\.[^\"]+\\.js)\"></script>"), Has.Length.EqualTo(1));
    }

    [Test]
    public void ServerAndClientHaveTheSameVersion()
    {
        string version = AppVersion.Of(typeof(Program).Assembly);

        Assert.That(version, Does.Match(@"^\d+\.\d+\.\d+( \([0-9a-f]{7}\))?$"));
        Assert.That(AppVersion.Of(typeof(AppVersion).Assembly), Is.EqualTo(version));
    }

    [Test]
    public void NumbersFollowTheLanguageOfThePage()
    {
        Assert.That(Lang.En.Format(1234.5, "N2"), Is.EqualTo("1,234.50"));
        Assert.That(Lang.De.Format(1234.5, "N2"), Is.EqualTo("1.234,50"));
        Assert.That(Lang.En.Format(0.5), Is.EqualTo("0.5"));
        Assert.That(Lang.De.Format(0.5), Is.EqualTo("0,5"));
        Assert.That(Lang.En.Format(-2) + Lang.De.Format(-0.5, "0.0"), Is.EqualTo("\u22122\u22120,5"), "a real minus sign, not a hyphen");
    }

    [TestCase(0, "0", "0")]
    [TestCase(9_999, "9999", "9999")]
    [TestCase(10_000, "10,000", "10.000")]
    [TestCase(268_435_456, "268,435,456", "268.435.456")]
    public void OnlyNumbersWithFiveDigitsHaveASeparator(long value, string english, string german)
    {
        Assert.That(Lang.En.Count(value), Is.EqualTo(english));
        Assert.That(Lang.De.Count(value), Is.EqualTo(german));
    }

    [TestCase(0, "0")]
    [TestCase(0.0714, "0.071")]
    [TestCase(0.0996, "0.10")]
    [TestCase(0.35, "0.35")]
    [TestCase(1, "1.0")]
    [TestCase(1.449, "1.4")]
    [TestCase(9.96, "10")]
    [TestCase(15.4, "15")]
    [TestCase(99.6, "100")]
    [TestCase(1_234, "1200")]
    [TestCase(23_456, "23,000")]
    public void MeasuredNumbersHaveTwoDigits(double value, string expected) =>
        Assert.That(Lang.En.Rough(value), Is.EqualTo(expected));

    [TestCase(0.0714, "0.071 ms", "0,071 ms")]
    [TestCase(994, "990 ms", "990 ms")]
    [TestCase(996, "1.0 seconds", "1,0 Sekunden")]
    [TestCase(100_000, "100 seconds", "100 Sekunden")]
    [TestCase(180_000, "3.0 minutes", "3,0 Minuten")]
    public void TimesHaveTheUnitThatSuitsThem(double milliseconds, string english, string german)
    {
        Assert.That(Lang.En.Duration(milliseconds).Replace('\u00A0', ' '), Is.EqualTo(english));
        Assert.That(Lang.De.Duration(milliseconds).Replace('\u00A0', ' '), Is.EqualTo(german));
    }

    private async Task<HttpResponseMessage> Get(string address, string? acceptLanguage = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (acceptLanguage is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);
        }

        return await _client.SendAsync(request);
    }

    /// <summary>The page with "&amp;#xFC;" and the like turned back into "ü".</summary>
    private static async Task<string> ReadHtml(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    /// <summary>What a visitor reads in every element of this kind, without the tags inside it.</summary>
    private static string[] Texts(string html, string tag) =>
        Matches(html, $"(?s)<{tag}\\b[^>]*>(.*?)</{tag}>")
            .Select(content => Regex.Replace(Regex.Replace(content, "(?s)<!--.*?-->|<[^>]*>", " "), "\\s+", " ").Trim())
            .ToArray();

    /// <summary>The last group of every match.</summary>
    private static string[] Matches(string text, string pattern) =>
        Regex.Matches(text, pattern).Select(match => match.Groups[^1].Value).ToArray();
}
