// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   m_DatabaseSerializer -> radiusHandleHash, line 1723
//   DrawSphereHandle -> same, line 3153
//   TransformHandles -> same, line 3179
//   RadiusHandle -> same, line 3256
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// DrawSphereHandle differs from the shipped method in four ways:
// - It returns true when it consumes a left click. The shipped method returns nothing.
// - A null onDraw draws SphereHandle.DrawDefault on Repaint. The shipped code draws nothing then.
// - A null onClick is skipped. The shipped code would throw.
// - A null distanceFunc falls back to the distance SphereHandle.Create installs, DistanceToCircle at
//   half the size. The shipped code calls GetDistances, which would throw.
// The one current caller, PhysBoneEditor.Pick, builds the handle without Create and leaves all three
// delegates null, so these fallbacks are the path in use. The shipped callers (ADOverhaul.cs 2022
// lines 3256-3318) go through Create and act in onClick.
//
// SHIPPED BUG
// TransformHandles computes a scale gate from its fourth and seventh parameters and discards it. No
// scale handle is drawn. Both builds have the same discarded expression. It is kept as a no-op.
//
// 2019 vs 2022
// All three methods and the hash seed agree (2019 lines 1810, 3229, 3255 and 3332). 2019 inverts the
// pivot branch of the move handle and writes the grip angle test with negated comparisons.
//
// NOTES
// The null-delegate path was traced against the shipped Create defaults and UnityEditor.CoreModule:
// - Picking: the Layout distance and the left-click test are the same.
// - Drawing: DrawDefault always passes EventType.Repaint to SphereHandleCap, so the shipped default
//   also issues its mesh draw on other events. GUI.Label draws on Repaint only. Neither registers a
//   control or uses the event on that path, so limiting the draw to Repaint does not affect picking.
// - Label: Pick leaves labelStyle null. DrawSceneLabel then uses EditorStyles.boldLabel, the style
//   Create copies.
// - Click: the event is used before Pick returns, so the membership edit now follows Use instead of
//   preceding it. Handles drawn later in the same event see it as used, as they did before.
// ControllerEditor ships twins in EditorUtils.cs: the hash seed at line 2027, RadiusHandle at line
// 5974 and DrawSphereHandle at line 6244. They are not consolidated here.
// The move handle is written as one PositionHandle call with the rotation chosen by pivot mode. The
// shipped code has one call per branch with the same arguments.
//
// Audit status: VERIFIED -- all four members diffed against both builds. TransformHandles, RadiusHandle
// and the hash seed match in behaviour, and DrawSphereHandle matches for a handle built by Create
// apart from the return value. The fallbacks were traced as described above. This is a source
// comparison. The handles were not exercised in the editor for it.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>
        /// Seed for the radius handle's control IDs. A stable per-call-site hash keeps IMGUI's
        /// control numbering steady across frames.
        /// </summary>
        private static readonly int radiusHandleHash = "RadiusHandleHash".GetHashCode();

        /// <summary>
        /// Draws <paramref name="handle"/> and runs its picking and click handling for this event.
        /// </summary>
        /// <remarks>
        /// Split across two event types the way IMGUI handles need: on Layout the handle registers
        /// its distances so Unity can decide what the pointer is nearest to, and on MouseDown it
        /// acts only if it won that decision. Registering several distances per handle is what lets
        /// one control cover more than one piece of geometry.
        /// </remarks>
        internal static bool DrawSphereHandle(SphereHandle handle)
        {
            Event current = Event.current;
            if (handle.onDraw != null) handle.onDraw(handle);
            else if (current.type == EventType.Repaint) SphereHandle.DrawDefault(handle);

            int controlId = handle.controlId;
            switch (current.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (HandleUtility.nearestControl == controlId && current.button == 0)
                    {
                        handle.onClick?.Invoke();
                        current.Use();
                        return true;
                    }

                    break;

                case EventType.Layout:
                    if (handle.distanceFunc == null)
                        HandleUtility.AddControl(controlId, HandleUtility.DistanceToCircle(handle.position, handle.size * .5f));
                    else
                        foreach (float distance in handle.distanceFunc(handle))
                            HandleUtility.AddControl(controlId, distance);
                    break;
            }
            return false;
        }

        /// <summary>
        /// Draws move and rotate handles for <paramref name="transform"/>, following the editor's
        /// current tool and pivot-rotation mode.
        /// </summary>
        /// <param name="forceMove">Draw the move handle whatever tool is selected.</param>
        /// <param name="forceRotate">Draw the rotate handle whatever tool is selected.</param>
        /// <param name="forceScale">
        /// Would force the scale handle. Has no effect: the scale handle was never implemented. See
        /// the note at the top of this file.
        /// </param>
        /// <param name="suppressMove">Never draw the move handle.</param>
        /// <param name="suppressRotate">Never draw the rotate handle.</param>
        /// <param name="suppressScale">Counterpart to <paramref name="forceScale"/>; likewise inert.</param>
        /// <remarks>
        /// Writes straight back to the transform without an <see cref="Undo"/> record; the callers in
        /// the PhysBone editors open their own undo group around the whole scene-GUI pass.
        /// </remarks>
        internal static void TransformHandles(
            Transform transform,
            bool forceMove = false,
            bool forceRotate = false,
            bool forceScale = false,
            bool suppressMove = false,
            bool suppressRotate = false,
            bool suppressScale = false)
        {
            if (transform == null)
            {
                return;
            }

            bool drawMove = !suppressMove && (forceMove || Tools.current == Tool.Move);
            bool drawRotate = !suppressRotate && (forceRotate || Tools.current == Tool.Rotate);

            // The scale gate the shipped build computes and discards. Kept so the two scale
            // parameters are not silently meaningless; nothing reads it, in either build.
            bool drawScale = !suppressScale && (forceScale || Tools.current == Tool.Scale);
            _ = drawScale;

            bool globalPivot = Tools.pivotRotation == PivotRotation.Global;

            if (drawMove)
            {
                // Orienting the handle by localRotation in Local mode gives the parent's frame, not
                // the object's own -- which is what "Local" means to Unity's own move handle.
                transform.position = Handles.PositionHandle(
                    transform.position, globalPivot ? transform.rotation : transform.localRotation);
            }

            if (drawRotate)
            {
                if (globalPivot)
                {
                    transform.rotation = Handles.RotationHandle(transform.rotation, transform.position);
                }
                else
                {
                    transform.localRotation = Handles.RotationHandle(transform.localRotation, transform.position);
                }
            }
        }

        /// <summary>
        /// A four-grip radius handle: draws a wire sphere of <paramref name="radius"/> at
        /// <paramref name="center"/> and lets the user drag any of its four equatorial grips.
        /// </summary>
        /// <param name="rotation">Orients the four grip axes.</param>
        /// <param name="drawArcs">Draw the wire arcs as well as the grips.</param>
        /// <param name="handleScale">Multiplier on the grip dot size, from the tool's handle-size setting.</param>
        /// <returns>The radius after any drag; unchanged when nothing was dragged.</returns>
        /// <remarks>
        /// <para>
        /// This is a reimplementation of Unity's own internal <c>Handles.RadiusHandle</c>, which is
        /// not public. Everything past the grip loop is what Unity's version does too: the grips on
        /// the far side of the sphere are faded, and the ones that would be drawn edge-on are
        /// skipped entirely because they cannot be aimed at.
        /// </para>
        /// <para>
        /// <c>horizonAngle</c> is the angular radius of the sphere's visible horizon from the camera,
        /// or 90 degrees under an orthographic camera where there is no perspective horizon. A grip
        /// further from the viewer than that is behind the sphere and gets a fifth of the alpha. The
        /// -1000 case is the camera being inside the sphere, where the whole surface is "near" and no
        /// grip is faded.
        /// </para>
        /// <para>
        /// <see cref="GUI.changed"/> is saved and restored around each grip so that only that grip's
        /// own change is read, and any change a caller had already made is not lost.
        /// </para>
        /// </remarks>
        internal static float RadiusHandle(Quaternion rotation, Vector3 center, float radius, bool drawArcs = true, float handleScale = 1f)
        {
            float horizonAngle = 90f;

            Vector3[] axes =
            {
                rotation * Vector3.right,
                rotation * Vector3.forward,
                rotation * -Vector3.right,
                rotation * -Vector3.forward
            };

            Vector3 toCamera;
            if (Camera.current.orthographic)
            {
                toCamera = Camera.current.transform.forward;
            }
            else
            {
                toCamera = center - Matrix4x4.Inverse(Handles.matrix).MultiplyPoint(Camera.current.transform.position);

                float distanceSquared = toCamera.sqrMagnitude;
                float radiusSquared = radius * radius;
                float horizonSquared = radiusSquared * radiusSquared / distanceSquared;

                horizonAngle = ((double)(horizonSquared / radiusSquared) < 1.0)
                    ? (Mathf.Atan2(Mathf.Sqrt(radiusSquared - horizonSquared), Mathf.Sqrt(horizonSquared)) * 57.29578f)
                    : (-1000f);
            }

            Color color = Handles.color;
            for (int i = 0; i < 4; i++)
            {
                int controlID = GUIUtility.GetControlID(radiusHandleHash, FocusType.Passive);
                float angle = Vector3.Angle(axes[i], -toCamera);

                if ((!((double)angle <= 5.0) && (double)angle < 175.0) || GUIUtility.hotControl == controlID)
                {
                    float alpha = ((double)angle <= (double)horizonAngle + 5.0)
                        ? Mathf.Clamp01(color.a * 2f)
                        : Mathf.Clamp01(0.2f * color.a * 2f);

                    Color gripColor = new Color(color.r, color.g, color.b, alpha);
                    Handles.color = (QualitySettings.activeColorSpace == ColorSpace.Linear) ? gripColor.linear : gripColor;

                    Vector3 gripPosition = center + radius * axes[i];

                    bool callerChanged = GUI.changed;
                    GUI.changed = false;

                    Vector3 dragged = Handles.Slider(controlID, gripPosition, axes[i], HandleUtility.GetHandleSize(gripPosition) * 0.05f * handleScale, Handles.DotHandleCap, 0f);
                    if (GUI.changed)
                    {
                        radius = Vector3.Distance(dragged, center);
                    }

                    GUI.changed |= callerChanged;
                    Handles.color = color;
                }

                if (drawArcs)
                {
                    Handles.DrawWireArc(center, axes[i], axes[(i + 1) % 4], 360f, radius);
                }
            }

            return radius;
        }
    }
}
