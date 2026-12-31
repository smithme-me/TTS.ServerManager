using System.Text.RegularExpressions;

namespace CodeRules.Tests;

/// <summary>The settings that could turn a rule off for a file or a project, where no reviewer looks.</summary>
public sealed partial class BuildSettingsTests
{
    private static readonly string[] s_projectFiles = [".csproj", ".props", ".targets"];
    private static readonly string[] s_severityFiles = [".editorconfig", ".globalconfig"];

    private static IEnumerable<string> Matches(Regex regex, params string[] endings) =>
        RepositoryFiles.Find(endings).SelectMany(file => regex.Matches(file.Text).Select(match => $"{file.Path}: error {match.Value.Trim()}"));

    [Fact]
    public void NoWarn_only_keeps_CS1591() => Problems.AssertNone(Matches(NoWarn(), s_projectFiles));

    [Fact]
    public void No_project_turns_a_check_off() => Problems.AssertNone(Matches(WeakerBuild(), s_projectFiles));

    [Fact]
    public void Tests_use_fakes_and_no_mocking_library() => Problems.AssertNone(Matches(MockingPackage(), s_projectFiles));

    [Fact]
    public void A_lowered_severity_has_a_reason_on_its_line() => Problems.AssertNone(Matches(LoweredWithoutReason(), s_severityFiles));

    [Fact]
    public void No_severity_file_turns_off_a_group_of_rules_the_banned_APIs_or_the_block_on_a_task() =>
        Problems.AssertNone(Matches(ProtectedSeverity(), s_severityFiles));

    [Fact]
    public void Only_the_root_and_build_rules_hold_severities()
    {
        Problems.AssertNone(
            RepositoryFiles.Find(s_severityFiles)
                .Where(file => file.Path != ".editorconfig" && !file.Path.StartsWith("build/rules/", StringComparison.Ordinal))
                .Where(file => AnySeverity().IsMatch(file.Text))
                .Select(file => $"{file.Path}: error move the severities to the root .editorconfig"));
    }

    [Fact]
    public void Each_project_gets_the_code_rules()
    {
        Assert.Contains("CodeRules.props", RepositoryFiles.Read("Directory.Build.props"), StringComparison.Ordinal);

        Problems.AssertNone(
            RepositoryFiles.Find("/Directory.Build.props")
                .Where(file => !file.Text.Contains("<Import ", StringComparison.Ordinal))
                .Select(file => $"{file.Path}: error import the Directory.Build.props above it, or its projects get no rules"));
    }

    [GeneratedRegex(@"^[ \t]*[^#\r\n]*(?:\.severity[ \t]*=|:(?:none|silent|suggestion|warning|error)\b)", RegexOptions.Multiline)]
    private static partial Regex AnySeverity();

    [GeneratedRegex(@"<NoWarn>(?!\$\(NoWarn\);CS1591</NoWarn>).*")]
    private static partial Regex NoWarn();

    [GeneratedRegex(
        @"<(?:TreatWarningsAsErrors|MSBuildTreatWarningsAsErrors|EnforceCodeStyleInBuild|RunAnalyzers|RunAnalyzersDuringBuild)>\s*false"
        + @"|<(?:WarningsNotAsErrors|CodeAnalysisRuleSet)>|<Nullable>\s*(?!enable\s*<)|<AnalysisLevel>\s*(?!latest)"
        + @"|<AnalysisMode>\s*(?i:none|minimum|default)\s*<|<WarningLevel>\s*[0-4]\s*<")]
    private static partial Regex WeakerBuild();

    [GeneratedRegex(
        "<PackageReference\\s+(?:Include|Update)\\s*=\\s*\"(?i:Moq|NSubstitute|FakeItEasy|(?:Telerik\\.)?JustMock|Rhino\\.?Mocks|Pose|Lib\\.Harmony"
        + "|AutoFixture\\.AutoMoq)\"")]
    private static partial Regex MockingPackage();

    [GeneratedRegex(@"^[ \t]*dotnet_\S+\.severity[ \t]*=[ \t]*(?:none|silent|suggestion)[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex LoweredWithoutReason();

    [GeneratedRegex(
        @"^[ \t]*(?:dotnet_analyzer_diagnostic\b|generated_code\b|[^#\r\n]*\bRS0030\b"
        + @"|dotnet_diagnostic\.S4462\.severity[ \t]*=[ \t]*(?:none|silent|suggestion)).*",
        RegexOptions.Multiline)]
    private static partial Regex ProtectedSeverity();
}
