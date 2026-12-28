// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
//   activeWindow -> activeWindow, line 4467
//   currentController -> currentController, line 4469
//   @class -> rootStateMachine, line 4471
//   activeStateMachine -> activeStateMachine, line 4473
//   windowScroll -> windowScroll, line 4475
//   thresholdControlCounter -> thresholdControlCounter, line 4477
//   writeDefaultsPanelOpen -> writeDefaultsPanelOpen, line 4479
//   subAssetPanelOpen -> subAssetPanelOpen, line 4481
//   stateSectionVisible -> stateSectionVisible, line 4483
//   anyStateNodeSelected -> anyStateNodeSelected, line 4485
//   entryNodeSelected -> entryNodeSelected, line 4487
//   exitNodeSelected -> exitNodeSelected, line 4489
//   hasStateTransitionSelected -> hasStateTransitionSelected, line 4491
//   hasPlainTransitionSelected -> hasPlainTransitionSelected, line 4493
//   showSharedConditions -> showSharedConditions, line 4495
//   exitTransitionNames -> exitTransitionNames, line 4497
//   parameterNames -> parameterNames, line 4499
//   boolParameterNames -> boolParameterNames, line 4501
//   floatParameterNames -> floatParameterNames, line 4503
//   @struct -> copiedBehaviours, line 4505
//   assetInventory -> assetInventory, line 4507
//   mixedValueTransitionPair -> mixedValueTransitionPair, line 4509
//   mixedValueTransitionSerialized -> mixedValueTransitionSerialized, line 4511
//   emptyNodeSelection -> emptyNodeSelection, line 4513
//   selectedStatesSerialized -> selectedStatesSerialized, line 4519
//   transitionInspectorSerialized -> transitionInspectorSerialized, line 4521
//   selectedStateMachines -> selectedStateMachines, line 4523
//   multiTransitionStateMachines -> multiTransitionStateMachines, line 4525
//   multiTransitionStates -> multiTransitionStates, line 4527
//   selectedStates -> selectedStates, line 4529
//   selectedNodes -> selectedNodes, line 4531
//   selectedTransitionEdits -> selectedTransitionEdits, line 4535
//   exitNodeIncomingTransitions -> exitNodeIncomingTransitions, line 4537
//   selectedStateTransitions -> selectedStateTransitions, line 4539
//   selectedTransitions -> selectedTransitions, line 4541
//   focusedTransition -> focusedTransition, line 4543
//   copiedTransitionSettings -> copiedTransitionSettings, line 4545
//   copiedConditions -> copiedConditions, line 4549
//   trackingControlEditor -> trackingControlEditor, line 4561
//   allStatesHaveTrackingControl -> allStatesHaveTrackingControl, line 4569
//   repaintTargetTypes -> repaintTargetTypes, line 4641
//   isDownloadingUpdate -> isDownloadingUpdate, line 4655
//   isCheckingForUpdate -> isCheckingForUpdate, line 4657
//   hasCheckedForUpdate -> hasCheckedForUpdate, line 4659
//   updateAvailable -> updateAvailable, line 4661
//   updateFoldout -> updateFoldout, line 4663
//   announcementFoldout -> announcementFoldout, line 4665
//   extraMenuLinks -> extraMenuLinks, line 4669
//   sharedConditionEditors -> sharedConditionEditors, line 4671
//   allConditionEditors -> allConditionEditors, line 4673
//   focusedConditionEditors -> focusedConditionEditors, line 4675
//   sharedConditionList -> sharedConditionList, line 4677
//   allConditionList -> allConditionList, line 4679
//   focusedConditionList -> focusedConditionList, line 4681
//   subAssetTabIndex -> subAssetTabIndex, line 4683
//   replicateTransitionsMode -> replicateTransitionsMode, line 4717
//   redirectTransitionsMode -> redirectTransitionsMode, line 4719
//   makeMultipleTransitionsMode -> makeMultipleTransitionsMode, line 4721
//   transitionHasExitTimeProperty -> transitionHasExitTimeProperty, line 4723
//   transitionExitTimeProperty -> transitionExitTimeProperty, line 4725
//   transitionHasFixedDurationProperty -> transitionHasFixedDurationProperty, line 4727
//   transitionDurationProperty -> transitionDurationProperty, line 4729
//   transitionOffsetProperty -> transitionOffsetProperty, line 4731
//   transitionInterruptionSourceProperty -> transitionInterruptionSourceProperty, line 4733
//   transitionOrderedInterruptionProperty -> transitionOrderedInterruptionProperty, line 4735
//   transitionCanTransitionToSelfProperty -> transitionCanTransitionToSelfProperty, line 4737
//   transitionSoloProperty -> transitionSoloProperty, line 4739
//   transitionMuteProperty -> transitionMuteProperty, line 4741
//   transitionSectionVisible -> transitionSectionVisible, line 4743
//   actionTargetController -> actionTargetController, line 4751
//   actionSourceName -> actionSourceName, line 4753
//   actionReplacementName -> actionReplacementName, line 4755
//   actionFilterText -> actionFilterText, line 4757
//   matchWholeWord -> matchWholeWord, line 4759
//   addRequiredParameters -> addRequiredParameters, line 4761
//   copiedParameterSuffix -> copiedParameterSuffix, line 4763
//   selectedAction -> selectedAction, line 4765
//   actionScope -> actionScope, line 4767
//   copySourceScope -> copySourceScope, line 4769
//   copyDestination -> copyDestination, line 4771
//   animationWindow -> animationWindow, line 4773
//   previewRoot -> previewRoot, line 4775
//   previewAnimator -> previewAnimator, line 4777
//   forceGameObjectSelectionUpdate -> forceGameObjectSelectionUpdate, line 4781
//   overrideAnimationController -> overrideAnimationController, line 4783
//   overrideAnimationRootActive -> overrideAnimationRootActive, line 4785
//   overrideAnimationRoot -> overrideAnimationRoot, line 4787
//   repaintGraphRequested -> repaintGraphRequested, line 4847
//   rebuildGraphRequested -> rebuildGraphRequested, line 4849
//   categoryLayerScroll -> categoryLayerScroll, line 4879
//   stateRenameOverlay -> stateRenameOverlay, line 4909
//   replaceTransitionsDefault -> replaceTransitionsDefault, line 4981
//   replaceTransitions -> replaceTransitions, line 4983
//   reverseModifiesValues -> reverseModifiesValues, line 4985
//   copiedLayer -> copiedLayer, line 4995
//   RepaintWindow -> RepaintWindow, line 5005
//   HasFocusedTransition -> HasFocusedTransition, line 5074
//
// Line numbers are relative to the decompiled snapshot audited on 2026-12-27; the member names are
// the durable reference.
//
// PARTIAL PORT
// These fields in the export's bank at lines 6627-7163 are not declared here:
// * emptyEdgeSelection, conditionEditorTransitions, selectedEdges and pendingTransitionEdits (lines
//   6675, 6677, 6693 and 6707). SyncSelection no longer keeps edges or pending edits in fields.
// * reflection handles at lines 6731-6741 and 7157-7163, and the update version at line 6827.
// * the style caches, parameter driver editors and state property bank (lines 6711-6719, 6723-6727
//   and 6845-6875). StateSection reads the selected states while drawing.
// * licence and feedback state (lines 6743-6799 and 6807-6813), excluded from this package.
// * reflection handles, layer view, node menu and drag state between lines 6905 and 7155. Other
//   partials and HarmonyPatchManager replace these.
//
// NOTES
// * selectedStates, allStatesHaveTrackingControl and copiedTransitionSettings are internal because
//   other types here read them.
// * isDownloadingUpdate, isCheckingForUpdate, hasCheckedForUpdate, updateAvailable, updateFoldout and
//   announcementFoldout have no reader or writer in this package. The update flow is not ported.
// * Some comments below cite older line numbers or describe retired behaviour.
//   multiTransitionStates, for example, is captured by StartMultiple, not by a selection change.
//
// Audit status: VERIFIED -- every declaration here was matched by script to its export line on
// 2026-12-28. Modifiers, types and initialisers agree, apart from the internal access noted above and
// ControllerAssetInventory, which is a top-level type here. Both method bodies match. This covers the
// declarations only. How each field is used belongs to the file that reads or writes it.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditor.Animations;
using UnityEditor.Graphs;
using UnityEditorInternal;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// The Controller Editor itself: the shared state behind the Harmony patches that rewrite
    /// Unity's Animator window, plus the small standalone window that hosts the bulk-edit panels.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Almost the whole tool lives in patches on <c>UnityEditor.Graphs</c> types rather than in a
    /// window of its own, so nearly every field here is <c>static</c>: a patch is a static method
    /// with no instance to hang state on. This file declares that state and nothing else; the
    /// members that read and write it are ported into sibling <c>ControllerEditor.*.cs</c> files.
    /// </para>
    /// <para>
    /// The type derives from <see cref="EditorWindow"/> because the shipped one does -- see the file
    /// header. Only a handful of its members are instance members; those, and the menu item that
    /// opens the window, are in ControllerEditor.Window.cs.
    /// </para>
    /// </remarks>
    internal partial class ControllerEditor : EditorWindow
    {
        #region Window and controller context

        /// <summary>
        /// The open Controller Editor window, assigned from <c>OnEnable</c>. Used only to repaint;
        /// see <see cref="RepaintWindow"/>.
        /// </summary>
        private static EditorWindow activeWindow;

        /// <summary>
        /// Backing field for the controller the tool is editing, read from the Animator window's
        /// <c>AnimatorControllerTool</c>.
        /// </summary>
        /// <remarks>
        /// Assign it only through <see cref="ActiveController"/>, never directly: that property
        /// lazily fills this field from the Animator window when it is null, and rebuilds the layer
        /// view on change. Writing the field behind its back skips both.
        /// </remarks>
        private static UnityEditor.Animations.AnimatorController currentController;

        /// <summary>
        /// The controller's root state machine, i.e. the state machine of the selected layer rather
        /// than whichever sub-machine is currently open.
        /// </summary>
        private static AnimatorStateMachine rootStateMachine;

        /// <summary>
        /// The state machine the graph is currently showing, which may be a sub-machine several
        /// breadcrumbs deep inside <see cref="rootStateMachine"/>.
        /// </summary>
        private static AnimatorStateMachine activeStateMachine;

        /// <summary>Scroll position of the window's single outer scroll view.</summary>
        private static Vector2 windowScroll;

        /// <summary>
        /// Running counter used to give each condition threshold field a unique GUI control name
        /// ("Threshold0", "Threshold1", ...), reset to zero at the top of every <c>OnGUI</c>.
        /// </summary>
        /// <remarks>
        /// The names exist so keyboard focus can be moved between threshold fields explicitly;
        /// IMGUI has no other way to address a control that is drawn in a loop.
        /// </remarks>
        private static int thresholdControlCounter;

        /// <summary>Whether the "Write Defaults" audit panel is expanded.</summary>
        private static bool writeDefaultsPanelOpen;

        /// <summary>Whether the "Explore Controller Sub-Assets" panel is expanded.</summary>
        private static bool subAssetPanelOpen;

        /// <summary>
        /// Whether the state-editing section is shown. Sticky: once any state is selected it stays
        /// on for the rest of the session unless the corresponding setting turns it off.
        /// </summary>
        private static bool stateSectionVisible;

        /// <summary>Whether the graph's Any State node is part of the current selection.</summary>
        private static bool anyStateNodeSelected;

        /// <summary>Whether the graph's Entry node is part of the current selection.</summary>
        private static bool entryNodeSelected;

        /// <summary>Whether the graph's Exit node is part of the current selection.</summary>
        private static bool exitNodeSelected;

        /// <summary>
        /// Whether the Unity selection contains at least one <see cref="AnimatorStateTransition"/>.
        /// </summary>
        private static bool hasStateTransitionSelected;

        /// <summary>
        /// Whether the Unity selection contains at least one plain <see cref="AnimatorTransition"/>,
        /// the kind that leaves Entry or a state machine rather than a state.
        /// </summary>
        private static bool hasPlainTransitionSelected;

        /// <summary>
        /// Whether the condition editor is showing only the conditions common to every selected
        /// transition ("Shared Conditions") rather than all of them ("All Conditions").
        /// </summary>
        private static bool showSharedConditions = true;

        /// <summary>
        /// Names of the Any State transitions of <c>RootStateMachine</c> that are exit transitions.
        /// Rebuilt whenever the root state machine changes.
        /// </summary>
        private static string[] exitTransitionNames;

        /// <summary>Every parameter name on the current controller, in declaration order.</summary>
        private static string[] parameterNames;

        /// <summary>The subset of <see cref="parameterNames"/> whose parameters are bools.</summary>
        private static string[] boolParameterNames;

        /// <summary>The subset of <see cref="parameterNames"/> whose parameters are floats.</summary>
        private static string[] floatParameterNames;

        /// <summary>
        /// The behaviours held by the "Behaviours/Copy" clipboard, pasted onto every selected state
        /// and state machine by "Behaviours/Paste".
        /// </summary>
        private static StateMachineBehaviour[] copiedBehaviours;

        /// <summary>
        /// Every sub-asset of the current controller, grouped by kind. Rebuilt whenever the
        /// sub-asset or write-defaults panel is opened or the controller changes.
        /// </summary>
        private static ControllerAssetInventory assetInventory;

        /// <summary>
        /// Two throwaway transitions built with deliberately opposite values for every property.
        /// </summary>
        /// <remarks>
        /// They exist only to be wrapped in <see cref="mixedValueTransitionSerialized"/>: a
        /// multi-object <see cref="SerializedObject"/> over two objects that disagree about
        /// everything reports every property as having mixed values, which is how the transition
        /// inspector draws itself as "nothing selected" without a separate code path. The names "a"
        /// and "b" and the values 69/420/80085 elsewhere in this file are the original author's.
        /// </remarks>
        private static AnimatorStateTransition[] mixedValueTransitionPair;

        /// <summary>
        /// <see cref="mixedValueTransitionPair"/> wrapped in a <see cref="SerializedObject"/>, used
        /// as the transition inspector's target when no transition is selected.
        /// </summary>
        private static SerializedObject mixedValueTransitionSerialized;

        /// <summary>
        /// Empty list returned in place of the graph's node selection when the graph cannot be
        /// reached. Never mutated -- it is a shared "no selection" sentinel.
        /// </summary>
        private static readonly List<AnimatorGraphReflection.GraphNodeRef> emptyNodeSelection =
            new List<AnimatorGraphReflection.GraphNodeRef>();

        /// <summary>
        /// The selected states wrapped in one multi-object <see cref="SerializedObject"/>, or null
        /// when no state is selected. Backs the state inspector's <c>state*Property</c> fields.
        /// </summary>
        private static SerializedObject selectedStatesSerialized;

        /// <summary>
        /// Whatever the transition inspector is currently editing: the focused transition, or the
        /// selected state transitions, or <see cref="mixedValueTransitionSerialized"/> when neither.
        /// </summary>
        private static SerializedObject transitionInspectorSerialized;

        #endregion

        #region Graph and object selection

        /// <summary>State machines in the Unity selection.</summary>
        private static AnimatorStateMachine[] selectedStateMachines;

        /// <summary>
        /// Snapshot of <see cref="selectedStateMachines"/> taken on the last selection change that
        /// happened outside "Make Multiple Transitions" mode, so that mode can keep operating on the
        /// set the user had chosen before it started hijacking the selection.
        /// </summary>
        private static AnimatorStateMachine[] multiTransitionStateMachines;

        /// <summary><see cref="multiTransitionStateMachines"/>'s counterpart for states.</summary>
        private static List<AnimatorState> multiTransitionStates = new List<AnimatorState>();

        /// <summary>States in the Unity selection.</summary>
        /// <remarks>
        /// <c>internal</c> rather than the shipped <c>private</c>, because the types that read it —
        /// BehaviourPropertyMultiEditor and TrackingControlEditor — were private nested classes of
        /// this one in the assembly and are top-level types here, so private would put it out of
        /// their reach. Widening follows from the hoist rather than being a separate decision: the
        /// assembly is internal throughout, so nothing outside it can see the field either way.
        /// </remarks>
        internal static List<AnimatorState> selectedStates = new List<AnimatorState>();

        /// <summary>
        /// The graph's own node selection, which is not the same thing as the Unity selection: it
        /// includes the Entry, Any State and Exit nodes, which are not assets and so can never
        /// appear in <c>Selection.objects</c>.
        /// </summary>
        private static List<AnimatorGraphReflection.GraphNodeRef> selectedNodes;

        /// <summary>
        /// Every transition carried by the selected edges. One edge is drawn per pair of
        /// nodes and can carry several transitions, so this is generally longer than the edge list.
        /// </summary>
        private static List<AnimatorGraphReflection.TransitionEditionInfo> selectedTransitionEdits;

        /// <summary>
        /// Transitions arriving at the Exit node, offered as a one-click selection.
        /// </summary>
        private static AnimatorTransitionBase[] exitNodeIncomingTransitions;

        /// <summary>State transitions in the Unity selection.</summary>
        private static List<AnimatorStateTransition> selectedStateTransitions =
            new List<AnimatorStateTransition>();

        /// <summary>
        /// <see cref="selectedTransitionEdits"/> reduced to the transitions themselves.
        /// </summary>
        private static List<AnimatorTransitionBase> selectedTransitions =
            new List<AnimatorTransitionBase>();

        /// <summary>
        /// The single transition the condition editor is pinned to, when the user has clicked one
        /// specific transition on a multi-transition edge. Its <c>transition</c> being null means
        /// "not pinned" -- see <see cref="HasFocusedTransition"/>.
        /// </summary>
        private static AnimatorGraphReflection.TransitionEditionInfo focusedTransition;

        /// <summary>
        /// Scratch transition holding the settings captured by the transition inspector's copy
        /// button, pasted onto every selected transition by the paste button. Allocated on first
        /// use and reused thereafter.
        /// </summary>
        internal static AnimatorStateTransition copiedTransitionSettings;

        /// <summary>
        /// The condition clipboard: conditions captured by the condition editor's copy button and
        /// appended to every target transition by the paste button.
        /// </summary>
        private static List<AnimatorCondition> copiedConditions = new List<AnimatorCondition>();

        #endregion

        #region Behaviour multi-editing

        /// <summary>
        /// Editor for the VRChat Animator Tracking Control behaviours of the selected states, drawn
        /// only when every selected state has one -- see <see cref="allStatesHaveTrackingControl"/>.
        /// </summary>
        private static TrackingControlEditor trackingControlEditor;

        /// <summary>
        /// Whether every selected state carries a tracking-control behaviour and there is at least
        /// one. Only then is <see cref="trackingControlEditor"/> meaningful, since the editor edits
        /// the behaviours as a single set.
        /// </summary>
        /// <remarks>
        /// <c>internal</c> for the same reason as <see cref="selectedStates"/>: TrackingControlEditor
        /// reads and clears it, and was a private nested type of this class in the assembly.
        /// </remarks>
        internal static bool allStatesHaveTrackingControl;

        #endregion

        #region Repaint targets

        /// <summary>
        /// The tool's own window types, repainted as a set whenever the state machine on show
        /// changes -- see <c>RepaintContextViewers</c>.
        /// </summary>
        /// <remarks>
        /// A type list rather than a list of instances because neither window is a singleton and
        /// neither registers itself anywhere: the repaint finds them with
        /// <see cref="Resources.FindObjectsOfTypeAll(Type)"/> at the moment it needs them.
        /// </remarks>
        private static readonly Type[] repaintTargetTypes =
        {
            typeof(ControllerEditor),
            typeof(ControllerEditorWindow)
        };

        #endregion

        #region Update and announcement banner

        /// <summary>Whether the update package is downloading, which disables the download button.</summary>
        private static bool isDownloadingUpdate;

        /// <summary>Whether an update check is in flight.</summary>
        private static bool isCheckingForUpdate;

        /// <summary>
        /// Whether an update check has already completed this session, which suppresses further
        /// automatic checks.
        /// </summary>
        private static bool hasCheckedForUpdate;

        /// <summary>
        /// Whether the cached remote version is newer than the tool's own. Gates the update banner
        /// and its menu entry.
        /// </summary>
        private static bool updateAvailable;

        /// <summary>Expansion state of the update banner.</summary>
        private static readonly AnimBool updateFoldout = new AnimBool();

        /// <summary>Expansion state of the announcement banner.</summary>
        private static readonly AnimBool announcementFoldout = new AnimBool();

        /// <summary>
        /// Extra (label, URL) entries appended to the tool's dropdown menu. The reading code handles
        /// a single entry as a plain item and several as a submenu; this build ships one.
        /// </summary>
        private static readonly (string, string)[] extraMenuLinks =
        {
            ("Templates", "https://notes.sleightly.dev/templates/")
        };

        #endregion

        #region Condition editing

        /// <summary>
        /// One editor per condition that every selected transition shares -- same parameter, mode
        /// and threshold. Editing one row writes through to all of them.
        /// </summary>
        private static List<ConditionMultiEditor> sharedConditionEditors = new List<ConditionMultiEditor>();

        /// <summary>
        /// One editor per condition of every selected transition, listed separately rather than
        /// merged. This is what "All Conditions" shows.
        /// </summary>
        private static List<ConditionMultiEditor> allConditionEditors = new List<ConditionMultiEditor>();

        /// <summary>
        /// One editor per condition of <see cref="focusedTransition"/>, used instead of the two
        /// lists above whenever a single transition is pinned.
        /// </summary>
        private static List<ConditionMultiEditor> focusedConditionEditors = new List<ConditionMultiEditor>();

        /// <summary>The reorderable list that draws <see cref="sharedConditionEditors"/>.</summary>
        private static ReorderableList sharedConditionList;

        /// <summary>The reorderable list that draws <see cref="allConditionEditors"/>.</summary>
        /// <remarks>
        /// Its add button is enabled only when exactly one transition is selected, because appending
        /// a condition to a merged list of several transitions has no single meaning.
        /// </remarks>
        private static ReorderableList allConditionList;

        /// <summary>The reorderable list that draws <see cref="focusedConditionEditors"/>.</summary>
        private static ReorderableList focusedConditionList;

        /// <summary>
        /// Selected tab of the sub-asset explorer, indexing the animator element types. -1 means no
        /// tab is chosen, which is the state a fresh inventory starts in.
        /// </summary>
        private static int subAssetTabIndex = -1;

        #endregion

        #region Bulk transition graph modes

        // The three modes the transition context menu offers. They are mutually exclusive: entering
        // one clears the other two, Escape clears all three, and Return commits whichever is active.

        /// <summary>
        /// "Replicate Transitions": the next nodes clicked receive copies of
        /// the captured transition sources.
        /// </summary>
        private static bool replicateTransitionsMode;

        /// <summary>
        /// "Redirect Transitions": the next node clicked becomes the destination of
        /// the captured transition sources.
        /// </summary>
        private static bool redirectTransitionsMode;

        /// <summary>
        /// "Make Multiple Transitions": clicks accumulate nodes instead of replacing the selection,
        /// so one gesture can wire many transitions at once.
        /// </summary>
        private static bool makeMultipleTransitionsMode;

        #endregion

        #region AnimatorStateTransition inspector properties

        // Serialised properties of transitionInspectorSerialized, refreshed together.

        /// <summary><c>m_HasExitTime</c>.</summary>
        private static SerializedProperty transitionHasExitTimeProperty;

        /// <summary><c>m_ExitTime</c>.</summary>
        private static SerializedProperty transitionExitTimeProperty;

        /// <summary><c>m_HasFixedDuration</c>.</summary>
        private static SerializedProperty transitionHasFixedDurationProperty;

        /// <summary><c>m_TransitionDuration</c>.</summary>
        private static SerializedProperty transitionDurationProperty;

        /// <summary><c>m_TransitionOffset</c>.</summary>
        private static SerializedProperty transitionOffsetProperty;

        /// <summary><c>m_InterruptionSource</c>.</summary>
        private static SerializedProperty transitionInterruptionSourceProperty;

        /// <summary><c>m_OrderedInterruption</c>.</summary>
        private static SerializedProperty transitionOrderedInterruptionProperty;

        /// <summary><c>m_CanTransitionToSelf</c>.</summary>
        private static SerializedProperty transitionCanTransitionToSelfProperty;

        /// <summary><c>m_Solo</c>.</summary>
        private static SerializedProperty transitionSoloProperty;

        /// <summary><c>m_Mute</c>.</summary>
        private static SerializedProperty transitionMuteProperty;

        /// <summary>
        /// Whether the transition-editing section is shown. Sticky in the same way as
        /// <see cref="stateSectionVisible"/>.
        /// </summary>
        private static bool transitionSectionVisible;

        #endregion

        #region Layer and parameter batch actions

        /// <summary>
        /// Destination controller for a Copy action, shown only when the destination is another
        /// controller rather than this one.
        /// </summary>
        private static UnityEditor.Animations.AnimatorController actionTargetController;

        /// <summary>
        /// The parameter name an action reads: the parameter to remove, or the one to replace.
        /// Typed freely or picked from <see cref="parameterNames"/>.
        /// </summary>
        private static string actionSourceName;

        /// <summary>The parameter name a Replace action substitutes in.</summary>
        private static string actionReplacementName;

        /// <summary>
        /// The layer name or tag an action is scoped by, shown whenever the chosen scope is
        /// "layers tagged with" or a named layer.
        /// </summary>
        private static string actionFilterText;

        /// <summary>
        /// Whether Remove/Replace match a parameter name exactly rather than as a substring.
        /// </summary>
        private static bool matchWholeWord = true;

        /// <summary>
        /// Whether a Copy also creates, on the destination controller, the parameters the copied
        /// layers use.
        /// </summary>
        private static bool addRequiredParameters = true;

        /// <summary>
        /// Suffix appended to the parameter names of copied layers, so a layer can be duplicated
        /// without its parameters colliding with the originals. Applies to the parameters added by
        /// <see cref="addRequiredParameters"/> as well.
        /// </summary>
        private static string copiedParameterSuffix;

        /// <summary>Which batch action the panel is configured for.</summary>
        private static ControllerAction selectedAction = ControllerAction.Copy;

        /// <summary>Which layers the selected action applies to.</summary>
        private static ActionMode actionScope = ActionMode.CurrentController;

        /// <summary>Which layers a Copy action takes as its source.</summary>
        private static MoveMode copySourceScope = MoveMode.CurrentLayer;

        /// <summary>
        /// Where a Copy action puts its result.
        /// </summary>
        /// <remarks>
        /// The only instance field in a class of 267 statics (decompiled line 8266), so unlike the
        /// scope settings beside it in the same GUI row this one is per-window and resets when the
        /// window is closed. Kept instance, as shipped.
        /// </remarks>
        private MoveDestination copyDestination;

        #endregion

        #region Animation window integration

        /// <summary>
        /// The open Animation window, found by type since it is internal. Cached after the first
        /// successful lookup.
        /// </summary>
        private static EditorWindow animationWindow;

        /// <summary>
        /// A hidden scratch GameObject the tool binds the Animation window to when there is no real
        /// avatar to preview against, so curves can still be authored.
        /// </summary>
        private static GameObject previewRoot;

        /// <summary>The <see cref="Animator"/> added to <see cref="previewRoot"/>.</summary>
        private static Animator previewAnimator;

        /// <summary>
        /// Forces the Animation window's "should I follow the scene selection?" check to answer yes
        /// for one call, so the tool can retarget the window itself.
        /// </summary>
        private static bool forceGameObjectSelectionUpdate;

        /// <summary>
        /// The controller the Animation window is made to edit instead of whatever the scene
        /// selection implies. Non-null means the tool has taken the window over, which is also what
        /// disables its play and record buttons.
        /// </summary>
        private static UnityEditor.Animations.AnimatorController overrideAnimationController;

        /// <summary>
        /// Whether the root-GameObject patch is currently allowed to substitute
        /// <see cref="overrideAnimationRoot"/>. Raised around the calls that need the substitution
        /// and cleared immediately after, so the patch does not affect unrelated queries.
        /// </summary>
        private static bool overrideAnimationRootActive;

        /// <summary>
        /// The GameObject curve authoring is resolved against while the tool owns the Animation
        /// window -- an avatar chosen by the user, so property paths resolve against a real
        /// hierarchy.
        /// </summary>
        private static GameObject overrideAnimationRoot;

        // The Animation window's own Type / PropertyInfo / FieldInfo handles that sat between these
        // fields in the original bank (decompiled 8284-8306, 8496) are declared in
        // ControllerEditor.ReflectionPriming.cs alongside the method that fills them. See the
        // "DECLARED ELSEWHERE" list in this file's header for the name mapping.

        #endregion

        #region Graph rendering state

        // The Type / MethodInfo handles for the graph types this region patches (decompiled
        // 8314-8318, 8330-8340, 8346) are declared in ControllerEditor.ReflectionPriming.cs.

        /// <summary>
        /// Request for a graph repaint at the end of the frame, raised from inside the arrow drawing
        /// so the animation keeps ticking. Repainting from the draw call itself would recurse.
        /// </summary>
        private static bool repaintGraphRequested;

        /// <summary>
        /// Request for a full graph rebuild at the end of the frame, raised by the operations that
        /// invalidate node layout.
        /// </summary>
        private static bool rebuildGraphRequested;

        #endregion

        /// <summary>Scroll position of the layer list in category view.</summary>
        private static Vector2 categoryLayerScroll;
        /// <summary>
        /// A rename overlay owned by the tool, used to rename a state in place on the graph -- a
        /// thing Unity's Animator window does not otherwise offer. Its callback also restores
        /// escaped newlines, so a multi-line state name can be typed.
        /// </summary>
        private static RenameOverlayWrapper stateRenameOverlay;

        #region Graph node menus and transition dragging

        // The node-type, node-member and menu reflection handles interleaved through this part of
        // the bank (decompiled 8406-8408, 8412-8436, 8492-8498) are declared in
        // ControllerEditor.ReflectionPriming.cs.

        /// <summary>
        /// The sticky default for <see cref="replaceTransitions"/>, toggled by the "(Replacing)"
        /// menu entry so the preference persists between menu invocations.
        /// </summary>
        private static bool replaceTransitionsDefault;

        /// <summary>
        /// Whether the bulk transition operations replace the transitions they act on rather than
        /// adding alongside them. Recomputed per menu as the default XOR the shift key.
        /// </summary>
        private static bool replaceTransitions;

        /// <summary>
        /// Whether reversing a transition also inverts its conditions' values rather than only their
        /// direction. Recomputed per menu as the setting XOR the control key.
        /// </summary>
        private static bool reverseModifiesValues;

        /// <summary>
        /// The layer on the copy clipboard. Non-null is what enables the layer menu's "Paste".
        /// </summary>
        private static UnityEditor.Animations.AnimatorControllerLayer copiedLayer;

        #endregion

        #region Accessors over this state

        /// <summary>
        /// Repaints the Controller Editor window if one is open. A no-op otherwise -- most of this
        /// state is written from Animator window patches, which have no window of their own to
        /// repaint.
        /// </summary>
        private static void RepaintWindow()
        {
            if (activeWindow != null)
            {
                activeWindow.Repaint();
            }
        }

        /// <summary>
        /// Whether the condition editor is pinned to one specific transition rather than showing the
        /// whole selection.
        /// </summary>
        private static bool HasFocusedTransition
        {
            get
            {
                return focusedTransition.transition != null;
            }
        }

        #endregion
    }
}
