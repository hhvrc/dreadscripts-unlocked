// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ContactReceiverEditor.DrawCollisionTag       -> DrawCollisionTagRow, line 1793
//   ContactReceiverEditor.UpdateShapeCapabilities -> dissolved into BeginContactSession, line 1798
//   ContactReceiverEditor.CacheProperties        -> dissolved into BeginContactInspector, line 1830
//   ContactReceiverEditor.OnDisable              -> OnDisable, line 1858
//   ContactSenderEditor.DrawCollisionTag         -> DrawCollisionTagRow, line 2023
//   ContactSenderEditor.UpdateShapeCapabilities  -> dissolved into BeginContactSession, line 2028
//   ContactSenderEditor.CacheProperties          -> dissolved into BeginContactInspector, line 2060
//   ContactSenderEditor.OnDisable                -> OnDisable, line 2082
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The export has no ContactEditor type. ContactReceiverEditor (lines 1696-1960) and
// ContactSenderEditor (lines 1962-2159) are two sealed Editor subclasses nested in ADOverhaul that
// repeat the same shape block, collision tag list, OnEnable and OnDisable. This base class holds
// what the two repeat. BeginContactSession, BeginContactInspector, DrawFiltering and
// EndContactInspector are local names for slices of the two OnEnable and OnInspectorGUI bodies,
// which the two subclass headers claim.
//
// DELIBERATE DEVIATION
// Licence gate. Both OnInspectorGUI bodies run only under FlushConfiguration() plus an inline
// HMACSHA256 comparison, and otherwise draw EnableConfiguration(ToggleEditor). None of that is
// here; the inspector always draws.
// Collision tag list. CacheProperties builds a new ReorderableList on every OnInspectorGUI call.
// ADOverhaul.CollisionTags keeps the list while the SerializedObject is unchanged. The four
// constructor flags and both callbacks match the export.
// Reason: Unity's ReorderableList (deps/unity UnityEditor.CoreModule.dll) sets m_Dragging on MouseDrag
// and only moves the element on a later event if it is still set. A list rebuilt for every event loses
// it, so the shipped draggable list cannot finish a reorder. Reuse is safe against a changed array:
// count reads the property each time, a height change invalidates the row cache, and so does a GUI
// change such as the row delete button.
// Shape block. The export passes six cached SerializedProperty values and UpdateShapeCapabilities
// as a callback into DrawShapeProperties(target, props, callback, false). Here the call is
// DrawShapeProperties(serializedObject, isPhysBoneCollider: false) and the helper finds the
// properties itself.
// Footer. GetConfiguration() (the "License:" and "Authorized For:" boxes) is replaced by
// LicenseFooter.Draw().
// Header menu. The export calls DrawToolHeader() with no arguments. "Switch Editor" exists there
// only as a toolbar button in the unlicensed EnableConfiguration fallback (line 6640). Here it is
// an entry in the header menu.
// EndContactInspector applies through ADOverhaul.CommitEdits, which also marks preview edits and
// refreshes the contact's cached shape. The export only calls ApplyModifiedProperties.
// Not in either export: WarnIfPreviewContact, the optional "contentTypes" field in Filtering, and
// the optional "localOnly" field on the sender path of DrawFiltering. Neither export contains the
// string "contentTypes".
//
// 2019 vs 2022
// The two builds differ in these two classes only by obfuscated names, the order of the if and
// else arms of the licence gate, and the order of the switch arms in the receiver's
// UpdateShapeCapabilities. Region diffed: 2019 lines 1695-2165 against 2022 lines 1696-2160.
//
// Audit status: VERIFIED -- source comparison only. Every statement here was compared with both nested
// classes in the 2022 and 2019 builds, and the shared helpers were followed into their bodies.
// Matching: Update before the property lookup, the foldout titles and order, the avatar selector first
// in Filtering, the horizontal and vertical scopes, applying properties before the footer, and
// OnEnable and OnDisable. BeginShapeInspectorSession and MapConfiguration run the same four steps.
// SetShapeCapabilities gives the same three flags as both UpdateShapeCapabilities bodies: stopping at
// the first capsule is equivalent because a capsule sets all three. DrawCollisionTagElement and
// DrawCollisionTagsHeader match lines 6044-6089 apart from the licence check. The remaining
// differences are the ones listed above, and those inside the helpers are listed in their own headers.
// The tag drag and the optional fields were not run in Unity in this pass.

using DreadScripts.Common;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditorInternal;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal abstract class ContactEditor : Editor
    {
        private readonly LicenseFooter footer = new LicenseFooter();
        private ReorderableList collisionTagList;
        private SerializedProperty collisionTags;

        protected void BeginContactSession(AnimBool[] foldouts)
        {
            ADOverhaul.ResetFoldouts(foldouts, Repaint);
            ADOverhaul.BeginShapeInspectorSession(serializedObject);
        }

        protected void OnDisable()
        {
            ADOverhaul.SetShapeEditOverlayActive(false);
        }

        protected void BeginContactInspector(AnimBool shapeFoldout)
        {
            serializedObject.Update();
            collisionTags = serializedObject.FindProperty("collisionTags");
            collisionTagList = ADOverhaul.CollisionTags(collisionTagList, collisionTags, DrawCollisionTagRow);
            ADOverhaul.WarnIfPreviewContact(targets);
            ADOverhaul.DrawFoldoutBox("Shape", shapeFoldout, null, () =>
                ADOverhaul.DrawShapeProperties(serializedObject, isPhysBoneCollider: false));
        }

        protected void DrawFiltering(AnimBool foldout, System.Action options = null)
        {
            ADOverhaul.DrawFoldoutBox("Filtering", foldout, null, () =>
            {
                ADOverhaul.DrawTargetAvatarSelector();
                ADOverhaul.DrawOptionalField(serializedObject, "contentTypes");
                if (options == null)
                {
                    ADOverhaul.DrawOptionalField(serializedObject, "localOnly");
                    using (new GUILayout.VerticalScope()) collisionTagList.DoLayoutList();
                    return;
                }

                using (new GUILayout.HorizontalScope()) options();
                collisionTagList.DoLayoutList();
            });
        }

        protected void EndContactInspector(GenericMenu.MenuFunction switchEditor)
        {
            ADOverhaul.CommitEdits(serializedObject);
            footer.Draw();
            ADOverhaul.DrawToolHeader(extraMenuItems: menu =>
                menu.AddItem(new GUIContent("Switch Editor"), false, switchEditor));
        }

        private void DrawCollisionTagRow(Rect rect, int index, bool active, bool focused)
        {
            ADOverhaul.DrawCollisionTagElement(collisionTags, rect, index);
        }
    }
}
