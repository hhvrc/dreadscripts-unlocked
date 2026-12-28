// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/GUILayoutUtils.cs
//   GUILayoutUtils -> GUILayoutUtils, lines 9-164
//   defaultLineColor -> separatorColor
//   splitterGUILayoutType -> unchanged
//   splitterStateType -> unchanged
//   splitterStateConstructor -> unchanged
//   beginSplitMethod -> unchanged
//   endLayoutGroupMethod -> unchanged
//   SplitterGUILayoutType -> SplitterGUILayoutType, line 24
//   SplitterStateType -> SplitterStateType, line 30
//   SplitterStateConstructor -> SplitterStateConstructor, line 36
//   BeginSplitMethod -> BeginSplitMethod, line 46
//   EndLayoutGroupMethod -> EndLayoutGroupMethod, line 62
//   CreateSplitterState -> CreateSplitterState, line 71
//   BeginHorizontalSplit -> NOT PORTED, line 76 -- wrapper; its one caller uses BeginSplit(vertical: false)
//   BeginVerticalSplit -> NOT PORTED, line 81 -- wrapper with no callers in the export
//   BeginSplit -> BeginSplit, line 86
//   EndSplit -> EndSplit, line 97
//   DrawTitle(string) -> TitleField(string), line 102
//   DrawTitle(GUIContent) -> TitleField(GUIContent), line 107
//   DrawVerticalLine -> DrawVerticalSeparator, line 114
//   DrawHorizontalLine -> DrawHorizontalSeparator, line 129
//   DrawUnderline -> DrawUnderline, line 144
//   VisitIterator -> NOT PORTED, line 160 -- GetMethod wrapper inlined into EndLayoutGroupMethod
// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/SplitterGUIUtils.cs
//   SplitterGUIUtils -> GUILayoutUtils, lines 9-159
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// ControllerEditor has the same members at the same lines, but calls GetMethod directly and has no
// VisitIterator. Nothing else in its export references SplitterGUIUtils. The reflection accessors
// became private properties, and splitterGUILayoutType became private. Neither has outside callers.
//
// Audit status: VERIFIED -- both copies diffed statement by statement. Type names, reflected signatures
// and binding flags, null fallbacks, colors, rectangle offsets and spacing match.

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// Layout helpers: resizable split panes, section titles and separator lines.
    /// </summary>
    /// <remarks>
    /// Unity's splitter (<c>UnityEditor.SplitterGUILayout</c> and <c>UnityEditor.SplitterState</c>)
    /// is internal to the editor assembly, so it is reached by reflection. Every reflected member is
    /// resolved once and cached; if a future Unity version renames or removes one, the corresponding
    /// property returns null and the split calls throw rather than silently drawing nothing.
    /// </remarks>
    internal static class GUILayoutUtils
    {
        private const string SplitterGUILayoutTypeName =
            "UnityEditor.SplitterGUILayout, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null";

        private const string SplitterStateTypeName =
            "UnityEditor.SplitterState, UnityEditor, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null";

        private static readonly Color separatorColor = new Color(0.33f, 0.33f, 0.33f);

        private static Type splitterGUILayoutType;
        private static Type splitterStateType;
        private static ConstructorInfo splitterStateConstructor;
        private static MethodInfo beginSplitMethod;
        private static MethodInfo endLayoutGroupMethod;

        private static Type SplitterGUILayoutType =>
            splitterGUILayoutType ?? (splitterGUILayoutType = Type.GetType(SplitterGUILayoutTypeName));

        private static Type SplitterStateType =>
            splitterStateType ?? (splitterStateType = Type.GetType(SplitterStateTypeName));

        private static ConstructorInfo SplitterStateConstructor =>
            splitterStateConstructor ?? (splitterStateConstructor =
                SplitterStateType.GetConstructor(new[] { typeof(float[]) }));

        private static MethodInfo BeginSplitMethod =>
            beginSplitMethod ?? (beginSplitMethod = SplitterGUILayoutType.GetMethod(
                "BeginSplit",
                new[] { SplitterStateType, typeof(GUIStyle), typeof(bool), typeof(GUILayoutOption[]) }));

        private static MethodInfo EndLayoutGroupMethod =>
            endLayoutGroupMethod ?? (endLayoutGroupMethod = typeof(GUILayoutUtility).GetMethod(
                "EndLayoutGroup", BindingFlags.Static | BindingFlags.NonPublic));

        /// <summary>
        /// Creates the opaque <c>SplitterState</c> to hand to
        /// <see cref="BeginSplit"/>. <paramref name="relativeSizes"/> gives one weight per
        /// pane; the state must be kept alive across frames, since it carries the sizes the user has
        /// dragged the splitters to.
        /// </summary>
        public static object CreateSplitterState(params float[] relativeSizes)
        {
            return SplitterStateConstructor.Invoke(new object[] { relativeSizes });
        }

        public static void BeginSplit(object state, GUIStyle style = null, bool vertical = true, params GUILayoutOption[] options)
        {
            BeginSplitMethod.Invoke(null, new object[] { state, style ?? GUIStyle.none, vertical, options });
        }

        public static void EndSplit()
        {
            EndLayoutGroupMethod.Invoke(null, null);
        }

        /// <summary>Draws a bold section title with a separator line beneath it.</summary>
        public static void TitleField(string title)
        {
            TitleField(new GUIContent(title));
        }

        /// <summary>Draws a bold section title with a separator line beneath it.</summary>
        public static void TitleField(GUIContent title)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            DrawHorizontalSeparator();
            GUILayout.Space(7f);
        }

        /// <summary>
        /// Draws a vertical rule down the left edge of <paramref name="rect"/>, defaulting to the
        /// last laid-out rect.
        /// </summary>
        public static void DrawVerticalSeparator(Rect rect = default(Rect), Color color = default(Color))
        {
            if (color == default(Color))
            {
                color = separatorColor;
            }

            if (rect == default(Rect))
            {
                rect = GUILayoutUtility.GetLastRect();
            }

            rect.width = 1.5f;
            rect.x -= 2f;
            EditorGUI.DrawRect(rect, color);
        }

        /// <summary>Reserves a thin layout row and draws a horizontal rule through it.</summary>
        public static void DrawHorizontalSeparator(Color color = default(Color))
        {
            if (color == default(Color))
            {
                color = separatorColor;
            }

            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(3.5f));
            rect.height = 1.5f;
            rect.y += 1f;
            rect.x -= 2f;
            rect.width += 6f;
            EditorGUI.DrawRect(rect, color);
        }

        /// <summary>
        /// Draws a rule just below <paramref name="rect"/> (defaulting to the last laid-out rect) and
        /// advances the layout past it — an underline for content that has already been drawn.
        /// </summary>
        public static void DrawUnderline(Rect rect = default(Rect), Color color = default(Color), float thickness = 1.5f)
        {
            if (color == default(Color))
            {
                color = separatorColor;
            }

            if (rect == default(Rect))
            {
                rect = GUILayoutUtility.GetLastRect();
            }

            rect.y += rect.height + thickness;
            rect.height = thickness;
            EditorGUI.DrawRect(rect, color);
            GUILayout.Space(thickness * 3f);
        }
    }
}
