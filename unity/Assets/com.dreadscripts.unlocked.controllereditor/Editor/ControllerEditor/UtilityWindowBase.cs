// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/UtilityWindowBase.cs
//
// NOT PORTED
// The decompile also carries `private static readonly PropertyInfo positionProperty` (a reflected
// lookup of EditorWindow.position) which nothing in the assembly reads -- ShowAt sets
// `base.position` directly. Dropped as dead, along with the unreferenced CancelClient/
// RestartClient decoy pair.
//
// Audit status: VERIFIED -- re-diffed in full on 2026-12-27 against all 100 lines of the current
// export file, after the one edit made since the a81abe4 stamp. The five fields, Create, CloseAll,
// ShowAt, Confirm, OnGUI and the three abstract members all match statement for statement. The two
// mangled explicit-interface names are the Title/OnCustomGUI pair described in the class remarks.
// The edit moved the Confirm button from EditorUtils.Button to Common.EditorGuiUtils.Button. Both
// were read: each forwards a new GUIContent to ToggleButton(false, content, null, options), which
// defaults the style to GUI.skin.button, calls GUILayout.Toggle and adds the link cursor
// (EditorUtils.cs 5508-5526 and 5554-5563 in the export). ShowAt passes the position vector
// straight to Rect where the shipped code rebuilds it from x and y.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Base for the small modal-ish utility windows (rename, quick input, pickers): a scrolling body
    /// supplied by the subclass, an optional info box, and an optional Confirm button that closes the
    /// window.
    /// </summary>
    /// <typeparam name="T">
    /// The concrete window type, so <see cref="Create"/> and <see cref="CloseAll"/> can work in
    /// terms of it without a cast.
    /// </typeparam>
    /// <remarks>
    /// In the shipped build <c>Title</c> and <c>OnCustomGUI</c> were explicit implementations of an
    /// interface named <c>CustomUtilityWindow&lt;T&gt;</c>. Nothing else in the assembly references
    /// that interface and it survives only as a mangled member name in the decompile, so it is
    /// reconstructed here as plain abstract members — which is all the call sites ever needed.
    /// </remarks>
    internal abstract class UtilityWindowBase<T> : EditorWindow where T : UtilityWindowBase<T>
    {
        /// <summary>
        /// Set to the window itself by <see cref="Create"/>. Unity revives editor windows across
        /// domain reloads, but not the non-serialized state a subclass needs, so a revived window
        /// finds this null and closes itself rather than drawing something half-initialised.
        /// </summary>
        private T self;

        private bool showConfirmButton;

        /// <summary>Set false to grey out the Confirm button while input is incomplete.</summary>
        internal bool canConfirm = true;

        /// <summary>Optional message shown in an info box above the body.</summary>
        internal string helpMessage;

        private Vector2 scrollPosition;

        /// <summary>Window title, supplied by the subclass.</summary>
        internal abstract string Title { get; }

        /// <summary>Draws the window body.</summary>
        internal abstract void OnCustomGUI();

        /// <summary>Called when the user confirms, just before the window closes.</summary>
        internal abstract void OnCustomConfirm();

        /// <summary>
        /// Closes any window of this type that is already open and returns a fresh one. Not shown
        /// yet — call <see cref="ShowAt"/>.
        /// </summary>
        internal static T Create(bool showConfirmButton = true, string helpMessage = "")
        {
            CloseAll();

            T window = CreateInstance<T>();
            window.titleContent.text = window.Title;
            window.showConfirmButton = showConfirmButton;
            window.self = window;
            window.helpMessage = helpMessage;
            return window;
        }

        /// <summary>
        /// Closes every open window of this type, so a second invocation replaces the first rather
        /// than stacking on it.
        /// </summary>
        internal static void CloseAll()
        {
            foreach (T window in Resources.FindObjectsOfTypeAll<T>())
            {
                try
                {
                    window.Close();
                }
                catch
                {
                    // A window Unity has partly torn down can throw from Close; destroying it
                    // outright still gets it off the screen.
                    DestroyImmediate(window);
                }
            }
        }

        /// <summary>Shows the window as a utility window at the given screen position and size.</summary>
        internal void ShowAt(Vector2 screenPosition, Vector2 size)
        {
            ShowUtility();
            position = new Rect(screenPosition, size);
        }

        internal void Confirm()
        {
            OnCustomConfirm();
            Close();
        }

        private void OnGUI()
        {
            if (self == null)
            {
                Close();
                return;
            }

            using (new ScrollViewScope(ref scrollPosition))
            {
                if (!string.IsNullOrEmpty(helpMessage))
                {
                    EditorGUILayout.HelpBox(helpMessage, MessageType.Info);
                }

                OnCustomGUI();
            }

            if (!showConfirmButton)
            {
                return;
            }

            using (new EditorGUI.DisabledScope(!canConfirm))
            {
                if (Common.EditorGuiUtils.Button("Confirm"))
                {
                    Confirm();
                }
            }
        }
    }
}
