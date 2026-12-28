// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/SearchablePickerPopup.cs
//   nested class PickerEntry -> unchanged,   lines 12-40
//     index, value, isVisible -> unchanged
//     extraData    -> content, line 18 -- every caller stored exactly one GUIContent
//     constructor  -> PickerEntry(T, int),   line 30
//     FirstExtra() -> NOT PORTED, line 25 -- content is read directly
//     MapSystem    -> NOT PORTED, line 22 -- obfuscator scaffolding: an always-null static, and
//     AddSystem()  -> NOT PORTED, line 36 -- the "is it still null" method that reads it
//   title, searchString, entries, drawEntry, onSelected, searchFilter, hasSearch, maxWidth,
//   isFirstFrame, scrollPosition, entryRects -> unchanged,   lines 42-62
//   entryStyle       -> unchanged,   lines 64-74
//   WriteSystem      -> NOT PORTED, line 76 -- the outer class's own always-null static, and
//   RemoveSystem()   -> NOT PORTED, line 190 -- its null-check; the same scaffolding as above
//   constructor      -> SearchablePickerPopup,   line 78
//   EnableSearch     -> unchanged,   line 87
//   SortBy           -> unchanged,   line 93
//   SetExtraData     -> NOT PORTED, line 98 -- callers assign content directly
//   OnGUI            -> unchanged,   line 107
//   GetWindowSize    -> unchanged,   line 175
//   Show             -> NOT PORTED, line 185 -- replaced by ShowAtScreenRect, see the deviations
//   Parameters, renamed from the decompiler's placeholders and read off their use sites:
//     PickerEntry ctor spec/cust_size  -> value/index
//     ctor param/attr/third/reference2 -> title/items/drawEntry/onSelected
//     EnableSearch key                 -> searchFilter
//     SortBy param                     -> keySelector
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference. Nothing from the type is left unported apart from the
// four scaffolding members, the two extra-data helpers and Show, all named above.
//
// NOTES
// The four scaffolding members are two always-null statics with a "is it still null" method each. The
// only occurrences of any of the four identifiers in the whole ControllerEditor export are their
// own declarations and the two null-checks; nothing calls or assigns them.
//
// The three EditorUtils helpers this file calls have all landed, and are used here under their real
// signatures rather than anticipated ones: ColorTexture (decompiled ReflectList) in
// EditorUtils/EditorUtils.Textures.cs, Separator (decompiled MapQueue) in
// EditorUtils/EditorUtils.Separators.cs, and the styles accessor (decompiled CalcError) in
// EditorUtils/EditorUtils.Styles.cs. Two consequences for the call sites here: the separator call
// passes no arguments, exactly as the decompiled `EditorUtils.MapQueue()` does, so it takes that
// helper's own defaults; and styles is a property in the port, so the decompiled
// `EditorUtils.styles()` call becomes a property read. An earlier note in this header said the
// first two were still unported and named them under the names they were expected to take -- both
// guesses turned out to match what landed, and the note went stale when those partials arrived.
//
// ScrollViewScope was lifted into DreadScripts.Common by its own port, which is why this file has a
// using for that namespace where the decompiled source has none. The two `base.editorWindow` uses
// in the decompiled OnGUI are written `editorWindow` here; it is the same inherited member.
//
// DELIBERATE DEVIATION
// Four differences from the shipped type. None is a transcription.
//   * PickerEntry.extraData, an object array filled by SetExtraData and read through FirstExtra, is
//     a single GUIContent field named content that callers assign themselves.
//   * Show(Rect), which calls PopupWindow.Show with the rect it is given, is replaced by
//     ShowAtScreenRect. That converts a screen rect to GUI space for the same call and records the
//     activator and click position.
//   * OnGUI starts with a KeepOnSourceDisplay call on every frame after the first, and repaints
//     while sourceAnchor is set as well as while the mouse is over the popup. Neither is shipped.
//   * OnClose destroys the two entryStyle background textures. The shipped type has no OnClose and
//     leaves them to Unity.
//
// Audit status: VERIFIED -- re-diffed in full on 2026-12-27 against all 194 lines of the current
// reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/SearchablePickerPopup.cs,
// after the edits made since the a81abe4 stamp. Every line number above lands on the member named,
// including the unported ones and the Show entry added on this pass. PickerEntry's remaining
// fields and constructor, the eleven outer fields, entryStyle with both colour triples, the
// constructor, EnableSearch, SortBy and GetWindowSize match statement for statement. OnGUI matches
// apart from the two additions listed above: title and separator, the first-frame control name,
// the filter loop, the measured-rect click target, the VerticalScope around drawEntry, the
// repaint-only rect capture and width tracking, and the first-frame focus. The width test is
// written `width > maxWidth` where the decompile has `!(width <= maxWidth)`. The extraData change
// was checked against the export's callers: the only SetExtraData selectors (ControllerEditor.cs
// 4209-4215 and 6150-6156) return a one-element array holding a GUIContent, and both FirstExtra
// reads (4205, 6146) cast it to GUIContent. OnClose destroys nothing shared: ColorTexture builds a
// new texture on every call, in the export (EditorUtils.cs 7133-7141) and in the port's
// EditorUtils.Textures.cs alike. The separator call moved
// to Common.SharedEditorUtils.Separator, compared with the shipped default-argument path
// (EditorUtils.cs 5725-5734). Not covered: KeepOnSourceDisplay and FitPopup in
// EditorUtils.GuiHelpers.cs have no export counterpart and their multi-monitor placement needs the
// editor, and the port's three call sites that construct this popup were not re-read.

