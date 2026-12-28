// Inspect only the editor setter and the literal writes feeding its branch guards.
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

using var module = ModuleDefMD.Load(args.Single());
var method = module.Find("DreadScripts.ControllerEditor.ControllerEditor", false)
    .Methods.Single(m => m.Name == "PatchMapper" && m.MethodSig.Params.Count == 1);
var il = method.Body.Instructions;
var guards = il.Where(i => i.OpCode.Code == Code.Ldsfld && i.Operand is FieldDef f &&
    f.FieldType.ElementType == ElementType.I4).Select(i => (FieldDef)i.Operand).Distinct().ToArray();
if (guards.Length == 0 || guards.Select(f => f.DeclaringType).Distinct().Count() != 1)
    throw new InvalidDataException("Expected one group of setter guards");
var owner = guards[0].DeclaringType;
// Model the inlined constants seen by the control-flow pass. The initializer
// is called through a proxy. This isolated probe does not resolve that proxy.
var stores = new Dictionary<FieldDef, int>();
foreach (var m in owner.Methods.Where(m => m.HasBody && m.IsStatic)) {
    var cleaner = Cleaner();
    var graph = new Blocks(m);
    cleaner.Initialize(graph);
    cleaner.Deobfuscate();
    graph.GetCode(out var body, out _);
    for (int i = 0; i < body.Count; i++) {
        if (body[i].OpCode.Code != Code.Stsfld || body[i].Operand is not FieldDef field || !guards.Contains(field))
            continue;
        if (i == 0 || !body[i-1].IsLdcI4() || !stores.TryAdd(field, body[i-1].GetLdcI4Value()))
            throw new InvalidDataException("Ambiguous guard initializer");
    }
}
// Model the two call signatures already visible in the named export.
var calls = il.Where(i => i.OpCode.Code == Code.Call).ToArray();
var comparison = ((IMethod)calls[0].Operand).MethodSig;
var obj = comparison.Params[0];
calls[0].Operand = new MemberRefUser(module, "op_Inequality",
    MethodSig.CreateStatic(module.CorLibTypes.Boolean, obj, obj), obj.ToTypeDefOrRef());
calls[1].Operand = method.DeclaringType.Methods.Single(m => m.Name == "DisableMapper" && m.MethodSig.Params.Count == 0);
foreach (var call in calls) {
    int index = il.IndexOf(call) - 1;
    if (il[index].OpCode.Code != Code.Ldsfld) throw new InvalidDataException("Unexpected proxy call shape");
    il[index].OpCode = OpCodes.Nop; il[index].Operand = null;
}
new Blocks(method).GetCode(out var prepared, out var handlers);
DotNetUtils.RestoreBody(method, prepared, handlers);
// Exercise the actual initializer search. Its candidate set includes this
// ordinary setter, before the guard values have been substituted.
var before = il.Select(i => i.OpCode.Code).ToArray();
var scan = new ProbeCleaner(method, Cleaner);
var finder = typeof(de4dot.code.Logger).Assembly.GetType(
    "de4dot.code.deobfuscators.dotNET_Reactor.v4.CflowConstantsInliner", true)!;
var stdout = Console.Out;
try {
    Console.SetOut(TextWriter.Null);
    Activator.CreateInstance(finder, module, scan);
}
finally { Console.SetOut(stdout); }
bool preserved = before.SequenceEqual(il.Select(i => i.OpCode.Code));
Console.WriteLine(JsonSerializer.Serialize(new { scan.Visited, scan.Invalidated, preserved }));
foreach (var load in il.Where(i => i.OpCode.Code == Code.Ldsfld && i.Operand is FieldDef f && guards.Contains(f))) {
    load.Operand = stores[(FieldDef)load.Operand];
    load.OpCode = OpCodes.Ldc_I4;
}
var expectedCalls = il.Where(i => i.OpCode.Code == Code.Call).Select(i => i.Operand).ToArray();
var expectedField = il.Single(i => i.OpCode.Code == Code.Stsfld).Operand;
new Blocks(method).GetCode(out var normalized, out var regions);
DotNetUtils.RestoreBody(method, normalized, regions);
var pass = Cleaner();
var setter = new Blocks(method);
pass.Initialize(setter);
pass.Deobfuscate();
setter.OptimizeLocals();
setter.RepartitionBlocks();
setter.GetCode(out var code, out var eh);
var ops = code.Where(i => i.OpCode.Code != Code.Nop).ToArray();
var ok = preserved && (!scan.Visited || scan.Invalidated)
    && ops.Length == 8 && ops[0].OpCode.Code == Code.Ldsfld && ops[0].Operand == expectedField
    && ops[1].IsLdarg() && ops[2].OpCode.Code == Code.Call
    && ops[3].OpCode.Code is Code.Brfalse or Code.Brfalse_S && ops[3].Operand == ops[7]
    && ops[4].IsLdarg() && ops[5].OpCode.Code == Code.Stsfld && ops[5].Operand == expectedField
    && ops[6].OpCode.Code == Code.Call && ops[7].OpCode.Code == Code.Ret
    && code.Where(i => i.OpCode.Code == Code.Call).Select(i => i.Operand).SequenceEqual(expectedCalls)
    && dnlib.DotNet.Writer.MaxStackCalculator.GetMaxStack(code, eh, out _)
    && !StateMachineTracer.HasClosedBranch(setter);
Console.WriteLine(JsonSerializer.Serialize(new { ok, method = method.FullName,
    code = code.Select(i => i.ToString()).ToArray() }));


sealed class ProbeCleaner(MethodDef setter, Func<BlocksCflowDeobfuscator> create)
    : de4dot.code.deobfuscators.ISimpleDeobfuscator {
    public bool Visited { get; private set; }
    public bool Invalidated { get; private set; }
    public void MethodModified(MethodDef method) { if (method == setter) Invalidated = true; }
    public void Deobfuscate(MethodDef method) {
        if (method == setter) Visited = true;
        var graph = new Blocks(method);
        var cleaner = create();
        cleaner.Initialize(graph);
        cleaner.Deobfuscate();
        graph.RepartitionBlocks();
        graph.GetCode(out var body, out var handlers);
        DotNetUtils.RestoreBody(method, body, handlers);
    }
    public void Deobfuscate(MethodDef method, de4dot.code.deobfuscators.SimpleDeobfuscatorFlags flags)
        => throw new NotSupportedException();
    public void DecryptStrings(MethodDef method, de4dot.code.deobfuscators.IDeobfuscator deob)
        => throw new NotSupportedException();
}
