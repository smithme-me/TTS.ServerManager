using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CodeRules.Tests;

public sealed partial class ProjectTests
{
    private const string ApprovedList = "build/rules/approved-references.txt";

    private static readonly string[] s_references = ["PackageReference", "ProjectReference", "FrameworkReference", "Reference"];

    [Fact]
    public void Each_package_and_project_reference_is_approved()
    {
        IEnumerable<string> inProjects = RepositoryFiles.Find(".csproj", ".props", ".targets").SelectMany(file => References(file.Path, file.Text));

        IEnumerable<string> inScripts = RepositoryFiles.Find(".cs")
            .SelectMany(file => ScriptReference().Matches(file.Text).Select(match => $"{file.Path} {Name(match.Groups[1].Value)}"));

        HashSet<string> used = [.. inProjects, .. inScripts];
        HashSet<string> approved = [.. RepositoryFiles.ReadList(ApprovedList)];

        Problems.AssertNone(
            used.Except(approved).Select(line => $"{line}: error not in {ApprovedList}: ask the maintainer")
                .Concat(approved.Except(used).Select(line => $"{line}: error not used any more: remove it from {ApprovedList}")));
    }

    [Fact]
    public void Each_project_has_its_test_project_which_sees_its_internal_types()
    {
        List<(string Path, string Text)> projects = [.. RepositoryFiles.Find(".csproj")];
        List<(string Path, string Text)> code = [.. RepositoryFiles.Find(".cs")];
        List<string> problems = [];
        foreach ((string path, string text) in projects.Where(project => project.Path.StartsWith("src/", StringComparison.Ordinal)))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (!projects.Exists(project => project.Path == $"tests/{name}.Tests/{name}.Tests.csproj"))
            {
                problems.Add($"{path}: error no test project {name}.Tests");
            }

            bool hasInternalTypes = code.Exists(
                file => file.Path.StartsWith($"src/{name}/", StringComparison.Ordinal) && InternalType().IsMatch(file.Text));

            if (hasInternalTypes && !text.Contains($"<InternalsVisibleTo Include=\"{name}.Tests\"", StringComparison.Ordinal))
            {
                problems.Add($"{path}: error no InternalsVisibleTo for {name}.Tests");
            }
        }

        Problems.AssertNone(problems);
    }

    private static IEnumerable<string> References(string path, string text)
    {
        return XDocument.Parse(text).Descendants()
            .Where(element => s_references.Contains(element.Name.LocalName))
            .SelectMany(element => (element.Attribute("Include")?.Value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            .Select(reference => $"{path} {Name(reference)}");
    }

    /// <summary>A project reference as the name of its project.</summary>
    private static string Name(string reference)
    {
        string file = reference[(reference.LastIndexOfAny(['/', '\\']) + 1)..];
        return file.EndsWith(".csproj", StringComparison.Ordinal) ? Path.GetFileNameWithoutExtension(file) : reference;
    }

    // #:package Name@1.0.0 or #:project path, in a program that is 1 file.
    [GeneratedRegex(@"^#:(?:package|project|sdk)\s+([^\s@]+)", RegexOptions.Multiline)]
    private static partial Regex ScriptReference();

    [GeneratedRegex(@"^\s*internal\s", RegexOptions.Multiline)]
    private static partial Regex InternalType();
}
