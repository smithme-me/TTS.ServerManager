using System.Globalization;
using Microsoft.CodeAnalysis;

namespace CodeRules.Tests.Rules;

/// <summary>The syntax node that the rules look at, and the findings of its file.</summary>
internal sealed record RuleContext(SyntaxNode Node, List<Finding> Findings)
{
    public void Report(Rule rule, Location location, params object[] values)
    {
        FileLinePositionSpan span = location.GetLineSpan();
        string message = string.Format(CultureInfo.InvariantCulture, rule.Message, values);
        Findings.Add(new(span.Path, span.StartLinePosition.Line + 1, rule.Id, message));
    }
}
