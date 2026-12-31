using System.Text.RegularExpressions;
using System.Xml.Linq;
using static TTS.ServerManager.Architecture.Tests.Repository;

namespace TTS.ServerManager.Architecture.Tests;

/// <summary>The layer rules in STYLEGUIDE.md (Structure): references go down the layers, never across.</summary>
public sealed partial class LayerTests
{
    // The same map that ValidateLayers in Directory.Build.targets applies to every build.
    private static readonly Dictionary<string, Rule> s_rules = XDocument.Load(Path.Combine(Root, "build", "Layers.props"))
        .Descendants("LayerRule")
        .Where(r => Value(r, "Include").StartsWith(Prefix, StringComparison.Ordinal))
        .ToDictionary(r => Value(r, "Include")[Prefix.Length..], r => new Rule(
            [.. Value(r, "References").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(name => name[Prefix.Length..])],
            Value(r, "PlatformTargets") == "true"));

    // Include paths use the separator of the OS that wrote them, so both are split.
    private static readonly char[] s_separators = ['\\', '/'];

    // Not a generated regex: the prefix is the solution name.
    private static readonly Regex s_lowerLayer = new(@"\b" + Regex.Escape(Prefix) + @"(Core|Data)\b");

    private static string Value(XElement element, string attribute) => (string?)element.Attribute(attribute) ?? "";

    public static TheoryData<string> Projects()
    {
        var data = new TheoryData<string>();
        foreach (string project in ProjectFiles().Select(ShortName).Order(StringComparer.Ordinal))
        {
            data.Add(project);
        }

        return data;
    }

    private static string ShortName(string projectPath) => Path.GetFileNameWithoutExtension(projectPath)[Prefix.Length..];

    private static XDocument Load(string project) => XDocument.Load(ProjectFiles().Single(path => ShortName(path) == project));

    private static string ReferencedProject(string include) =>
        Path.GetFileNameWithoutExtension(include.Split(s_separators)[^1])[Prefix.Length..];

    [Fact]
    public void Every_project_has_a_layer_rule() =>
        Assert.Equal(s_rules.Keys.Order(StringComparer.Ordinal), ProjectFiles().Select(ShortName).Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Projects))]
    public void References_only_the_layers_below_it(string project)
    {
        IEnumerable<string> references = Load(project).Descendants("ProjectReference").Select(r => ReferencedProject(Value(r, "Include")));

        Assert.Equal(s_rules[project].References.Order(StringComparer.Ordinal), references.Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Only_executables_and_their_tests_pick_a_platform_implementation(string project)
    {
        bool imports = Load(project).Descendants("Import")
            .Any(i => Value(i, "Project").EndsWith("Platform.targets", StringComparison.Ordinal));

        Assert.Equal(s_rules[project].PlatformTargets, imports);
    }

    // A file linked from another project would be a reference that the layer rules do not see.
    [Theory]
    [MemberData(nameof(Projects))]
    public void Links_source_files_only_from_the_shared_test_folder(string project) =>
        Assert.DoesNotContain(Load(project).Descendants("Compile").Select(c => Value(c, "Include")),
            include => include.Split(s_separators) is not ["..", "Shared", ..]);

    private static IEnumerable<string> FilesWith(Regex text, string project) =>
        Files("*.cs", Path.Combine("src", Prefix + project)).Where(f => text.IsMatch(File.ReadAllText(f))).Select(Relative);

    // A second check behind build/banned/, in case a set is removed.
    [GeneratedRegex(@"\bProcess\.Start\b|\bProcessStartInfo\b|\bConsole\.|\bOperatingSystem\.Is")]
    private static partial Regex OsCall();

    [Theory]
    [InlineData("Core")]
    [InlineData("ViewModels")]
    [InlineData("Data")]
    [InlineData("App")]
    public void Only_the_platform_projects_use_the_OS(string project) => Assert.Empty(FilesWith(OsCall(), project));

    [GeneratedRegex(@"\bAppPaths\.")]
    private static partial Regex DataPaths();

    [Fact]
    public void View_models_get_data_paths_only_through_app_services() =>
        Assert.DoesNotContain(FilesWith(DataPaths(), "ViewModels"), f => !f.EndsWith("/AppServices.cs", StringComparison.Ordinal));

    [Fact]
    public void App_uses_the_lower_layers_only_through_the_view_models() => Assert.Empty(FilesWith(s_lowerLayer, "App"));

    [GeneratedRegex(@"\busing\s+(static\s+)?Avalonia\b")]
    private static partial Regex Avalonia();

    [Theory]
    [InlineData("ViewModels")]
    [InlineData("Core")]
    [InlineData("Data")]
    [InlineData("Platform")]
    public void Only_the_app_uses_avalonia(string project) => Assert.Empty(FilesWith(Avalonia(), project));

    private sealed record Rule(string[] References, bool PlatformTargets);
}
