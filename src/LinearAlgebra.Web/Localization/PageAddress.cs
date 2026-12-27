using LinearAlgebra.Web.Client.Localization;
using Microsoft.AspNetCore.Diagnostics;

namespace LinearAlgebra.Web.Localization;

/// <summary>
/// The address of the current page, split into the language and the rest.
/// "/LinearAlgebra/de/arrows" becomes <see cref="Lang.De"/> and "arrows".
/// </summary>
/// <param name="Lang">The language of the page.</param>
/// <param name="Rest">What follows the language, without slashes at the ends. Empty for the start page.</param>
public sealed record PageAddress(Lang Lang, string Rest)
{
    /// <summary>The same page in the given language, relative to the base address, for example "en/arrows".</summary>
    public string In(Lang lang) => Rest.Length == 0 ? lang.Code() : $"{lang.Code()}/{Rest}";

    /// <summary>
    /// Reads the address of a request. If it contains no language, the browser's preferred one is used
    /// and <see cref="Rest"/> is empty.
    /// </summary>
    public static PageAddress Of(HttpContext context)
    {
        // Error pages run under their own address ("/not-found"). The visitor's is remembered here.
        string? path = context.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath
            ?? context.Features.Get<IExceptionHandlerPathFeature>()?.Path
            ?? context.Request.Path.Value;

        string[] parts = (path ?? "").Trim('/').Split('/', 2);
        return LangExtensions.TryParse(parts[0], out Lang lang)
            ? new PageAddress(lang, parts.Length == 2 ? parts[1] : "")
            : new PageAddress(PreferredLanguage(context.Request), "");
    }

    /// <summary>
    /// The first of our languages in the browser's list (header Accept-Language), or English if it has none.
    /// </summary>
    public static Lang PreferredLanguage(HttpRequest request)
    {
        var wanted = request.GetTypedHeaders().AcceptLanguage
            .Where(language => language.Quality is null or > 0)
            .OrderByDescending(language => language.Quality ?? 1);

        foreach (var language in wanted)
        {
            // "de-AT" is German too.
            if (LangExtensions.TryParse(language.Value.ToString().Split('-')[0], out Lang lang))
            {
                return lang;
            }
        }

        return Lang.En;
    }
}
