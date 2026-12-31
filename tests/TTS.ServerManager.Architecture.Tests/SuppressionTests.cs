using System.Text.RegularExpressions;
using System.Xml.Linq;
using static TTS.ServerManager.Architecture.Tests.Repository;

namespace TTS.ServerManager.Architecture.Tests;

/// <summary>
/// The build's checks stay on (STYLEGUIDE.md): no rule is turned off to pass the build. If a rule is wrong for this
/// code, the maintainer changes it in .editorconfig with a reason.
/// </summary>
public sealed partial class SuppressionTests
{
    private const string RootProps = "Directory.Build.props";
    private const string RuleProps = "build/CodeRules.props";

    private static readonly string[] s_platforms = ["Windows", "Mac", "Linux"];

    private static string Value(XElement element, string attribute) => (string?)element.Attribute(attribute) ?? "";

    private static XDocument Props(string file) => XDocument.Load(Path.Combine(Root, file));

    private static IEnumerable<string> BuildFiles()
    {
        IEnumerable<string> shared = Directory.EnumerateFiles(Path.Combine(Root, "build")).Where(IsPropsOrTargets);
        return Files("*.csproj").Concat(Files("*.props")).Concat(Files("*.targets"))
            .Concat(Directory.EnumerateFiles(Root, "Directory.Build.*"))
            .Concat(shared)
            .Distinct();
    }

    private static bool IsPropsOrTargets(string file) => Path.GetExtension(file) is ".props" or ".targets";

    private static IEnumerable<(string File, XElement Element)> BuildElements() =>
        BuildFiles().SelectMany(file => XDocument.Load(file).Descendants().Select(e => (Relative(file), e)));

    // MV1403 checks the C# files.
    [GeneratedRegex(@"ReSharper\s+(disable|restore)\b")]
    private static partial Regex InspectionSuppression();

    [Fact]
    public void Views_turn_off_no_inspection() =>
        Assert.Empty(Files("*.axaml").Where(f => InspectionSuppression().IsMatch(File.ReadAllText(f))).Select(Relative));

    [Theory]
    [InlineData("WarningsNotAsErrors")]
    [InlineData("RunAnalyzers")]
    [InlineData("RunAnalyzersDuringBuild")]
    [InlineData("CodeAnalysisRuleSet")]
    [InlineData("TreatWarningsAsErrors")]
    [InlineData("MSBuildTreatWarningsAsErrors")]
    [InlineData("EnforceCodeStyleInBuild")]
    [InlineData("AnalysisLevel")]
    [InlineData("Nullable")]
    [InlineData("NuGetAudit")]
    public void Build_settings_that_weaken_the_checks_are_only_in_the_rule_props(string setting) =>
        Assert.Empty(BuildElements().Where(x => x.Element.Name.LocalName == setting && x.File != RuleProps).Select(x => x.File));

    [Theory]
    [InlineData(RuleProps, "TreatWarningsAsErrors", "true")]
    [InlineData(RuleProps, "MSBuildTreatWarningsAsErrors", "true")]
    [InlineData(RuleProps, "EnforceCodeStyleInBuild", "true")]
    [InlineData(RuleProps, "AnalysisLevel", "latest-recommended")]
    [InlineData(RuleProps, "Nullable", "enable")]
    [InlineData(RootProps, "IsAotCompatible", "true")]
    [InlineData(RuleProps, "NuGetAudit", "true")]
    [InlineData(RuleProps, "NuGetAuditMode", "all")]
    [InlineData(RuleProps, "NuGetAuditLevel", "low")]
    public void Props_keep_the_checks_on(string file, string setting, string value) =>
        Assert.Equal([value], Props(file).Descendants(setting).Select(e => e.Value));

    [Fact]
    public void No_reference_turns_off_a_warning() =>
        Assert.Empty(BuildElements().Where(x => x.Element.Attribute("NoWarn") is not null).Select(x => $"{x.File}: {x.Element}"));

    [GeneratedRegex(@"_highlighting\s*=\s*(none|do_not_show)\b[^#]*$")]
    private static partial Regex InspectionWithoutReason();

    [Fact]
    public void Every_lowered_inspection_in_editorconfig_says_why() =>
        Assert.DoesNotContain(File.ReadAllLines(Path.Combine(Root, ".editorconfig")), l => InspectionWithoutReason().IsMatch(l));

    [Fact]
    public void Each_layer_gets_its_banned_APIs()
    {
        XElement[] sets = [.. Props(RootProps).Descendants("CodeRulesBannedSets")];

        Assert.Equal(
            ["ProcessStart", "$(CodeRulesBannedSets);Console", "$(CodeRulesBannedSets);Os;Process;Settings", "$(CodeRulesBannedSets);Network"],
            sets.Select(e => e.Value));

        Assert.Equal(
            ["", "'$(MSBuildProjectName)' != 'TTS.ServerManager.CLI'", "'$(IsPlatformImplementation)' != 'true'", "'$(IsNetworkLayer)' != 'true'"],
            sets.Select(e => Value(e, "Condition")));

        Assert.DoesNotContain(BuildElements(), x => x.Element.Name.LocalName == "CodeRulesBannedSets" && x.File is not (RootProps or RuleProps));
    }

    [Fact]
    public void Only_the_platform_implementations_use_the_OS_APIs()
    {
        string exempt = Value(Props(RootProps).Descendants("IsPlatformImplementation").Single(), "Condition");

        Assert.Equal(s_platforms.Length, exempt.Split(" or ").Length);
        Assert.All(s_platforms, os => Assert.Contains($"'{Prefix}Platform.{os}'", exempt, StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_data_layer_uses_the_network_APIs()
    {
        string exempt = Value(Props(RootProps).Descendants("IsNetworkLayer").Single(), "Condition");

        Assert.Equal($"'$(MSBuildProjectName)' == '{Prefix}Data' or '$(MSBuildProjectName)' == '{Prefix}Data.Tests'", exempt);
    }

    [Fact]
    public void Layer_check_runs_in_every_build()
    {
        XElement target = XDocument.Load(Path.Combine(Root, "Directory.Build.targets")).Descendants("Target")
            .Single(t => Value(t, "Name") == "ValidateLayers");

        Assert.Equal("ResolveProjectReferences", Value(target, "BeforeTargets"));
        Assert.Null(target.Attribute("Condition"));
        Assert.Equal(3, target.Descendants("Error").Count());
    }
}
