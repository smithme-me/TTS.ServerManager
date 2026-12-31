namespace CodeRules.Tests;

/// <summary>The files of this repository, without the output of a build and without folders such as .git and .temp.</summary>
internal static class RepositoryFiles
{
    private const string Marker = "build/CodeRules.props";

    private static readonly HashSet<string> s_skipped =
        new(["bin", "obj", "node_modules", "packages", "dist", "artifacts", "TestResults"], StringComparer.OrdinalIgnoreCase);

    private static readonly string s_root = FindRoot();

    public static string Read(string path) => File.ReadAllText(Path.Combine(s_root, path));

    public static bool Exists(string path) => Path.Exists(Path.Combine(s_root, path));

    /// <summary>The lines of a list in build/rules/, without its comments.</summary>
    public static IEnumerable<string> ReadList(string path) =>
        Read(path).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(line => !line.StartsWith('#'));

    /// <summary>Each file as its path from the root, with forward slashes, and its text.</summary>
    public static IEnumerable<(string Path, string Text)> Find(params string[] endings)
    {
        return FilesIn(s_root)
            .Select(file => Path.GetRelativePath(s_root, file).Replace('\\', '/'))
            .Where(path => endings.Any(ending => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase)))
            .Select(path => (path, Read(path)));
    }

    private static IEnumerable<string> FilesIn(string folder)
    {
        return Directory.EnumerateDirectories(folder)
            .Where(child => !Path.GetFileName(child).StartsWith('.') && !s_skipped.Contains(Path.GetFileName(child)))
            .SelectMany(FilesIn)
            .Concat(Directory.EnumerateFiles(folder));
    }

    private static string FindRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Marker)))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The tests run outside the repository.");
    }
}
