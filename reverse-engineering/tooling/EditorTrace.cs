// Static inspection only. Do not load the input into the CLR or follow calls.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using de4dot.blocks;
using de4dot.blocks.cflow;

foreach (var file in args) {
    using var module = ModuleDefMD.Load(file);
    foreach (var type in module.GetTypes()) {
        if (!type.FullName.StartsWith("DreadScripts.", StringComparison.Ordinal))
            continue;
        foreach (var method in type.Methods) {
            var name = method.Name.String;
            if (name is not ("OnGUI" or "OnSceneGUI" or "OnInspectorGUI" or "OnPreviewGUI"
                or "OnLostFocus" or "OnFocus" or "OnSelectionChange" or "OnHierarchyChange"
                or "BuildRoot" or "RowGUI" or "OnHeaderGUI" or "HasPreviewGUI" or "OnValidate"))
                continue;
            if (!method.HasBody)
                continue;
            var il = method.Body.Instructions;
            var trace = StateMachineTracer.Trace(new Blocks(method), method);
            Console.WriteLine(JsonSerializer.Serialize(new {
                sample = Path.GetFileNameWithoutExtension(file), name, token = method.MDToken.Raw,
                instructions = il.Count, switches = il.Count(i => i.OpCode.Code == Code.Switch),
                verdict = trace.Verdict.ToString(), states = trace.States
            }));
        }
    }
}
