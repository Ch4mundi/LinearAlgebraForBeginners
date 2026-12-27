using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>Loads our JavaScript files from wwwroot/js.</summary>
internal static class JsModules
{
    /// <summary>Loads "js/{name}.js" unless it is loaded already. [JSImport] refers to it by this name.</summary>
    public static Task LoadAsync(NavigationManager navigation, string name)
    {
        if (!OperatingSystem.IsBrowser())
        {
            throw new PlatformNotSupportedException(
                "There is no JavaScript while the server prepares the page. Do this in OnAfterRenderAsync.");
        }

        // A complete address, because a relative one would start at the _framework folder.
        return JSHost.ImportAsync(name, $"{navigation.BaseUri}js/{name}.js");
    }
}
