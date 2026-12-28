using System.Globalization;
using System.Text.Json;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using dnlib.DotNet.Writer;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SourceAnalysis;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "-h" or "--help")
            {
                Console.Error.WriteLine("Usage: SourceAnalysis <calls|transforms|state-machines|closed-loops|closures|methods|diagnostics|patch-caller-check> --in FILE [--out FILE]");
                return args.Length == 0 ? 1 : 0;
            }

            return args[0] switch
            {
                "calls" => ScanCalls(ReadRequiredInput(args, requireOutput: false)),
                "transforms" => ScanTransforms(ReadRequiredInput(args, requireOutput: false)),
                "state-machines" => ScanStateMachines(ReadRequiredInput(args, requireOutput: false)),
                "closures" => ScanClosures(ReadRequiredInput(args, requireOutput: false)),
                "methods" => ScanMethods(ReadRequiredInput(args, requireOutput: false)),
                "diagnostics" => Diagnostics(ReadRequiredInput(args, requireOutput: false).Input),
                "closed-loops" => Diagnostics(ReadRequiredInput(args, requireOutput: false).Input, loops: true),
                "patch-caller-check" => PatchCallerCheck(ReadRequiredInput(args, requireOutput: true)),
                _ => Fail($"unknown command: {args[0]}"),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    private static int Diagnostics(string input, bool loops = false)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(input));
        var root = manifest.RootElement;
        var trees = root.GetProperty("sources").EnumerateObject().Select(source =>
            CSharpSyntaxTree.ParseText(source.Value.GetString()!, path: source.Name));
        var paths = root.GetProperty("references").EnumerateArray().Select(path => path.GetString()!).ToList();
        const string unsafeLibrary = "System.Runtime.CompilerServices.Unsafe.dll";
        if (!paths.Any(path => string.Equals(Path.GetFileName(path), unsafeLibrary, StringComparison.OrdinalIgnoreCase)))
            paths.Add(Path.Combine(AppContext.BaseDirectory, "references", unsafeLibrary));
        var references = paths.Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create(root.GetProperty("assembly").GetString()!,
            trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        if (loops)
            return ClosedLoops(compilation);
        if (root.TryGetProperty("sdkReferences", out var sdk) && sdk.GetBoolean())
        {
            foreach (var tree in compilation.SyntaxTrees)
            {
                var model = compilation.GetSemanticModel(tree);
                var counts = new Dictionary<string, int>();
                foreach (var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
                {
                    var symbol = model.GetSymbolInfo(name).Symbol;
                    if (symbol is IMethodSymbol { ReducedFrom: { } extension }) symbol = extension;
                    if (symbol is not (IMethodSymbol or INamedTypeSymbol or IFieldSymbol or IPropertySymbol or IEventSymbol)
                        || symbol.ContainingAssembly?.Name is not string assembly
                        || !assembly.StartsWith("VRC", StringComparison.OrdinalIgnoreCase)) continue;
                    var id = assembly + ":" + (symbol.OriginalDefinition.GetDocumentationCommentId() ?? symbol.ToDisplayString());
                    counts[id] = counts.GetValueOrDefault(id) + 1;
                }
                Write(new { file = tree.FilePath, counts });
            }
            return 0;
        }
        var original = compilation;
        if (root.TryGetProperty("verifyNames", out var expected))
            Write(new { missing = RenamePreview.Missing(compilation, expected.Deserialize<string[]>()!) });
        if (root.TryGetProperty("renamePreview", out var names) && names.ValueKind == JsonValueKind.Object)
        {
            var proposed = names.Deserialize<Dictionary<string, string>>()!;
            compilation = RenamePreview.Apply(compilation, proposed, out var missing);
            Write(new { missing, rebound = RenamePreview.Rebound(original, compilation, proposed.Values).ToArray() });
        }
        if (root.TryGetProperty("previewAccess", out var preview) && preview.GetBoolean())
            compilation = PreviewGeneratedAccess(compilation);
        if (root.TryGetProperty("repairBindings", out var repair) && repair.GetBoolean())
            compilation = PositiveConditions.Rewrite(GeneratedBindings.Repair(LocalFunctionScopes.Repair(compilation)));
        if (root.TryGetProperty("previewDirectory", out var directory) && directory.GetString() is { } output)
        {
            int index = 0;
            foreach (var tree in compilation.SyntaxTrees.Except(original.SyntaxTrees))
                File.WriteAllText(Path.Combine(output, $"{index++}.json"),
                    JsonSerializer.Serialize(new { path = tree.FilePath, text = tree.GetText().ToString() }));
        }
        // A clean semantic check can still fail during lowering or metadata emission.
        // Discard the result without loading or executing any compiled source.
        var diagnostics = compilation.GetDiagnostics();
        if (!diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
            diagnostics = compilation.Emit(Stream.Null).Diagnostics;
        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity != DiagnosticSeverity.Error)
                continue;
            var span = diagnostic.Location.GetLineSpan();
            Write(new { file = span.Path ?? "", line = diagnostic.Location.IsInSource ?
                span.StartLinePosition.Line + 1 : 0, id = diagnostic.Id,
                message = diagnostic.GetMessage(CultureInfo.InvariantCulture) });
        }
        return 0;
    }

    // A reachable loop can have no normal exit even if a sibling branch returns.
    // Calls may throw or block, so these are review candidates, not proof of a hang.
    private static int ClosedLoops(CSharpCompilation compilation)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var loop in tree.GetRoot().DescendantNodes().OfType<StatementSyntax>())
            {
                var body = loop switch
                {
                    WhileStatementSyntax w => w.Statement,
                    DoStatementSyntax d => d.Statement,
                    ForStatementSyntax f => f.Statement,
                    _ => null
                };
                if (body == null || loop.ContainsDiagnostics) continue;
                var flow = model.AnalyzeControlFlow(loop);
                if (flow is not { Succeeded: true, StartPointIsReachable: true }) continue;
                if (loop is not WhileStatementSyntax wLoop || !LiteralBackEdge(wLoop))
                {
                    if (flow.EndPointIsReachable || flow.ExitPoints.Length != 0) continue;
                    var bodyFlow = model.AnalyzeControlFlow(body);
                    if (bodyFlow is not { Succeeded: true } ||
                        (!bodyFlow.EndPointIsReachable && !bodyFlow.ExitPoints.Any(s => s is ContinueStatementSyntax)))
                        continue;
                }
                if (body.DescendantNodesAndSelf(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                    .Any(n => n is ThrowStatementSyntax or ThrowExpressionSyntax or YieldStatementSyntax))
                    continue;
                var owner = model.GetEnclosingSymbol(loop.SpanStart);
                while (owner is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction })
                    owner = owner.ContainingSymbol;
                var tokens = string.Join(" ", loop.DescendantTokens().Select(t => t.Text));
                Write(new {
                    file = tree.FilePath, line = loop.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    method = owner?.ToDisplayString() ?? EnclosingMethod(loop),
                    fingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                        System.Text.Encoding.UTF8.GetBytes(tokens))),
                    snippet = tokens[..Math.Min(tokens.Length, 150)]
                });
            }
        }
        return 0;
    }

    // Rebind a hypothetical source edit without changing the export or assembly metadata.
    private static CSharpCompilation PreviewGeneratedAccess(CSharpCompilation compilation)
    {
        static bool Generated(ISymbol symbol) => symbol.GetAttributes().Any(a =>
            a.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute");

        var edits = new Dictionary<MethodDeclarationSyntax, SyntaxKind>();
        foreach (var error in compilation.GetDiagnostics())
        {
            if (error.Id is not ("CS0051" or "CS0122") || error.Location.SourceTree is not { } tree)
                continue;
            var model = compilation.GetSemanticModel(tree);
            var node = tree.GetRoot().FindToken(error.Location.SourceSpan.Start).Parent;
            if (error.Id == "CS0051")
            {
                // CS0051 accounts for arrays, type arguments and enclosing type visibility.
                // Only narrow generated helpers. The export stage rechecks every caller.
                var declaration = node?.FirstAncestorOrSelf<MethodDeclarationSyntax>();
                if (declaration != null && model.GetDeclaredSymbol(declaration) is
                    { IsStatic: true, DeclaredAccessibility: Accessibility.Internal } method &&
                    Generated(method))
                    edits[declaration] = SyntaxKind.PrivateKeyword;
                continue;
            }
            // A lifted body in the outer type still calls a nested implementation helper.
            if (node?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } call)
                continue;
            var binding = model.GetSymbolInfo(call);
            if (binding.CandidateReason != CandidateReason.Inaccessible ||
                binding.CandidateSymbols.Length != 1 || binding.CandidateSymbols[0] is not
                IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Private } target ||
                !Generated(target.ContainingType) ||
                !SymbolEqualityComparer.Default.Equals(target.ContainingType.ContainingType,
                    model.GetEnclosingSymbol(call.SpanStart)?.ContainingType))
                continue;
            if (target.OriginalDefinition.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax()
                is MethodDeclarationSyntax helper)
                edits[helper] = SyntaxKind.InternalKeyword;
        }
        foreach (var group in edits.Keys.GroupBy(m => m.SyntaxTree))
        {
            var tree = group.Key;
            var root = tree.GetRoot().ReplaceNodes(group, (original, updated) =>
            {
                var modifiers = updated.Modifiers;
                var old = modifiers.FirstOrDefault(t => t.IsKind(SyntaxKind.PrivateKeyword)
                    || t.IsKind(SyntaxKind.InternalKeyword));
                var token = SyntaxFactory.Token(edits[original]);
                if (old.RawKind != 0)
                    return updated.WithModifiers(modifiers.Replace(old, token.WithTriviaFrom(old)));
                var first = modifiers.First();
                return updated.WithModifiers(modifiers.Replace(first, first.WithLeadingTrivia(SyntaxTriviaList.Empty))
                    .Insert(0, token.WithLeadingTrivia(first.LeadingTrivia).WithTrailingTrivia(SyntaxFactory.Space)));
            });
            var text = root.ToFullString();
            compilation = compilation.ReplaceSyntaxTree(tree,
                CSharpSyntaxTree.ParseText(text, (CSharpParseOptions)tree.Options, tree.FilePath));
        }
        return compilation;
    }

    private static (string Input, string? Output) ReadRequiredInput(string[] args, bool requireOutput)
    {
        if (args.Length < 3)
            throw new ArgumentException("expected --in FILE");

        string? input = null;
        string? output = null;
        for (var i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (option is not ("--in" or "--out"))
                throw new ArgumentException($"invalid argument: {option}");
            if (++i == args.Length)
                throw new ArgumentException($"missing value for {option}");

            if (option == "--in")
            {
                if (input is not null)
                    throw new ArgumentException("--in may only be supplied once");
                input = args[i];
            }
            else
            {
                if (output is not null)
                    throw new ArgumentException("--out may only be supplied once");
                output = args[i];
            }
        }

        if (input is null)
            throw new ArgumentException("missing required --in FILE");
        if (!File.Exists(input))
            throw new FileNotFoundException("input file not found", input);
        if (requireOutput && output is null)
            throw new ArgumentException("missing required --out FILE");
        if (!requireOutput && output is not null)
            throw new ArgumentException("--out is only valid for patch-caller-check");
        if (output is not null && !Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(output))!))
            throw new DirectoryNotFoundException($"output directory does not exist: {Path.GetDirectoryName(Path.GetFullPath(output))}");

        return (Path.GetFullPath(input), output is null ? null : Path.GetFullPath(output));
    }

    private static int ScanCalls((string Input, string? Output) files)
    {
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(files.Input), path: files.Input);
        foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (invocation.Expression is not MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } access
                || !IsModuleReceiver(access.Expression)
                || !IsSmethod(generic.Identifier.ValueText)
                || generic.TypeArgumentList.Arguments.Count != 1
                || invocation.ArgumentList.Arguments.Count != 1
                || !TryInteger(invocation.ArgumentList.Arguments[0].Expression, out var key))
            {
                continue;
            }

            Write(new
            {
                spanStart = invocation.SpanStart,
                spanLength = invocation.Span.Length,
                method = generic.Identifier.ValueText,
                key,
            });
        }
        return 0;
    }

    private static bool IsModuleReceiver(ExpressionSyntax receiver) =>
        receiver switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText == "_003CModule_003E",
            AliasQualifiedNameSyntax
            {
                Alias.Identifier.ValueText: "global",
                Name.Identifier.ValueText: "_003CModule_003E",
            } => true,
            _ => false,
        };

    private static bool IsSmethod(string name) =>
        name.StartsWith("smethod_", StringComparison.Ordinal)
        && name.Length > "smethod_".Length
        && name["smethod_".Length..].All(char.IsAsciiDigit);

    private static int ScanTransforms((string Input, string? Output) files)
    {
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(files.Input), path: files.Input);
        foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                     .Where(method => IsSmethod(method.Identifier.ValueText)))
        {
            var transform = method.DescendantNodes(ShouldDescend)
                .OfType<AssignmentExpressionSyntax>()
                .Select(ExtractTransform)
                .FirstOrDefault(transform => transform is not null);
            if (transform is not null)
                Write(new { method = method.Identifier.ValueText, a = transform.A, b = transform.B });
        }
        return 0;
    }

    private static Transform? ExtractTransform(AssignmentExpressionSyntax assignment)
    {
        if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            || assignment.Left is not IdentifierNameSyntax { Identifier.ValueText: "id" })
        {
            return null;
        }

        var expression = Unwrap(assignment.Right);
        if (expression is not BinaryExpressionSyntax { RawKind: (int)SyntaxKind.ExclusiveOrExpression } xor
            || !TryInteger(Unwrap(xor.Right), out var b))
        {
            return null;
        }

        var multiply = Unwrap(xor.Left);
        if (multiply is not BinaryExpressionSyntax { RawKind: (int)SyntaxKind.MultiplyExpression } product
            || !IsId(Unwrap(product.Left))
            || !TryInteger(Unwrap(product.Right), out var a))
        {
            return null;
        }

        return new Transform(a, b);
    }

    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            expression = expression switch
            {
                ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression,
                CastExpressionSyntax cast => cast.Expression,
                CheckedExpressionSyntax checkedExpression => checkedExpression.Expression,
                _ => expression,
            };
            if (expression is not ParenthesizedExpressionSyntax
                and not CastExpressionSyntax
                and not CheckedExpressionSyntax)
            {
                return expression;
            }
        }
    }

    private static bool IsId(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax { Identifier.ValueText: "id" };

    // A constant switch can jump out of the inner loop and straight back
    // into it. Both Roslyn loop regions then have syntactic exit points.
    private static bool LiteralBackEdge(WhileStatementSyntax loop)
    {
        if (!loop.Condition.IsKind(SyntaxKind.TrueLiteralExpression) ||
            loop.Parent is not BlockSyntax parent || loop.Statement is not BlockSyntax body ||
            body.Statements.SkipWhile(s => s is ExpressionStatementSyntax).FirstOrDefault()
                is not SwitchStatementSyntax dispatch || !TryInteger(dispatch.Expression, out var state))
            return false;
        var labels = dispatch.Sections.SelectMany(s => s.Labels).ToArray();
        if (labels.Any(l => l is not DefaultSwitchLabelSyntax && LabelValue(l) is not long))
            return false;
        var selected = labels.FirstOrDefault(l => LabelValue(l) is long n && n == state)
            ?? labels.OfType<DefaultSwitchLabelSyntax>().FirstOrDefault();
        if (selected?.Parent is not SwitchSectionSyntax section ||
            section.Statements.FirstOrDefault() is not GotoStatementSyntax { Expression: IdentifierNameSyntax target } jump ||
            !jump.IsKind(SyntaxKind.GotoStatement))
            return false;
        foreach (var previous in parent.Statements.TakeWhile(s => s != loop).Reverse())
        {
            if (previous is LabeledStatementSyntax { Statement: ExpressionStatementSyntax } label)
                return label.Identifier.ValueText == target.Identifier.ValueText;
            if (previous is not ExpressionStatementSyntax) return false;
        }
        return false;
    }

    private static int ScanStateMachines((string Input, string? Output) files)
    {
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(files.Input), path: files.Input);
        foreach (var loop in tree.GetRoot().DescendantNodes().OfType<WhileStatementSyntax>())
        {
            if (!loop.Condition.IsKind(SyntaxKind.TrueLiteralExpression)
                || loop.Statement is not BlockSyntax body)
            {
                continue;
            }

            static bool DefaultContinues(SwitchStatementSyntax statement) =>
                statement.Sections.Any(section => section.Labels.Any(label => label is DefaultSwitchLabelSyntax)
                    && section.Statements is [ContinueStatementSyntax]);

            var dispatcher = body.Statements.OfType<SwitchStatementSyntax>()
                .FirstOrDefault(s => s.Expression is IdentifierNameSyntax || TryInteger(s.Expression, out _)
                    || DefaultContinues(s));
            if (dispatcher == null)
                continue;

            var variable = dispatcher.Expression is IdentifierNameSyntax state ? state.Identifier.ValueText :
                TryInteger(dispatcher.Expression, out _) ? "<literal>" : dispatcher.Expression.ToString();
            var seed = TryInteger(dispatcher.Expression, out var literal) ? literal : FindSeed(loop, variable);
            var cases = dispatcher.Sections.Select(section => DescribeCase(section, variable)).ToList();
            // Falling off a switch that is the entire loop body retries the
            // same local for every unmatched value. Keep unknown inputs distinct
            // from machines whose actual initial value proves a loop.
            var retriesUnmatched = DefaultContinues(dispatcher) || body.Statements.Count == 1 &&
                dispatcher.Sections.SelectMany(s => s.Labels).All(label =>
                    label is CaseSwitchLabelSyntax c && TryInteger(c.Value, out _));
            var verdict = Classify(cases, seed, out var path, retriesUnmatched);
            if (variable == "<literal>" && LiteralBackEdge(loop)) verdict = "LOOPS";
            var line = tree.GetLineSpan(loop.WhileKeyword.Span).StartLinePosition.Line + 1;

            Write(new
            {
                method = EnclosingMethod(loop),
                whileLine = line,
                retriesUnmatched,
                variable,
                seed,
                cases,
                verdict,
                path,
            });
        }
        return 0;
    }

    /// <summary>
    /// Reports every compiler-generated closure type left standing in a decompiled file, and every
    /// place a method still constructs one explicitly.
    ///
    /// A closure the decompiler managed to inline leaves no trace: it becomes a lambda and the type
    /// disappears from the output. So everything this reports is, by construction, a closure that was
    /// NOT inlined -- and the fields it carries say why. A static field of the closure's own type is
    /// obfuscator residue that should have been stripped upstream; an instance field whose type is
    /// another closure is a captured parent scope, which is the shape the decompiler is documented to
    /// give up on. Distinguishing those two is the whole point of the record.
    ///
    /// Purely syntactic and per-file, like the other commands here; joining sites to types and
    /// aggregating across a tree is the caller's job.
    /// </summary>
    /// <summary>
    /// Every method declaration in a file with its line span, so a caller can map changed lines back
    /// to the methods that contain them. Filenames and diff hunks alone cannot answer "which methods
    /// changed" -- a hunk sits inside exactly one method, and only a parser knows which.
    /// </summary>
    private static int ScanMethods((string Input, string? Output) files)
    {
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(files.Input), path: files.Input);
        foreach (var member in tree.GetRoot().DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
        {
            var span = tree.GetLineSpan(member.Span);
            var owner = member.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
            Write(new
            {
                type = owner?.Identifier.ValueText ?? "<none>",
                name = member switch
                {
                    MethodDeclarationSyntax m => m.Identifier.ValueText,
                    ConstructorDeclarationSyntax c => ".ctor",
                    DestructorDeclarationSyntax d => "~" + d.Identifier.ValueText,
                    OperatorDeclarationSyntax o => "operator " + o.OperatorToken.ValueText,
                    ConversionOperatorDeclarationSyntax cv => "operator " + cv.Type,
                    _ => "?",
                },
                startLine = span.StartLinePosition.Line + 1,
                endLine = span.EndLinePosition.Line + 1,
            });
        }
        return 0;
    }

    private static int ScanClosures((string Input, string? Output) files)
    {
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(files.Input), path: files.Input);
        var root = tree.GetRoot();

        foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            var name = type.Identifier.ValueText;
            if (!IsClosureTypeName(name))
                continue;

            var staticSelfRefFields = new List<string>();
            var capturedClosureFields = new List<object>();
            var instanceFields = 0;

            foreach (var field in type.Members.OfType<FieldDeclarationSyntax>())
            {
                var isStatic = field.Modifiers.Any(SyntaxKind.StaticKeyword);
                var typeName = field.Declaration.Type.ToString();
                foreach (var declarator in field.Declaration.Variables)
                {
                    if (isStatic)
                    {
                        // The C# compiler emits exactly one static *readonly* self-reference per
                        // <>c type -- the singleton delegate cache. That one is legitimate and
                        // DisplayClassCleaner deliberately preserves it. Only a writable static
                        // self-reference is obfuscator residue.
                        if (typeName == name && !field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
                            staticSelfRefFields.Add(declarator.Identifier.ValueText);
                        continue;
                    }

                    instanceFields++;
                    if (IsClosureTypeName(typeName))
                        capturedClosureFields.Add(new { field = declarator.Identifier.ValueText, type = typeName });
                }
            }

            Write(new
            {
                kind = "closureType",
                name,
                line = tree.GetLineSpan(type.Identifier.Span).StartLinePosition.Line + 1,
                instanceFields,
                staticSelfRefFields,
                capturedClosureFields,
                delegateTargets = type.Members.OfType<MethodDeclarationSyntax>()
                    .Where(m => !m.Modifiers.Any(SyntaxKind.StaticKeyword))
                    .Select(m => m.Identifier.ValueText)
                    .ToList(),
            });
        }

        foreach (var creation in root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
        {
            var typeName = creation.Type.ToString();
            if (!IsClosureTypeName(typeName))
                continue;

            Write(new
            {
                kind = "constructionSite",
                closureType = typeName,
                method = EnclosingMethod(creation),
                line = tree.GetLineSpan(creation.Span).StartLinePosition.Line + 1,
            });
        }

        return 0;
    }

    /// <summary>
    /// C# names compiler-generated closures &lt;&gt;c__DisplayClassN_M and the static delegate cache
    /// &lt;&gt;c. ILSpy escapes the angle brackets to _003C_003E, so accept both spellings.
    /// </summary>
    private static bool IsClosureTypeName(string name) =>
        name.StartsWith("_003C_003Ec", StringComparison.Ordinal)
        || name.StartsWith("<>c", StringComparison.Ordinal);

    private static long? FindSeed(WhileStatementSyntax loop, string variable)
    {
        if (loop.Parent is not BlockSyntax block)
            return null;
        var index = block.Statements.IndexOf(loop);
        if (index <= 0 || block.Statements[index - 1] is not LocalDeclarationStatementSyntax declaration)
            return null;

        var declarator = declaration.Declaration.Variables
            .SingleOrDefault(v => v.Identifier.ValueText == variable);
        if (declarator?.Initializer is null)
            return null;
        if (TryInteger(declarator.Initializer.Value, out var value))
            return value;
        return declarator.Initializer.Value is DefaultExpressionSyntax
            or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression } ? 0 : null;
    }

    private static CaseResult DescribeCase(SwitchSectionSyntax section, string variable)
    {
        var labels = section.Labels.Select(LabelValue).ToArray();
        var descendants = section.DescendantNodes(ShouldDescend).ToArray();
        var nestedOrConditionalWrite = descendants.Any(node => node is SwitchStatementSyntax)
            || descendants.OfType<VariableDeclaratorSyntax>().Any(d => d.Identifier.ValueText == variable);
        var exits = descendants.Any(node => node is ReturnStatementSyntax or ThrowStatementSyntax);
        var targets = new HashSet<long>();

        foreach (var assignment in descendants.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is not IdentifierNameSyntax left || left.Identifier.ValueText != variable)
                continue;
            if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                || !TryInteger(assignment.Right, out var target)
                || IsConditional(assignment, section))
            {
                nestedOrConditionalWrite = true;
                continue;
            }
            targets.Add(target);
        }

        if (descendants.OfType<PrefixUnaryExpressionSyntax>()
                .Concat<SyntaxNode>(descendants.OfType<PostfixUnaryExpressionSyntax>())
                .Any(node => WritesVariable(node, variable)))
        {
            nestedOrConditionalWrite = true;
        }

        var outcome = nestedOrConditionalWrite || (exits && targets.Count != 0) || targets.Count > 1
            ? "unknown"
            : exits ? "exit"
            : targets.Count == 1 ? "goto"
            : "unknown";
        return new CaseResult(labels, outcome, targets.Count == 1 ? targets.Single() : null);
    }

    private static bool ShouldDescend(SyntaxNode node) =>
        node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax);

    private static bool WritesVariable(SyntaxNode node, string variable) =>
        node switch
        {
            PrefixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } => id.Identifier.ValueText == variable,
            PostfixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } => id.Identifier.ValueText == variable,
            _ => false,
        };

    private static bool IsConditional(SyntaxNode node, SwitchSectionSyntax section) =>
        node.Ancestors().TakeWhile(parent => parent != section).Any(parent =>
            parent is IfStatementSyntax
                or ConditionalExpressionSyntax
                or ForStatementSyntax
                or ForEachStatementSyntax
                or ForEachVariableStatementSyntax
                or WhileStatementSyntax
                or DoStatementSyntax
                or TryStatementSyntax);

    private static object LabelValue(SwitchLabelSyntax label) =>
        label is DefaultSwitchLabelSyntax ? "default"
        : label is CaseSwitchLabelSyntax { Value: var value } && TryInteger(value, out var number) ? number
        : label.ToString();

    private static string EnclosingMethod(SyntaxNode node) =>
        node.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault() switch
        {
            MethodDeclarationSyntax method => method.Identifier.ValueText,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
            DestructorDeclarationSyntax destructor => "~" + destructor.Identifier.ValueText,
            OperatorDeclarationSyntax op => "operator " + op.OperatorToken.ValueText,
            ConversionOperatorDeclarationSyntax conversion => "operator " + conversion.Type,
            _ => "?",
        };

    private static string Classify(IReadOnlyCollection<CaseResult> sections, long? seed, out List<long>? path, bool retriesUnmatched)
    {
        path = seed is null ? null : [];
        if (seed is null)
            return "UNKNOWN";

        var cases = new Dictionary<long, CaseResult>();
        CaseResult? defaultCase = null;
        foreach (var section in sections)
        {
            foreach (var label in section.Labels)
            {
                if (label is long value)
                    cases[value] = section;
                else if (label is string { } text && text == "default")
                    defaultCase = section;
            }
        }

        var seen = new HashSet<long>();
        var state = seed.Value;
        for (var i = 0; i < 512; i++)
        {
            if (!seen.Add(state))
                return "LOOPS";
            path!.Add(state);
            var outcome = cases.GetValueOrDefault(state) ?? defaultCase;
            if (outcome is null && retriesUnmatched) return "LOOPS";
            if (outcome is null || outcome.Outcome == "unknown")
                return "UNKNOWN";
            if (outcome.Outcome == "exit")
                return "TERMINATES";
            if (outcome.Next is null)
                return "UNKNOWN";
            state = outcome.Next.Value;
        }
        return "UNKNOWN";
    }

    private static int PatchCallerCheck((string Input, string? Output) files)
    {
        var output = files.Output!;
        using var module = ModuleDefMD.Load(files.Input);
        var patched = 0;
        foreach (var method in module.GetTypes().SelectMany(type => type.Methods)
                     .Where(method => IsSmethod(method.Name) && method.HasBody))
        {
            var instructions = method.Body.Instructions;

            // Collect matches by *reference* in a first pass, then mutate, so inserting an
            // unconditional branch below cannot invalidate an index we still need. In practice
            // Reactor emits exactly one guard per smethod, but nothing here assumes that.
            var guards = new List<(Instruction Branch, Instruction Body, bool BodyAtTarget)>();
            for (var i = 0; i < instructions.Count; i++)
            {
                var branch = instructions[i];
                if (!IsConditionalBranch(branch) || !IsCallerGuard(instructions, i))
                    continue;

                // The guard is `if (executing.Equals(calling)) <run> else return default`, and the
                // obfuscator emits it in BOTH polarities: `brfalse` past the body to the
                // return-default, and `brtrue` to the body with the return-default falling through.
                // Neutralising blindly with `pop` is only correct for the first shape -- in the
                // second it drops execution straight into the return-default and every call yields
                // default(T). So decide from where the *return-default* actually sits: the body is
                // whichever successor is not it.
                var target = (Instruction)branch.Operand;
                var targetIsFail = IsGuardFailPath(instructions, instructions.IndexOf(target));
                var fallIsFail = IsGuardFailPath(instructions, i + 1);
                if (targetIsFail == fallIsFail)
                    continue;  // can't tell body from fail path; leave it rather than guess wrong

                var bodyAtTarget = fallIsFail;
                var body = bodyAtTarget ? target : instructions[i + 1];
                guards.Add((branch, body, bodyAtTarget));
            }

            foreach (var (branch, body, bodyAtTarget) in guards)
            {
                var offset = branch.Offset;

                // Consume the equality result the branch would have consumed, then reach the body
                // unconditionally. When the body is the fall-through, popping is enough; when it is
                // the branch target, an explicit `br` replaces the conditional jump (dnlib
                // recomputes the offset, so the long form is always safe).
                branch.OpCode = OpCodes.Pop;
                branch.Operand = null;
                string replacement;
                if (bodyAtTarget)
                {
                    instructions.Insert(instructions.IndexOf(branch) + 1,
                        Instruction.Create(OpCodes.Br, body));
                    replacement = "pop+br-to-body";
                }
                else
                {
                    replacement = "pop";
                }

                Write(new { method = method.FullName, offset, replacement });
                patched++;
            }
        }

        if (patched == 0)
            throw new InvalidOperationException("no Assembly caller guards found in smethod_N methods");

        var options = new ModuleWriterOptions(module)
        {
            Logger = DummyLogger.NoThrowInstance,
        };
        options.MetadataOptions.Flags |= MetadataFlags.PreserveAll;
        module.Write(output, options);
        Write(new { patched, output });
        return 0;
    }

    private static bool IsConditionalBranch(Instruction instruction) =>
        instruction.OpCode.Code is Code.Brfalse or Code.Brfalse_S or Code.Brtrue or Code.Brtrue_S;

    // Recognises the guard's return-default arm: a short run ending in `ret` that only loads a
    // default (a zeroed local, null, or a constant) and does none of the arithmetic, indexing or
    // calls the real decryption body opens with. Reactor's arm is `ldloca.s N; initobj T; ldloc.N;
    // ret` for the generic overload and `ldnull; ret` (or `ldc.i4.0; ret`) for the concrete ones.
    private static bool IsGuardFailPath(IList<Instruction> instructions, int start)
    {
        if (start < 0)
            return false;
        for (var i = start; i < instructions.Count && i - start < 8; i++)
        {
            var code = instructions[i].OpCode.Code;
            if (code is Code.Ret)
                return true;
            if (!IsDefaultLoadOrLocal(code))
                return false;  // real work -> this is the body, not the fail path
        }
        return false;
    }

    private static bool IsDefaultLoadOrLocal(Code code) => code is
        Code.Nop or Code.Ldnull or Code.Initobj
        or Code.Ldloc or Code.Ldloc_S or Code.Ldloc_0 or Code.Ldloc_1 or Code.Ldloc_2 or Code.Ldloc_3
        or Code.Ldloca or Code.Ldloca_S
        or Code.Stloc or Code.Stloc_S or Code.Stloc_0 or Code.Stloc_1 or Code.Stloc_2 or Code.Stloc_3
        or Code.Ldc_I4 or Code.Ldc_I4_S or Code.Ldc_I4_0 or Code.Ldc_I4_1 or Code.Ldc_I4_2
        or Code.Ldc_I4_3 or Code.Ldc_I4_4 or Code.Ldc_I4_5 or Code.Ldc_I4_6 or Code.Ldc_I4_7
        or Code.Ldc_I4_8 or Code.Ldc_I4_M1 or Code.Ldstr;

    private static bool IsCallerGuard(IList<Instruction> instructions, int branchIndex)
    {
        var calls = new List<(int Index, IMethod Method)>();
        for (var i = branchIndex - 1; i >= 0 && branchIndex - i <= 12 && calls.Count < 3; i--)
        {
            if (instructions[i].Operand is IMethod method
                && instructions[i].OpCode.Code is Code.Call or Code.Callvirt)
            {
                calls.Add((i, method));
            }
        }
        if (calls.Count != 3)
            return false;

        calls.Reverse();
        return CallsAssemblyMethod(calls[0].Method, "GetExecutingAssembly")
            && CallsAssemblyMethod(calls[1].Method, "GetCallingAssembly")
            && CallsAssemblyEquality(calls[2].Method)
            && OnlyAssemblyProxyLoads(instructions, calls[0].Index + 1, calls[1].Index)
            && OnlyAssemblyProxyLoads(instructions, calls[1].Index + 1, calls[2].Index)
            && EqualityFeedsBranch(instructions, calls[2].Index + 1, branchIndex);
    }

    private static bool OnlyAssemblyProxyLoads(IList<Instruction> instructions, int start, int end) =>
        Enumerable.Range(start, end - start).All(index =>
            instructions[index].OpCode.Code is Code.Ldsfld or Code.Nop);

    private static bool EqualityFeedsBranch(IList<Instruction> instructions, int start, int end)
    {
        var between = Enumerable.Range(start, end - start)
            .Select(index => instructions[index])
            .Where(instruction => instruction.OpCode.Code != Code.Nop)
            .ToArray();
        return between.Length == 0
            || between.Length == 2
            && TryGetLocalSlot(between[0], store: true, out var stored)
            && TryGetLocalSlot(between[1], store: false, out var loaded)
            && stored == loaded;
    }

    private static bool TryGetLocalSlot(Instruction instruction, bool store, out int slot)
    {
        slot = instruction.OpCode.Code switch
        {
            Code.Stloc_0 when store => 0,
            Code.Stloc_1 when store => 1,
            Code.Stloc_2 when store => 2,
            Code.Stloc_3 when store => 3,
            Code.Ldloc_0 when !store => 0,
            Code.Ldloc_1 when !store => 1,
            Code.Ldloc_2 when !store => 2,
            Code.Ldloc_3 when !store => 3,
            _ when instruction.OpCode.Code is Code.Stloc or Code.Stloc_S && store
                && instruction.Operand is Local local => local.Index,
            _ when instruction.OpCode.Code is Code.Ldloc or Code.Ldloc_S && !store
                && instruction.Operand is Local local => local.Index,
            _ => -1,
        };
        return slot >= 0;
    }

    private static bool CallsAssemblyMethod(IMethod method, string name) =>
        IsAssemblyMethod(method, name)
        || method.ResolveMethodDef()?.Body?.Instructions.Any(instruction =>
            instruction.Operand is IMethod called && IsAssemblyMethod(called, name)) == true;

    private static bool CallsAssemblyEquality(IMethod method)
    {
        if (IsAssemblyEquality(method))
            return true;
        var definition = method.ResolveMethodDef();
        return definition?.ReturnType.ElementType == ElementType.Boolean
            && definition.Body?.Instructions.Any(instruction =>
                instruction.Operand is IMethod called && IsAssemblyEquality(called)) == true;
    }

    private static bool IsAssemblyMethod(IMethod method, string name) =>
        method.Name.String == name && method.DeclaringType?.FullName == "System.Reflection.Assembly";

    private static bool IsAssemblyEquality(IMethod method) =>
        method.Name.String is "Equals" or "op_Equality"
        && method.DeclaringType?.FullName is "System.Reflection.Assembly" or "System.Object";

    private static bool TryInteger(ExpressionSyntax expression, out long value)
    {
        if (expression is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression } negative
            && TryInteger(negative.Operand, out value))
        {
            value = -value;
            return true;
        }
        if (expression is not LiteralExpressionSyntax literal
            || !literal.IsKind(SyntaxKind.NumericLiteralExpression)
            || literal.Token.Value is null)
        {
            value = default;
            return false;
        }

        try
        {
            value = Convert.ToInt64(literal.Token.Value, CultureInfo.InvariantCulture);
            return true;
        }
        catch (OverflowException)
        {
            value = default;
            return false;
        }
    }

    private static void Write<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, Json));

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"error: {message}");
        return 1;
    }

    private sealed record CaseResult(object[] Labels, string Outcome, long? Next);

    private sealed record Transform(long A, long B);
}
