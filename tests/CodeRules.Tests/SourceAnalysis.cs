using CodeRules.Tests.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CodeRules.Tests;

/// <summary>Runs the rules on source text. A path is relative to the repository, with forward slashes.</summary>
internal static class SourceAnalysis
{
    private static readonly CSharpParseOptions s_options = new(LanguageVersion.Preview);

    public static List<Finding> Find(string path, string code)
    {
        List<Finding> findings = [];
        SyntaxNode root = CSharpSyntaxTree.ParseText(code, s_options, path, cancellationToken: TestContext.Current.CancellationToken).GetRoot();
        foreach (SyntaxNode node in root.DescendantNodesAndSelf())
        {
            RuleContext context = new(node, findings);
            ReadabilityRules.Analyze(context);
            AntiSlopRules.Analyze(context);
            AsyncRules.Analyze(context);
            SuppressionRules.Analyze(context);
            JsonRules.Analyze(context);
            NameRules.Analyze(context);
            LogRules.Analyze(context);
        }

        return findings;
    }

    /// <summary>The findings of one rule, as "ID@line".</summary>
    public static List<string> Find(string id, string path, string code) =>
        [.. Find(path, code).Where(finding => finding.Id == id).Select(finding => $"{id}@{finding.Line}").Order(StringComparer.Ordinal)];
}
