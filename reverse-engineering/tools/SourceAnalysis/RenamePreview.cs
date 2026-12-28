using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SourceAnalysis;

internal static class RenamePreview
{
    // Use symbols from the unchanged compilation for all edits, including extension calls.
    static string TypeKey(INamedTypeSymbol t) => t.ContainingType is { } parent
        ? TypeKey(parent) + "/" + t.MetadataName
        : (t.ContainingNamespace.IsGlobalNamespace ? "" : t.ContainingNamespace.ToDisplayString() + ".") + t.MetadataName;

    static string? Key(ISymbol? symbol)
    {
        if (symbol is IMethodSymbol method)
        {
            if (method.MethodKind is MethodKind.Constructor or MethodKind.Destructor)
                symbol = method.ContainingType;
            else if (method.MethodKind == MethodKind.LocalFunction)
                return null;
            else
                symbol = method.ReducedFrom ?? method;
        }
        return symbol switch
        {
            INamedTypeSymbol type => TypeKey(type),
            IMethodSymbol or IFieldSymbol or IPropertySymbol or IEventSymbol when symbol.ContainingType != null
                => TypeKey(symbol.ContainingType) + "::" + symbol.Name,
            _ => null
        };
    }

    // Replacing identifiers preserves the syntax node order but shifts character offsets.
    // Match source declarations by their ordinal, even for overloads on the same line.
    static string Binding(ISymbol? symbol, Dictionary<SyntaxTree, Dictionary<int, int>> indices)
    {
        if (symbol is IMethodSymbol { ReducedFrom: { } extension }) symbol = extension;
        if (symbol == null) return "<unbound>";
        symbol = symbol.OriginalDefinition;
        if (symbol.DeclaringSyntaxReferences.FirstOrDefault() is not { } decl)
            return symbol.GetDocumentationCommentId() ?? symbol.ToDisplayString();
        var tree = decl.SyntaxTree;
        if (!indices.TryGetValue(tree, out var index))
        {
            index = tree.GetRoot().DescendantTokens().Select(t => t.SpanStart).Distinct()
                .Select((pos, i) => (pos, i)).ToDictionary(x => x.pos, x => x.i);
            indices[tree] = index;
        }
        return $"{tree.FilePath}#{index[decl.Span.Start]}";
    }

    internal static IEnumerable<string> Rebound(CSharpCompilation before, CSharpCompilation after,
                                               IEnumerable<string> changed)
    {
        var names = changed.ToHashSet();
        var positions = new Dictionary<SyntaxTree, Dictionary<int, int>>();
        foreach (var (a, b) in before.SyntaxTrees.Zip(after.SyntaxTrees))
        {
            var oldModel = before.GetSemanticModel(a);
            var newModel = after.GetSemanticModel(b);
            var original = a.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>();
            var updated = b.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>();
            foreach (var (left, right) in original.Zip(updated))
            {
                if (!names.Contains(right.Identifier.ValueText)) continue;
                var oldSymbol = oldModel.GetSymbolInfo(left).Symbol;
                var newSymbol = newModel.GetSymbolInfo(right).Symbol;
                if (Binding(oldSymbol, positions) != Binding(newSymbol, positions))
                    yield return $"{a.FilePath}:{left.GetLocation().GetLineSpan().StartLinePosition.Line + 1} "
                        + $"{oldSymbol} -> {newSymbol}";
            }
        }
    }

    // Verify the resulting declaration counts by owner. Shared overload names need
    // one declaration per token, not just a hit for the first overload.
    internal static string[] Missing(CSharpCompilation compilation, string[] expected)
    {
        var remaining = expected.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is not (BaseTypeDeclarationSyntax or MethodDeclarationSyntax or PropertyDeclarationSyntax
                    or VariableDeclaratorSyntax or DelegateDeclarationSyntax or EventDeclarationSyntax
                    or EnumMemberDeclarationSyntax)) continue;
                if (Key(model.GetDeclaredSymbol(node)) is string key && remaining.TryGetValue(key, out int n) && n > 0)
                    remaining[key] = n - 1;
            }
        }
        return remaining.SelectMany(pair => Enumerable.Repeat(pair.Key, pair.Value)).Order().ToArray();
    }

    internal static CSharpCompilation Apply(CSharpCompilation original, Dictionary<string, string> names,
                                           out string[] missing)
    {
        var pending = names.Keys.ToHashSet();
        var identifiers = names.Keys.Select(k => k.Split('/', '.', ':').Last()).ToHashSet();
        var result = original;
        foreach (var tree in original.SyntaxTrees)
        {
            var model = original.GetSemanticModel(tree);
            var root = tree.GetRoot();
            var edits = new Dictionary<SyntaxToken, string>();
            foreach (var token in root.DescendantTokens())
            {
                if (!token.IsKind(SyntaxKind.IdentifierToken) || !identifiers.Contains(token.ValueText))
                    continue;
                var node = token.Parent!;
                var symbol = node is SimpleNameSyntax ? model.GetSymbolInfo(node).Symbol : model.GetDeclaredSymbol(node);
                if (symbol == null || !SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, original.Assembly)
                    || Key(symbol) is not string key || !names.TryGetValue(key, out var replacement))
                    continue;
                if (node is not SimpleNameSyntax) pending.Remove(key);
                edits[token] = replacement;
            }
            if (edits.Count == 0) continue;
            var updated = root.ReplaceTokens(edits.Keys, (token, _) =>
                SyntaxFactory.Identifier(token.LeadingTrivia, edits[token], token.TrailingTrivia));
            result = result.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(updated, tree.Options));
        }
        missing = pending.Order().ToArray();
        return result;
    }
}
