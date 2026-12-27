// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   static SetDontSave            -> same,                 line 2586
//   static SetHidden             -> same,                 line 2601
//   static SetDontSaveRecursively -> same,                line 2616
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// The first three entries were written against the pre-561e9ec snapshot, where they were still
// obfuscated as InitResolver (2586), VisitResolver (2601) and DefineResolver (2616). The
// re-snapshot renamed them at the same lines; the names above are the current ones.
//
// HideFlags helpers on UnityEngine.Object. SetDontSave toggles the DontSaveInEditor|DontSaveInBuild
// pair (the "temporary object" flags); SetHidden toggles HideInHierarchy|HideInInspector. Both are
// null-tolerant no-ops, matching the original. SetDontSaveRecursively walks every child transform's
// GameObject (including inactive ones) and applies SetDontSave to each.
//
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Sets or clears the DontSaveInEditor and DontSaveInBuild hide flags -- i.e. marks the
        /// object as a temporary object that should not be persisted. No-op on a null object.
        /// </summary>
        internal static void SetDontSave(this Object obj, bool dontSave)
        {
            if (obj == null)
            {
                return;
            }

            if (dontSave)
            {
                obj.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            }
            else
            {
                obj.hideFlags &= ~(HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild);
            }
        }

        /// <summary>
        /// Sets or clears the HideInHierarchy and HideInInspector hide flags. No-op on a null object.
        /// </summary>
        internal static void SetHidden(this Object obj, bool hidden)
        {
            if (obj == null)
            {
                return;
            }

            if (hidden)
            {
                obj.hideFlags |= HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            }
            else
            {
                obj.hideFlags &= ~(HideFlags.HideInHierarchy | HideFlags.HideInInspector);
            }
        }

        /// <summary>
        /// Applies <see cref="SetDontSave"/> to the GameObject and every descendant GameObject
        /// (inactive children included).
        /// </summary>
        internal static void SetDontSaveRecursively(this GameObject go, bool dontSave)
        {
            Transform[] transforms = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].gameObject.SetDontSave(dontSave);
            }
        }
    }
}
