using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static CodeRules.Tests.Rules.SyntaxHelpers;

namespace CodeRules.Tests.Rules;

internal static class AntiSlopRules
{
    private static readonly string[] s_copyCalls = ["ToList", "ToArray", "ToHashSet"];
    private static readonly string[] s_growCalls = ["Append", "Prepend", "Concat", "Union"];

    public static void Analyze(RuleContext context)
    {
        switch (context.Node)
        {
            case PredefinedTypeSyntax or IdentifierNameSyntax:
                AnalyzeType(context);
                break;
            case AnonymousObjectCreationExpressionSyntax:
                AnalyzeAnonymous(context);
                break;
            case CastExpressionSyntax:
                AnalyzeCast(context);
                break;
            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AsExpression):
                AnalyzeCast(context);
                break;
            case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                AnalyzeNullForgiving(context);
                break;
            case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression):
                AnalyzeAssignment(context);
                break;
            case InvocationExpressionSyntax:
                AnalyzeInvocation(context);
                break;
            case BlockSyntax:
                AnalyzeBlock(context);
                break;
            case TypeDeclarationSyntax:
                AnalyzeMembers(context);
                break;
            default:
                break;
        }
    }

    private static void AnalyzeType(RuleContext context)
    {
        var type = (TypeSyntax)context.Node;
        if (!IsObjectOrDynamic(type) || !IsInTypePosition(type) || IsTestCode(context.Node.SyntaxTree))
        {
            return;
        }

        if (type.Parent is TypeOfExpressionSyntax || IsEventSender(type) || IsInOverride(type))
        {
            return;
        }

        if (IsOutArgument(type) || IsConverterSignature(type))
        {
            return;
        }

        context.Report(RuleList.UntypedValue, type.GetLocation(), type.ToString());
    }

    private static bool IsObjectOrDynamic(TypeSyntax type) => type switch
    {
        PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.ObjectKeyword),
        IdentifierNameSyntax name => name.Identifier.Text == "dynamic",
        _ => false,
    };

    /// <summary>An identifier named dynamic is a type only where the grammar expects a type.</summary>
    private static bool IsInTypePosition(TypeSyntax type)
    {
        if (type is PredefinedTypeSyntax)
        {
            return true;
        }

        return type.Parent is VariableDeclarationSyntax or ParameterSyntax or TypeArgumentListSyntax or MethodDeclarationSyntax
            or PropertyDeclarationSyntax or ArrayTypeSyntax or NullableTypeSyntax or CastExpressionSyntax;
    }

    /// <summary>The event declares its sender as an object.</summary>
    private static bool IsEventSender(TypeSyntax type)
    {
        return type.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { ParameterList.Parameters: { Count: 2 } parameters } method
            && parameters[0].Span.Contains(type.Span)
            && IsEventHandler(method);
    }

    /// <summary>Convert and ConvertBack of an XAML value converter: the interface sets their types.</summary>
    private static bool IsConverterSignature(TypeSyntax type)
    {
        return type.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { Identifier.Text: "Convert" or "ConvertBack" } method
            && method.Body?.Span.Contains(type.Span) != true
            && IsValueConverter(method.Parent);
    }

    private static bool IsValueConverter(SyntaxNode? node) =>
        node is TypeDeclarationSyntax { BaseList.Types: var bases } && bases.Any(item => HasNameSuffix(item.Type, "ValueConverter"));

    /// <summary>The called method sets the type of an out variable, as in TryGetResource(key, out object? value).</summary>
    private static bool IsOutArgument(TypeSyntax type)
    {
        SyntaxNode? declared = type.Parent is NullableTypeSyntax nullable ? nullable.Parent : type.Parent;
        return declared is DeclarationExpressionSyntax { Parent: ArgumentSyntax argument } && argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword);
    }

    /// <summary>An override such as Equals(object?) keeps the signature of the member it overrides.</summary>
    private static bool IsInOverride(SyntaxNode node)
    {
        return node.FirstAncestorOrSelf<MemberDeclarationSyntax>() is BaseMethodDeclarationSyntax method
            && method.Modifiers.Any(SyntaxKind.OverrideKeyword);
    }

    private static void AnalyzeAnonymous(RuleContext context)
    {
        if (!IsTestCode(context.Node.SyntaxTree))
        {
            context.Report(RuleList.AnonymousObject, context.Node.GetLocation());
        }
    }

    private static void AnalyzeCast(RuleContext context)
    {
        ExpressionSyntax inner = context.Node switch
        {
            CastExpressionSyntax cast => cast.Expression,
            BinaryExpressionSyntax binary => binary.Left,
            _ => (ExpressionSyntax)context.Node,
        };

        if (IsConversion(inner))
        {
            context.Report(RuleList.CastOfCast, context.Node.GetLocation());
        }
    }

    private static bool IsConversion(ExpressionSyntax expression)
    {
        ExpressionSyntax inner = Unwrap(expression);
        return inner is CastExpressionSyntax || inner.IsKind(SyntaxKind.AsExpression);
    }

    private static void AnalyzeNullForgiving(RuleContext context)
    {
        if (!IsTestCode(context.Node.SyntaxTree))
        {
            context.Report(RuleList.NullForgiving, context.Node.GetLocation());
        }
    }

    private static void AnalyzeAssignment(RuleContext context)
    {
        var assignment = (AssignmentExpressionSyntax)context.Node;
        string target = assignment.Left.ToString();

        bool isSelfCopy = assignment.Right switch
        {
            CollectionExpressionSyntax collection =>
                collection.Elements.OfType<SpreadElementSyntax>().Any(s => s.Expression.ToString() == target),
            InvocationExpressionSyntax call => RootOf(call) == target && IsGrowAndCopy(call),
            _ => false,
        };

        if (isSelfCopy)
        {
            context.Report(RuleList.SelfCopy, assignment.GetLocation(), target);
        }
    }

    private static string RootOf(ExpressionSyntax expression) => expression switch
    {
        InvocationExpressionSyntax call => RootOf(call.Expression),
        MemberAccessExpressionSyntax member => RootOf(member.Expression),
        _ => expression.ToString(),
    };

    private static bool IsGrowAndCopy(InvocationExpressionSyntax call)
    {
        List<string> names = [.. call.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>().Select(m => m.Name.Identifier.Text)];
        return names.Count > 0 && s_copyCalls.Contains(names[0]) && names.Any(s_growCalls.Contains);
    }

    private static void AnalyzeInvocation(RuleContext context)
    {
        var call = (InvocationExpressionSyntax)context.Node;
        if (call.Expression.ToString() is "Type.GetType" or "System.Type.GetType")
        {
            context.Report(RuleList.TypeLookup, call.GetLocation());
        }

        if (call.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Aggregate" } member)
        {
            context.Report(RuleList.Aggregate, member.Name.GetLocation());
        }
    }

    /// <summary>A blank line after a block and around a multi-line declaration.</summary>
    private static void AnalyzeBlock(RuleContext context)
    {
        SyntaxList<StatementSyntax> statements = ((BlockSyntax)context.Node).Statements;
        for (int i = 1; i < statements.Count; i++)
        {
            if (NeedsBlankLine(statements[i - 1], statements[i]) && !StartsWithBlankLine(statements[i]))
            {
                context.Report(RuleList.StatementSpacing, statements[i].GetFirstToken().GetLocation());
            }
        }
    }

    private static bool NeedsBlankLine(StatementSyntax previous, StatementSyntax next)
    {
        if (previous.GetLastToken().IsKind(SyntaxKind.CloseBraceToken))
        {
            return true;
        }

        return IsMultiLineDeclaration(previous) || IsMultiLineDeclaration(next);
    }

    private static bool IsMultiLineDeclaration(StatementSyntax statement) =>
        statement is LocalDeclarationStatementSyntax && SpansLines(statement);

    /// <summary>A blank line between type members, except between single-line members such as fields.</summary>
    private static void AnalyzeMembers(RuleContext context)
    {
        SyntaxList<MemberDeclarationSyntax> members = ((TypeDeclarationSyntax)context.Node).Members;
        for (int i = 1; i < members.Count; i++)
        {
            bool isMultiLine = SpansLines(members[i - 1]) || SpansLines(members[i]);
            if (isMultiLine && !StartsWithBlankLine(members[i]))
            {
                context.Report(RuleList.MemberSpacing, members[i].GetFirstToken().GetLocation());
            }
        }
    }
}
