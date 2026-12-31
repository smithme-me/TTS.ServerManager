using System.Text.RegularExpressions;
using static TTS.ServerManager.Architecture.Tests.Repository;

namespace TTS.ServerManager.Architecture.Tests;

public sealed partial class DocsTests
{
    private static IEnumerable<string> MarkdownFiles() =>
        Directory.EnumerateFiles(Root, "*.md").Concat(Directory.EnumerateFiles(Path.Combine(Root, "docs"), "*.md", SearchOption.AllDirectories));

    [GeneratedRegex(@"`(?<type>[A-Z]\w*Tests)(?:\.(?<test>\w+))?`")]
    private static partial Regex TestReference();

    // A doc that points at a test as the spec must point at a test that exists.
    [Fact]
    public void Every_test_reference_in_the_docs_exists()
    {
        string tests = string.Join('\n', Files("*.cs", "tests").Select(File.ReadAllText));

        IEnumerable<string> missing = MarkdownFiles()
            .SelectMany(f => TestReference().Matches(File.ReadAllText(f)).Select(m => (File: Relative(f), Match: m)))
            .Where(r => !TestExists(tests, r.Match))
            .Select(r => $"{r.File}: {r.Match.Value}");

        Assert.Empty(missing);
    }

    private static bool TestExists(string tests, Match reference)
    {
        Group test = reference.Groups["test"];
        bool hasType = tests.Contains($"class {reference.Groups["type"].Value}", StringComparison.Ordinal);
        return test.Success ? hasType && tests.Contains($" {test.Value}(", StringComparison.Ordinal) : hasType;
    }
}
