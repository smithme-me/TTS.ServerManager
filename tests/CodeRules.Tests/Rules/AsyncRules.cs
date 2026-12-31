using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeRules.Tests.Rules;

internal static class AsyncRules
{
    public static void Analyze(RuleContext context)
    {
        switch (context.Node)
        {
            case InvocationExpressionSyntax:
                AnalyzeInvocation(context);
                break;
            case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.AddAssignmentExpression):
                AnalyzeSubscription(context);
                break;
            case MethodDeclarationSyntax or LocalFunctionStatementSyntax:
                AnalyzeMethod(context);
                break;
            default:
                break;
        }
    }

    private static void AnalyzeInvocation(RuleContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;
        if (call.Expression is MemberAccessExpressionSyntax
            {
                Name.Identifier.Text: "GetResult",
                Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "GetAwaiter" } },
            })
        {
            context.Report(RuleList.BlockingGetResult, call.GetLocation());
        }
    }

    private static void AnalyzeSubscription(RuleContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        if (assignment.Right is AnonymousFunctionExpressionSyntax handler && handler.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
        {
            context.Report(RuleList.AsyncEventLambda, handler.AsyncKeyword.GetLocation());
        }
    }

    private static void AnalyzeMethod(RuleContext context)
    {
        (SyntaxTokenList modifiers, TypeSyntax returnType, SyntaxToken name) = context.Node switch
        {
            MethodDeclarationSyntax method => (method.Modifiers, method.ReturnType, method.Identifier),
            LocalFunctionStatementSyntax local => (local.Modifiers, local.ReturnType, local.Identifier),
            _ => throw new InvalidOperationException(context.Node.Kind().ToString()),
        };

        bool isAsyncVoid = modifiers.Any(SyntaxKind.AsyncKeyword) && returnType.ToString() == "void";
        if (isAsyncVoid)
        {
            context.Report(RuleList.AsyncVoid, name.GetLocation(), name.Text);
        }
    }
}
