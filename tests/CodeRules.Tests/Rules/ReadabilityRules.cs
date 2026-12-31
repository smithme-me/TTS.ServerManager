using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using static CodeRules.Tests.Rules.SyntaxHelpers;

namespace CodeRules.Tests.Rules;

internal static class ReadabilityRules
{
    private const int MaxConditionParts = 3;
    private const int MaxSummaryLines = 3;

    // The compiler fills these in only for a parameter with a default value.
    private static readonly string[] s_callerInfoAttributes = ["CallerMemberName", "CallerFilePath", "CallerLineNumber", "CallerArgumentExpression"];

    public static void Analyze(RuleContext context)
    {
        switch (context.Node)
        {
            case BinaryExpressionSyntax binary when IsLogical(binary):
                AnalyzeCondition(context);
                break;
            case PrefixUnaryExpressionSyntax prefix when prefix.IsKind(SyntaxKind.LogicalNotExpression):
                AnalyzeNot(context);
                break;
            case IfStatementSyntax:
                AnalyzeIf(context);
                break;
            case ArgumentListSyntax:
                AnalyzeArguments(context);
                break;
            case ArrowExpressionClauseSyntax:
                AnalyzeArrow(context);
                break;
            case ClassDeclarationSyntax:
                AnalyzeClass(context);
                break;
            case ParameterSyntax:
                AnalyzeParameter(context);
                break;
            case CompilationUnitSyntax:
                AnalyzeSummaries(context);
                AnalyzeTopLevelTypes(context);
                break;
            default:
                break;
        }
    }

    private static void AnalyzeCondition(RuleContext context)
    {
        var condition = (BinaryExpressionSyntax)context.Node;
        if (!IsTopCondition(condition))
        {
            return;
        }

        List<BinaryExpressionSyntax> operators = [.. Operators(condition)];
        if (operators.Count >= MaxConditionParts)
        {
            context.Report(RuleList.ConditionParts, condition.GetLocation(), operators.Count + 1);
        }

        if (operators.Select(o => o.Kind()).Distinct().Count() > 1)
        {
            context.Report(RuleList.MixedAndOr, condition.GetLocation());
        }
    }

    /// <summary>The top of a chain of logical operators; a lambda inside it is a separate expression.</summary>
    private static bool IsTopCondition(BinaryExpressionSyntax expression)
    {
        SyntaxNode? parent = expression.Parent;
        while (parent is ParenthesizedExpressionSyntax)
        {
            parent = parent.Parent;
        }

        return parent is not BinaryExpressionSyntax binary || !IsLogical(binary);
    }

    private static IEnumerable<BinaryExpressionSyntax> Operators(ExpressionSyntax expression)
    {
        if (Unwrap(expression) is not BinaryExpressionSyntax binary || !IsLogical(binary))
        {
            return [];
        }

        return Operators(binary.Left).Concat(Operators(binary.Right)).Prepend(binary);
    }

    private static void AnalyzeNot(RuleContext context)
    {
        var not = (PrefixUnaryExpressionSyntax)context.Node;
        if (Unwrap(not.Operand) is BinaryExpressionSyntax binary && IsLogical(binary))
        {
            context.Report(RuleList.NegatedGroup, not.GetLocation());
        }
    }

    private static void AnalyzeIf(RuleContext context)
    {
        var statement = (IfStatementSyntax)context.Node;
        if (statement.Else is null)
        {
            return;
        }

        StatementSyntax? last = statement.Statement is BlockSyntax block ? block.Statements.LastOrDefault() : statement.Statement;

        string? jump = last switch
        {
            ReturnStatementSyntax => "return",
            ThrowStatementSyntax => "throw",
            ContinueStatementSyntax => "continue",
            BreakStatementSyntax => "break",
            _ => null,
        };

        if (jump is not null)
        {
            context.Report(RuleList.ElseAfterJump, statement.Else.ElseKeyword.GetLocation(), jump);
        }
    }

    private static void AnalyzeArguments(RuleContext context)
    {
        var list = (ArgumentListSyntax)context.Node;
        if (list.Arguments.Count < 2)
        {
            return;
        }

        foreach (ArgumentSyntax argument in list.Arguments.Where(IsUnnamedLiteral))
        {
            context.Report(RuleList.UnnamedLiteral, argument.GetLocation(), argument.Expression.ToString());
        }
    }

    private static bool IsUnnamedLiteral(ArgumentSyntax argument)
    {
        return argument.NameColon is null
            && argument.Expression.Kind()
                is SyntaxKind.TrueLiteralExpression or SyntaxKind.FalseLiteralExpression or SyntaxKind.NullLiteralExpression;
    }

