// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   SphereHandle -> SphereHandle, lines 814-878
//   SphereHandle.getDistances -> distanceFunc, line 834
//   SphereHandle.Create -> Create, line 840
//   SphereHandle.Draw -> Draw, line 855
//   SphereHandle.GetDistances -> NOT PORTED, line 860 -- wrapper; DrawSphereHandle invokes distanceFunc directly
//   SphereHandle.DrawDefault -> DrawDefault, line 865
//   DrawWorldLabel -> DrawSceneLabel, line 3078
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//   HandleSphere -> SphereHandle, lines 1049-1113
//   HandleSphere.distanceFunc -> distanceFunc, line 1069
//   HandleSphere.Create -> Create, line 1075
//   HandleSphere.Draw -> Draw, line 1090
//   HandleSphere.GetDistances -> NOT PORTED, line 1095 -- wrapper; the shared type exposes distanceFunc
//   HandleSphere.DrawDefault -> DrawDefault, line 1100
//   DrawWorldLabel -> DrawSceneLabel, line 5871
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOT PORTED
// - The unnamed Quaternion, Vector3 and float[] fields. Neither export reads or writes them.
// - The static object field and its null predicate. Neither export assigns the field or calls the predicate.
//
// DELIBERATE DEVIATION
// The label depth guard is z > 0 in ControllerEditor and !(z <= 0) in ADOverhaul. This port uses the
// ControllerEditor form. They only differ for NaN depth, where ADOverhaul tries to draw at a NaN position.
//
// Audit status: VERIFIED -- both copies and both label helpers diffed statement by statement. Factory
// defaults, distance calculation, cap arguments, label gate and label geometry match. The omitted multiply
// by 1 has no effect.

using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// A clickable sphere drawn into the scene view, optionally labelled, with pluggable drawing
    /// and hit-testing.
    /// </summary>
    /// <remarks>
    /// Callers build one per object they want to expose in the scene (a PhysBone, a collider, a
    /// bone position), then drive selection themselves from <see cref="distanceFunc"/> rather than
    /// letting Unity's handle system own the picking. Both <see cref="onDraw"/> and
    /// <see cref="distanceFunc"/> are fields rather than virtual members so a call site can swap in
    /// its own drawing -- typically to tint the sphere by selection state -- and still delegate to
    /// <see cref="DrawDefault"/> for the rest.
    /// </remarks>
    internal struct SphereHandle
    {
        /// <summary>Text drawn above the sphere; nothing is drawn when null or blank.</summary>
        internal string label;

        internal GUIStyle labelStyle;

        internal Vector3 position;

        /// <summary>Radius passed to the handle cap, in world units.</summary>
        internal float size;

        /// <summary>
        /// The control id the handle cap draws under, so the caller can correlate a picked control
        /// back to the object this handle stands for. -1 means the handle is decorative.
        /// </summary>
        internal int controlId;

        internal Action onClick;

        /// <summary>
        /// Returns the screen-space distances used to decide whether the pointer is over this
        /// handle. It returns an array rather than a single value so a handle standing for
        /// something with extent -- a bone chain, a capsule -- can report one distance per part.
        /// </summary>
        internal Func<SphereHandle, float[]> distanceFunc;

        internal Action<SphereHandle> onDraw;

        /// <summary>
        /// Creates a handle with the default sphere-and-label drawing and a single distance measured
        /// to the sphere's silhouette.
        /// </summary>
        /// <param name="size">Radius in world units; the default is deliberately small so handles do not obscure the model.</param>
        /// <param name="controlId">-1 for a handle that is not meant to be picked.</param>
        internal static SphereHandle Create(Vector3 position, string label = "", float size = 0.05f, int controlId = -1, Action onClick = null)
        {
            return new SphereHandle
            {
                onDraw = DrawDefault,

                // A copy of the style, not the shared instance, because a caller is free to recolor
                // its own handle's label and must not tint every bold label in the editor.
                labelStyle = new GUIStyle(EditorStyles.boldLabel),
                distanceFunc = (SphereHandle handle) => new float[1] { HandleUtility.DistanceToCircle(handle.position, handle.size / 2f) },
                position = position,
                size = size,
                label = label,
                controlId = controlId,
                onClick = onClick
            };
        }

        internal void Draw()
        {
            onDraw(this);
        }

        /// <summary>
        /// Draws the sphere cap and its label. Exposed so a caller that replaces
        /// <see cref="onDraw"/> only to change state around the draw -- a color scope, say -- can
        /// still call back into the standard appearance.
        /// </summary>
        internal static void DrawDefault(SphereHandle handle)
        {
            Handles.SphereHandleCap(handle.controlId, handle.position, Quaternion.identity, handle.size, EventType.Repaint);
            if (!string.IsNullOrWhiteSpace(handle.label))
            {
                DrawSceneLabel(handle.label, handle.position, handle.size, handle.labelStyle);
            }
        }

        /// <summary>
        /// Draws <paramref name="text"/> in the scene view at the screen position of
        /// <paramref name="worldPosition"/>, horizontally centred and lifted clear of the handle.
        /// </summary>
        /// <param name="offset">
        /// World-space size of the thing being labelled; the label is raised by an amount that
        /// shrinks with distance so it clears a handle of that size at any zoom.
        /// </param>
        /// <remarks>
        /// Both products carry this as a static helper on their editor-utility class (FindStatus in
        /// ADOverhaul, CreateQueue in ControllerEditor), so this is the shared copy rather than a
        /// third one. It was private while the utility regions were unported; ADOEditorUtility has
        /// since landed and deliberately did not port FindStatus again, and the ADOverhaul root
        /// class calls it directly in three places, so it is internal now.
        /// </remarks>
        internal static void DrawSceneLabel(string text, Vector3 worldPosition, float offset = 0f, GUIStyle style = null)
        {
            if (style == null)
            {
                style = EditorStyles.boldLabel;
            }

            GUIContent content = new GUIContent(text);
            float width = style.CalcSize(content).x;
            Vector3 guiPoint = HandleUtility.WorldToGUIPointWithDepth(worldPosition);

            // Behind the camera: WorldToGUIPointWithDepth still yields a point, but drawing it would
            // put the label on the wrong side of the view.
            if (guiPoint.z > 0f)
            {
                // The second term reduces to a constant 20 pixels; it is transcribed as shipped
                // rather than folded, since only the first term is depth-dependent.
                Vector3 labelPosition = guiPoint - new Vector3(width * 0.5f, offset * 500f / guiPoint.z + guiPoint.z / (guiPoint.z * 0.05f));
                Handles.BeginGUI();
                GUI.Label(new Rect(labelPosition, new Vector2(width, 20f)), content, style);
                Handles.EndGUI();
            }
        }
    }
}
