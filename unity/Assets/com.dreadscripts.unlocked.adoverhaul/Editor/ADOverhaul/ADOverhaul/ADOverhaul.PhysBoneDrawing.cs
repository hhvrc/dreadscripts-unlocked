// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
// Ported region: the two members that draw a dynamics component's shape -- the inspector block and
// the scene-view handles. Line numbers are relative to the snapshot at the time of the port -- see
// the audit note at the end for the offset since; the decompiled names are the durable reference.
//
//   RunConfiguration    -> DrawShapeProperties, line 5950
//   OrderConfiguration  -> DrawShapeHandles,    line 5840
//
// Used by the region above, but owned by another file. DrawPropertyWithEditToggle is called
// directly, three times; DrawIconToggle only through it -- this file has no direct reference to it:
//
//   SearchConfiguration -> DrawPropertyWithEditToggle, line 6717, in ADOverhaul.AvatarSelection.cs
//   LoginConfiguration  -> DrawIconToggle, line 6726, in ADOverhaul.AvatarSelection.cs
//
// Members folded into the two above rather than given their own declarations:
//
//   InvokeConfiguration      6410  the shape-toggle row dispatcher. Its only three call sites are
//                                  the three consecutive calls at 5812-5814, and its whole body is
//                                  a switch that selects which of the three rows to draw, so it is
//                                  expressed here as the three rows themselves.
//   ChangeConfiguration      6769  a null-guarded EditorGUILayout.PropertyField.
//   UpdateConfiguration      6712  Mathf.Max over a Transform's lossyScale.
//   CollectIdentifier        8299  } compiler-generated liftings of three local functions of
//   PrintIdentifier          8352  } OrderConfiguration (note their DisplayClass46_* parameters);
//   InterruptIdentifier      8366  } restored here as local functions, per the lambda rule.
//
// SearchConfiguration and LoginConfiguration are genuinely shared: besides the three calls the
// folded InvokeConfiguration makes, LoginConfiguration was recorded at port time as also called
// from 3064, 3066, 3152, 3154 and 4279 and SearchConfiguration from 3055 -- inspector regions
// ported elsewhere or still to come. They were briefly reproduced here as private local functions
// (ShapePropertyRow / SceneEditToggle) rather than as file-level methods, so that this file could
// not claim a name the port of decompiled 6400-6800 would want and break that region's
// compilation. That port has since landed as ADOverhaul.AvatarSelection.cs; both bodies were
// diffed statement by statement against it and against decompiled SearchConfiguration and
// LoginConfiguration, found equivalent, and deleted on 2026-08-05, and the three rows now call the
// shared DrawPropertyWithEditToggle directly. It is a member of the same partial class, so nothing
// had to be widened to reach it. Nothing in this file duplicates ported code.
//
// The four compiler-generated capture structs this region uses (_003C_003Ec__DisplayClass46_0,
// _1, _2 and _3, decompiled 5468-5512) are artifacts of the closures above and are not ported; the
// locals they carried are ordinary locals of DrawShapeHandles again. _2 in particular held a single
// float that is now the `delta` parameter of the ResizeToRadius local function.
//
// LICENCE GATE, NOT PORTED. Both methods are peppered with `if (!((Func<bool>)delegate { ... })())
// return;` blocks (decompiled 5754, 5788, 5881, 5961, 6021, 6044) whose bodies HMAC-SHA256 two
// outer-class strings against a hard-coded key and abandon the draw if the digest does not match.
// That is the protector's activation gate -- the same shape already removed from PhysBoneEditor,
// PhysBoneParameter and ObfuscationMarker -- and it is deliberately not reproduced. Note that in
// DrawShapeHandles two of those gates sit *between* handle blocks and one sits between the two
// height sliders, so with the gate failing the shipped tool would draw a partial handle set and
// skip the final write-back; removing them restores the intended, ungated path.
//
// Reused rather than reimplemented (all checked before writing anything here):
//   ADOEditorUtility.contents.edit / styles.compactIconButton  the pencil toggle and its style
//   ADOEditorUtility.ToggleButton                              decompiled ChangeStatus/PrepareStatus
//   EditorPalette.Valid / EditorPalette.Highlight               the palette
//   DreadScripts.Common.GUIColorScope                          the conditional tint scope
//   DreadScripts.Common.PhysBoneColliderSnapshot     decompiled ADOEditorUtility.cs's
//     nested ShapeSnapshot (line 1264) is the same struct under a different obfuscated name, and
//     ShapeSnapshot.Apply() is its Restore(). ADOEditorUtility.VRChat.cs already established that
//     equivalence; this file follows it.
// ADOEditorUtility.RadiusHandle is deliberately NOT used: the shipped code calls Unity's own
// UnityEditor.Handles.RadiusHandle with handlesOnly:true here, not the tool's transcription of it.
//
// No static state is declared in this file. Everything it reads and writes -- editingRadius,
// editingHeight, editingPosition, editingRotation -- is already in ADOverhaul.State.cs.
//
// 2019 vs 2022: no behavioural divergence (2019 ReflectSystem, line 5727, and CountSystem, line
// 5821, with their local functions lifted as InitStruct and CancelStruct). The 2019 decompile
// was used to settle two places where ILSpy mangled the 2022 output, and both are noted at their
// sites: the position-handle switch, which 2022 renders as a `default:`/`goto IL_029b` loop spliced
// into the switch body and 2019 renders as the plain `for` loop it is, and the ordering of the two
// arms of the local-pivot branch inside it, which the two builds emit inverted from each other
// (2019 tests `==` and 2022 tests `!=` on the same pair). The only real textual difference is the
// snapshot's component field, called `target` in 2019 and `source` in 2022.
//
// Audit status: PARTIAL -- SearchConfiguration and LoginConfiguration were re-diffed against the
// snapshot on 2026-08-05, when the local copies of them were deleted in favour of the shared port;
// the rest of the file has not been re-checked since it was written. Every decompiled line number
// in the three entry blocks at the top predates the 561e9ec re-snapshot and is uniformly 204 low
// (SearchConfiguration is at 6921 and LoginConfiguration at 6930 today); the line numbers quoted in
// prose were not re-checked. The member names are the durable reference either way.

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
