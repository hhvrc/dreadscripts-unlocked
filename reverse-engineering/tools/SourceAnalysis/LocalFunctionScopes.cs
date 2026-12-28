using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceAnalysis;

// ILSpy can declare a local function in the wrong block when its captures come from more than one
// scope: too deep for a later call, or outside the block that declares a captured variable. The
// second case also leaves the name of the closure parameter behind, as in `closure.captured`.
// Move the declaration to the block that makes every name resolve.
internal static class LocalFunctionScopes
{
    sealed record Move(LocalFunctionStatementSyntax Function, BlockSyntax Target);

    public static CSharpCompilation Repair(CSharpCompilation compilation)
    {
        // A move can expose the next one, but each settles at least one name.
        for (int round = 0; round < 8; round++)
        {
            var before = compilation;
            foreach (var group in compilation.GetDiagnostics().Where(d => d.Id == "CS0103" && d.Location.IsInSource)
                         .GroupBy(d => d.Location.SourceTree!))
                compilation = RepairTree(compilation, group.Key, group);
            if (compilation == before)
                break;
        }
        return compilation;
    }

    static CSharpCompilation RepairTree(CSharpCompilation compilation, SyntaxTree tree, IEnumerable<Diagnostic> errors)
    {
        var unresolved = errors.Select(d => tree.GetRoot().FindNode(d.Location.SourceSpan, getInnermostNodeForTie: true))
            .OfType<IdentifierNameSyntax>();
        foreach (var member in unresolved.GroupBy(n => n.Ancestors().OfType<MemberDeclarationSyntax>().First()))
        {
            var changes = new List<TextChange>();
            var moves = PlaceCaptures(member.Key, member, changes) ?? Widen(member.Key, member);
            if (moves is null || moves.Count == 0 || moves.Any(m => !CanMove(m.Function)))
                continue;
            var text = tree.GetText();
            foreach (var move in moves)
            {
                var own = changes.Where(c => move.Function.Span.Contains(c.Span)).ToList();
                changes.RemoveAll(own.Contains);
                changes.AddRange(Relocate(text, move, own));
            }
            var fixedTree = tree.WithChangedText(text.WithChanges(changes.OrderBy(c => c.Span.Start)));
            var candidate = compilation.ReplaceSyntaxTree(tree, fixedTree);
            if (Errors(candidate, fixedTree) < Errors(compilation, tree)
                && moves.All(m => SameBindings(compilation, tree, candidate, fixedTree, member.Key, m.Function)))
                return candidate;
        }
        return compilation;
    }

    /// <summary>`closure.captured` in a local function: move it to the block declaring `captured`.</summary>
    static List<Move>? PlaceCaptures(SyntaxNode member, IEnumerable<IdentifierNameSyntax> names, List<TextChange> changes)
    {
        var target = new Dictionary<LocalFunctionStatementSyntax, BlockSyntax>();
        foreach (var name in names)
        {
            if (name.Parent is not MemberAccessExpressionSyntax access || access.Expression != name
                || name.FirstAncestorOrSelf<LocalFunctionStatementSyntax>() is not { } function)
                continue;
            var declared = member.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                .Where(v => v.Identifier.ValueText == access.Name.Identifier.ValueText).ToList();
            if (declared is not [{ Parent.Parent: LocalDeclarationStatementSyntax { Parent: BlockSyntax block } }]
                || function.Span.Contains(block.Span))
                return null;
            changes.Add(new TextChange(TextSpan.FromBounds(access.SpanStart, access.Name.SpanStart), ""));
            target[function] = target.TryGetValue(function, out var known) ? Inner(known, block) ?? known : block;
        }
        if (target.Count == 0)
            return null;
        // A caller left outside the new block has to follow, to where it is called itself.
        var pending = new Queue<LocalFunctionStatementSyntax>(target.Keys);
        while (pending.TryDequeue(out var function))
            foreach (var use in Uses(member, function).Where(u => !target[function].Span.Contains(u.Span)))
            {
                if (use.Ancestors().OfType<LocalFunctionStatementSyntax>().LastOrDefault() is not { } caller)
                    return null;
                if (target.TryGetValue(caller, out var placed))
                {
                    if (!target[function].Span.Contains(placed.Span))
                        return null;
                    continue;
                }
                var calls = Uses(member, caller).Where(u => !caller.Span.Contains(u.Span)).ToList();
                if (calls.Count == 0 || CommonBlock(calls) is not { } block || !target[function].Span.Contains(block.Span))
                    return null;
                target[caller] = block;
                pending.Enqueue(caller);
            }
        return target.Select(t => new Move(t.Key, t.Value)).ToList();
    }

