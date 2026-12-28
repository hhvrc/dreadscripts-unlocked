// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   RunConfiguration    -> DrawShapeProperties, line 5348
//   OrderConfiguration  -> DrawShapeHandles,    line 5443
//   InvokeConfiguration -> dissolved into DrawShapeProperties, line 6011
//   CollectIdentifier   -> the local function RadiusGrip, line 8116
//   PrintIdentifier     -> the local function ResizeToRadius, line 8169
//   InterruptIdentifier -> the local function HeightGrip, line 8183
//   SearchConfiguration -> DrawPropertyWithEditToggle, line 6355, in ADOverhaul.AvatarSelection.cs
//   LoginConfiguration  -> DrawIconToggle, line 6364, in ADOverhaul.AvatarSelection.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The two members draw a dynamics component's shape: the inspector block and the scene handles.
// InvokeConfiguration (6021) is the row dispatcher whose only callers are the three consecutive
// calls at 5425-5427; its switch is written out as the three rows. CollectIdentifier,
// PrintIdentifier and InterruptIdentifier are compiler liftings of three local functions of
// DrawShapeHandles and are local functions again. The four capture structs
// (_003C_003Ec__DisplayClass46_0 to _3, export 5123-5169) are ordinary locals again.
// DrawPropertyWithEditToggle is called three times; DrawIconToggle only through it. Both belong
// to ADOverhaul.AvatarSelection.cs, as do GetMaxLossyScale (6360) and DrawOptionalProperty (6417).
// The snapshot type is Common's PhysBoneColliderSnapshot; the export's is the nested
// ADOEditorUtility.ShapeSnapshot (ADOEditorUtility.cs 1241-1302) and its Apply() is Restore().
// The export calls Unity's own Handles.RadiusHandle with handlesOnly: true (5616, 5622), not the
// tool's RadiusHandle, and so does the port.
// The rotation edit toggle is a raw GUILayout.Toggle tinted Color.green and Color.red, as in the
// export (5441-5444).
// No static state is declared here. editingRadius, editingHeight, editingPosition and
// editingRotation are in ADOverhaul.State.cs.
//
// NOT PORTED
// The licence gates. DrawShapeProperties has two inline HMAC-SHA256 checks (5366-5373,
// 5401-5408) and DrawShapeHandles has four (5494-5501, 5568-5575, 5628-5635, 5651-5658). The first of
// those four sits before every handle and the second between the position and rotation handles. The
// last two are in the capsule height block, before and after its two sliders.
//
// DELIBERATE DEVIATION
// The file was a statement-level transcription when first written. It has since been reworked,
// and each item below differs from both builds.
// DrawShapeProperties:
// 1. Signature. The export takes (Object, SerializedProperty[], Action, bool) and reads the array
//    by index; the callers build it as shapeType, rootTransform, radius, height, position,
//    rotation and, for the collider only, insideBounds and bonesAsSpheres (1755, 2008, 2214). The
//    port takes the SerializedObject and looks the same eight properties up by name.
// 2. After a type change the export invokes the caller's Action (5391). The port calls
//    SetShapeCapabilities(shape), which the three callbacks reduce to.
// 3. The Inside Bounds button shows "Mixed Bounds" for differing values and writes only on a
//    change. The export assigns boolValue on every repaint (5397).
// 4. "Set to Self" goes through SetShapeRootsToSelf: every selected component, skipping ones
//    already rooted on themselves, committed through CommitEdits. The export records one Undo
//    step and writes only the single object it was handed (5414-5421).
// 5. Rotation is a PropertyField on the quaternion property. The export draws a Vector3Field of
//    the Euler angles and writes Quaternion.Euler back on change (5432-5440). Unity 2022.3's
//    EditorGUI.QuaternionEulerField does the same, after flooring the angles to 1e-6, and the
//    property field also shows mixed values, which the export does not.
// 6. Extra fields with no counterpart in either build: "size" for a box-shaped contact, and
//    globalCollision, globalCollisionAllowSelf, globalCollisionAllowOthers and
//    globalCollisionFlags under bonesAsSpheres. The export ends with DrawOptionalProperty on
//    bonesAsSpheres alone (5447-5450). In the SDK examined ContactBase has size and
//    VRCPhysBoneColliderBase has globalCollisionFlags; the other three are absent and draw
//    nothing. tests/PORT-AUDIT.md records the addition.
// DrawShapeHandles:
// 7. Exit keys go through HandleShapeExit (ADOverhaul.SceneView.cs). The export clears the four
//    edit flags on any Return, KeypadEnter or Escape KeyDown and does not use the event
//    (5458-5464).
// 8. Returns early when no edit toggle is on. The export builds the snapshots and writes them
//    back on every event regardless.
// 9. The handle colour is scoped with Handles.DrawingScope; the export assigns Handles.color and
//    leaves it (5469).
// 10. Snapshots: kind 0 casts to VRCPhysBoneCollider and anything else to ContactBase. The export
//    casts kind 1 to VRCContactSender and every other kind to VRCContactReceiver (5479-5490).
// 11. Returns when the root transform is missing or its scale is near zero, and takes the
//    largest absolute lossy-scale axis. The export uses GetMaxLossyScale, with no absolute value
//    and no guard (5491-5492).
// 12. Radius drags clamp the radius at zero and the height at twice the radius. The export
//    applies the delta unclamped (8179-8190, 8151-8172). The results agree whenever neither limit
//    is reached. tests/COVERAGE.md (rc.22) records keeping the limits.
// 13. Height drags project the slider motion on the outward axis. The export takes the length of
//    the motion and picks its sign by comparing distances to the centre (8210-8211). Heights are
//    clamped at twice the radius, and without a modifier only the active capsule's actual change
//    is passed to the others; the export adds the raw delta to all (8214-8232). Handles.Slider
//    moves along the given axis, so the two agree until the grip is dragged past the opposite end
//    or a limit is reached.
// 14. Snapshots are written back only after a change, followed by
//    RecordPrefabInstancePropertyModifications, MarkUnapplied and RefreshSimulation. The export calls
//    Apply() on every snapshot on every event and does none of the three (5660-5664).
// Additions with no decompiled member: CollisionTags, which builds the ReorderableList the two
// contact inspectors construct inline in the export (1855-1858, 2079-2082) and reuses it during
// a drag; DrawOptionalField; SetShapeRootsToSelf.
// DrawShapeProperties, DrawShapeHandles and the helpers are internal where the export has
// private.
//
// 2019 vs 2022
// No divergence. DrawShapeProperties (2019 line 5360), InvokeConfiguration (2019 InsertSystem,
// 6024), PrintIdentifier (2019 CheckStruct, 8182) and InterruptIdentifier (2019 CancelStruct,
// 8196) are identical apart from local names. DrawShapeHandles (5455) differs only in the order
// of the three snapshot-construction cases. CollectIdentifier (2019 InitStruct, 8129) has the
// sphere test of its Shift branch inverted with the arms swapped. In the current snapshots both
// builds render the position-handle switch as the same three plain cases.
//
// Audit status: VERIFIED -- both members and the three restored local functions compared with export
// 5358-5665, 6021-6042 and 8126-8234 on 2026-12-28, and the 2019 IL makes the same calls and field
// accesses. The type-change flag clearing, the edit rows and their conditions, the cap and span
// geometry, the modifier modes, the position and rotation blocks and the grip placement match. The
// fourteen deviations above are the only differences. Not run in Unity.

