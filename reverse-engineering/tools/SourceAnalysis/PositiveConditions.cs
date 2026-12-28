using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace SourceAnalysis;

internal static class PositiveConditions
{
    public static CSharpCompilation Rewrite(CSharpCompilation compilation)
    {
        var result = compilation;
        foreach (var tree in compilation.SyntaxTrees)
        {
            var root = tree.GetRoot();
            var model = compilation.GetSemanticModel(tree);
            var targets = root.DescendantNodes().OfType<ConditionalExpressionSyntax>()
                .Where(node => Negation(node.Condition) != null && !node.ContainsDiagnostics &&
                    !node.DescendantTrivia().Any(t => !t.IsKind(SyntaxKind.WhitespaceTrivia) &&
                        !t.IsKind(SyntaxKind.EndOfLineTrivia)));
            var updated = root.ReplaceNodes(targets, (original, current) =>
            {
                var condition = original.Condition;
                var rewritten = current.Condition;
                bool swap = false;
                while (Negation(condition) is { } negation &&
                    model.GetOperation(negation) is IUnaryOperation
                    {
                        OperatorKind: UnaryOperatorKind.Not, OperatorMethod: null, IsLifted: false,
                        Operand.Type.SpecialType: SpecialType.System_Boolean
                    } && model.GetTypeInfo(negation.Operand).Type?.SpecialType == SpecialType.System_Boolean)
                {
                    condition = negation.Operand;
                    rewritten = Negation(rewritten)!.Operand;
                    swap = !swap;
                }
                if (condition == original.Condition) return current;
                var expression = current.WithCondition(rewritten.WithTriviaFrom(current.Condition));
                return swap ? expression
                    .WithWhenTrue(current.WhenFalse.WithTriviaFrom(current.WhenTrue))
                    .WithWhenFalse(current.WhenTrue.WithTriviaFrom(current.WhenFalse)) : expression;
            });
            // ILSpy puts a space after each switch arm comma even at the end
            // of a line. Only remove that trivia, never whitespace inside literals.
            var separators = updated.DescendantNodes().OfType<SwitchExpressionSyntax>()
                .SelectMany(expression => expression.Arms.GetSeparators())
                .Where(token => token.TrailingTrivia.Count == 2 &&
                    token.TrailingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia) &&
                    token.TrailingTrivia[1].IsKind(SyntaxKind.EndOfLineTrivia));
            updated = updated.ReplaceTokens(separators, (_, token) => token.WithTrailingTrivia(token.TrailingTrivia[1]));
            if (updated == root) continue;
            // Validate the actual text, including token boundaries and nested conditionals.
            var parsed = tree.WithChangedText(SourceText.From(updated.ToFullString(), tree.Encoding));
            if (updated.IsEquivalentTo(parsed.GetRoot()))
                result = result.ReplaceSyntaxTree(tree, parsed);
        }
        return result;
    }

    static PrefixUnaryExpressionSyntax? Negation(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax group) expression = group.Expression;
        return expression.IsKind(SyntaxKind.LogicalNotExpression) ? (PrefixUnaryExpressionSyntax)expression : null;
    }
}
