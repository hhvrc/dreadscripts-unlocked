// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using DreadScripts.Common;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        private static Contents contentsInstance;

        /// <summary>
        /// The shared icon table, built on first use. Not built eagerly: every entry calls
        /// <see cref="EditorGUIUtility.IconContent(string)"/>, which is only valid once the editor
        /// skin has loaded.
        /// </summary>
        internal static Contents contents => contentsInstance ?? (contentsInstance = new Contents());

        /// <summary>
        /// Every icon the tool draws. Field names come from each entry's tooltip where it has one,
        /// and from its built-in icon name otherwise.
        /// </summary>
        internal sealed class Contents : ToolContents
        {
            // ── Mode toggles ────────────────────────────────────────────────────────────────
            internal readonly GUIContent simpleMode = IconContent("Prefab Icon", "Simple Mode");
            internal readonly GUIContent advancedMode = IconContent("GameObject Icon", "Advanced Mode");

            // ── Clip handling ───────────────────────────────────────────────────────────────
            internal readonly GUIContent defaultMergeClip = IconContent("NetworkStartPosition Icon", "Default Merge Clip");
            internal readonly GUIContent defaultReplaceClip = IconContent("CompositeCollider2D Icon", "Default Replace Clip");
            internal readonly GUIContent keyframeSemiSelected = EditorGUIUtility.IconContent("curvekeyframesemiselectedoverlay");
            internal readonly GUIContent keyframeWeighted = EditorGUIUtility.IconContent("curvekeyframeweighted");
            internal readonly GUIContent linear = IconContent("EditCollider", "Linear");
            internal readonly GUIContent loopingClip = IconContent("preAudioLoopOff", "Looping Clip");

            // ── Clipboard and defaults ──────────────────────────────────────────────────────
            internal readonly GUIContent copy = IconContent("SaveActive", "Copy");
            internal readonly GUIContent paste = IconContent("Clipboard", "Paste");
            internal readonly GUIContent restoreDefaults = IconContent("Refresh", "Restore Defaults");

            // ── Animator graph element types ────────────────────────────────────────────────
            internal readonly GUIContent animatorStates = IconContent("AnimatorState Icon", "Animator States");
            internal readonly GUIContent stateMachines = IconContent("AnimatorStateMachine Icon", "StateMachines");
            internal readonly GUIContent stateMachineBehaviours = IconContent("dll Script Icon", "StateMachine Behaviors");
            internal readonly GUIContent transitions = IconContent("AnimatorStateTransition Icon", "Transitions");
            internal readonly GUIContent blendTrees = IconContent("BlendTree Icon", "BlendTrees");
            internal readonly GUIContent animationClip = IconContent("Animation.Play", "Animation Clip");

            /// <summary>
            /// The six entries above, in the order the element-type filter toolbar draws them.
            /// Built in the constructor because a field initialiser cannot read sibling fields.
            /// </summary>
            internal readonly GUIContent[] animatorElementTypes;

            // ── Layer and transition editing ────────────────────────────────────────────────
            internal readonly GUIContent switchLayer = IconContent("UnityEditor.VersionControl", "Switch");
            internal readonly GUIContent separate = IconContent("BlendTree Icon", "Separate");
            internal readonly GUIContent merge = IconContent("AnimatorStateTransition Icon", "Merge");
            internal readonly GUIContent shared = IconContent("Animation.Record", "Shared?");
            internal readonly GUIContent removeCondition = IconContent("Toolbar Minus", "Remove Condition");
            internal readonly GUIContent removeElement = IconContent("Toolbar Minus", "Remove element from list");
            internal readonly GUIContent deselect = IconContent("winbtn_win_close", "Deselect");
            internal readonly GUIContent settings = IconContent("_Popup", "Settings");
            internal readonly GUIContent invalidPattern = IconContent("CollabError", "Invalid Pattern");

            // ── Bare images ─────────────────────────────────────────────────────────────────
            internal readonly Texture bodySilhouette = EditorGUIUtility.IconContent("BodySilhouette").image;
            internal readonly Texture trash = EditorGUIUtility.IconContent("TreeEditor.Trash").image;
            internal readonly GUIContent folderOpened = EditorGUIUtility.IconContent("FolderOpened Icon");

            // ── Session-cached icons ────────────────────────────────────────────────────────
            // These are trimmed copies of built-in icons, so they are kept in SessionState rather
            // than re-trimmed after every domain reload. See CachedIcon.
            internal readonly CachedIcon reset = new CachedIcon("Refresh", "ds-icon-refresh", "Reset");
            internal readonly CachedIcon note = new CachedIcon("console.warnicon.inactive.sml", "ds-icon-note");
            internal readonly CachedIcon ping = new CachedIcon("Lightmapping", "ds-icon-light", "Ping");
            internal readonly CachedIcon visible = new CachedIcon("scenevis_visible_hover", "ds-icon-visible", "Visible");
            internal readonly CachedIcon hidden = new CachedIcon("scenevis_hidden_hover", "ds-icon-hidden", "Hidden");
            internal readonly CachedIcon mirror = new CachedIcon("Mirror", "ds-icon-mirror", "Mirror");

            // ── Toolbar and window chrome ───────────────────────────────────────────────────
            internal readonly GUIContent edit = IconContent("editicon.sml");
            internal readonly GUIContent settingsGear = IconContent("settings");
            internal readonly GUIContent selectable = IconContent("Selectable Icon");
            internal readonly GUIContent eyeDropper = IconContent("eyeDropper.Large");
            internal readonly GUIContent addNew = IconContent("d_CreateAddNew@2x");
            internal readonly GUIContent pickable = IconContent("d_scenepicking_pickable_hover@2x");
            internal readonly GUIContent notPickable = IconContent("d_scenepicking_notpickable@2x");
            internal readonly GUIContent close = IconContent("winbtn_win_close");
            internal readonly GUIContent search = IconContent("Search Icon");
            internal readonly GUIContent blendTree = IconContent("BlendTree Icon");
            internal readonly GUIContent findDependencies = IconContent("UnityEditor.FindDependencies");
            internal readonly GUIContent sceneHierarchy = IconContent("UnityEditor.SceneHierarchyWindow");
            internal readonly GUIContent folderAdded = IconContent("Collab.FolderAdded");
            internal readonly GUIContent sort = IconContent("AlphabeticalSorting", "Sort");

            internal Contents() : base(refreshIcons: false)
            {
                animatorElementTypes = new[]
                {
                    stateMachines, animatorStates, transitions,
                    blendTrees, stateMachineBehaviours, animationClip
                };
            }
        }
    }
}
