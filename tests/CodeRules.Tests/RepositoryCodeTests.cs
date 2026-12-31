using CodeRules.Tests.Rules;

namespace CodeRules.Tests;

public sealed class RepositoryCodeTests
{
    private const string ExceptionList = "build/rules/exceptions.txt";

    private static readonly string[] s_generated = [".Designer.cs", ".g.cs", ".g.i.cs", ".generated.cs"];

    [Fact]
    public void The_code_of_the_repository_follows_the_rules()
    {
        List<(string Path, string Text)> files = [.. RepositoryFiles.Find(".cs").Where(file => !IsGenerated(file.Path))];
        Assert.Contains(files, file => file.Path.EndsWith("/RepositoryCodeTests.cs", StringComparison.Ordinal));

        List<Finding> findings = [.. files.SelectMany(file => SourceAnalysis.Find(file.Path, file.Text))];
        List<RuleException> exceptions = [.. RepositoryFiles.ReadList(ExceptionList).Select(RuleException.Parse)];

        IEnumerable<string> open = findings.Where(finding => !exceptions.Exists(exception => exception.Covers(finding)))
            .Select(finding => finding.ToString());

        IEnumerable<string> unused = exceptions.Where(exception => !findings.Exists(exception.Covers))
            .Select(exception => $"{ExceptionList}: error no finding of {exception.Id} in {exception.Path}: remove the line");

        Problems.AssertNone(open.Concat(unused));
    }

    private static bool IsGenerated(string path) => s_generated.Any(ending => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase));
}