    /// <summary>A call outside the declaring block: move the function out to the block they share.</summary>
    static List<Move>? Widen(SyntaxNode member, IEnumerable<IdentifierNameSyntax> names)
    {
        foreach (var name in names)
        {
            var functions = member.DescendantNodes().OfType<LocalFunctionStatementSyntax>()
                .Where(f => f.Identifier.ValueText == name.Identifier.ValueText).ToList();
            if (functions is [var function] && CommonBlock([function, name]) is { } block && block != function.Parent)
                return [new Move(function, block)];
        }
        return null;
    }

    static List<IdentifierNameSyntax> Uses(SyntaxNode member, LocalFunctionStatementSyntax function) =>
        member.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(n => n.Identifier.ValueText == function.Identifier.ValueText).ToList();

    static BlockSyntax? Inner(BlockSyntax a, BlockSyntax b) =>
        a.Span.Contains(b.Span) ? b : b.Span.Contains(a.Span) ? a : null;

    static BlockSyntax? CommonBlock(IReadOnlyList<SyntaxNode> nodes) => nodes[0].Ancestors().OfType<BlockSyntax>()
        .FirstOrDefault(b => nodes.All(n => b.Span.Contains(n.Span)));

    // Reindenting must not change a literal.
    static bool CanMove(LocalFunctionStatementSyntax function) => function.Parent is BlockSyntax
        && function.DescendantTokens().All(t => !t.Text.Contains('\n'));

    static IEnumerable<TextChange> Relocate(SourceText text, Move move, List<TextChange> own)
    {
        var first = text.Lines.GetLineFromPosition(move.Function.SpanStart);
        var last = text.Lines.GetLineFromPosition(move.Function.Span.End);
        var close = text.Lines.GetLineFromPosition(move.Target.CloseBraceToken.SpanStart);
        var span = TextSpan.FromBounds(first.Start, last.EndIncludingLineBreak);
        var body = text.ToString(span);
        foreach (var change in own.OrderByDescending(c => c.Span.Start))
            body = body.Remove(change.Span.Start - span.Start, change.Span.Length);
        string from = Indent(first), to = Indent(close) + "\t";
        body = string.Join('\n', body.Split('\n').Select(l => l.StartsWith(from, StringComparison.Ordinal) ? to + l[from.Length..] : l));
        yield return new TextChange(span, "");
        yield return new TextChange(new TextSpan(close.Start, 0), body);

        static string Indent(TextLine line) => string.Concat(line.ToString().TakeWhile(char.IsWhiteSpace));
    }

    static int Errors(CSharpCompilation compilation, SyntaxTree tree) =>
        compilation.GetSemanticModel(tree).GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error);

    // Every name that resolved before the move must still mean the same thing.
    static bool SameBindings(CSharpCompilation oldCompilation, SyntaxTree oldTree, CSharpCompilation newCompilation,
        SyntaxTree newTree, MemberDeclarationSyntax member, LocalFunctionStatementSyntax function)
    {
        int index = oldTree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>().ToList().IndexOf(member);
        var after = newTree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>().ElementAt(index)
            .DescendantNodes().OfType<LocalFunctionStatementSyntax>()
            .Single(f => f.Identifier.ValueText == function.Identifier.ValueText);
        var left = Bindings(newCompilation.GetSemanticModel(newTree), after);
        return Bindings(oldCompilation.GetSemanticModel(oldTree), function).All(left.Remove);

        static List<string> Bindings(SemanticModel model, SyntaxNode node) => node.DescendantNodes()
            .OfType<SimpleNameSyntax>().Select(n => (n, model.GetSymbolInfo(n).Symbol)).Where(p => p.Symbol != null)
            .Select(p => $"{p.n} {p.Symbol!.Kind} {p.Symbol.ToDisplayString()}").ToList();
    }
}
