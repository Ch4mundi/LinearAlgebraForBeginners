using LinearAlgebra.Web.Client.Localization;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Localization;

/// <summary>
/// Base class of every page that exists in both languages. The page's address starts with the language:
/// <code>
/// @page "/{LangCode:regex(^(en|de)$)}/arrows"
/// @inherits LocalizedPage
/// </code>
/// </summary>
public abstract class LocalizedPage : ComponentBase
{
    /// <summary>"en" or "de", filled in from the address.</summary>
    [Parameter]
    public string LangCode { get; set; } = "";

    /// <summary>The language of the page. Pass it on to every component that shows text or numbers.</summary>
    protected Lang Lang => LangExtensions.TryParse(LangCode, out Lang lang)
        ? lang
        : throw new InvalidOperationException($"Unknown language \"{LangCode}\". Is the constraint missing in @page?");
}
