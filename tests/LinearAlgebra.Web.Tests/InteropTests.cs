using System.Reflection;
using System.Text.RegularExpressions;
using LinearAlgebra.Web.Client;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Tests;

/// <summary>
/// C# and JavaScript only meet in the browser, and nothing warns when they disagree: a missing argument is "undefined", and two numbers
/// in the wrong order make a wrong picture. So this compares both sides.
/// </summary>
public class InteropTests
{
    // [JSImport("updateLine", "plane")]. Only its text is read, because the attribute itself is made for the browser.
    private static IEnumerable<TestCaseData> Calls =>
        from type in typeof(AppVersion).Assembly.GetTypes()
        from method in type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
        from import in method.CustomAttributes
        where import.AttributeType.Name == "JSImportAttribute"
        let names = import.ConstructorArguments.Select(argument => (string)argument.Value!).ToArray()
        select new TestCaseData(names[1], names[0], method).SetArgDisplayNames(names[1], names[0]);

    [TestCaseSource(nameof(Calls))]
    public void JavaScriptHasTheFunctionWithTheSameParametersInTheSameOrder(string module, string function, MethodInfo method)
    {
        Match match = Regex.Match(File.ReadAllText(InWebRoot("js", module + ".js")), $@"^export function {function}\((.*?)\)", RegexOptions.Multiline);

        Assert.That(match.Success, Is.True, $"{module}.js does not export {function}");
        Assert.That(match.Groups[1].Value.Split(", ", StringSplitOptions.RemoveEmptyEntries), Is.EqualTo(method.GetParameters().Select(parameter => parameter.Name)));
    }

    // Colour.ChalkSoft is --chalk-soft. If first and second were exchanged here, every column in the course would have the wrong colour.
    [Test]
    public void EveryColourHasItsOwnNameInTheStyleSheet([Values] Colour colour)
    {
        Assert.That(colour.CssVariable(), Is.EqualTo("--" + Regex.Replace(colour.ToString(), "(?<=.)(?=[A-Z])", "-").ToLowerInvariant()));
        Assert.That(File.ReadAllText(InWebRoot("app.css")), Does.Match($@"(?m)^    {colour.CssVariable()}: #[0-9a-f]{{6}};"));
    }

    private static string InWebRoot(params string[] path)
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string file = Path.Combine([folder.FullName, "src", "LinearAlgebra.Web", "wwwroot", .. path]);
            if (File.Exists(file))
            {
                return file;
            }
        }

        throw new FileNotFoundException($"{string.Join('/', path)} was not found above the folder of the tests.");
    }
}
