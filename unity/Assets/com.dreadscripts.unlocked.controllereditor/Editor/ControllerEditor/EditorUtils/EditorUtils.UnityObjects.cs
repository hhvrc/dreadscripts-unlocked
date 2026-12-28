// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   SetDontSave -> same, line 2393
//   SetHidden -> same, line 2408
//   SetDontSaveRecursively -> same, line 2423
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// Before the 561e9ec snapshot these three were obfuscated as InitResolver, VisitResolver and
// DefineResolver.
// HideFlags helpers on UnityEngine.Object. SetDontSave toggles the DontSaveInEditor|DontSaveInBuild
// pair (the "temporary object" flags); SetHidden toggles HideInHierarchy|HideInInspector. Both are
// null-tolerant no-ops, matching the original. SetDontSaveRecursively walks every child transform's
// GameObject (including inactive ones) and applies SetDontSave to each.
// The export tests the SetHidden flag negated and has its two branches in the other order.
// None of the three has a caller outside this group on either side: SetDontSaveRecursively calls
// SetDontSave, and nothing calls SetHidden or SetDontSaveRecursively.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- all three bodies diffed statement by statement against lines 2393-2430.
// The Unity null checks, both flag pairs, set and clear, and the inactive-inclusive child walk match.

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
