// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   EditorSettings.SettingBase -> SettingBase, line 1153
//   EditorSettings.SettingBase.defaultValue -> defaultValue, line 1155
//   EditorSettings.SettingBase.Reset -> Reset, line 1157
//   EditorSettings.NonSerializedSettingAttribute -> NonSerializedSettingAttribute, line 1161
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   ADOSettings.SettingBase -> SettingBase, line 1417
//   ADOSettings.SettingBase.defaultValue -> defaultValue, line 1419
//   ADOSettings.SettingBase.QueryCollection -> Reset, line 1421
//   ADOSettings.NonSerializedSettingAttribute -> NonSerializedSettingAttribute, line 1425
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - The base type now holds onChange and CommitChange. Each shipped subclass declared its own callback
//   and repeated the same sequence, callback first and then save.
// - DrawResetButton replaces the reset control in each draw method, because Common cannot refer to
//   either tool's icon table. The default is ADOverhaul's icon, tooltip, tightLabel style and 18 by 18
//   size, plus a link cursor that ADOverhaul did not have. ControllerEditorWindow.OnGUI assigns
//   resetButton while it draws, so its rows get IconButton and the trimmed icon as shipped (EditorUtils.cs
//   lines 165, 329 and 5488). Its Vector2 rows used the tight style; they now match the rows beside them.
//
// NOTES
// resetButton is one static for both tools. ControllerEditorWindow restores it in a finally block, or
// ADOverhaul's rows would change too.
//
// Audit status: VERIFIED -- both type declarations, the lifted callback sequence and both reset buttons
// were compared with the two exports (2026-12-28). Not run in Unity.

using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// One persisted editor setting: a value that saves itself when assigned, remembers what it was
    /// created with, and knows how to draw itself.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Settings are declared as initialised fields of a product's settings class, and that class is
    /// round-tripped through <see cref="JsonUtility"/>. Only the <c>[SerializeField]</c> members of
    /// each subclass survive that trip; <see cref="defaultValue"/> and the change callbacks do not,
    /// and are re-established by the field initialiser running during deserialisation. That is the
    /// whole of the default-value mechanism: a setting absent from the stored JSON — because it was
    /// added after the JSON was written — simply keeps what its initialiser gave it.
    /// </para>
    /// <para>
    /// Values are stored by <see cref="JsonUtility"/>, whose number formatting and parsing are
    /// culture-invariant, so a settings block written under one locale reads back correctly under
    /// another.
    /// </para>
    /// </remarks>
    internal abstract class SettingBase
    {
        /// <summary>
        /// The value the setting was constructed with, boxed. Each subclass unboxes it with a hard
        /// cast in <see cref="Reset"/>, so the box must hold exactly the subclass's value type.
        /// </summary>
        internal object defaultValue;

        internal readonly Action onChange;

        protected SettingBase(object defaultValue, Action onChange)
        {
            this.defaultValue = defaultValue;
            this.onChange = onChange;
        }

        /// <summary>Runs the change callback, then requests a save. Call after storing the new value.</summary>
        protected void CommitChange()
        {
            onChange?.Invoke();
            SettingsPersistence.Save();
        }

        /// <summary>Returns the setting to <see cref="defaultValue"/>, saving as any assignment does.</summary>
        internal abstract void Reset();

        /// <summary>
        /// Draws the small revert button that sits at the right of most settings rows. Assign to
        /// have a product draw it with its own icon table and button style.
        /// </summary>
        /// <remarks>
        /// The default below reproduces the button ADOverhaul shipped, and the one ControllerEditor
        /// used for vector settings: an 18x18 refresh icon with no button chrome. ControllerEditor's
        /// other settings rows went through its <c>EditorUtils.IconButton</c> instead, which sizes
        /// the button to a line height and adds a link cursor — a product wanting that back assigns
        /// it here.
        /// </remarks>
        internal static Func<bool> resetButton { get; set; }

        private static GUIContent resetContent;

        private static GUIStyle resetStyle;

        internal static bool DrawResetButton()
        {
            if (resetButton != null)
            {
                return resetButton();
            }

            // Built lazily rather than in a static initialiser: both of these need the editor skin,
            // which is not loaded when the static constructor would run.
            if (resetContent == null)
            {
                resetContent = new GUIContent(EditorGUIUtility.IconContent("Refresh").image, "Reset");
            }

            if (resetStyle == null)
            {
                resetStyle = new GUIStyle(GUI.skin.label)
                {
                    padding = new RectOffset(),
                    margin = new RectOffset(1, 1, 1, 1)
                };
            }

            bool clicked = GUILayout.Button(resetContent, resetStyle, GUILayout.Width(18f), GUILayout.Height(18f));
            SharedEditorUtils.AddLinkCursor();
            return clicked;
        }
    }

    /// <summary>
    /// Marks a settings field that cannot go through <see cref="JsonUtility"/> with the rest of the
    /// block — typically a reference to a Unity object — so that it is persisted separately.
    /// </summary>
    /// <remarks>
    /// A product's settings class collects these fields by reflection and writes each one as its own
    /// <see cref="EditorJsonUtility"/> entry alongside the main block, keyed by field name. That
    /// keying is why such a field can be renamed only at the cost of its stored value.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Field)]
    internal class NonSerializedSettingAttribute : Attribute
    {
    }
}
