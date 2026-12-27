// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// The three accessors that answer "what is the tool looking at right now": which controller, which
// layer's state machine, and which sub-machine the graph has been navigated into. Almost every other
// member of the god class starts by asking one of them.
//
//   ActiveController   -> ActiveController,   line 8509
//   PatchMapper        -> the ActiveController setter,   line 8519
//   RootStateMachine   -> RootStateMachine,   line 8532
//   PrintMapper        -> the RootStateMachine setter,   line 8542
//   ActiveStateMachine -> ActiveStateMachine, line 8552
//   OrderInitializer   -> the ActiveStateMachine setter, line 8562
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// The native layer view checks the controller and layer data before rebuilding its
// category tree. This context only caches the controller and synchronizes graph selection.
//
// ======================================== NOTES ================================================
//
// SHAPE. The shipped members are C# properties: ILSpy renders them as `[SpecialName]` methods, and
// the attribute plus the get_/set_ pairing say property. A rename pass has since given the three
// getters their English names in the snapshot, so lines 8509/8532/8552 now read `ActiveController()`,
// `RootStateMachine()` and `ActiveStateMachine()`; the three setters are still on their obfuscated
// names, PatchMapper/PrintMapper/OrderInitializer. Anything still citing `LogoutMapper`,
// `ManageMapper` or `RevertMapper` is citing a name that no longer exists in the snapshot.
// Accessibility follows the shipped members: ActiveController is internal, the other two private,
// and each property's two accessors have the same accessibility as each other, as they did.
//
// THE TWO CORRECTIONS THIS HEADER USED TO CARRY ARE SPENT. It recorded, at length, that
// ControllerEditor.Window.cs's header listed these three accessors among its blockers and described
// two of them wrongly -- LogoutMapper as "is a controller loaded" when it returns the
// AnimatorController itself and only reads as a bool through UnityEngine.Object's implicit
// conversion, and ManageMapper as "is a VRC avatar loaded" when it has nothing to do with VRChat and
// returns the selected layer's root state machine. Window.cs no longer says either of those things:
// its header now names all three as ported here and describes what they are. The disagreement was
// recorded rather than fixed because that file belonged to another port at the time; there is
// nothing left to disagree with, so the record goes rather than being kept as a description of a
// sentence that no longer exists.
//
// The same applies to the "OnGUI IS NOW UN-DEFERRED" note that followed it, which spelled out the
// six lines Window.cs could write once these accessors landed -- the two `BeginDisabledGroup`/
// `EndDisabledGroup` pairs, the machine-name label and the exit-transition strip, omitted as pairs
// on the rule that half a Begin/End pair corrupts the GUI stack for the rest of the frame. They are
// written, at decompiled 8626-8664's shape, in ControllerEditor.Window.cs. A note telling another
// file to make an edit it has made is the second copy of a fact, and the copy that rots.
//
// WHAT IS STILL NOT REACHABLE FROM HERE. `RootStateMachine`'s notifier dereferences the property it
// was just set from, so setting the root state machine to null from a non-null value re-enters the
// getter, fails to pull a replacement off a graph that no longer has one, and throws on
// `.anyStateTransitions`. That is the shipped behaviour, transcribed; it is reachable only by the
// Animator window losing its graph between two reads, and correcting it would be a behaviour change.
//
// ==================================== 2019 vs 2022 =============================================
//
// ControllerEditor ships a single build, so there is no second decompilation to diff this against.
//
// Audit status: VERIFIED -- all six accessors were transcribed statement by statement from decompiled
// lines 8508-8569 on this pass, and the six helpers they call (9655, 9698, 9703, 9732, 10837, 16776)
// were each read in place and are ported in the two files named above. The one place the port does
// not match the snapshot character for character is the ActiveController setter, and that difference
// is the decompiler artifact set out under DEOBF-BUG.

using UnityEditor;
using UnityEditor.Animations;

namespace DreadScripts.ControllerEditor
{
    internal partial class ControllerEditor : EditorWindow
    {
        #region Controller context

        /// <summary>
        /// The controller the tool is editing: whatever the Animator window currently has open.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the class's root question. The tool does not own a controller field that the user
        /// assigns -- it follows Unity's own Animator window, so that editing in the graph and
        /// editing in this window always act on the same asset. Everything downstream (the layer
        /// list, the parameter caches, every batch action) is derived from this value, which is why
        /// so many members open by testing it.
        /// </para>
        /// <para>
        /// It is written as a Unity object test rather than an explicit null comparison at the call
        /// sites -- <c>if (ActiveController)</c> -- so a controller that has been destroyed but whose
        /// C# wrapper is still alive reads as absent, which is the behaviour wanted here.
        /// </para>
        /// <para>
        /// The layer view detects changes to the active controller when drawing.
        /// </para>
        /// </remarks>
        internal static UnityEditor.Animations.AnimatorController ActiveController
        {
            get
            {
                if (!currentController)
                {
                    PullControllerFromGraph();
                }

                return currentController;
            }
            set
            {
                if (currentController != value)
                {
                    currentController = value;
                }
            }
        }

        /// <summary>
        /// The state machine of the layer the Animator window has selected -- the top of that layer,
        /// not wherever the user has since navigated to.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The distinction from <see cref="ActiveStateMachine"/> is the whole point of having both.
        /// A layer's machine can contain sub-machines nested arbitrarily deep, and double-clicking
        /// one moves the graph inside it. Operations that mean "this layer" -- listing the
        /// transitions that leave it, auditing write-defaults across it -- must use this one, or they
        /// would silently narrow to whichever sub-machine happened to be open.
        /// </para>
        /// <para>
        /// Writing it is what refreshes <see cref="exitTransitionNames"/>, so the "these transitions
        /// leave this layer" strip tracks the selected layer without anything polling for it.
        /// </para>
        /// </remarks>
        private static AnimatorStateMachine RootStateMachine
        {
            get
            {
                if (!rootStateMachine)
                {
                    PullRootStateMachineFromGraph();
                }

                return rootStateMachine;
            }
            set
            {
                if (rootStateMachine != value)
                {
                    rootStateMachine = value;
                    RefreshExitTransitionNames();
                }
            }
        }

        /// <summary>
        /// The state machine the graph is actually showing, which is <see cref="RootStateMachine"/>
        /// until the user walks into a sub-machine and one of its descendants after that.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the "you are here" value: it is what the window's title bar names, and what
        /// anything that adds or arranges nodes has to target, because a new state belongs to the
        /// machine on screen rather than to the layer as a whole. When it is null there is no graph
        /// open at all, and the title bar says so.
        /// </para>
        /// <para>
        /// Writing it repaints every window and inspector of the tool's own types, which is how both
        /// windows' chrome follows the graph without either of them subscribing to anything.
        /// </para>
        /// </remarks>
        private static AnimatorStateMachine ActiveStateMachine
        {
            get
            {
                if (!activeStateMachine)
                {
                    ActiveStateMachine = AnimatorGraphReflection.GraphAccessors.ActiveStateMachine;
                }

                return activeStateMachine;
            }
            set
            {
                if (activeStateMachine != value)
                {
                    activeStateMachine = value;
                    RepaintContextViewers();
                }
            }
        }

        #endregion
    }
}