    /// <summary>A switch expression, an initializer or a call chain may span lines; a condition goes into a block body.</summary>
    private static void AnalyzeArrow(RuleContext context)
    {
        var arrow = (ArrowExpressionClauseSyntax)context.Node;
        ExpressionSyntax inner = Unwrap(arrow.Expression);
        bool isBranching = inner is ConditionalExpressionSyntax || IsLogical(inner);
        if (isBranching && SpansLines(arrow.Expression))
        {
            context.Report(RuleList.MultiLineConditionBody, arrow.Expression.GetLocation());
        }
    }

    private static void AnalyzeClass(RuleContext context)
    {
        var type = (ClassDeclarationSyntax)context.Node;
        bool isOpen = !type.Modifiers.Any(SyntaxKind.SealedKeyword) && !type.Modifiers.Any(SyntaxKind.AbstractKeyword);
        if (isOpen && type.Members.OfType<MethodDeclarationSyntax>().Any(IsTestMethod))
        {
            context.Report(RuleList.UnsealedTestClass, type.Identifier.GetLocation(), type.Identifier.Text);
        }
    }

    private static void AnalyzeParameter(RuleContext context)
    {
        var parameter = (ParameterSyntax)context.Node;
        if (parameter.Default is null || IsInOverride(parameter))
        {
            return;
        }

        bool isCallerInfo = parameter.AttributeLists
            .SelectMany(l => l.Attributes)
            .Any(a => s_callerInfoAttributes.Contains(AttributeName(a.Name.ToString())));

        if (!isCallerInfo)
        {
            context.Report(RuleList.ParameterDefault, parameter.Identifier.GetLocation(), parameter.Identifier.Text);
        }
    }

    // An override keeps the default of the base member: S1006 requires it, and the caller does not see the override.
    private static bool IsInOverride(ParameterSyntax parameter) =>
        parameter.Parent?.Parent is MemberDeclarationSyntax member && member.Modifiers.Any(SyntaxKind.OverrideKeyword);

    /// <summary>Reads the /// lines of the comment trivia, so that it works whether or not the compiler parses doc comments.</summary>
    private static void AnalyzeSummaries(RuleContext context)
    {
        SourceText text = context.Node.SyntaxTree.GetText();
        int start = -1;
        int count = 0;
        int previous = -2;
        foreach (TextLine line in DocCommentLines(context.Node, text))
        {
            string content = line.ToString().Trim();
            bool isNextLine = line.LineNumber == previous + 1;
            previous = line.LineNumber;
            if (!content.StartsWith("///", StringComparison.Ordinal) || !isNextLine)
            {
                start = -1;
            }

            if (content.Contains("<summary>"))
            {
                start = line.LineNumber;
                count = 0;
            }

            if (start < 0)
            {
                continue;
            }

            count += HasSummaryText(content) ? 1 : 0;
            if (content.Contains("</summary>"))
            {
                ReportLongSummary(context, text, start, count);
                start = -1;
            }
        }
    }

    private static IEnumerable<TextLine> DocCommentLines(SyntaxNode root, SourceText text)
    {
        return root.DescendantTrivia()
            .Where(IsDocComment)
            .SelectMany(t => Enumerable.Range(text.Lines.GetLineFromPosition(t.SpanStart).LineNumber, LineCount(t, text)))
            .Distinct()
            .Select(n => text.Lines[n]);
    }

    /// <summary>Without documentation mode, the parser gives a /// line as a plain comment.</summary>
    private static bool IsDocComment(SyntaxTrivia trivia)
    {
        if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
        {
            return true;
        }

        return trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && trivia.ToString().StartsWith("///", StringComparison.Ordinal);
    }

    private static int LineCount(SyntaxTrivia trivia, SourceText text)
    {
        int first = text.Lines.GetLineFromPosition(trivia.SpanStart).LineNumber;
        int last = text.Lines.GetLineFromPosition(Math.Max(trivia.Span.End - 1, trivia.SpanStart)).LineNumber;
        return last - first + 1;
    }

    private static bool HasSummaryText(string line) =>
        line.Replace("///", "").Replace("<summary>", "").Replace("</summary>", "").Trim().Length > 0;

    private static void ReportLongSummary(RuleContext context, SourceText text, int start, int count)
    {
        if (count <= MaxSummaryLines)
        {
            return;
        }

        var location = Location.Create(context.Node.SyntaxTree, text.Lines[start].Span);
        context.Report(RuleList.LongSummary, location, count);
    }

    private static void AnalyzeTopLevelTypes(RuleContext context)
    {
        SyntaxNode root = context.Node;
        foreach (MemberDeclarationSyntax extra in TopLevelTypes(root).Skip(1))
        {
            SyntaxToken name = extra switch
            {
                BaseTypeDeclarationSyntax type => type.Identifier,
                DelegateDeclarationSyntax @delegate => @delegate.Identifier,
                _ => extra.GetFirstToken(),
            };

            context.Report(RuleList.TopLevelTypes, name.GetLocation(), name.Text);
        }
    }
}