using System;
using System.Collections.Generic;
using System.Linq;
using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// A dropdown list of arbitrary items with an optional search box, where the caller draws each
    /// row itself. Used wherever a plain <see cref="GenericMenu"/> would be too plain — property and
    /// type pickers that want icons, two-line rows or a filter.
    /// </summary>
    /// <typeparam name="T">The item type being picked.</typeparam>
    /// <remarks>
    /// Rows are drawn by the caller's delegate, so this class never knows how tall or wide a row is
    /// until it has drawn one. Everything awkward here follows from that: the row's clickable area
    /// and the window's width both come from rects measured on a previous frame, which is what
    /// <see cref="isFirstFrame"/> tracks.
    /// </remarks>
    internal class SearchablePickerPopup<T> : PopupWindowContent
    {
        /// <summary>One row: the item, where it came from, and whatever the caller attached to it.</summary>
        internal class PickerEntry
        {
            /// <summary>Position in the list the popup was constructed from, kept through sorting.</summary>
            internal readonly int index;

            internal readonly T value;

            /// <summary>
            /// Optional label cached by the caller. The drawing delegate runs for every visible row
            /// on every repaint, which is too often to repeat icon lookups.
            /// </summary>
            internal GUIContent content;

            /// <summary>False while the current search string filters this row out.</summary>
            internal bool isVisible = true;

            internal PickerEntry(T value, int index)
            {
                this.value = value;
                this.index = index;
            }
        }

        private readonly string title;

        private string searchString;

        internal PickerEntry[] entries;

        private readonly Action<PickerEntry> drawEntry;

        private readonly Action<int, T> onSelected;

        private Func<T, string, bool> searchFilter;

        private bool hasSearch;

        /// <summary>Widest row measured on the first frame; the window is sized to it afterwards.</summary>
        private float maxWidth;

        private bool isFirstFrame = true;

        private Vector2 scrollPosition;

        /// <summary>
        /// Where each row was drawn last frame, used as its clickable area this frame. Index-parallel
        /// to <see cref="entries"/> as it stood at construction, so it must not be resized by sorting.
        /// </summary>
        private readonly Rect[] entryRects;

        /// <summary>
        /// A style with nothing but hover and pressed backgrounds, so the click target over a row
        /// shows selection feedback without drawing anything over the row itself.
        /// </summary>
        internal readonly GUIStyle entryStyle = new GUIStyle
        {
            hover = { background = EditorUtils.ColorTexture(new Color(0.302f, 0.302f, 0.302f)) },
            active = { background = EditorUtils.ColorTexture(new Color(0.1725f, 0.3647f, 0.5294f)) }
        };

        public override void OnClose()
        {
            // Each popup creates its own two textures, separate from the skin.
            UnityEngine.Object.DestroyImmediate(entryStyle.hover.background);
            UnityEngine.Object.DestroyImmediate(entryStyle.active.background);
            base.OnClose();
        }

        /// <param name="title">Heading drawn above the list; pass empty for none.</param>
        /// <param name="items">The items to offer.</param>
        /// <param name="drawEntry">Draws one row. Called for every visible row, every repaint.</param>
        /// <param name="onSelected">Receives the picked item and its original index.</param>
        public SearchablePickerPopup(string title, IEnumerable<T> items, Action<PickerEntry> drawEntry, Action<int, T> onSelected)
        {
            this.title = title;
            this.onSelected = onSelected;
            this.drawEntry = drawEntry;
            entries = items.Select((item, i) => new PickerEntry(item, i)).ToArray();
            entryRects = new Rect[entries.Length];
        }

        /// <summary>
        /// Adds the search box, filtering rows with <paramref name="searchFilter"/> (item, search
        /// string) as the user types.
        /// </summary>
        public void EnableSearch(Func<T, string, bool> searchFilter)
        {
            hasSearch = true;
            this.searchFilter = searchFilter;
        }

        /// <summary>
        /// Reorders the rows by a key. Each entry keeps the index it was constructed with, so
        /// <see cref="onSelected"/> still reports the caller's own ordering.
        /// </summary>
        public void SortBy(Func<T, object> keySelector)
        {
            entries = keySelector == null ? entries : entries.OrderBy(entry => keySelector(entry.value)).ToArray();
        }

        private Rect? sourceAnchor;
        private Vector2 sourcePoint;

        internal void ShowAtScreenRect(Rect activator, Rect click)
        {
            // The click selects the display. The shifted row positions the
            // picker, even if Unity first opened it on another monitor.
            sourceAnchor = activator;
            sourcePoint = click.position;
            PopupWindow.Show(GUIUtility.ScreenToGUIRect(activator), this);
        }

        public override void OnGUI(Rect rect)
        {
            if (!isFirstFrame) EditorUtils.KeepOnSourceDisplay(editorWindow, ref sourceAnchor, sourcePoint);
            using (new GUILayout.AreaScope(rect))
            {
                Event current = Event.current;
                using (new ScrollViewScope(ref scrollPosition))
                {
                    if (!string.IsNullOrEmpty(title))
                    {
                        GUILayout.Label(title, EditorUtils.styles.centeredBoldRichLabel);
                        Common.SharedEditorUtils.Separator();
                    }

                    if (hasSearch)
                    {
                        EditorGUI.BeginChangeCheck();
                        if (isFirstFrame)
                        {
                            // Named only while the name is needed: the focus below is by name, but
                            // once focus lands IMGUI tracks it by control id, which stays stable
                            // across frames as long as the layout does.
                            GUI.SetNextControlName(title + "SearchBar");
                        }

                        searchString = EditorGUILayout.TextField(searchString, GUI.skin.GetStyle("SearchTextField"));
                        if (EditorGUI.EndChangeCheck())
                        {
                            foreach (PickerEntry entry in entries)
                            {
                                entry.isVisible = searchFilter(entry.value, searchString);
                            }
                        }
                    }

                    EventType eventType = current.type;
                    for (int i = 0; i < entries.Length; i++)
                    {
                        PickerEntry entry = entries[i];
                        if (!entry.isVisible)
                        {
                            continue;
                        }

                        // The click target is a fixed-rect button over where this row was drawn last
                        // frame, laid down before the row so the row's own content draws on top of
                        // the highlight. On the first frame no rect has been measured yet, so the
                        // list is not clickable until it has been drawn once.
                        if (!isFirstFrame && GUI.Button(entryRects[i], string.Empty, entryStyle))
                        {
                            onSelected(entry.index, entry.value);
                            editorWindow.Close();
                        }

                        using (new GUILayout.VerticalScope())
                        {
                            drawEntry(entry);
                        }

                        if (eventType == EventType.Repaint)
                        {
                            entryRects[i] = GUILayoutUtility.GetLastRect();
                            if (isFirstFrame && entryRects[i].width > maxWidth)
                            {
                                maxWidth = entryRects[i].width;
                            }
                        }
                    }

                    if (eventType == EventType.Repaint && isFirstFrame)
                    {
                        isFirstFrame = false;

                        // Focus is claimed after the first full pass, not during it: the control has
                        // to exist before it can be focused by name. From here the user can type
                        // straight into the filter without clicking the field, and Escape reaches
                        // the host popup window, which closes itself.
                        GUI.FocusControl(title + "SearchBar");
                    }
                }

                // PopupWindow does not repaint on mouse movement, so the hover highlight would only
                // update when something else forced a frame.
                if (sourceAnchor.HasValue || rect.Contains(current.mousePosition))
                {
                    editorWindow.Repaint();
                }
            }
        }

        public override Vector2 GetWindowSize()
        {
            Vector2 windowSize = base.GetWindowSize();
            if (!isFirstFrame)
            {
                // Widest row plus room for the vertical scrollbar. Height is left at the default, so
                // the first frame is drawn at the default size and the window snaps to its real
                // width immediately afterwards.
                windowSize.x = maxWidth + 21f;
            }

            return windowSize;
        }
    }
}
