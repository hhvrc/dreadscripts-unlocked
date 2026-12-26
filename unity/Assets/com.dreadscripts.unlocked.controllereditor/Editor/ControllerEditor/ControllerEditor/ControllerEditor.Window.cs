// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// The window half of the ControllerEditor type: its EditorWindow message handlers and the menu item
// that opens it. Every other partial in this folder holds statics; these are the only instance
// members the shipped type has, which is why ControllerEditor.State.cs had to stop declaring the
// type `static` before this file could exist. See that file's header.
//
//   InterruptWrapper -> ShowWindow,  line 8578
//   OnGUI            -> OnGUI,       line 8583
//   OnFocus          -> OnFocus,     line 8831
//   PrintWrapper     -> OnUndoRedo,  line 8836
//   OnDisable        -> OnDisable,   line 8842
//   OnEnable         -> OnEnable,    line 8857
// ShowWindow is the [MenuItem] entry point; the attribute sits one line above the declaration, at
// decompiled 8577.
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// ================================ LICENCE GATE, NOT PORTED ====================================
//
// The shipped OnGUI opens `if (!OrderVisitor(this)) return;`. OrderVisitor is this tool's licence
// gate, the ControllerEditor counterpart of ADOverhaul's FlushConfiguration: when unlicensed it
// draws the activation UI over the whole window and returns false. It is dropped on the same basis
// as every other licence wall in this package -- the vendor's validation endpoint is gone, so the
// gate can only ever fail, and it would lock out precisely the legitimate holders this restoration
// exists for. The window here behaves as fully licensed and draws its contents unconditionally.
//
// The restored window uses the shared state inspector and the parameter and graph
// actions in ControllerEditor.GraphActions.cs. Diagnostics cover failed hooks.
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Window lifecycle

        /// <summary>
        /// Opens the Controller Editor window, or focuses it if it is already open.
        /// </summary>
        /// <remarks>
        /// The leading space in the title is the shipped value, not a typo: it offsets the tab label
        /// from the icon that is assigned immediately after. The icon is Unity's built-in
        /// <c>d_EditCollider</c>, read through <see cref="EditorGUIUtility.IconContent(string)"/>
        /// rather than shipped as an asset.
        /// </remarks>
        [MenuItem("DreadTools/Controller Editor/Window %t", false, 200)]
        internal static void ShowWindow()
        {
            GetWindow<ControllerEditor>(utility: false, " Controller Editor", focus: true)
                .titleContent.image = EditorGUIUtility.IconContent("d_EditCollider").image;
        }

        /// <summary>
        /// Draws the window: the section toolbar, the title bar, and three of the four editor
        /// sections.
        /// </summary>
        /// <remarks>
        /// See the file header. The licence gate this body opened with is dropped; the two disabled
        /// groups around the title bar are drawn as shipped.
        /// </remarks>
        private void OnGUI()
        {
            Event current = Event.current;
            if ((current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter)
                && current.type == EventType.KeyDown)
            {
                GUI.FocusControl(null);
                Repaint();
                return;
            }

            thresholdControlCounter = 0;

            using (new ScrollViewScope(ref windowScroll))
            {
                using (new GUILayout.HorizontalScope())
                {
                    BoolSetting[] sections =
                    {
                        EditorSettings.Instance.editingTransitions,
                        EditorSettings.Instance.editingStates,
                        EditorSettings.Instance.editingController
                    };
                    string[] labels = { "Transitions", "States", "Controller" };

                    for (int i = 0; i < sections.Length; i++)
                    {
                        EditorGUI.BeginChangeCheck();
                        sections[i].value = EditorUtils.ToggleButton(sections[i], labels[i], EditorStyles.toolbarButton);
                        if (EditorGUI.EndChangeCheck())
                        {
                            // Only the first two mirror their setting into a session flag; the
                            // controller section reads its setting directly every frame.
                            switch (i)
                            {
                                case 0:
                                    transitionSectionVisible = EditorSettings.Instance.editingTransitions;
                                    break;
                                case 1:
                                    stateSectionVisible = EditorSettings.Instance.editingStates;
                                    break;
                            }
                        }
                    }
                }

                EditorGUI.BeginDisabledGroup(!ActiveController);
                using (new GUILayout.VerticalScope(EditorUtils.styles.bigTitleBackground))
                {
                    using (new GUILayout.HorizontalScope())
                    {
                        GUILayout.Space(18f);
                        GUILayout.Label(ActiveStateMachine ? ActiveStateMachine.name : "No Active Machine",
                            EditorUtils.styles.centeredMiniLabel, GUILayout.ExpandWidth(expand: true));

                        // The manual and settings buttons stay live with no controller loaded, which
                        // is why the shipped body closes the group here and opens a second one below.
                        EditorGUI.EndDisabledGroup();

                        if (EditorUtils.Button(EditorUtils.contents.inspectorWindow, GUIStyle.none, GUILayout.Width(18f), GUILayout.Height(18f))
                            && EditorUtility.DisplayDialog("Instructions", "Open Controller Editor's Online Manual?", "Open", "Cancel"))
                        {
                            Application.OpenURL("https://notes.sleightly.dev/ceditor");
                        }

                        if (EditorUtils.Button(EditorUtils.contents.settings, GUIStyle.none, GUILayout.Width(18f), GUILayout.Height(18f)))
                        {
                            ControllerEditorWindow.ShowWindow();
                        }

                        EditorGUI.BeginDisabledGroup(!ActiveController);
                    }

                    if (RootStateMachine && exitTransitionNames.Length != 0)
                    {
                        using (new GUILayout.HorizontalScope())
                        {
                            GUILayout.FlexibleSpace();
                            for (int j = 0; j < exitTransitionNames.Length; j++)
                            {
                                GUILayout.Label(exitTransitionNames[j], "AssetLabel");
                            }

                            GUILayout.FlexibleSpace();
                        }
                    }
                }

                EditorGUI.EndDisabledGroup();
                EditorUtils.Separator();

                if (ActiveController && ActiveStateMachine) DrawGraphActions();
                DrawTransitionSection();
                SeparatorIf(transitionSectionVisible && (stateSectionVisible || EditorSettings.Instance.editingController.value));
                DrawStateSection();
                SeparatorIf(stateSectionVisible && EditorSettings.Instance.editingController.value);
                DrawControllerSection();

                if (ActiveController && EditorSettings.Instance.editingController) DrawParameters();
                if (HarmonyPatchManager.patchingFailed)
                {
                    EditorGUILayout.HelpBox(HarmonyPatchManager.patchErrorLog, MessageType.Warning);
                    if (GUILayout.Button("Retry Animator integration"))
                        EditorApplication.delayCall += HarmonyPatchManager.RetryPatching;
                }
            }
        }

        /// <summary>
        /// Re-reads everything derived from the selection when the window is focused.
        /// </summary>
        /// <remarks>
        /// One statement, as shipped. Focus is the tool's cheapest "something may have changed while
        /// you were elsewhere" signal: the graph selection lives behind reflection and raises no
        /// event, so returning to this window is one of the two moments a full re-read is worth
        /// doing. The other is Unity's own <see cref="Selection.selectionChanged"/>, which the
        /// shipped code subscribes to the same routine.
        /// </remarks>
        private void OnFocus()
        {
            OnSelectionChange();
        }

        /// <summary>
        /// Rebuilds the shared condition rows after an undo or redo, and repaints.
        /// </summary>
        /// <remarks>
        /// <para>
        /// An undo can rewrite the conditions of a transition that is still selected, which leaves
        /// the shared rows describing conditions that no longer exist while the selection itself is
        /// unchanged -- so <see cref="SyncSelection"/>, which diffs on the selection, would find
        /// nothing to do. That is why the undo handler goes straight to
        /// <see cref="RefreshSharedConditions"/> instead.
        /// </para>
        /// <para>
        /// It is an instance method because it repaints this window, which is also why the
        /// subscription is made in <see cref="OnEnable"/> rather than statically.
        /// </para>
        /// </remarks>
        private void OnUndoRedo()
        {
            InvalidateInventory();
            RefreshSharedConditions();
            Repaint();
        }

        /// <summary>
        /// Clears the three transition-editing modes and drops the undo subscription when the
        /// window is closed or reloaded.
        /// </summary>
        /// <remarks>
        /// The three modes are session state, not settings: a mode armed by a button in the
        /// transition section must not survive the window going away, or the next open would start
        /// mid-gesture.
        /// </remarks>
        private void OnDisable()
        {
            makeMultipleTransitionsMode = false;
            redirectTransitionsMode = false;
            replicateTransitionsMode = false;

            EditorApplication.projectChanged -= InvalidateInventory;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.playmodeStateChanged -= ApplyGraphBackground;
        }

        /// <summary>
        /// Claims the singleton window slot and builds the mixed-value transition pair the
        /// multi-edit inspectors compare against.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The pair is two <see cref="AnimatorStateTransition"/> objects whose every serialised
        /// field is deliberately set to opposite values -- "a" takes each field's low value, "b" its
        /// high one. Wrapping both in one <see cref="SerializedObject"/> makes every property in it
        /// report <c>hasMultipleDifferentValues</c>, which is what lets the transition inspector
        /// draw a real mixed-value dash without inventing one. They are built once and kept for the
        /// lifetime of the domain; nothing ever writes to them.
        /// </para>
        /// <para>
        /// The transitions are plain <c>new</c> objects rather than assets, so they are never saved
        /// and leak nothing into the project. The shipped code does not destroy them either.
        /// </para>
        /// <para>
        /// The undo subscription is written as a remove followed by an add, which is what the
        /// shipped body does and is not redundant: a domain reload can run OnEnable against a
        /// delegate list that survived it, and removing a handler that is not subscribed is a no-op.
        /// </para>
        /// <para>
        /// See the file header for the play-mode subscription this body also makes, which cannot be
        /// written against a modern Unity, and for the one first-open initialiser still deferred.
        /// </para>
        /// </remarks>
        private void OnEnable()
        {
            activeWindow = this;

            EditorApplication.projectChanged -= InvalidateInventory;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.projectChanged += InvalidateInventory;
            Undo.undoRedoPerformed += OnUndoRedo;

            // The graph background is a GUIStyle held in a static field of Unity's own graph code,
            // and entering or leaving play mode rebuilds those styles -- so the cosmetic background
            // has to be written back over the top afterwards or it reverts. Same remove-then-add
            // shape, for the same reason.
            EditorApplication.playmodeStateChanged -= ApplyGraphBackground;
            EditorApplication.playmodeStateChanged += ApplyGraphBackground;

            if (mixedValueTransitionPair == null)
            {
                mixedValueTransitionPair = new[]
                {
                    new AnimatorStateTransition
                    {
                        name = "a",
                        canTransitionToSelf = false,
                        duration = 0f,
                        exitTime = 0f,
                        hasExitTime = false,
                        hasFixedDuration = false,
                        interruptionSource = TransitionInterruptionSource.None,
                        mute = false,
                        offset = 0f,
                        orderedInterruption = false,
                        solo = false
                    },
                    new AnimatorStateTransition
                    {
                        name = "b",
                        canTransitionToSelf = true,
                        duration = 1f,
                        exitTime = 1f,
                        hasExitTime = true,
                        hasFixedDuration = true,
                        interruptionSource = TransitionInterruptionSource.Destination,
                        mute = true,
                        offset = 1f,
                        orderedInterruption = true,
                        solo = true
                    }
                };

                mixedValueTransitionSerialized = new SerializedObject(mixedValueTransitionPair);
            }

            transitionInspectorSerialized = mixedValueTransitionSerialized;

            // The first-open initialisers, in shipped order. The property banks are refreshed
            // against the SerializedObject assigned on the line above, then the condition list is
            // built so the condition editor has something to draw on the very first frame.
            RefreshInspectorProperties();
            RebuildConditionList();

            selectedTransitionEdits ??= new System.Collections.Generic.List<AnimatorGraphReflection.TransitionEditionInfo>();
        }

        #endregion
    }
}
