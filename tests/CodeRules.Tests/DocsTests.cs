using System.Text.RegularExpressions;

namespace CodeRules.Tests;

public sealed partial class DocsTests
{
    private const int MaxAgentsLines = 150;

    [Fact]
    public void Agents_md_is_short() => Assert.InRange(RepositoryFiles.Read("AGENTS.md").Split('\n').Length, 1, MaxAgentsLines);

    [Fact]
    public void Claude_md_only_imports_agents_md() => Assert.Equal("@AGENTS.md", RepositoryFiles.Read("CLAUDE.md").Trim());

    [Fact]
    public void Agents_md_links_each_guide_in_docs()
    {
        string agents = RepositoryFiles.Read("AGENTS.md");
        Problems.AssertNone(
            RepositoryFiles.Find(".md")
                .Where(file => file.Path.StartsWith("docs/", StringComparison.Ordinal))
                .Where(file => !agents.Contains($"]({file.Path})", StringComparison.Ordinal))
                .Select(file => $"{file.Path}: error AGENTS.md has no link to this guide, so no agent reads it"));
    }

    [Fact]
    public void Each_rule_of_the_style_guide_has_a_tag()
    {
        Problems.AssertNone(
            RepositoryFiles.Read("STYLEGUIDE.md").Split('\n', StringSplitOptions.TrimEntries)
                .Where(line => line.StartsWith("- ", StringComparison.Ordinal) && !RuleTag().IsMatch(line))
                .Select(line => $"STYLEGUIDE.md: error no [enforced: ...] or [advisory] at the end of: {line}"));
    }

    [Fact]
    public void Each_enforced_tag_of_the_style_guide_names_a_check_that_exists()
    {
        ILookup<string, string> tests = RepositoryFiles.Find("Tests.cs")
            .ToLookup(file => Path.GetFileNameWithoutExtension(file.Path), file => file.Text);

        string rules = string.Concat(RepositoryFiles.Find("/RuleList.cs").Select(file => file.Text))
            + RepositoryFiles.Read("build/rules/CodeRules.globalconfig")
            + RepositoryFiles.Read("build/CodeRules.props");

        List<string> problems = [];
        foreach (string tag in EnforcedTag().Matches(RepositoryFiles.Read("STYLEGUIDE.md")).Select(match => match.Value))
        {
            problems.AddRange(TestName().Matches(tag).Where(match => !Exists(tests, match)).Select(match => match.Value));
            problems.AddRange(RuleId().Matches(tag).Select(match => match.Value).Where(id => !Regex.IsMatch(rules, $@"\b{id}\b")));
        }

        Problems.AssertNone(problems.Select(name => $"STYLEGUIDE.md: error no check has the name {name}"));
    }

    [Fact]
    public void Each_relative_link_in_the_docs_resolves()
    {
        Problems.AssertNone(
            from file in RepositoryFiles.Find(".md")
            let folder = Path.GetDirectoryName(file.Path) ?? string.Empty
            from match in RelativeLink().Matches(file.Text)
            let target = Path.Combine(folder, Uri.UnescapeDataString(match.Groups[1].Value))
            where !RepositoryFiles.Exists(target)
            select $"{file.Path}: error the link {match.Groups[1].Value} has no target");
    }

    private static bool Exists(ILookup<string, string> tests, Match name)
    {
        string test = name.Groups[2].Value;
        return tests[name.Groups[1].Value].Any(text => test.Length == 0 || text.Contains($" {test}(", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\[(?:enforced: [^\]]+|advisory)\]$")]
    private static partial Regex RuleTag();

    [GeneratedRegex(@"\[enforced: [^\]]*\]")]
    private static partial Regex EnforcedTag();

    [GeneratedRegex(@"\b(\w+Tests)\b(?:\.(\w+))?")]
    private static partial Regex TestName();

    // Not CA, CS and NU: the SDK turns those on (AnalysisLevel, NuGetAudit), so no file here names them.
    [GeneratedRegex(@"\b(?:MV|RA|RS|IDE|S)[0-9]{3,4}\b")]
    private static partial Regex RuleId();

    [GeneratedRegex(@"\]\((?!https?:|mailto:|#)([^)\s#]+)(?:#[^)]*)?\)")]
    private static partial Regex RelativeLink();
}
