using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

internal static class NameRules
{
    public static void Analyze(RuleContext context)
    {
        switch (context.Node)
        {
            // A program with top-level statements has the name of the program, not of a type in it.
            case CompilationUnitSyntax root when !root.Members.OfType<GlobalStatementSyntax>().Any():
                AnalyzeFileName(context, root);
                break;
            case ParameterSyntax parameter when parameter.Modifiers.Any(SyntaxKind.ThisKeyword):
            case ExtensionBlockDeclarationSyntax:
                context.Report(RuleList.ExtensionMethod, context.Node.GetLocation());
                break;
            case MethodDeclarationSyntax method
                when SyntaxHelpers.IsTestMethod(method) && !method.Identifier.Text.Contains('_', StringComparison.Ordinal):
                context.Report(RuleList.TestName, method.Identifier.GetLocation(), method.Identifier.Text);
                break;
            default:
                break;
        }
    }

    private static void AnalyzeFileName(RuleContext context, CompilationUnitSyntax root)
    {
        MemberDeclarationSyntax? type = SyntaxHelpers.TopLevelTypes(root).FirstOrDefault();
        (SyntaxToken name, TypeParameterListSyntax? parameters) = type switch
        {
            TypeDeclarationSyntax declaration => (declaration.Identifier, declaration.TypeParameterList),
            BaseTypeDeclarationSyntax declaration => (declaration.Identifier, null),
            DelegateDeclarationSyntax declaration => (declaration.Identifier, declaration.TypeParameterList),
            _ => default,
        };

        string expected = parameters is null
            ? name.Text
            : $"{name.Text}{{{string.Join(',', parameters.Parameters.Select(parameter => parameter.Identifier.Text))}}}";

        string fileName = Path.GetFileNameWithoutExtension(root.SyntaxTree.FilePath);
        if (Path.GetExtension(fileName) is ".axaml" or ".xaml" or ".razor")
        {
            fileName = Path.GetFileNameWithoutExtension(fileName);
        }

        // A part of a partial type can say what it holds: MainViewModel.Search.cs.
        bool isPart = type?.Modifiers.Any(SyntaxKind.PartialKeyword) == true && fileName.StartsWith($"{expected}.", StringComparison.Ordinal);

        if (type is not null && !isPart && fileName != expected)
        {
            context.Report(RuleList.FileName, name.GetLocation(), expected);
        }
    }
}
