using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceAnalysis;

// Limit repairs to compiler errors with a unique binding in this compilation.
internal static class GeneratedBindings
{
    static readonly SymbolEqualityComparer Symbols = SymbolEqualityComparer.Default;

    public static CSharpCompilation Repair(CSharpCompilation compilation)
    {
        var result = compilation;
        var errors = compilation.GetDiagnostics().Where(d => d.Location.IsInSource &&
            d.Id is "CS0538" or "CS1678" or "CS0165" or "CS0177");
        foreach (var group in errors.GroupBy(d => d.Location.SourceTree!))
        {
            var tree = group.Key;
            var model = compilation.GetSemanticModel(tree);
            var text = tree.GetText();
            var changes = new HashSet<TextChange>();
            foreach (var diagnostic in group)
            {
                var node = tree.GetRoot().FindToken(diagnostic.Location.SourceSpan.Start).Parent!;
                switch (diagnostic.Id)
                {
                    case "CS0538": RestoreOverride(model, node, changes); break;
                    case "CS1678": AdaptDelegate(model, node, changes); break;
                    case "CS0165": RestoreCapture(model, node, changes); break;
                    case "CS0177": LiftEntryAssignment(model, node, changes); break;
                }
            }
            if (changes.Count > 0)
                result = result.ReplaceSyntaxTree(tree, tree.WithChangedText(text.WithChanges(
                    changes.OrderBy(c => c.Span.Start))));
        }
        return result;
    }

