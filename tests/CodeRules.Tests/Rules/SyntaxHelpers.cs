using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

internal static class SyntaxHelpers
{
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    public static bool IsLogical(ExpressionSyntax expression) =>
        expression.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression;

    public static bool SpansLines(SyntaxNode node)
    {
        FileLinePositionSpan span = node.GetLocation().GetLineSpan();
        return span.StartLinePosition.Line != span.EndLinePosition.Line;
    }

    /// <summary>True when the leading trivia starts with an empty line, before any comment.</summary>
    public static bool StartsWithBlankLine(SyntaxNode node)
    {
        foreach (SyntaxTrivia trivia in node.GetLeadingTrivia())
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return true;
            }

            if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// (sender, e) where e is an XxxEventArgs, generic or not, or where the type subscribes the method with +=.
    /// Syntax only: a subscription in another file is not seen.
    /// </summary>
    public static bool IsEventHandler(MethodDeclarationSyntax method)
    {
        SeparatedSyntaxList<ParameterSyntax> parameters = method.ParameterList.Parameters;
        if (parameters.Count != 2)
        {
            return false;
        }

        return HasNameSuffix(parameters[1].Type, "EventArgs") || IsSubscribed(method);
    }

    /// <summary>The type name without namespace, alias or type arguments ends with the suffix.</summary>
    public static bool HasNameSuffix(TypeSyntax? type, string suffix) => type switch
    {
        NullableTypeSyntax nullable => HasNameSuffix(nullable.ElementType, suffix),
        QualifiedNameSyntax qualified => HasNameSuffix(qualified.Right, suffix),
        AliasQualifiedNameSyntax alias => HasNameSuffix(alias.Name, suffix),
        SimpleNameSyntax simple => simple.Identifier.Text.EndsWith(suffix, StringComparison.Ordinal),
        _ => false,
    };

    private static bool IsSubscribed(MethodDeclarationSyntax method)
    {
        string name = method.Identifier.Text;
        return method.Parent is TypeDeclarationSyntax type
            && type.DescendantNodes()
                .OfType<AssignmentExpressionSyntax>()
                .Any(a => a.IsKind(SyntaxKind.AddAssignmentExpression) && NamesMethod(a.Right, name));
    }

    /// <summary>Handler, this.Handler or new EventHandler(Handler).</summary>
    private static bool NamesMethod(ExpressionSyntax expression, string name) => Unwrap(expression) switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.Text == name,
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } member => member.Name.Identifier.Text == name,
        BaseObjectCreationExpressionSyntax { ArgumentList: { Arguments.Count: 1 } arguments } =>
            NamesMethod(arguments.Arguments[0].Expression, name),
        _ => false,
    };

    public static IEnumerable<MemberDeclarationSyntax> TopLevelTypes(SyntaxNode root)
    {
        return root
            .DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<MemberDeclarationSyntax>()
            .Where(m => m is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax);
    }

    public static bool IsTestMethod(MethodDeclarationSyntax method) =>
        method.AttributeLists.SelectMany(l => l.Attributes).Any(a => IsTestAttribute(a.Name.ToString()));

    private static bool IsTestAttribute(string name) => AttributeName(name) is "Fact" or "Theory" or "Test" or "TestMethod" or "TestCase";

    /// <summary>The last part of the name, without the Attribute suffix.</summary>
    public static string AttributeName(string name)
    {
        string last = name.Substring(name.LastIndexOf('.') + 1);
        return last.EndsWith("Attribute", StringComparison.Ordinal) ? last.Substring(0, last.Length - "Attribute".Length) : last;
    }

    /// <summary>A folder such as tests/ or App.Tests/: some rules are for production code only.</summary>
    public static bool IsTestCode(SyntaxTree tree) => tree.FilePath.Split('/')[..^1].Any(IsTestFolder);

    private static bool IsTestFolder(string name) =>
        name.EndsWith("Tests", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".Test", StringComparison.OrdinalIgnoreCase);
}
