namespace TTS.ServerManager.Architecture.Tests;

/// <summary>The repository's files. The tests read them, so that they can check every project without a reference.</summary>
internal static class Repository
{
    private static readonly string[] s_codeFolders = ["src", "tests"];

    private static readonly string s_solution = FindSolution();

    public static string Root { get; } = Path.GetDirectoryName(s_solution) ?? "";

    /// <summary>Every project name starts with this: the solution name and a dot.</summary>
    public static string Prefix { get; } = Path.GetFileNameWithoutExtension(s_solution) + ".";

    private static string FindSolution()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (dir.EnumerateFiles("*.slnx").FirstOrDefault() is { } solution)
            {
                return solution.FullName;
            }
        }

        throw new InvalidOperationException("No .slnx file was found above the test folder.");
    }

    /// <summary>Files under src and tests, without build output.</summary>
    public static IEnumerable<string> Files(string pattern) => s_codeFolders.SelectMany(folder => Files(pattern, folder));

    public static IEnumerable<string> Files(string pattern, string folder) =>
        Directory.EnumerateFiles(Path.Combine(Root, folder), pattern, SearchOption.AllDirectories).Where(path => !IsSkipped(path));

    public static IEnumerable<string> ProjectFiles() => Files("*.csproj");

    public static string Relative(string path) => Path.GetRelativePath(Root, path).Replace(Path.DirectorySeparatorChar, '/');

    public static string Read(string relative) => File.ReadAllText(Path.Combine(Root, relative));

    // CodeRules.Tests is not a part of the product, and its samples break the rules on purpose.
    private static bool IsSkipped(string path) =>
        Relative(path).Split('/').Any(part => part is "obj" or "bin" or "CodeRules.Tests");
}
