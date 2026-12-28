// Shared by both tools: Editor and SDK type resolution.
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   FindType -> Find, line 2406
//
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   FindType -> Find, line 5076
//   RequireType -> NOT PORTED, line 5066 -- its throwing lookup is not used by the current TypeResolver
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Names starting with VRC are first matched by simple name through TypeCache, among Editor or
// Component types. Other types such as VRCExpressionParameters still reach the assembly scan.
// If another package declares an Editor or Component with the same simple name, TypeCache order
// decides here and AppDomain order decided in the shipped builds. Neither order prefers the SDK.
// The scan keeps the types that did load when an assembly throws ReflectionTypeLoadException. The
// shipped code lets that exception escape.
//
// 2019 vs 2022
// Both ADOverhaul bodies search in the same order (2019 line 2489, still named ResolveManager).
//
// NOTES
// Type.GetType runs first. Within each assembly a full name wins over a simple name, and assemblies
// keep their AppDomain order. These steps match all shipped copies.
// ADOverhaul's SDK component types are now compile-time references. Only its SDK inspectors use Find.
//
// Audit status: VERIFIED -- all shipped bodies and the current callers were diffed on 2026-12-28.
// Assembly metadata for VRChat SDK 3.10.7 and the Unity 2022.3 references has one definition of each
// VRC name looked up here. The four SDK inspectors derive from Editor and VRCAvatarDescriptor from
// Component, so TypeCache returns the same type as the shipped scan. The other VRC names miss
// TypeCache and use the scan. ProjectBrowser skips the TypeCache step. Not run in Unity.

using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    internal static class EditorTypeLookup
    {
        internal static Type Find(string name)
        {
            var resolved = Type.GetType(name);
            if (resolved != null) return resolved;

            if (name.StartsWith("VRC", StringComparison.Ordinal))
            {
                var baseType = name.EndsWith("Editor", StringComparison.Ordinal) ? typeof(Editor) : typeof(Component);
                foreach (var type in TypeCache.GetTypesDerivedFrom(baseType))
                    if (type.Name == name) return type;
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types; }
                resolved = types.FirstOrDefault(t => t?.FullName == name) ?? types.FirstOrDefault(t => t?.Name == name);
                if (resolved != null) return resolved;
            }
            return null;
        }
    }
}
