namespace LinearAlgebra.Web.Tests;

/// <summary>Finds files of the repository. The tests run in a folder far below it.</summary>
public static class Repository
{
    /// <summary>The complete path of a file, for example <c>Find("tools", "try", "try.mjs")</c>.</summary>
    public static string Find(params string[] path)
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string file = Path.Combine([folder.FullName, .. path]);
            if (File.Exists(file))
            {
                return file;
            }
        }

        throw new FileNotFoundException($"{string.Join('/', path)} was not found above the folder of the tests.");
    }
}