    // The compiler considers every switch arm on the first iteration. Move the
    // entry store only if both state locals prove the entry case runs exactly once.
    static void LiftEntryAssignment(SemanticModel model, SyntaxNode node, HashSet<TextChange> edits)
    {
        if (node.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.Body is not { } body ||
            body.Statements is not [LocalDeclarationStatementSyntax seed, LocalDeclarationStatementSyntax temp,
                WhileStatementSyntax { Statement: BlockSyntax outer } loop] ||
            !loop.Condition.IsKind(SyntaxKind.TrueLiteralExpression) ||
            outer.Statements is not [LocalDeclarationStatementSyntax copy, WhileStatementSyntax inner] ||
            !inner.Condition.IsKind(SyntaxKind.TrueLiteralExpression) ||
            inner.Statement is not BlockSyntax block ||
            block.Statements.OfType<SwitchStatementSyntax>().FirstOrDefault() is not { } dispatch ||
            dispatch.Expression is not IdentifierNameSyntax key ||
            seed.Declaration.Variables is not [{ Initializer.Value: LiteralExpressionSyntax { Token.Value: int start } } initial] ||
            copy.Declaration.Variables is not [{ Initializer.Value: IdentifierNameSyntax from } current] ||
            model.GetDeclaredSymbol(initial) is not ILocalSymbol { Type.SpecialType: SpecialType.System_Int32 } first ||
            model.GetDeclaredSymbol(current) is not ILocalSymbol { Type.SpecialType: SpecialType.System_Int32 } second ||
            !Symbols.Equals(model.GetSymbolInfo(from).Symbol, first) ||
            !Symbols.Equals(model.GetSymbolInfo(key).Symbol, second) ||
            temp.Declaration.Variables is not [{ Initializer.Value: DefaultExpressionSyntax zero } variable] ||
            model.GetDeclaredSymbol(variable) is not ILocalSymbol { Type.SpecialType: SpecialType.System_UInt32 } ||
            model.GetTypeInfo(zero).Type?.SpecialType != SpecialType.System_UInt32 ||
            block.Statements.SkipWhile(s => s != dispatch).Skip(1).Any(s => s is not BreakStatementSyntax) ||
            !block.Statements.TakeWhile(s => s != dispatch).All(s => s is LocalDeclarationStatementSyntax local &&
                local.Declaration.Variables.All(v => v.Initializer == null)))
            return;

        var entry = dispatch.Sections.FirstOrDefault(s => s.Labels is [CaseSwitchLabelSyntax label] &&
            model.GetConstantValue(label.Value).Value is int value && value == start);
        if (entry?.Statements.FirstOrDefault() is not ExpressionStatementSyntax {
                Expression: AssignmentExpressionSyntax { Left: IdentifierNameSyntax target, Right: LiteralExpressionSyntax rhs } store
            } statement || !store.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
            !rhs.IsKind(SyntaxKind.NullLiteralExpression) ||
            model.GetSymbolInfo(target).Symbol is not IParameterSymbol { RefKind: RefKind.Out, Type.IsReferenceType: true } ||
            dispatch.DescendantNodes().OfType<GotoStatementSyntax>().Any(g =>
                g.IsKind(SyntaxKind.GotoCaseStatement) && model.GetConstantValue(g.Expression!).Value is int n && n == start))
            return;

        foreach (var id in body.DescendantNodes().OfType<IdentifierNameSyntax>()) {
            if (id == from || id == key) continue;
            var symbol = model.GetSymbolInfo(id).Symbol;
            if (!Symbols.Equals(symbol, first) && !Symbols.Equals(symbol, second)) continue;
            if (id.Parent is not AssignmentExpressionSyntax { Right: LiteralExpressionSyntax { Token.Value: int next } } a ||
                a.Left != id || !a.IsKind(SyntaxKind.SimpleAssignmentExpression) || next == start)
                return;
        }
        var text = body.SyntaxTree.GetText();
        var line = text.Lines.GetLineFromPosition(loop.SpanStart);
        var indent = text.ToString(TextSpan.FromBounds(line.Start, loop.SpanStart));
        var separator = string.IsNullOrWhiteSpace(indent)
            ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak)) + indent : " ";
        edits.Add(new TextChange(new TextSpan(loop.SpanStart, 0), statement + separator));
        var original = text.Lines.GetLineFromPosition(statement.SpanStart);
        edits.Add(new TextChange(original.ToString().Trim() == statement.ToString()
            ? original.SpanIncludingLineBreak : statement.Span, ""));
    }

    static void RestoreOverride(SemanticModel model, SyntaxNode node, HashSet<TextChange> edits)
    {
        var spec = node.FirstAncestorOrSelf<ExplicitInterfaceSpecifierSyntax>();
        if (spec?.Parent is not MemberDeclarationSyntax member ||
            model.GetSymbolInfo(spec.Name).Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } parent ||
            model.GetDeclaredSymbol(member) is not { } derived ||
            !Symbols.Equals(derived.ContainingType.BaseType, parent) ||
            !Symbols.Equals(derived.ContainingAssembly, parent.ContainingAssembly))
            return;

        SyntaxToken name;
        TypeSyntax returns;
        if (member is MethodDeclarationSyntax { ParameterList.Parameters.Count: 0, TypeParameterList: null } m)
            (name, returns) = (m.Identifier, m.ReturnType);
        else if (member is PropertyDeclarationSyntax { ExpressionBody: not null } p)
            (name, returns) = (p.Identifier, p.Type);
        else return;

        // ILSpy escapes the qualified metadata name of the abstract slot.
        var matches = parent.GetMembers().Where(s => s.IsAbstract && !s.IsStatic &&
            s.DeclaredAccessibility == Accessibility.Internal &&
            s.Name.EndsWith("_002E" + name.ValueText, StringComparison.Ordinal) &&
            (member is MethodDeclarationSyntax
                ? s is IMethodSymbol { Parameters.Length: 0, Arity: 0 } method &&
                  Symbols.Equals(method.ReturnType, model.GetTypeInfo(returns).Type)
                : s is IPropertySymbol { SetMethod: null } property &&
                  Symbols.Equals(property.Type, model.GetTypeInfo(returns).Type))).ToArray();
        if (matches.Length != 1) return;
        edits.Add(new TextChange(new TextSpan(returns.SpanStart, 0), "internal override "));
        edits.Add(new TextChange(TextSpan.FromBounds(spec.SpanStart, name.Span.End), matches[0].Name));
    }

    static void AdaptDelegate(SemanticModel model, SyntaxNode node, HashSet<TextChange> edits)
    {
        if (node.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is not
                { ParameterList.Parameters.Count: 1, Parent: CastExpressionSyntax cast } anon ||
            model.GetTypeInfo(cast.Type).Type is not INamedTypeSymbol
                { DelegateInvokeMethod: { Parameters.Length: 1 } invoke } ||
            anon.ParameterList.Parameters[0] is not { Type: { } old, Modifiers.Count: 0 } param ||
            invoke.Parameters[0].RefKind != RefKind.None ||
            model.GetTypeInfo(old).Type is not { } original) return;
        var actual = invoke.Parameters[0].Type;
        var conversion = model.Compilation.ClassifyConversion(actual, original);
        if (!conversion.IsImplicit || !conversion.IsReference) return;

        // Retain the original static type inside the body for overload resolution.
        const string incoming = "capturedArgument";
        if (anon.DescendantTokens().Any(t => t.ValueText == incoming) ||
            model.LookupSymbols(anon.SpanStart, name: incoming).Length != 0) return;
        string type = actual.ToMinimalDisplayString(model, param.SpanStart);
        edits.Add(new TextChange(param.Span, type + " " + incoming));
        var first = anon.Block.Statements.FirstOrDefault();
        var text = anon.SyntaxTree.GetText();
        var line = text.Lines.GetLineFromPosition((first ?? (SyntaxNode)anon.Block).SpanStart);
        var pad = first == null ? "" : text.ToString(TextSpan.FromBounds(line.Start, first.SpanStart));
        var separator = string.IsNullOrWhiteSpace(pad) && line.EndIncludingLineBreak > line.End
            ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak)) + pad : " ";
        edits.Add(new TextChange(new TextSpan(first?.SpanStart ?? anon.Block.CloseBraceToken.SpanStart, 0),
            $"{old} {param.Identifier.Text} = {incoming};" + separator));
    }

    static void RestoreCapture(SemanticModel model, SyntaxNode node, HashSet<TextChange> edits)
    {
        if (node is not IdentifierNameSyntax id || id.Parent is not AssignmentExpressionSyntax assignment ||
            assignment.Right != id || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
            model.GetSymbolInfo(id).Symbol is not ILocalSymbol { Type: INamedTypeSymbol type } local ||
            type.TypeKind != TypeKind.Class || !type.IsSealed || !type.Name.Contains("DisplayClass") ||
            !type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() ==
                "System.Runtime.CompilerServices.CompilerGeneratedAttribute") ||
            local.DeclaringSyntaxReferences.SingleOrDefault()?.GetSyntax() is not
                VariableDeclaratorSyntax { Initializer: null, Parent: VariableDeclarationSyntax declaration } variable ||
            declaration.Parent?.Parent is not BlockSyntax block ||
            model.GetSymbolInfo(assignment.Left).Symbol is not IFieldSymbol link ||
            !Symbols.Equals(link.Type, type) || link.IsStatic ||
            !link.ContainingType.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() ==
                "System.Runtime.CompilerServices.CompilerGeneratedAttribute") ||
            type.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared)) return;

        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic).ToArray();
        if (fields.Length != 1 || fields[0].IsReadOnly || !fields[0].Type.IsReferenceType ||
            !SyntaxFacts.IsValidIdentifier(fields[0].Name)) return;
        var field = fields[0];
        var candidates = model.LookupSymbols(variable.SpanStart).Where(s => s switch
        {
            ILocalSymbol l => Symbols.Equals(l.Type, field.Type) && l.Name == field.Name &&
                l.DeclaringSyntaxReferences.FirstOrDefault()?.Span.Start < variable.SpanStart,
            IParameterSymbol p => p.RefKind == RefKind.None && Symbols.Equals(p.Type, field.Type),
            _ => false
        }).ToArray();
        if (candidates.Length != 1 || !SyntaxFacts.IsValidIdentifier(candidates[0].Name)) return;
        var capture = candidates[0];
        // Only share a stable reference. Writing through it (for example, adding
        // entries to the same dictionary) is intentional; replacing it is not.
        if (variable.Parent?.Parent is not LocalDeclarationStatementSyntax statement ||
            block.Statements.LastOrDefault() is not { } last) return;
        var flow = model.AnalyzeDataFlow(statement, last);
        if (flow?.Succeeded != true || !flow.Captured.Contains(local, Symbols) ||
            flow.WrittenInside.Contains(capture, Symbols) || flow.WrittenInside.Contains(local, Symbols)) return;
        edits.Add(new TextChange(new TextSpan(variable.Span.End, 0),
            $" = new {declaration.Type} {{ {field.Name} = {capture.Name} }}"));
    }
}
