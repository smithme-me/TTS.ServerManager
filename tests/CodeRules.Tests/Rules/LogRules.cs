using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

/// <summary>Production code logs only names that a person approved. The rule sees the name, not the value that the code gives it.</summary>
internal static partial class LogRules
{
    private static readonly HashSet<string> s_calls =
        ["LogTrace", "LogDebug", "LogInformation", "LogWarning", "LogError", "LogCritical", "BeginScope"];

    private static readonly HashSet<string> s_approved = [.. RepositoryFiles.ReadList("build/rules/approved-log-names.txt")];

    public static void Analyze(RuleContext context)
    {
        if (SyntaxHelpers.IsTestCode(context.Node.SyntaxTree))
        {
            return;
        }

        if (context.Node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } && IsDirectLog(member))
        {
            context.Report(RuleList.DirectLog, member.Name.GetLocation(), member.ToString());
        }

        if (context.Node is AttributeSyntax attribute && attribute.Name.ToString() == "LoggerMessage")
        {
            AnalyzeNames(context, attribute);
        }
    }

    private static bool IsDirectLog(MemberAccessExpressionSyntax member)
    {
        return member.Name.Identifier.Text switch
        {
            "Log" => LoggerName().IsMatch(member.Expression.ToString()),
            "Define" or "DefineScope" => member.Expression.ToString() == "LoggerMessage",
            string name => s_calls.Contains(name),
        };
    }

    // The whole message: a name can start in 1 text of a concatenation only.
    private static void AnalyzeNames(RuleContext context, AttributeSyntax attribute)
    {
        string message = string.Concat(
            attribute.DescendantTokens().Where(token => token.IsKind(SyntaxKind.StringLiteralToken)).Select(token => token.ValueText));

        foreach (string name in Placeholder().Matches(message).Select(match => match.Groups[1].Value).Where(name => !s_approved.Contains(name)))
        {
            context.Report(RuleList.LogName, attribute.GetLocation(), name);
        }
    }

    [GeneratedRegex("log(?:ger)?$", RegexOptions.IgnoreCase)]
    private static partial Regex LoggerName();

    [GeneratedRegex("\\{[@$]?(\\w+)")]
    private static partial Regex Placeholder();
}
