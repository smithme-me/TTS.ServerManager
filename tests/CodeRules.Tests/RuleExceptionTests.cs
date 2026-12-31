using CodeRules.Tests.Rules;

namespace CodeRules.Tests;

public sealed class RuleExceptionTests
{
    [Theory]
    [InlineData("MV1110 * # a public API", true)]
    [InlineData("MV1110 src/Old/ # moves out next month", true)]
    [InlineData("MV1110 src/Old/Store.cs # a public API", true)]
    [InlineData("MV1110 src/Ol # not a folder", false)]
    [InlineData("MV1101 * # another rule", false)]
    public void An_exception_covers_its_rule_in_its_path(string line, bool isCovered) =>
        Assert.Equal(isCovered, RuleException.Parse(line).Covers(new Finding("src/Old/Store.cs", Line: 1, "MV1110", "Text")));

    [Theory]
    [InlineData("MV1110 *")]
    [InlineData("MV1110 * #")]
    [InlineData("MV1110 # a reason but no path")]
    public void An_exception_needs_a_path_and_a_reason(string line) => Assert.Throws<FormatException>(() => RuleException.Parse(line));
}
