using System.Reflection;

namespace LinearAlgebra.Web.Client;

/// <summary>Which build of the app is running.</summary>
public static class AppVersion
{
    /// <summary>
    /// The version and the start of the git commit it was built from, for example "0.1.0 (5f5ed0b)".
    /// Server and client are built together, so both must give the same answer.
    /// </summary>
    public static string Of(Assembly assembly)
    {
        // The build writes "0.1.0+5f5ed0b...", with all 40 digits of the commit.
        string[] parts = (assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?").Split('+', 2);
        return parts.Length == 2 ? $"{parts[0]} ({parts[1][..Math.Min(7, parts[1].Length)]})" : parts[0];
    }
}
