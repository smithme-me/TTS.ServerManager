using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

/// <summary>
/// A rule is lowered in .editorconfig, with a reason, so that every exception is in one reviewed place.
/// </summary>
internal static class SuppressionRules
{
    private static readonly Regex s_inspectionComment =
        new(@"ReSharper\s+(?:disable|restore)\b|\bNOSONAR\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static void Analyze(RuleContext context)
    {
        switch (context.Node)
        {
            case AttributeSyntax:
                AnalyzeAttribute(context);
                break;
            case UsingDirectiveSyntax:
                AnalyzeUsing(context);
                break;
            case CompilationUnitSyntax:
                AnalyzeTrivia(context);
                break;
            default:
                break;
        }
    }

    private static void AnalyzeAttribute(RuleContext context)
    {
        var attribute = (AttributeSyntax)context.Node;
        string name = attribute.Name.ToString();
        string last = name.Substring(name.LastIndexOf('.') + 1);
        if (last is "SuppressMessage" or "SuppressMessageAttribute" or "UnconditionalSuppressMessage" or "UnconditionalSuppressMessageAttribute")
        {
            context.Report(RuleList.SuppressMessage, attribute.GetLocation());
        }
    }

    private static void AnalyzeUsing(RuleContext context)
    {
        var directive = (UsingDirectiveSyntax)context.Node;
        if (directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
        {
            context.Report(RuleList.GlobalUsing, directive.GetLocation());
        }
    }

    private static void AnalyzeTrivia(RuleContext context)
    {
        SyntaxNode root = context.Node;
        foreach (SyntaxTrivia trivia in root.DescendantTrivia(descendIntoTrivia: true))
        {
            if (trivia.GetStructure() is PragmaWarningDirectiveTriviaSyntax pragma
                && pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword))
            {
                context.Report(RuleList.PragmaDisable, pragma.GetLocation());
            }

            bool isComment = trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia);
            if (isComment && s_inspectionComment.IsMatch(trivia.ToString()))
            {
                context.Report(RuleList.InspectionSuppression, trivia.GetLocation());
            }
        }
    }
}