using System;
using DreadScripts.Common;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class ADOverhaul
    {
        // Keep the same ReorderableList during a drag, but rebind after an inspector switch.
        internal static ReorderableList CollisionTags(ReorderableList list, SerializedProperty tags,
            ReorderableList.ElementCallbackDelegate drawRow)
        {
            if (list?.serializedProperty?.serializedObject == tags.serializedObject) return list;
            return new ReorderableList(tags.serializedObject, tags, draggable: true, displayHeader: true,
                displayAddButton: true, displayRemoveButton: false)
            {
                drawElementCallback = drawRow,
                drawHeaderCallback = DrawCollisionTagsHeader
            };
        }

        private const int Sphere = 0;
        private const int Capsule = 1;

        /// <summary>
        /// Draws the shape block shared by the PhysBone collider, contact sender and contact
        /// receiver inspectors: type, root transform, the radius/height/position rows with their
        /// scene-edit toggles, and the rotation row.
        /// </summary>
        /// <param name="shape">The inspector's serialized selection.</param>
        /// <param name="isPhysBoneCollider">
        /// Whether the selection is PhysBone colliders, which have insideBounds and bonesAsSpheres
        /// where contacts do not.
        /// </param>
        /// <remarks>
        /// The type field's change handler reads the shape type as it was <em>before</em> the field
        /// drew, not after, and turns off the toggles that the old type supported: leaving Sphere
        /// clears the rotation and height toggles, leaving Plane clears the height and radius ones.
        /// Reading the old value is what makes this work -- the toggles being cleared are the ones
        /// that were on-screen a moment ago.
        /// </remarks>
        internal static void DrawShapeProperties(SerializedObject shape, bool isPhysBoneCollider)
        {
            SerializedProperty shapeType = shape.FindProperty("shapeType");
            SerializedProperty rootTransform = shape.FindProperty("rootTransform");
            SerializedProperty rotation = shape.FindProperty("rotation");
            SerializedProperty insideBounds = isPhysBoneCollider ? shape.FindProperty("insideBounds") : null;
            SerializedProperty bonesAsSpheres = isPhysBoneCollider ? shape.FindProperty("bonesAsSpheres") : null;
            int shapeTypeBeforeDraw = shapeType.intValue;

            using (new GUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(shapeType, new GUIContent("Type"));
                if (EditorGUI.EndChangeCheck())
                {
                    if (shapeTypeBeforeDraw == 0)
                    {
                        editingRotation = false;
                        editingHeight = false;
                    }
                    else if (shapeTypeBeforeDraw == 2)
                    {
                        editingHeight = false;
                        editingRadius = false;
                    }

                    SetShapeCapabilities(shape);
                }

                if (isPhysBoneCollider && insideBounds != null)
                {
                    using (new GUIColorScope(GUIColorScope.ColoringType.BG, insideBounds.boolValue, EditorPalette.Highlight, EditorPalette.Valid))
                    {
                        bool inside = Common.EditorGuiUtils.ToggleButton(
                            insideBounds.boolValue,
                            insideBounds.hasMultipleDifferentValues ? "Mixed Bounds" : insideBounds.boolValue ? "Inside Bounds" : "Outside Bounds",
                            GUI.skin.button,
                            GUILayout.ExpandWidth(false));
                        if (inside != insideBounds.boolValue) insideBounds.boolValue = inside;
                    }
                }
            }

            using (new GUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(rootTransform, new GUIContent("Root"));

                if (GUILayout.Button(new GUIContent("S", "Set to Self"), GUILayout.Width(18f), GUILayout.Height(18f)))
                {
                    SetShapeRootsToSelf(shape.targetObjects);
                }
            }

            EditorGUILayout.Space();

            // Radius is meaningless on a Plane, height on anything but a Capsule. Both conditions
            // re-read the type property, which the field above may have just changed.
            if (shapeType.intValue != 2)
            {
                editingRadius = DrawPropertyWithEditToggle(shape.FindProperty("radius"), editingRadius);
            }

            if (shapeType.intValue == 1)
            {
                editingHeight = DrawPropertyWithEditToggle(shape.FindProperty("height"), editingHeight);
            }

            editingPosition = DrawPropertyWithEditToggle(shape.FindProperty("position"), editingPosition);

            if (shapeType.enumValueIndex != Sphere)
            {
                using (new GUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(rotation, new GUIContent("Rotation", "Rotation offset from the root transform"));

                    // Unlike every other toggle on this panel, the rotation one is drawn with a raw
                    // GUILayout.Toggle tinted with the stock Color.green/Color.red rather than with
                    // ADOEditorUtility.ToggleButton and the palette. The visible difference is small
                    // -- a slightly more saturated tint -- but it is what shipped.
                    using (new GUIColorScope(GUIColorScope.ColoringType.BG, editingRotation, Color.green, Color.red))
                    {
                        editingRotation = GUILayout.Toggle(
                            editingRotation,
                            ADOEditorUtility.contents.edit,
                            ADOEditorUtility.styles.compactIconButton,
                            GUILayout.Width(18f),
                            GUILayout.Height(18f));
                    }
                }
            }

            if (!isPhysBoneCollider && shapeType.intValue == 2 && !shapeType.hasMultipleDifferentValues)
                DrawOptionalField(shape, "size");

            if (isPhysBoneCollider && bonesAsSpheres != null)
            {
                EditorGUILayout.PropertyField(bonesAsSpheres);
                DrawOptionalField(shape, "globalCollision");
                DrawOptionalField(shape, "globalCollisionAllowSelf");
                DrawOptionalField(shape, "globalCollisionAllowOthers");
                DrawOptionalField(shape, "globalCollisionFlags");
            }
        }

        internal static void DrawOptionalField(SerializedObject target, string name)
        {
            var field = target.FindProperty(name);
            if (field != null) EditorGUILayout.PropertyField(field, true);
        }

        // Each selected shape needs its own transform. CommitEdits records preview changes
        // for each modified component, and Unity groups the serialized writes under one click.
        internal static void SetShapeRootsToSelf(UnityEngine.Object[] shapes)
        {
            foreach (var shape in shapes)
            {
                if (!(shape is Component component) || !component) continue;
                using var serialized = new SerializedObject(component);
                var root = serialized.FindProperty("rootTransform");
                if (root.objectReferenceValue == component.transform) continue;
                root.objectReferenceValue = component.transform;
                CommitEdits(serialized);
            }
        }

        /// <summary>
        /// Draws the scene-view shape handles for a selection of PhysBone colliders or contacts and
        /// writes any drag straight back onto the components.
        /// </summary>
        /// <param name="target">The active object, which the handles are placed on and sized from.</param>
        /// <param name="targets">
        /// The whole selection. Which of these a drag reaches depends on the modifier key: none
        /// edits all of them relative to their own roots, Alt edits only <paramref name="target"/>,
        /// Shift edits all of them and then copies the active object's value onto every one.
        /// </param>
        /// <param name="componentKind">0 PhysBone collider, 1 contact sender, 2 contact receiver.</param>
        /// <param name="handleColor">Per-component-type handle tint, one of green, yellow and cyan.</param>
        /// <remarks>
        /// <para>
        /// Every component in <paramref name="targets"/> is snapshotted at the top, edited as plain
        /// numbers, and written back in one pass at the bottom. Going through the snapshots rather
        /// than the components is what lets a single drag apply consistently across a mixed
        /// selection -- the relative maths needs each entry's original value, not the value another
        /// entry's write has already changed.
        /// </para>
        /// <para>
        /// The snapshots hold local-space values, so most of this method is the conversion in and
        /// out of world space. <c>scale</c> is the largest component of the root's lossy scale, and
        /// is the single factor that maps a local radius or height onto the world-space handle; a
        /// non-uniformly scaled root therefore gets handles that do not match the drawn shape, which
        /// is the shipped behaviour and is what VRChat's own gizmos do too.
        /// </para>
        /// </remarks>
        internal static void DrawShapeHandles(UnityEngine.Object target, UnityEngine.Object[] targets, int componentKind, Color handleColor)
        {
            HandleShapeExit();

            if (!target || !EditingShape)
            {
                return;
            }

            using var handleScope = new Handles.DrawingScope(handleColor);

            int activeIndex = Mathf.Max(0, Array.IndexOf(targets, target));

            // Contact senders and receivers share every field the snapshot reads.
            var snapshots = new PhysBoneColliderSnapshot[targets.Length];
            for (int i = 0; i < targets.Length; i++)
                snapshots[i] = componentKind == 0
                    ? new PhysBoneColliderSnapshot((VRCPhysBoneCollider)targets[i])
                    : new PhysBoneColliderSnapshot((VRC.Dynamics.ContactBase)targets[i]);

            Transform root = snapshots[activeIndex].rootTransform;
            if (!root) return;
            var axis = root.lossyScale;
            float scale = Mathf.Max(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            if (scale < .000001f) return;
            int shapeType = snapshots[activeIndex].shapeType;

            Quaternion worldRotation = root.rotation * snapshots[activeIndex].rotation;
            Vector3 worldPosition = root.TransformPoint(snapshots[activeIndex].position);
            Vector3 up = worldRotation * Vector3.up;

            // Distance from the centre to either cap's centre, in local units. Negative when the
            // capsule is shorter than it is wide, which the Max below collapses to a sphere.
            float halfSpan = snapshots[activeIndex].height * 0.5f - snapshots[activeIndex].radius;
            float worldRadius = snapshots[activeIndex].radius * scale;
            Vector3 capOffset = worldRadius * up;
            Vector3 spanOffset = Mathf.Max(halfSpan * scale, 0f) * up;
            Vector3 topCap = worldPosition + spanOffset;
            Vector3 bottomCap = worldPosition - spanOffset;

            // 0 all, 1 active only, 2 all then equalise. Shift wins over Alt.
            int mode = Event.current.shift ? 2 : (Event.current.alt ? 1 : 0);
            bool activeOnly = mode == 1;
            bool edited = false;

            if (editingPosition)
            {
                using (EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope())
                {
                    bool localPivot = Tools.pivotRotation == PivotRotation.Local;
                    Vector3 moved = Handles.PositionHandle(worldPosition, localPivot ? worldRotation : Quaternion.identity);
                    if (check.changed)
                    {
                        RecordUndo("Adjust Position");

                        Vector3 delta = moved - worldPosition;

                        // In global-pivot "all" mode the delta stays in world space so each entry
                        // can convert it through its own root below. Every other combination works
                        // in the active object's root space.
                        if (localPivot || mode != 0)
                        {
                            delta = root.InverseTransformVector(delta);
                        }

                        switch (mode)
                        {
                            case 2:
                                snapshots[activeIndex].position += delta;
                                for (int i = 0; i < snapshots.Length; i++)
                                {
                                    snapshots[i].position = snapshots[activeIndex].position;
                                }

                                break;

                            case 1:
                                snapshots[activeIndex].position += delta;
                                break;

                            default:
                                for (int i = 0; i < snapshots.Length; i++)
                                {
                                    if (!localPivot)
                                    {
                                        snapshots[i].position += snapshots[i].rootTransform.InverseTransformVector(delta);
                                    }
                                    else if (snapshots[i].source == snapshots[activeIndex].source)
                                    {
                                        snapshots[activeIndex].position += delta;
                                    }
                                    else
                                    {
                                        // Re-express the active object's local delta in this
                                        // entry's own shape rotation, so a drag along the active
                                        // capsule's axis moves each other capsule along its own.
                                        snapshots[i].position += snapshots[i].rotation * Quaternion.Inverse(snapshots[activeIndex].rotation) * delta;
                                    }
                                }

                                break;
                        }
                    }
                }
            }

            // A sphere has no meaningful orientation, so the rotation handle is suppressed for it.
            if (editingRotation && shapeType != Sphere)
            {
                using (EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope())
                {
                    Quaternion rotated = Handles.RotationHandle(worldRotation, worldPosition);
                    if (check.changed)
                    {
                        RecordUndo("Adjust Rotation");

                        // Round-tripped through Euler angles rather than assigned directly. That
                        // normalises the sign of the quaternion and keeps the inspector's Euler
                        // readout from flipping by 360 degrees mid-drag.
                        Quaternion localRotation = Quaternion.Euler((Quaternion.Inverse(root.rotation) * rotated).eulerAngles);

                        // SHIPPED BEHAVIOUR: unlike position and height, rotation treats Shift
                        // and no-modifier the same -- both assign the active object's rotation
                        // to every entry outright, rather than applying a relative delta.
                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            if (!activeOnly || i == activeIndex) snapshots[i].rotation = localRotation;
                        }
                    }
                }
            }

            // A plane has no radius. A capsule gets a ring at each cap; a sphere gets one ring,
            // unrotated, at its centre.
            if (editingRadius && shapeType != 2)
            {
                if (shapeType == Capsule)
                {
                    RadiusGrip(worldRotation, topCap);
                    RadiusGrip(worldRotation, bottomCap);
                }
                else
                {
                    RadiusGrip(Quaternion.identity, worldPosition);
                }
            }

            // Height is only editable on a capsule; a sphere's height tracks its radius and a plane
            // has none.
            if (editingHeight && shapeType == Capsule)
            {
                HeightGrip(topCap + capOffset, up);
                HeightGrip(bottomCap - capOffset, -up);
            }

            // Unlike the export, skip writing unchanged snapshots on layout and repaint.
            if (edited)
            {
                foreach (var snapshot in snapshots) snapshot.Restore();

                // Restore writes the fields directly, so prefab overrides and preview edits have to
                // be recorded here.
                UnityEngine.Object[] editedTargets = activeOnly ? new[] { target } : targets;
                foreach (UnityEngine.Object editedTarget in editedTargets)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(editedTarget))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(editedTarget);
                }

                MarkUnapplied(editedTargets);
                RefreshSimulation(editedTargets);
            }

            void RecordUndo(string label)
            {
                edited = true;
                if (activeOnly)
                {
                    Undo.RecordObject(target, label);
                }
                else
                {
                    Undo.RecordObjects(targets, label);
                }
            }

            // Grows or shrinks one snapshot by a radius delta, keeping a sphere's height locked to
            // its diameter and lengthening a capsule by the same amount at both ends.
            void ResizeToRadius(ref PhysBoneColliderSnapshot snapshot, float radiusDelta)
            {
                float newRadius = Mathf.Max(0, snapshot.radius + radiusDelta);
                radiusDelta = newRadius - snapshot.radius;
                float newHeight = snapshot.shapeType != Sphere ? snapshot.height + radiusDelta * 2f : newRadius * 2f;
                snapshot.radius = newRadius;
                snapshot.height = Mathf.Max(2 * newRadius, newHeight);
            }

            void RadiusGrip(Quaternion rotation, Vector3 center)
            {
                using EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope();
                float draggedRadius = Handles.RadiusHandle(rotation, center, worldRadius, handlesOnly: true) / scale;
                if (!check.changed)
                {
                    return;
                }

                RecordUndo("Adjust Radius");

                float radiusDelta = draggedRadius - snapshots[activeIndex].radius;

                switch (mode)
                {
                    case 2:
                        ResizeToRadius(ref snapshots[activeIndex], radiusDelta);
                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            if (i == activeIndex)
                            {
                                continue;
                            }

                            // Shift matches radius, but capsule height follows the active
                            // handle's delta even when the starting radii differ.
                            float radius = snapshots[activeIndex].radius;
                            snapshots[i].radius = radius;
                            snapshots[i].height = snapshots[i].shapeType == Sphere ? 2f * radius :
                                Mathf.Max(2f * radius, snapshots[i].height + 2f * radiusDelta);
                        }

                        break;

                    case 1:
                        ResizeToRadius(ref snapshots[activeIndex], radiusDelta);
                        break;

                    case 0:
                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            ResizeToRadius(ref snapshots[i], radiusDelta);
                        }

                        break;
                }
            }

            void HeightGrip(Vector3 grip, Vector3 outward)
            {
                using EditorGUI.ChangeCheckScope check = new EditorGUI.ChangeCheckScope();
                Vector3 moved = Handles.Slider(grip, outward);
                if (!check.changed)
                {
                    return;
                }

                RecordUndo("Adjust Height");
                float heightDelta = Vector3.Dot(moved - grip, outward.normalized) * 2f / scale;

                float HeightAfterDrag(int index)
                {
                    float minimum = 2f * snapshots[index].radius;
                    return Mathf.Max(minimum, Mathf.Max(minimum, snapshots[index].height) + heightDelta);
                }

                switch (mode)
                {
                    case 2:
                        snapshots[activeIndex].height = HeightAfterDrag(activeIndex);
                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            snapshots[i].height = Mathf.Max(2f * snapshots[i].radius, snapshots[activeIndex].height);
                        }

                        break;

                    case 1:
                        snapshots[activeIndex].height = HeightAfterDrag(activeIndex);
                        break;

                    case 0:
                        // The handle keeps reporting overshoot once the active cap stops.
                        // Only pass the active capsule's actual movement to the others.
                        float before = Mathf.Max(2f * snapshots[activeIndex].radius, snapshots[activeIndex].height);
                        heightDelta = HeightAfterDrag(activeIndex) - before;
                        for (int i = 0; i < snapshots.Length; i++)
                        {
                            snapshots[i].height = HeightAfterDrag(i);
                        }

                        break;
                }
            }
        }
    }
}
