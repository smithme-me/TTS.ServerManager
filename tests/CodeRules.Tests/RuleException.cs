using System.Text.RegularExpressions;
using CodeRules.Tests.Rules;

namespace CodeRules.Tests;

/// <summary>A line of build/rules/exceptions.txt: a rule that the maintainer turned off for a file, a folder or all the code.</summary>
internal sealed partial record RuleException(string Id, string Path)
{
    public static RuleException Parse(string line)
    {
        Match match = Line().Match(line);
        return match.Success
            ? new(match.Groups[1].Value, match.Groups[2].Value)
            : throw new FormatException($"build/rules/exceptions.txt: error write 'ID path # reason', not: {line}");
    }

    public bool Covers(Finding finding) => finding.Id == Id && CoversPath(finding.Path);

    private bool CoversPath(string path) => Path switch
    {
        "*" => true,
        [.., '/'] => path.StartsWith(Path, StringComparison.Ordinal),
        _ => path == Path,
    };

    [GeneratedRegex(@"^(\S+)\s+(\S.*?)\s+#\s*\S")]
    private static partial Regex Line();
}
