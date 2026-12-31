using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

/// <summary>
/// A read by property name starts with one of these parses, so production code has none. A file whose JSON has no fixed
/// shape gets a line in build/rules/exceptions.txt.
/// </summary>
internal static class JsonRules
{
    public static void Analyze(RuleContext context)
    {
        if (context.Node is not MemberAccessExpressionSyntax)
        {
            return;
        }

        string call = context.Node.ToString();
        bool isParse = call is "JsonNode.Parse" or "JsonNode.ParseAsync" or "JsonDocument.Parse" or "JsonDocument.ParseAsync" or "JsonElement.Parse";
        SyntaxTree tree = context.Node.SyntaxTree;
        if (isParse && !SyntaxHelpers.IsTestCode(tree))
        {
            context.Report(RuleList.UntypedJson, context.Node.GetLocation(), call);
        }
    }
}
