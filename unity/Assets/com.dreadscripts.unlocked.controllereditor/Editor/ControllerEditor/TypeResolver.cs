// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/TypeResolver.cs
//
// DELIBERATE DEVIATION
// A missing type resolves to null on every access. On the first access the export throws
// "Type ... not found." from RequireQualifiedType or RequireType, and returns null after that. Null
// is the documented contract of this class, so callers handle it or fail at the point of use.
// The all-assembly search matches full names only. The export's FindType (EditorUtils.cs line 5076)
// also accepts a simple name. No caller in either tree turns that search on.
//
// NOTES
// The [SpecialName] ResolvedType() accessor at lines 17-25 is a property here.
//
// Audit status: VERIFIED -- every member was diffed against export/ on 2026-12-28. The fields,
// constructors, conversion and successful lookups match. All fifteen graph type names equal the
// export's, and they and RenameOverlay exist in Unity 2022.3.22f1, the supported editor line, so the
// missing-type difference cannot occur there. On an editor without one of these types, the export
// reports the type name first, while ReflectionMemberRef here fails with NullReferenceException.

using System;
using System.Reflection;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Resolves a <see cref="Type"/> from its name once, on first use, and caches the result —
    /// including the failure, so a type that is not present is looked up only once.
    /// </summary>
    /// <remarks>
    /// ControllerEditor drives Unity's internal animator graph window, whose types live in
    /// <c>UnityEditor.Graphs</c> and cannot be referenced directly. Declaring them as
    /// <see cref="TypeResolver"/> fields keeps the lookup lazy, so a Unity version that has moved or
    /// removed one of them costs a null rather than a type-load failure at class-initialisation time.
    /// </remarks>
    internal class TypeResolver
    {
        public readonly string typeName;

        /// <summary>
        /// Scan every loaded assembly when the name alone does not resolve. Only needed for names
        /// that are not assembly-qualified.
        /// </summary>
        public readonly bool searchAllAssemblies;

        public bool resolved;

        private Type cachedType;

        public TypeResolver(string typeName, bool searchAllAssemblies = false)
        {
            this.typeName = typeName;
            this.searchAllAssemblies = searchAllAssemblies;
        }

        public TypeResolver(Type type)
        {
            cachedType = type;
            typeName = type.FullName;
            resolved = true;
        }

        /// <summary>The resolved type, or null if the name could not be resolved.</summary>
        /// <remarks>
        /// The first lookup caches failure as null. The original throws on that first miss
        /// and returns null on subsequent reads. Callers must handle a missing type here.
        /// </remarks>
        public Type ResolvedType
        {
            get
            {
                if (resolved)
                {
                    return cachedType;
                }

                resolved = true;
                cachedType = Type.GetType(typeName);

                if (cachedType == null && searchAllAssemblies)
                {
                    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        cachedType = assembly.GetType(typeName);
                        if (cachedType != null)
                        {
                            break;
                        }
                    }
                }

                return cachedType;
            }
        }

        public static implicit operator Type(TypeResolver resolver)
        {
            return resolver.ResolvedType;
        }
    }
}
