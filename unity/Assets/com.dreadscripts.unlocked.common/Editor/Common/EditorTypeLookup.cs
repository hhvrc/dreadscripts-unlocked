// Shared by both tools: Editor and SDK type resolution.
// Audit status: UNAUDITED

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
