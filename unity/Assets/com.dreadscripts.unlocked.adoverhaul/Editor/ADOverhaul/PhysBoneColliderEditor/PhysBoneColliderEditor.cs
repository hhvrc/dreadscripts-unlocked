// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Shape fields and capability checks are shared with ContactEditor. The SDK override
// is registered on script reload by ADOverhaul.InspectorInstall. Original export
// mapping and port notes are available in 306bc36.
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// ADOverhaul's replacement inspector for <c>VRCPhysBoneCollider</c>.
    /// </summary>
    /// <remarks>
    /// Move preserves references in loaded PhysBone lists. Conversion to a contact removes
    /// the replaced collider from those lists in the same Undo group.
    /// </remarks>
    internal sealed class PhysBoneColliderEditor : Editor
    {
        private readonly DreadScripts.Common.LicenseFooter footer = new DreadScripts.Common.LicenseFooter();

        /// <summary>
        /// Animation state for the single "Shape" foldout, which starts expanded.
        /// </summary>
        /// <remarks>
        /// An array of one, and static rather than per-instance, because ADOverhaul's foldout helper
        /// takes an <see cref="AnimBool"/>[] and re-seeds every element on enable so the expansion
        /// state survives reselecting the component. The sibling editors in the shipped build use the
        /// same array shape with more entries.
        /// </remarks>
        private static readonly AnimBool[] shapeFoldout = { new AnimBool(true) };

        internal static readonly InspectorOverride Inspector = new InspectorOverride(typeof(VRCPhysBoneCollider), typeof(PhysBoneColliderEditor));

        /// <summary>
        /// Context-menu entry that swaps between this inspector and VRChat's.
        /// </summary>
        /// <remarks>
        /// The SDK's collider inspector carries fields and warnings this one does not reproduce, so
        /// the escape hatch is worth having even now that the shape panel draws.
        /// </remarks>
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Move To Empty", true)]
        private static bool CanMoveCollider(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCPhysBoneCollider, false);

        /// <summary>Checks whether the selected collider can be converted to a contact sender or receiver.</summary>
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Sender", true)]
        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Receiver", true)]
        private static bool CanEditCollider(MenuCommand command) =>
            ADOEditorUtility.CanReplaceShape(command.context as VRCPhysBoneCollider, true);

        private enum ColliderAction { Move, Sender, Receiver }

        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Move To Empty", false, 896)]
        private static void MoveToEmpty(MenuCommand command) => ReplaceCollider((VRCPhysBoneCollider)command.context, ColliderAction.Move);

        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Sender", false, 897)]
        private static void ConvertToSender(MenuCommand command) => ReplaceCollider((VRCPhysBoneCollider)command.context, ColliderAction.Sender);

        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/To Receiver", false, 898)]
        private static void ConvertToReceiver(MenuCommand command) => ReplaceCollider((VRCPhysBoneCollider)command.context, ColliderAction.Receiver);

        private static Component ReplaceCollider(VRCPhysBoneCollider source, ColliderAction action)
        {
            if (!ADOEditorUtility.CanReplaceShape(source, action != ColliderAction.Move)) return null;
            Component replacement = null;
            Common.UndoGroup.Run(() =>
            {
                if (action == ColliderAction.Move)
                {
                    var t = source.transform;
                    var go = new GameObject(source.gameObject.name + " Collider");
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, source.gameObject.scene);
                    Undo.RegisterCreatedObjectUndo(go, "Move collider to empty");
                    Undo.SetTransformParent(go.transform, t.parent, "Parent collider");
                    Undo.RecordObject(go.transform, "Position collider");
                    go.transform.localPosition = t.localPosition;
                    go.transform.localRotation = t.localRotation;
                    go.transform.localScale = t.localScale;
                    go.SetActive(source.gameObject.activeSelf);
                    var copy = Undo.AddComponent<VRCPhysBoneCollider>(go);
                    EditorUtility.CopySerialized(source, copy);
                    replacement = copy;
                }
                else if (action == ColliderAction.Sender) replacement = ADOEditorUtility.AddShape<VRC.SDK3.Dynamics.Contact.Components.VRCContactSender>(source);
                else if (action == ColliderAction.Receiver) replacement = ADOEditorUtility.AddShape<VRC.SDK3.Dynamics.Contact.Components.VRCContactReceiver>(source);
                else throw new ArgumentOutOfRangeException(nameof(action));
                foreach (var bone in Resources.FindObjectsOfTypeAll<VRCPhysBone>())
                {
                    if (!bone || !bone.gameObject.scene.isLoaded || bone.colliders == null || !bone.colliders.Contains(source)) continue;
                    Undo.RegisterCompleteObjectUndo(bone, "Update collider references");
                    for (int i = bone.colliders.Count - 1; i >= 0; --i)
                        if (bone.colliders[i] == source)
                        {
                            if (replacement is VRCPhysBoneCollider moved) bone.colliders[i] = moved;
                            else bone.colliders.RemoveAt(i);
                        }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(bone);
                    EditorUtility.SetDirty(bone);
                }
                Undo.DestroyObjectImmediate(source);
            });
            return replacement;
        }

        [MenuItem("CONTEXT/VRCPhysBoneCollider/ADOverhaul/Toggle Editor", false, 899)]
        private static void ToggleEditorOverride()
        {
            Inspector.SetEnabled(!Inspector.Enabled);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Applying test-mode changes can move colliders the running simulation is using, which
            // is what the restart prompt exists to offer.
            if (ADOverhaul.DrawTestModeToolbar(targets))
            {
                ADOverhaul.PromptForColliderRestart();
            }

            ADOverhaul.DrawFoldoutBox("Shape", shapeFoldout[0], null, () =>
                ADOverhaul.DrawShapeProperties(serializedObject, isPhysBoneCollider: true));

            if (ADOverhaul.ApplyModifiedProperties(serializedObject, targets))
            {
                SceneView.RepaintAll();
            }

            footer.Draw();
            ADOverhaul.DrawToolHeader(extraMenuItems: menu =>
                menu.AddItem(new GUIContent("Switch Editor"), false, ToggleEditorOverride));
            ADOverhaul.DrawAnnouncementBanner();
        }

        /// <summary>Draws the collider's shape handles in the scene view.</summary>
        /// <remarks>
        /// Component kind 0 is the collider; the same helper draws contacts under the other kinds.
        /// </remarks>
        public void OnSceneGUI()
        {
            ADOverhaul.DrawShapeHandles(target, targets, 0, Color.green);
        }

        private void OnEnable()
        {
            ADOverhaul.ResetFoldouts(shapeFoldout, Repaint);
            ADOverhaul.BeginShapeInspectorSession(serializedObject);
        }

        public void OnDisable()
        {
            ADOverhaul.SetShapeEditOverlayActive(false);
        }
    }
}
