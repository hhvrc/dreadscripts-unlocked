// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   shapeFoldout -> same, line 2163
//   editorOverrideEnabled -> Inspector, line 2168
//   rootTransform -> dissolved into ADOverhaul.DrawShapeProperties, line 2170
//   shapeType -> dissolved into ADOverhaul.DrawShapeProperties, line 2172
//   insideBounds -> dissolved into ADOverhaul.DrawShapeProperties, line 2174
//   bonesAsSpheres -> dissolved into ADOverhaul.DrawShapeProperties, line 2176
//   radius -> dissolved into ADOverhaul.DrawShapeProperties, line 2178
//   height -> dissolved into ADOverhaul.DrawShapeProperties, line 2180
//   position -> dissolved into ADOverhaul.DrawShapeProperties, line 2182
//   rotation -> dissolved into ADOverhaul.DrawShapeProperties, line 2184
//   colliderType -> Inspector, line 2186
//   sdkColliderEditorType -> Inspector, line 2188
//   OnInspectorGUI -> same, line 2190
//   OnSceneGUI -> same, line 2227
//   MoveToEmpty -> same, line 2233
//   ConvertToSender -> same, line 2251
//   ConvertToReceiver -> same, line 2262
//   ToggleEditorOverride -> same, line 2273
//   InstallEditorOverride -> InspectorOverride.SetEnabled, line 2278, in ADOverhaul.InspectorInstall.cs
//   RecomputeShapeCapabilities -> SetShapeCapabilities, line 2292, in ADOverhaul.SceneView.cs
//   CacheProperties -> dissolved into ADOverhaul.DrawShapeProperties, line 2324
//   OnEnable -> same, line 2336
//   OnDisable -> same, line 2342
//   DisableProperty -> the Shape foldout lambda in OnInspectorGUI, line 2348
//   RestartProperty -> the inherited target property, line 2353
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOT PORTED
// The licence gate that opens OnInspectorGUI (lines 2192-2199: FlushConfiguration, isLicensed,
// EnableConfiguration) and the inline keyed-hash comparison wrapping the rest of the body (lines
// 2202-2206). The MoveConfiguration guard on the three context commands (lines 2235, 2253, 2264) is
// the same gate. GetConfiguration (line 7321, the licence and authorised-for labels) is replaced by
// the Common LicenseFooter.
//
// DELIBERATE DEVIATION
// None of the following is in either export; each was confirmed absent by reading lines 2161-2357.
// - CanMoveCollider, CanEditCollider, the ColliderAction enum and ReplaceCollider are new. The export
//   has no validator menu items and three independent command bodies.
// - MoveToEmpty: the export copies through ComponentUtility.CopyComponent and PasteComponentAsNew,
//   registers "Move Colliders To Empty", assigns transform.parent directly and copies the world
//   position and rotation plus localScale. The port adds the component with Undo.AddComponent and
//   EditorUtility.CopySerialized, parents with Undo.SetTransformParent, copies the local TRS, moves
//   the object into the source scene and copies activeSelf. The two transforms agree because both
//   objects share a parent. For a root-level collider the export leaves the new object in the active
//   scene, which may not be the collider's scene, and always leaves it active.
// - ConvertToSender and ConvertToReceiver: the export calls the VRCPhysBoneCollider extension methods
//   at ADOEditorUtility.cs lines 3550 and 3575 (Undo.AddComponent, ShapeSnapshot.Apply, rootTransform
//   copy with self mapped to null) and destroys the source. The port goes through
//   ADOEditorUtility.AddShape and refuses any shape other than sphere or capsule.
// - All three commands now rewrite or remove the source collider in the colliders list of every
//   loaded VRCPhysBone, inside one Undo group. The export leaves those references dangling.
// - OnInspectorGUI: the export sets colliderChangedDuringTest itself after a successful apply
//   (line 2219), even outside a test, and only StopTestMode clears it (line 5998). A collider edit made
//   before a test can therefore raise the restart prompt on the first Apply. The port leaves the flag
//   to ADOverhaul.MultiObjectApply, which sets it only for clones in a running test and also for scene
//   handle edits. The export calls DrawToolHeader
//   with no arguments. The port adds a "Switch Editor" entry, which the export only offered through
//   the unlicensed EnableConfiguration path.
// - ToggleEditorOverride and the three override fields are folded into one InspectorOverride.
//
// 2019 vs 2022
// Same members in the same order at 2019 lines 2166-2362. An identifier-masked diff of every member
// shows only renamed locals and parameters, the inverted licence branch in OnInspectorGUI and a
// reordered switch in RecomputeShapeCapabilities. No behavioural difference.
//
// NOTES
// Matches the export statement for statement: OnSceneGUI (DrawShapeHandles with kind 0 and
// Color.green), OnDisable, the ResetFoldouts call in OnEnable, the four MenuItem paths and
// priorities 896-899, the "Shape" foldout title and the order test toolbar, restart prompt, foldout,
// apply, repaint, footer, tool header, announcement banner. MapConfiguration (line 6091) and
// ADOverhaul.BeginShapeInspectorSession run the same four steps in the same order.
// The summary comment above CanMoveCollider describes the editor toggle, not the validator.
//
// Audit status: PARTIAL -- every member of lines 2161-2357 and the helpers it calls were compared with
// this file and with the 2019 build. The deviations above are the only differences.
// VRCPhysBoneColliderBase has nine serialized fields, all public, and its subclass and base add none.
// tests/ControllerDefaultsSmoke.cs covers the move, both conversions, Undo and the plane refusal.
// tests/COVERAGE.md ("Original DLL comparison") records an earlier run of all three commands beside the
// original, where only the kept PhysBone reference differed. Nothing was run for this audit. Open:
// CopySerialized here and CopyComponent with PasteComponentAsNew in the export are both native, so
// source cannot show that they treat prefab instances alike. No test moves a collider that belongs to
// a prefab instance or sits at the scene root. No reason is recorded for refusing the commands in Play
// Mode, which the original allowed.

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
