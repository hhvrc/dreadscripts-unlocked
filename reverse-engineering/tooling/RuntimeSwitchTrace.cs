using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using de4dot.blocks;
using de4dot.blocks.cflow;

static BlocksCflowDeobfuscator Cleaner() {
    var names = new[] { "DotNetReactorCflowDeobfuscator", "xorswitch.XorSwitchDeobfuscator" };
    var assembly = typeof(de4dot.code.Logger).Assembly;
    return new BlocksCflowDeobfuscator(names.Select(n => (IBlocksDeobfuscator)Activator.CreateInstance(
        assembly.GetType("de4dot.code.deobfuscators.dotNET_Reactor.v4." + n, true)!)!).Append(new MethodCallInliner(false)));
}


// Inspect the default destinations without executing the input assemblies.
var output = Console.Out;
Console.SetOut(TextWriter.Null);
foreach (var path in args) {
    using var module = ModuleDefMD.Load(path);
    foreach (var method in module.GetTypes().Where(t => t.Name == "ClassProperty")
                 .SelectMany(t => t.Methods).Where(m => m.Name == "EnableError" && m.HasBody)) {
        var graph = new Blocks(method);
        var pass = Cleaner();
        pass.Initialize(graph);
        pass.Deobfuscate();
        graph.RepartitionBlocks();
        var tests = graph.MethodBlocks.GetAllBlocks().Where(b => b.Sources.Count == 3 &&
            b.IsConditionalBranch() && b.Instructions.Any(i => i.OpCode.Code == Code.Ldlen) &&
            b.FirstInstr.IsLdloc()).ToArray();
        bool reset = tests.Any(test => test.Sources.Count(s => s.Instructions.Count >= 2 &&
            s.LastInstr.IsStloc() && Instr.GetLocalVar(graph.Locals, s.LastInstr) == Instr.GetLocalVar(graph.Locals, test.FirstInstr) &&
            s.Instructions[^2].IsLdcI4() && s.Instructions[^2].GetLdcI4Value() == 0) == 2);
        graph.GetCode(out var code, out var handlers);
        output.WriteLine(JsonSerializer.Serialize(new { method = "EditorUtils.EnableError", reset,
            ok = reset && dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _) }));
    }
    foreach (var method in module.GetTypes().Where(t => t.Name == "AuthenticationThread")
                 .SelectMany(t => t.Methods).Where(m => m.Name == "RowGUI" && m.HasBody)) {
        var graph = new Blocks(method);
        int before = graph.Locals.Count;
        var pass = Cleaner();
        pass.Initialize(graph);
        pass.Deobfuscate();
        graph.RepartitionBlocks();
        var flag = graph.Locals.Count == before + 1 ? graph.Locals[before] : null;
        graph.GetCode(out var code, out var handlers);
        output.WriteLine(JsonSerializer.Serialize(new { method = "MenuExpressionTreeView.RowGUI",
            ok = flag?.Type.ElementType == ElementType.Boolean &&
                code.Count(i => i.IsStloc() && i.Operand == flag) == 1 &&
                code.Any(i => i.IsLdloc() && i.Operand == flag) &&
                dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _) }));
    }
    foreach (var method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody &&
                 (m.DeclaringType.Name.String, m.Name.String) is ("ProcessorObserver", "PushError")
                 or ("ExporterServerStub", "SetupRef") or ("PublisherTemplate", "ConnectRequest"))) {
        var graph = new Blocks(method);
        var pass = Cleaner();
        pass.Initialize(graph);
        pass.Deobfuscate();
        graph.RepartitionBlocks();
        var paths = graph.MethodBlocks.GetAllBlocks().Where(b => b.LastInstr.OpCode.Code == Code.Switch &&
            b.Targets?.Count == 4 && b.Instructions.Count >= 2 && b.Instructions[^2].OpCode.Code == Code.Sub)
            .Select(b => (top: Edge(b.FallThrough, 8, true), bottom: Edge(Edge(b.FallThrough, 8, false), 16, true)))
            .ToArray();
        bool cursor = paths.Any(p => p.top != null && p.top == p.bottom && p.top.FirstInstr.IsLdcI4() &&
            p.top.FirstInstr.GetLdcI4Value() == 2 && p.top.LastInstr.IsStloc());
        bool drag = paths.Any(p => UpdatesField(p.top, Code.Sub) && UpdatesField(p.bottom, Code.Add));
        graph.GetCode(out var code, out var handlers);
        output.WriteLine(JsonSerializer.Serialize(new { method = "ResizeHandle", assembly = module.Name.String,
            cursor, drag, ok = paths.Length == 2 && cursor && drag &&
                dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _) }));
    }
    foreach (var method in module.GetTypes().Where(t => t.Name == "ControllerEditor")
                 .SelectMany(t => t.Methods).Where(m => m.HasBody &&
                     m.Name.String is "ReadAlgo" or "OrderMapper" or "UpdateAlgo" or "GraphGUINodeGUIPost")) {
        var graph = new Blocks(method);
        var pass = Cleaner();
        pass.Initialize(graph);
        pass.Deobfuscate();
        int before = graph.Locals.Count;
        graph.RepartitionBlocks();
        graph.GetCode(out var code, out var handlers);
        if (method.Name != "ReadAlgo") {
            var blocks = graph.MethodBlocks.GetAllBlocks();
            var order = blocks.Select((b, i) => (b, i)).ToDictionary(pair => pair.b, pair => pair.i);
            var backEdges = blocks.SelectMany(b => b.GetTargets().Where(t => order[t] <= order[b])
                .Select(t => (source: b, target: t))).ToArray();
            // Only the two iteration tests in the layer menu should branch backwards.
            bool ordered = method.Name == "OrderMapper"
                ? backEdges.Length == 2 && backEdges.All(e => e.source.LastInstr.IsConditionalBranch() &&
                    (e.target.GetTargets().Contains(e.source) ||
                     e.target.GetTargets().Any(t => t.GetTargets().Contains(e.source))))
                : backEdges.Length == 0;
            if (method.Name == "OrderMapper")
                ordered &= graph.Locals.Count == before + 1 && graph.Locals[before].Type.ElementType == ElementType.Boolean &&
                    blocks.Count(b => b.Sources.Count == 3 && b.FirstInstr.IsLdloc() &&
                        Instr.GetLocalVar(graph.Locals, b.FirstInstr) == graph.Locals[before]) == 1;
            if (method.Name == "UpdateAlgo")
                ordered &= blocks.Count(b => b.LastInstr.IsStloc() && b.FallThrough?.LastInstr.OpCode.Code == Code.Ret) == 5;
            output.WriteLine(JsonSerializer.Serialize(new { method = method.Name.String, backwards = backEdges.Length, added = graph.Locals.Count - before,
                ok = ordered && dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _) }));
            continue;
        }
        bool shared = graph.MethodBlocks.GetAllBlocks().Any(b => b.Sources.Count == 2 &&
            b.FirstInstr.OpCode.Code == Code.Dup && b.IsConditionalBranch() &&
            b.Sources.Any(s => s.LastInstr.OpCode.Code == Code.Ldnull));
        int nulls = code.Count(i => i.OpCode.Code == Code.Ldnull);
        int casts = code.Count(i => i.OpCode.Code == Code.Isinst);
        bool valid = dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _);
        output.WriteLine(JsonSerializer.Serialize(new { method = "ReadAlgo", nulls, casts, shared,
            ok = shared && nulls == 2 && casts == 2 && valid && !StateMachineTracer.HasClosedBranch(graph) }));
    }
    foreach (var (name, cases) in new[] { ("NewIdentifier", 3), ("DisableAnnotation", 4), ("CustomizeVisitor", 6), ("QueryConnection", 3), ("ConnectMapper", 4), ("FillPolicy", 6), ("EndSlotDraggingPost", 4) }) {
        var method = module.GetTypes().SelectMany(t => t.Methods).SingleOrDefault(m =>
            m.Name == name && (name != "QueryConnection" || m.DeclaringType.Name == "<>c__DisplayClass400_0") &&
            (name != "FillPolicy" || m.DeclaringType.Name == "TokenizerTests") &&
            m.HasBody && m.Body.Instructions.Skip(1).Any(i =>
                i.OpCode.Code == Code.Switch && ((IList<Instruction>)i.Operand).Count == cases &&
                m.Body.Instructions[m.Body.Instructions.IndexOf(i) - 1].OpCode.Code != Code.Rem_Un));
        if (method == null) continue;
        var graph = new Blocks(method);
        var pass = Cleaner();
        pass.Initialize(graph);
        pass.Deobfuscate();
        graph.RepartitionBlocks();
        if (name == "EndSlotDraggingPost") {
            var tables = graph.MethodBlocks.GetAllBlocks().Where(b => b.LastInstr.OpCode.Code == Code.Switch).ToArray();
            var arms = tables.Length != 1 || tables[0].FallThrough == null ? Array.Empty<string>() :
                tables[0].Targets!.Append(tables[0].FallThrough!).Select(b =>
                    (b.Instructions.FirstOrDefault(i => i.OpCode.Code == Code.Ldsfld)?.Operand as IField)?.Name.String).ToArray();
            output.WriteLine(JsonSerializer.Serialize(new { method = name, arms,
                ok = arms.SequenceEqual(new[] { "tokenizerVisitor", "roleVisitor", "modelVisitor", "paramVisitor", "modelVisitor" }) }));
            continue;
        }
        if (name == "FillPolicy") {
            var tables = graph.MethodBlocks.GetAllBlocks().Where(b =>
                b.LastInstr.OpCode.Code == Code.Switch && b.Targets?.Count == cases).ToArray();
            var arms = tables.Length != 1 || tables[0].FallThrough == null ? Array.Empty<string>() :
                tables[0].Targets!.Append(tables[0].FallThrough!).Select(block =>
                string.Join(",", block.Instructions.Where(i => i.OpCode.Code == Code.Ldfld)
                    .Select(i => ((IField)i.Operand).Name.String))).ToArray();
            output.WriteLine(JsonSerializer.Serialize(new { method = "GraphNodeRef.Node", arms,
                ok = arms.Length == 7 && arms[0].Contains("comparatorTests") && arms[1].Contains("m_ExceptionTests") &&
                     arms[2] == "valueTests" && arms[6] == "valueTests" }));
            continue;
        }
        if (name == "ConnectMapper") {
            graph.GetCode(out var code, out var handlers);
            var selectors = code.Where(i => i.OpCode.Code == Code.Switch).ToArray();
            int switches = selectors.Length;
            bool valid = dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, handlers, out _);
            output.WriteLine(JsonSerializer.Serialize(new { method = name, switches, instructions = code.Count,
                ok = switches == 1 && ((IList<Instruction>)selectors[0].Operand).Count == cases &&
                     valid && !StateMachineTracer.HasClosedBranch(graph) }));
            continue;
        }
        var results = graph.MethodBlocks.GetAllBlocks().Where(b =>
            b.LastInstr.OpCode.Code == Code.Switch && b.Targets?.Count == cases).Select(b => {
            var seen = new HashSet<Block> { b };
            var next = b.FallThrough;
            var selector = next?.Instructions.FirstOrDefault(i => i.OpCode.Code == Code.Ldsfld)?.Operand as IField;
            var route = new List<string>();
            while (next != null && seen.Add(next)) {
                route.Add(string.Join(" ", next.Instructions.Select(i => i.OpCode.Name)));
                if (next.Targets?.Count > 0) break;
                next = next.FallThrough;
            }
            var destination = route.Count == 1 ? route[0] : null;
            bool expected = name switch {
                "CustomizeVisitor" => destination == "ret",
                "NewIdentifier" => destination == "ldarg.2 ret",
                "DisableAnnotation" => destination == "ldloc.s ldc.i4.2 bne.un",
                "QueryConnection" => selector?.Name == "CancelStrategy" &&
                    route.Count == 2 && route[0] == "ldloca.s ldsfld call stloc.s" &&
                    route[1].EndsWith("callvirt ret", StringComparison.Ordinal),
                _ => false
            };
            return new { expected, route };
        }).ToArray();
        output.WriteLine(JsonSerializer.Serialize(new { method = name == "NewIdentifier" ? "Log" : name, results,
            ok = results.Length == 1 && results[0].expected }));
    }
}

// Follow the comparison regardless of which direction the block sorter chose.
static Block? Edge(Block? block, int value, bool equal) {
    if (block == null || block.Targets?.Count != 1 || block.Instructions.Count < 2 ||
        !block.Instructions[^2].IsLdcI4() || block.Instructions[^2].GetLdcI4Value() != value)
        return null;
    return block.LastInstr.OpCode.Code switch {
        Code.Beq or Code.Beq_S => equal ? block.Targets[0] : block.FallThrough,
        Code.Bne_Un or Code.Bne_Un_S => equal ? block.FallThrough : block.Targets[0],
        _ => null
    };
}

static bool UpdatesField(Block? block, Code op) => block != null &&
    block.Instructions.Zip(block.Instructions.Skip(1)).Any(pair =>
        pair.First.OpCode.Code == op && pair.Second.OpCode.Code == Code.Stfld);
