using System.ComponentModel.DataAnnotations;

namespace LinearAlgebra.Web;

/// <summary>Where the app lives below the domain. Read from the top level of appsettings.json.</summary>
public sealed class SiteOptions
{
    /// <summary>For example "/LinearAlgebra", or empty when the app runs at the root.</summary>
    [RegularExpression("(/[A-Za-z0-9_-]+)*", ErrorMessage = "PathBase must be empty or look like \"/LinearAlgebra\", without a slash at the end.")]
    public string PathBase { get; init; } = "";

    /// <summary>
    /// The value for the base tag. It always ends in a slash: browsers drop everything after the last
    /// slash, so "/LinearAlgebra" without one would send every relative link to the root of the domain.
    /// </summary>
    public string BaseHref => PathBase + "/";
}
