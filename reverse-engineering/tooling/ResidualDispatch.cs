// Compile the current C# in memory. Never load the resulting assembly into the CLR.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using de4dot.blocks;
using de4dot.blocks.cflow;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

foreach (var file in args) {
    using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
    var root = doc.RootElement;
    var sample = Path.GetFileNameWithoutExtension(file);
    var refs = root.GetProperty("references").EnumerateArray().Select(r => MetadataReference.CreateFromFile(r.GetString()!));
    var trees = root.GetProperty("sources").EnumerateObject().Select(s => CSharpSyntaxTree.ParseText(s.Value.GetString()!, path: s.Name));
    var compilation = CSharpCompilation.Create(sample, trees, refs,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, allowUnsafe: true));
    using var image = new MemoryStream();
    var result = compilation.Emit(image);
    if (!result.Success)
        throw new Exception(string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
    using var module = ModuleDefMD.Load(image.ToArray());
    var candidates = compilation.SyntaxTrees.SelectMany(t => t.GetRoot().DescendantNodes()
        .OfType<WhileStatementSyntax>())
        .Where(w => w.Condition.IsKind(SyntaxKind.TrueLiteralExpression) &&
            w.Statement is BlockSyntax b && b.Statements.OfType<SwitchStatementSyntax>()
                .Any(s => s.Expression is IdentifierNameSyntax))
        .Select(w => w.FirstAncestorOrSelf<MethodDeclarationSyntax>())
        .OfType<MethodDeclarationSyntax>()
        .Select(m => (m.FirstAncestorOrSelf<TypeDeclarationSyntax>()!.Identifier.ValueText,
            m.Identifier.ValueText, m.ParameterList.Parameters.Count)).ToHashSet();
    foreach (var type in module.GetTypes()) {
        foreach (var method in type.Methods.Where(m => m.HasBody)) {
            var il = method.Body.Instructions;
            int before = il.Count(i => i.OpCode.Code == Code.Switch);
            int remainderBefore = il.Count(i => i.OpCode.Code == Code.Rem_Un);
            bool arithmetic = remainderBefore > 0;
            var key = (type.Name.String.Split('`')[0], method.Name.String, method.MethodSig.Params.Count);
            if (!arithmetic && (before == 0 || !candidates.Contains(key))) continue;
            var specialized = before > 0 ? StateMachineTracer.SpecializeFallback(method) : null;
            bool changed = specialized != null;
            var graph = specialized ?? new Blocks(method);
            if (before == 0 && StateMachineTracer.RemoveDispatchResidue(graph)) {
                var cleanup = new BlocksCflowDeobfuscator();
                cleanup.Initialize(graph);
                cleanup.Deobfuscate();
                graph.RepartitionBlocks();
                changed = true;
            }
            graph.GetCode(out var code, out var handlers);
            int after = code.Count(i => i.OpCode.Code == Code.Switch);
            int remainderAfter = code.Count(i => i.OpCode.Code == Code.Rem_Un);
            var status = !changed ? "unchanged" : after != 0 || StateMachineTracer.HasClosedBranch(graph)
                || !dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _)
                || StateMachineTracer.Trace(graph, method).Verdict != StateMachineTracerResult.ExitReachable
                ? "failed" : before == 0 ? "cleaned" : "specialized";
            Console.WriteLine(JsonSerializer.Serialize(new {sample, name = method.FullName, before, after, status, arithmetic,
                remainderBefore, remainderAfter, originalSize = il.Count, size = code.Count, handlers = handlers.Count}));
        }
    }
}
