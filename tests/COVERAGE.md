# Restoration coverage

The comparison uses the shipped Controller Editor and ADOverhaul 2022 UI strings,
reconstructed classes and Unity 2022.3 graph methods. A string establishes that a
control existed. It does not establish its exact layout, defaults or side effects.

| Workflow | Implementation and verification | Remaining comparison |
| --- | --- | --- |
| Menu registrations | The assembly check compares all original Controller Editor and ADOverhaul 2022 menu attributes, including validators, priorities and shortcut strings. | Dynamic menus are outside the attribute check. |
| Blend trees | The Animator probe replaced the second occurrence of a clip following an empty slot, retained mirror and speed, appended two clips with thresholds 6 and 8 and parameter Weight, and invoked Add Root Tree from the right-click menu. Undo and Redo, cycle rejection and saved-copy round trips have regression checks. | The native Windows popup opened at the node on a negative-X monitor. A second invocation exercised the callback. Other window managers are untested. |
| State and transition defaults | Creation hooks and regression checks cover enabled and disabled defaults, transition conditions, nested states, unique custom names and grid placement. | Other Unity versions |
| Transition commands | Unity tests exercise mixed selection toggles, Enter, keypad Enter, Escape, empty replacement, redirects from states, Entry and Any State, replication, reverse replacement, Any State expansion without self-loops and repeated paste selection. | A Unity 2022.3.22f1 Animator window received Ctrl+A, Ctrl+Shift+A and Enter via SendEvent. The selection counts were 2 states, 2 states plus 1 edge, 1 edge and then empty. The restored editor passed Entry and Any State double-click, Exit exclusion, all three visual drags and Escape. Menu order follows the exported source. The original runtime showed only stock Unity menus, so its plugin gestures could not be confirmed live. |
| Animation overrides | Dropped a controller and separate root into the Animation window. The clip stayed selected across hierarchy selection changes, preview and recording were disabled, and closing the window removed the proxy. Numeric and object curves retained destination-only keys and used the source at equal times through grouped Undo/Redo. | Two Animation windows and Timeline 1.7.7 passed independent property lookup, playback permissions, takeover and unlink. Other sequencer packages are untested. |
| Mask target | The From Animator picker rejected an empty target and accepted Use Once and Always Use in a Unity window. | Other editor versions. |
| Animation drop target | Active curves start at frames 0 and 1. Tests cover nested paths, inactive objects, duplicates, unrelated objects, existing curves and Undo/Redo. | A docked tab and a floating window each received a drop below Add Property. Both keys were added and Undo preserved the preceding picker edit. The floating window passed at 100% and 150%, and the docked tab passed at 100%. Native Windows drags from the Hierarchy passed both add and retarget in floating windows on the 100% display. |
| Graph actions | Graph actions and Shift-right-click provide transition selection, alignment, packing, behaviour clipboard, Any State actions and nine style tags. Tests cover linked states, grouping and independent behaviour copies. | Unity measured all nine rendered sizes. Native state, Blend Tree and group menu order, sticky note F2, multiline keypad commit, Escape, style toggle and Undo/Redo passed. A live capture showed the opaque black and two-tone sticky fills. Exact pixel equality to the original is unverified. |
| Nesting | Unpacking tests cover nested machines, incoming links, Any State, unconditional exits, duplicate names and Undo/Redo. | Contents-only mode matches the native move operation for complex groups. It does not preserve group-level behaviour or routing. |
| Animation | The Animation window probe retargeted a curve to Hat, opened both searchable pickers, changed GameObject activity to MeshRenderer enabled, verified the key value, undid the change and checked Shift-preview without modifying the clip. It also searched component types with Hat missing. Batch checks cover grouped Undo, collision rejection, temporary property discovery and secondary shader properties. | Both pickers opened and committed edits in a dock beside Scene and in a floating window. Exact placement against the original remains unverified. Components that Unity cannot instantiate or animate may have no compatible properties. |
| Layers and audit | Layer browser, templates, controller copies, Write Defaults Undo/Redo, sub-asset visibility and guarded deletion. | Unity 2022.3.22f1 captures covered the default toolbar, both category views and compact rows. In Unity, a compact drag moved layer 1 to index 3 and F2 renamed the moved layer. Removal checks saved dependencies. Runtime references and unsaved edits remain outside the scan. |
| Layer and parameter menus | Saved-copy tests cover hierarchy filtering, blend tree masks, synced layer insertion, parameter defaults, split transitions with Undo/Redo, nested and entry transitions and isolated curve renaming. | Numeric-to-boolean and trigger conversions can lose distinctions. Cross-controller references and expression assets need manual review. |
| Graph tools | Filtered transition edits and duplicate-safe folder imports with Any State triggers have regression tests, including a Blender-generated animated FBX. | The live window accepted a folder drop, found a nested clip, created both triggers, skipped duplicates on rescan and retained both transitions through Undo, Redo and asset reimport. The folder import workflow is an additional tool. |
| SDK behaviours | Shared entries match by target, operation and applicable values. Mixed editing matches by name and occurrence. Tracking controls support per-part and all-body actions. | The original DLL and restored editor returned identical counts for seven driver matching cases. Unity clicks tested mixed Local Only, add, remove and Undo. Batch tests cover reordered templates and missing drivers and targets. Paired Unity tests entered float and integer values, negative Add, Random bounds and Boolean chance. Both tested All, right-clicking Head and field Undo on three tracking behaviours across two states. Both versions passed target, operation and Boolean menu callbacks. The restored editor also tested Copy conversion and Undo at 290 pixels. The Inspector dock was resized from 320 to 520 pixels and back while editing both states. All six driver popup anchor rectangles matched the DLL. Windows measured identical target menu rectangles and operation menu origins. Copy increased the operation menu height by 35 pixels on the tested display. |
| Dynamics | Scene tool and property overlays, endpoint, radius, scalar, curve, collider, ignore-list and contact tools. Tests cover scalar modifiers, membership, component copying, simulation start/stop, writeback after clone destruction and all 15 property drags with Undo/Redo, plus non-uniform and mirrored pull drags. Collider moves and contact conversion check shape, references and Undo. | The 1 Hz two-chain motion comparison below covers two pull settings. RC32 compares sphere and offset capsule response and contact overlap. Other rigs, collider shapes, runtime contact events and frame-by-frame timing remain open. |
| Avatar tools | Tests exercise a cyclic menu, Play Audio, receiver, PhysBone prefix, derived names, layer repair, merge offsets, expression sync, collision checks and state-machine layout. Aevryn provided 15 matching visemes and 88 machines for preview. | Other viseme naming conventions and avatars with custom overrides. |
| Dynamics table | Tests sample a clip on a clone, verify source isolation, capture a ghost and transfer two settings through actual Play Mode exit with Undo. | A 30-second Play Mode run captured two identically named targets and checked scalar, curve and vector writeback through Undo, Redo and saved scene reload. It does not measure simulation accuracy or third-party runtime effects. |
| Avatar export | The export probe invokes the installed SDK’s local builder and checks the reopened bundle for skinned meshes, animators and playable controllers. | In-client playback and SDK upload validation |

## RC36 motion ownership and release validation

The shipped Embed command detached the motion before adding it to the
controller. Extract reused an existing file name and detached the motion
before creating a new asset. The restoration embeds a copy of a saved
motion and offers deletion of an unshared source only after the controller
is saved. Extract uses a unique path and preserves imported or shared
sources by copying them. Clips use .anim and blend trees use .asset.
Dependency checks cannot see unsaved references. The new smoke test uses two
controllers and the original clip as a same-name sentinel, then reimports
both controllers. It has only been compiled. Unity testing remains paused.

The release tool rejected animator-graph.md because eight lines appeared
above the first section. The release note heading now follows the title.
Validation runs the pinned release-tool status command before packaging.
The release and listing build were rehearsed in a separate local repository.

## RC35 offline comparison with the regenerated export

Compared the working export in the sibling dreadful-re repository with the
restored package. The Controller Editor controller section now offers the
inline Write Defaults columns and six sub-asset tabs. Single-state changes
use Undo. Bulk changes preserve marked exceptions. Removal and cleanup
reuse Controller Audit's reference checks. The layer menu follows the
export's category prompt, separators and mask order. The empty state list
now reserves the original space without displaying selection actions.

The ADOverhaul 2022 export's RefreshIgnoreTransformStates includes a cleanup
path. Explicitly leaving ignore selection now prunes nulls, the root itself,
out-of-tree transforms and descendants of ignored branches. Cleanup uses
serialized edits per bone so it participates in preview tracking. Repainting
the overlay or closing the inspector alone does not edit the list.

The regenerated conversion operators for settings, event and object wrappers,
reflection references and version strings are restored. Standalone Roslyn
compiled all three packages and the smoke probe against the existing 2022.3
references. The RC35 archive check passed for 724 entries, four checksums
and 17 distinct upgrade timestamps. No Unity session ran for these changes.
Inline controls, layer menu interaction and ignore cleanup still need live
verification. The preview storage probe now requires cleanup Undo and Redo.

## RC34 layer selection and Yuna

The two-window field probe observed normal and default colors 0 and 5.
Changing the second controller's X coordinate from 245 to 385 survived
Undo, Redo and reimport. Only the clicked Animator framed the changed
layer. Repeating the click or disabling Auto-Frame left framing alone.
The Inspector selected the correct state machine. Duplicate and Undo
affected only the second controller. Inserting and removing an earlier
layer kept its nested path open. The Yuna run passed 22,281 binding round
trips and preserved 11,534 AssetDatabase paths, 21,270 disk paths and 295
watched hashes. The full queued live rerun was paused after the two-window
checks. RC33 remains the source of the paired popup measurements.

## RC33 two Animator windows

With different controllers in two windows the edge lookup found a clicked
arrow on the second graph but asked the cached first graph for its transitions.
Reverse Transitions was absent. The state menu also omitted Select Out
Transitions, and dropping a motion failed to update both selected states.
Graph context, edge metadata, state and background menus and drop handling
now use the receiving graph. State coordinates, default-state styling and
layer framing use that same ownership rule. RC34 subsequently exercised all three controls.

The live test sends Unity mouse events to identical graphs backed by distinct
controller assets. It opens the edge menu, moves focus to the first window,
invokes the captured Reverse Transitions callback, then checks both directions
before and after Undo. The node and background menus selected the second
controller's outgoing edge and states. Dropping a clip assigned it to both
selected states. Undo cleared both assignments. The first controller stayed
unchanged. Chained Entry creation and layer-switch cancellation also passed.

Windows reported these visible transition popup rectangles on the second
Animator. Negative coordinates are on the left display. Each top left corner
was within one physical pixel of the click. The test dismissed the native
popup with Escape before invoking the captured callback. It does not test
picking a row with the mouse or establish a pixel match to the original DLL.

| Scale | Click in Unity points | Native bounds in pixels |
| --- | --- | --- |
| 100% | (−1417, 792) | (−1417, 792) to (−1194, 1014) |
| 150% | (1402.67, 311.33) | (2104, 467) to (2419, 810) |

Special nodes, gestures, styles, conditions and synced layers passed again.
Yuna passed 22,281 binding round trips with 11,534 AssetDatabase paths,
21,270 disk paths and 295 watched hashes unchanged. All 724 archive entries
matched both installations. Four source files and three manifests changed
from RC32. Upgrade timestamps and all four checksums passed. Unchanged
dynamics and animation workflows still use the earlier evidence below.

## RC32 source edits, automatic saves and Yuna

The first automatic save test reproduced an overwritten source radius. Apply
now compares top-level fields with the clone at preview start or the last
successful Apply. The live variant test observed two automatic saves. A
source radius of 0.17 and a preview pull of 0.65 survived reimport together.
The base prefab stayed unchanged. The explicit save and exit probe passed
again. The storage test also covered source collider references, a source
change after Apply, curve editing, Undo, Redo and scene persistence.

A conflicting change to the same field still takes the preview value.
Lists count as one field. Preview retains snapshots through Stop for Undo.
A partial Apply with unresolved references does not advance the baseline.
Testing used a prefab variant, leaving deeper nesting and visual captures open.

The Yuna batch checked concurrent radius edits through Apply, Undo, Apply All
and reload. All 22,281 binding round trips passed. The earlier template test
left six generated clips per run. Twelve confirmed outputs from two runs
and their metadata were moved outside the project after reference checks.
The corrected fixture redirects output to temporary folders. The clean run
preserved 11,534 AssetDatabase paths, 21,270 disk paths and 295 file hashes.
All 724 package entries matched Yuna, including three manifests. All four
checksums and five changed-entry upgrade timestamps passed.

The collision fixture now records all 75 samples per phase. Moving the
collider directly across the chain produced brief reverse movement in
both tools. One of five original capsule runs settled at −44.7893° instead
of +18.2485°. No restored run in that set stuck on the wrong side. The
crossing case remains timing-sensitive. The probe now approaches each
side from below and fails on an unexpected settled direction or angle.

With that approach the sphere in both batch projects and the live editor
matched the RC31 means. The interactive test paused when Unity lost focus
and completed after focus returned. Five capsule previews per tool all settled
at 0°, −18.2485°, 0°, +18.2485° and 0° in batch mode. The 0.8-unit capsule
was rotated 90° with a 0.2-unit offset along its axis. Its radius alone
could not reach the chain. The interactive restoration gave the same means.
Both tools recorded 30 of 30 geometric overlaps in the first deflection
and zero elsewhere. Neither reported IsColliding. This does not validate
in-client receiver events. The original collider initialization exception
occurred on each start. The restored runs had none. Timing varies with
editor focus and cadence, so this comparison checks settling within 45
samples and the final 30 samples, leaving exact transient timing open.

Foreground motion and opacity, preview buttons and unfocused Apply passed.
The combined verifier also uses previous runs for unchanged workflows.

## RC31 Prefab Mode and collision response

A Prefab Mode save during preview wrote the temporary inactive state to the
asset. Restoring activation around the save dirtied the stage again and
prompted for another save on exit. The final fix keeps the source active,
hides only previously visible objects and puts the tester in a separate
preview scene with the same culling mask.

The live `prefab` probe invoked Unity's Prefab Stage save method. A save with
a pending pull of 0.65 preserved the original 0.2. A save in the same event
as Apply stored 0.65. The asset stayed active, retained its one child and
contained no tester. Stop restored visibility without revealing the hidden
child. Save, Stop and restart left the stage clean. Closing the stage while
testing stopped preview without another prompt. Reimport retained 0.65.
Automatic save scheduling, nested variants, frame captures of the tester and
editing unrelated source fields concurrently remain unverified.

The same collision fixture ran against the original DLL in batch mode and
the restoration in the interactive editor. A sphere with radius 0.14 moved
to either side of a 0.3-unit chain. For each phase the probe skipped 45
player frames and averaged the next 30. The source stayed fixed.

| Phase | Original mean Z angle | Restored mean Z angle |
| --- | ---: | ---: |
| Clear | 0° | 0° |
| Sphere on right | −18.2485° | −18.2485° |
| Clear | 0° | 0° |
| Sphere on left | 18.2485° | 18.2485° |
| Clear | 0° | 0° |

The original raised one NullReferenceException in DefineConfiguration before
phase zero. Its export calls the collider Start method unconditionally.
The installed VRCPhysBoneColliderBase has OnEnable and OnDisable but no Start.
The comparison warns on this specific original stack. The restored run had
no exception. The results cover settled angles, excluding transient motion,
other collider shapes and contact events. One background repeat timed out
waiting for player frames. Foreground collision and motion runs passed, as
did a separate unfocused idle Apply run. The two modes need different focus
conditions. Preview buttons and mixed opacity passed again.

All 724 RC31 entries matched both installations. Two ADOverhaul sources and
three manifests changed from RC30. All four checksums and the in-place
upgrade check passed. The full Yuna batch and unchanged controller evidence
come from RC30. The Prefab Mode test used a disposable asset.

## RC30 graph ownership, clip switching and synced layers

The live `special` probe reproduced a pending Entry edge surviving a controller
switch. Both Entry and visual drags now cancel on switch. The same-machine
chain, native Exit drag, selection commands and reimport checks passed.
With two Animator windows open, `twoanimators` double-clicked Entry in the
second window, clicked Target, checked the destination and chained edge
there, and verified that the first window had neither. Changing layers in
the second window cancelled the pending edge. RC33 above covers context menus and motion drops in two windows.

The original calls StartInitializer when auto-switch is enabled and an
animation state with a clip is selected. The restored FocusClip handler
skipped the override owner. The live `over` probe now invokes that handler
with two clips under combined controller and root overrides and under a
root override alone. Both switches passed, as did the separate Timeline
and peer-window ownership checks. Selecting the state via mouse with an
override and checking the first key recorded on another root remain open.
One run after assembly reload missed the initial Override Root control.
Two subsequent runs passed. The UI measurement is timing-sensitive.

The RC30 archive changed 10 entries from RC29. All four checksums passed
and 724 entries matched the open test project and the closed avatar project.
Live checks also passed for gestures, condition removal, templates and
preview buttons. The verifier checks horizontal and vertical ordering of
the nine Scene view anchors, the horizontal midpoint and successful probe
completion. The earlier floating, compact and docked traces passed these
stronger checks. Custom editor overlays can still change panel positions.

### RC30 Yuna integration

The Unity 2022.3.22f1 batch exited 0. The original scene opened and finished
inventory clean. The scan covered 104 controllers, 6,900 states and 10,798
state and Any State transitions. All 13 templates and 15 visemes passed.
All five Yuna controller copies accepted the mapped template after reimport.
On a temporary scene copy, preview included 53 PhysBones across two roots.
The test applied, undid, applied all, saved during preview, stopped and
reopened the copy with activation and pull values intact.

The binding probe worked on clones of 2,167 animation clips. For each of
22,058 numeric curves and 223 object curves, it checked the destination keys
and absence of the old binding immediately after moving and again after
reversing the move. Numeric wrap modes were also compared. All 22,281
passed. This exercises the binding operation separately from the drop UI.
SHA-256 hashes matched for 295 files covering Yuna scenes, controllers,
animations and three package manifests. The scratch folder and temporary
test scripts were absent after the run. The interactive test editor stayed
open. Earlier original-tool captures and the longer simulation traces were
reused for the aggregate check.

### Synced layers

In a four-layer controller, deleting the spacer before the leader left only
the base and leader. Copying the leader and follower together into a fresh
controller failed because Unity rejected the follower before index remapping.
The live `sync` regression now checks the follower's index and timing flag,
a clip on a nested state, and a distinct VRChat parameter driver owned by
the destination. Copy, deletion, Undo, Redo, pasting before a shifted leader,
follower-first copying and reimport passed. A further fixture
renamed a float used only by a synced embedded blend tree and its driver.
After reimport the copy referenced the renamed float and the source kept
its original names. Animated curves inside an override clip remain untested.

## RC29 review regressions

The same Unity 2022.3.22f1 editor stayed open for these checks. See
[review triage](REVIEW.md) for unresolved risks and follow-up experiments.

| Live check | Before | After |
| --- | --- | --- |
| `apply` | Escape closed preview and lost a pending pull edit. | Repeated Escape left the tool, repeated Return left shape editing. The clone retained 0.9 and the original retained 0.7. Clicking Stop preserved 0.7. Apply, Undo, reapply and Apply All passed in the same run. |
| `template` | Two states sharing a parent and child tree created three trees. | Exactly two trees were created, both states referenced the same copy and the source hierarchy remained intact. |
| `conditions` | Removing the last A in ABA and a different threshold A in AC produced BA and AC. | AB and C survived. Undo restored ABA and AC. Redo restored AB and C. This exercises mapped targets directly. The list UI still needs a click test after removal. |

The RC30 live `opacity` test opened the registered multi-object inspector
with global gizmos disabled. Both sliders were drawn. Bone and limit opacity
stayed at 0.2 and 0.3 on one PhysBone and 0.8 and 0.9 on the other.
The verifier rejects obsolete paths during in-place upgrade checks with
`--previous`. RC28 to RC29 changed 12 entries, all with distinct upgrade
timestamps. Both test and avatar installations matched all 724 archived
files. All four checksums passed. The next full Yuna run used RC30.
The combined verification uses earlier evidence for unaffected workflows.

## RC28 standalone template motions

The original Controller Editor's ReflectServer and DeleteServer (lines
7031–7119) keep sub-assets embedded and create standalone files under
the generated assets folder when a template needs an independent motion.
RC28 restores that distinction. The live import used a standalone blend
tree, an animated parameter clip, a T_ clip, an unchanged tree and an
unchanged child clip. The pre-existing Drive.anim stayed intact. The new
Drive 1.anim was shared by the imported state and blend tree. The test
checked the mapped tree parameter and curve, untouched source assets,
generated paths, Undo, Redo and reimport. A later layer with colliding
animated parameter names triggered rollback. The generated asset GUID
list, destination layer count and prior import remained intact.

The four archive checksums passed. All six changed package entries had
different timestamps from RC27. The open test editor and the closed
avatar project each matched all 724 RC28 package files. The live editor
tested the standalone asset scenario. The next full Yuna run used RC30. Direct visual comparison to the original dialog remains open.

## RC27 template import and native drops

The original template dropdown calls OrderAlgo and opens ParameterRenameWindow
(ControllerEditor.cs lines 3998–4154, 13406–13481 and 16250–16256). The
restored menu previously copied layers immediately. It now opens Parameter
Rename with Unique Parameters and the three Write Defaults options. Ctrl
or Shift at menu open keeps the original names. Template labels decode
double percent signs as literals. Imported layer, root state machine and
state names expand parameter placeholders.

The open Unity editor loaded Toggle/Simple with Toggle already present.
The dialog proposed Toggle 1. The test set Hat and Force On and clicked
Confirm. The first implementation lost name changes on Redo. Recording
the post-copy edits fixed that. Undo, Redo and asset reimport retained
the expected parameter, layer, state names and transition conditions.
A custom fixture tested cancellation, Force Off, reserved and unused
parameters, a nested state and two references to a shared animated clip.
RC27 embedded all changed and T_ clips. RC28 corrected standalone assets. All 13 bundled
templates kept their parameters and layer counts. The synthetic descriptor
generated 15 viseme clips with 15 curves each. These checks use the
original source as reference, without a live original dialog comparison.

The RC27 archive changed two Controller Editor sources and three package
manifests from RC26. All four hashes and five changed entry timestamps
were checked. Both the disposable test editor and the closed avatar project
matched all 724 archive entries. The live template fixture uses a temporary avatar. After installing
RC27 the same editor repeated template import, the four Dynamics inspectors,
active-preview scene save, selected Apply and Apply All Undo/Redo, simulation
isolation, motion sampling, ghost capture and 17 Scene handle gestures with
zero reported window errors. The aggregate verifier also uses earlier
original DLL measurements, the RC25 numerical traces and RC26 focus runs.

The RC27 Yuna batch exited with code 0. It found 104 controllers, 6,900
states, 10,798 state and Any State transitions and 2,167 clips. All 13
bundled templates, 15 visemes, 22,281 binding round trips and five controller
copies passed. Each scratch controller copy received Toggle/Simple with a
new name and Force On. Reimport preserved the existing parameter names and
types, layer names and the multiset of state names and Write Defaults.
Each added layer had three states and four conditions on the new parameter.
The scene-copy preview test covered 53 PhysBones and two roots, including
Apply, Undo, Apply All, saving while active, Stop and reload. The source
scene, Yuna controller and animation files and project manifests matched
all 294 pre-run hashes. Scratch assets and temporary probes were removed.
Yuna still lacks the embedded FBX fixture covered by the separate test.

On RC26, the Hierarchy and Animation windows were positioned on the 100%
negative-X monitor. Window messages alone started a drag but never
delivered the drop. A Windows pointer drag from Hat at (-2216, 913)
reached the Add Property drop area at (-1870, 939). The new active
curve had keys at 0 and 1/30 s. A second drag reached the curve at
(-1870, 889) and retargeted the existing one-second animation. Each
operation preserved both values and Undo restored the original root
curve. The observer checked Unity's original Hierarchy drag payload,
DragUpdated and DragPerform inside the destination rect. Other monitor
scales and physical drags to docked tabs remain unverified.

## RC26 Exit double-click

Unity 2022.3.22f1 calls SelectNode, NodeUI and DragNodes in that order.
SelectNode updates selection only on click count 1. DragNodes still begins
a drag and registers Undo for the current selection on the second click.
The RC25 probe selected Target, sent an ordinary double-click to Exit and
observed another BeginDrag on Target. RC26 consumes that second click
after checking for a visual link. The regression counted zero BeginDrag
calls with either Target or Exit selected, and a native drag on a single
Exit click. Ctrl+Shift visual links, all six menu selection callbacks,
both controller switches and transition persistence passed. The earlier
null Undo owner was intermittent. The test proves this path no longer
reaches BeginDrag, without identifying which owner was null in that run.

In the same editor, the first floating Animation row check read the old
binding before the delayed drop ran. The recovered clip contained the
expected Hat.m_IsActive binding. The probe now waits for Unity's delayed
callbacks and removes its fixture on failure. Controller overrides, Timeline
ownership, floating rows and docked rows passed in sequence without restarting
Unity. Each layout completed three callback waits and the Add Property drop
and Undo. These tests use editor events. The separate native test above covers the two floating drops.

### Native Animation row menus on Windows

Unity 2022.3.22f1 opened four native row menus per layout. Each test
kept one existing command and sent Down and Enter to the Unity GUI thread.
Set Property Name, Set Type, Set Type after renaming the target, and Set
Property Name after removing the component all opened the expected picker.
Windows measured the following physical origins in pixels.

| Animation layout | Native menu | First picker |
| --- | --- | --- |
| Floating 100% | (-1631, 892) | (-1631, 893) |
| Floating 150% | (690, 466) | (690, 468) |
| Docked 100% | (-2325, 634) | (-2325, 635) |

The 100% floating measurement came from a requested primary window that
Windows placed on the left. The repeat positioned the window again after
the DPI change and measured 150%. Verification checks actual scale and X,
all twelve menu origins and all eight floating picker origins. Unity's
PopupLocationHelper.FitRect uses the mouse screen. With the physical
pointer on the primary display a simulated left-screen click at (-2250, 970)
opened the menu there but the picker at (0, 821). The docked test also
observed a picker on the other display. These runs verify placement for
same-display floating interactions. They do not prove original DLL pixel
parity, full native menu contents or physical pointer travel.

One background docked rerun timed out waiting for the first delayed edit.
The probe now requests a player loop update after sending each drop. The
native and direct docked tests then passed consecutively. In the native
repeat all three callbacks ran within 0.15 seconds. Its four menus stayed
at (-2325, 634) with the pointer elsewhere and the pickers at (0, 485).

RC26 changed one graph implementation file and three manifests. The archive
matched all 724 package entries in the open test editor and the avatar
project. The full Yuna, PhysBone and scene save runs below are from RC25.

## RC25 special Animator nodes

The open Animator completed Ctrl+Shift visual links from Entry, Any State
and Exit to a non-default state. Each arrow appeared in the graph with no
state, Entry or Any State transitions in the controller. Ordinary double-click
started repeated transitions from Entry and Any State only. The test clicked
the destination twice from each and ended each gesture with Escape. The
controller retained two Entry, two Any State and one explicitly added Exit
transition after closing the graph and reimporting. The default stayed intact.

The test invoked the actual GenericMenu callbacks for outgoing Entry and Any
State, incoming Exit, and shared selection with Target on all three. They
selected 2, 2 and 1 transitions respectively and preserved Target for shared
selection. Selecting an already selected state can retain previously selected
edges. The isolated cases first click a different state to clear them.

Two earlier runs logged an ArgumentNullException inside Unity's
Node.BeginDrag during Exit double-click. The verifier rejected the log even
when the probe completed. Three subsequent runs with Undo owner logging
passed, including a run immediately following the regular gesture suite.
No null owner was observed in those runs. An additional test switched
controllers with Entry selected, double-clicked Exit, selected a state on
the second controller and switched back. Both Exit nodes resolved the
correct Undo owner and neither started a transition. See RC26 above for
the second-click regression. The original DLL showed only stock menus in the comparison
project. Its exported ConnectMapper and CalculateMapper supply the routing
and menu reference, not a live comparison of the original plugin callbacks.

## RC26 editor focus and PhysBone persistence

The original and restored implementations invoke PhysBoneManager.LateUpdate
from EditorApplication.update. Neither requests a player frame. With the
restored test editor visible and unfocused for 15 seconds, 153 editor samples
shared one player frame. Even requesting frames during seconds 4–9 and
12–15 did not advance it. Adding local Scene mouse movement and repaint
in those intervals produced 237 samples and still no additional frame.

A separate run began unfocused, regained focus around second 3 and lost
it again after the drive ended. Across 2,521 samples the editor recorded
1,590 distinct frames. Both chains swung in both directions in each of
seconds 6, 7 and 8. From second 10 onward the counter stayed constant and
the angles held at -9.879 and -1.432 degrees. The earlier original batch
run without loop requests also held a nonzero pose (-9.878 and -1.519).
This verifies the restored pause and recovery behavior. An original
interactive focus transition and uninterrupted background motion remain
unverified. The active numerical comparison below is separate.

A stationary editor also held a pending pull change from 0.20 to 0.65
without changing the source. Selected Apply persisted through Restart.
Apply All then wrote 0.35, still present one second after Stop with the
source active and the clone gone. This checks the handlers without new
player frames. The earlier button and scene reload checks exercise other
parts of that workflow. The active motion test now counts distinct frames
and requires both directions in two one-second intervals on each side of
Restart. It passed with a 12.72 degree peak and 704/773 moving frames.

## RC25 original and restored PhysBone motion

The original ADOverhaul2022 DLL and RC25 ran on Unity 2022.3.22f1 with
identical SHA-256 hashes for the VRChat Dynamics and PhysBone runtime DLLs.
The probe invoked the original test-mode toggle and the restored equivalent,
verified clone isolation and drove a 0.15 m horizontal sine at 1 Hz. The two
chains had a 0.3 m child, 0.15 m endpoint and zero immobile. Both sessions
restored the source after Stop. The paired runs recorded 2,546 original
background samples and 3,971 restored graphics samples.

| Pull | Original / restored 1 Hz amplitude (degrees) | Phase (degrees) | Settling (s) | RMS error (degrees) |
| --- | --- | --- | --- | --- |
| 0.20 | 10.890 / 10.891 | 155.01 / 155.32 | 0.321 / 0.320 | 0.108 |
| 0.65 | 1.525 / 1.526 | 176.42 / 176.92 | 0.061 / 0.062 | 0.074 |

A repeat with a floating Scene view and ten warmup frames recorded 2,214
samples. Relative to the same original trace, RMS errors were 0.127 and
0.078 degrees. Both chains returned to zero. The probe now rejects a stalled
player loop during warmup and requires each chain to swing in both directions
in every measured cycle. A background run with a fixed frame counter failed
this check. Bringing the same editor forward allowed the repeat to proceed.

The verifier interpolates at 100 Hz from seconds 3 to 10, excluding startup
and the first two drive cycles. It compares the median fundamental amplitude
and phase over six complete cycles and the RMS angle difference including
the first second after stopping. Settling is the last sample more than 0.1
degrees from rest after second 9. Regression tolerances are 10% amplitude,
8 degrees phase, 0.5 degrees RMS and 0.1 seconds settling difference.
Both final poses must be stable and within 0.1 degrees of rest. These are
local test thresholds, not vendor accuracy specifications.

The original run without player-loop requests froze at the final driven
angle. A passive background graphics run produced no movement and repaint
alone produced a nonzero frozen pose. Both were rejected by the numerical
comparison. The matched runs request Unity player-loop updates. The live
editor also receives Scene view mouse movement and repaints. This establishes
the active simulated response for this fixture only. Background continuity
without input, startup transients and exact frame-by-frame equality are
unverified.

## RC25 Save Scene during PhysBone testing

RC24 wrote two temporarily disabled source roots to disk when the user
saved during preview. Both reopened inactive. The simulated bone and
collider also pointed to disabled originals across two separately cloned
hierarchies. The original export at ADOverhaul.cs lines 6513–6565 likewise
instantiates each root separately and disables its source. That source
comparison does not establish what the original DLL saved on disk.

RC25 restores active source roots for the scene being saved, then disables
them again for the running preview. It resolves cross-root references after
all selected hierarchies are cloned. The live test saved during preview,
stopped without resaving and reopened the scene. The originally active
roots reopened active, an inactive root stayed inactive, the temporary
tester was absent and the unselected external collider stayed linked.

The scratch copy of Yuna V1 included both PhysBone roots. The test changed
one pull on each root, applied one, undid it, checked both pending flags,
applied all and saved before stopping. Reopening verified the two edits,
the other 51 pull values and every root's activation. The verifier requires
the checked count to match the inventory. RC25 also passed the prefab
Undo/Redo suite, button clicks, simulation restart and three Scene view
layouts. Failed saves and custom third-party save callbacks are unverified.
The avatar batch returned zero after 22,281 binding round trips. The Yuna
scene hash stayed unchanged. Both installations matched all 724 archive
entries after cleanup. The combined report reuses RC24 handle measurements
and earlier Controller Editor, export and Play Mode evidence.

## RC24 PhysBone preview

Undoing Apply Changes restored the original pull but left the edited clone
marked clean in RC23. RC24 recomputes pending edits on Undo and Redo using
the same serialized fields and reference mapping as Apply. The comparison
discards its staged edits. The prefab fixture checked both button states,
independent dirty flags, duplicate sibling references and persistence on reload.

At 700 × 600 and 150% scaling the pull hint occupied Y 535–551 and Apply All
occupied Y 533–551. It moved to Y 427–443 after reserving the preview panel.
The live probe clicked Test PhysBones in Scene, Apply Changes, Undo via the
editor API, Apply Changes again, Apply All Changes and Stop Testing. It checked
that an extra unapplied edit was discarded. At 420 × 330 the selector, hints
and shape editing controls cleared the preview controls. The shape overlay
was activated directly. Layouts without space beside or above/below the
preview panel and arbitrary custom toolbar configurations are unverified.

On a scratch copy of Yuna V1, two edits on the root with 34 PhysBones
survived selected Apply, Undo, Apply All, Stop, save and reload. All 32
other pull values on that root stayed unchanged. This check did not edit
the other roots in the scene. RC24 also passed the moving-chain restart
check, the three Scene view layouts and all 17 property handle drags.
Yuna completed 22,281 binding round trips and exited with code 0. The
original scene hash was unchanged. All 724 RC24 package entries matched
both installations after removing the temporary avatar scripts.

## RC23 Animator drops

The RC23 archive matched all 724 entries in the open test project and in
Yuna after removal of the two temporary test scripts. Yuna completed 22,281
binding round trips and the regression suite with exit code 0. The scene and
package manifests stayed clean. The live editor also passed animation override,
two-window ownership and Timeline, floating and docked row drops, and the
inspector and preview suite. The aggregate verifier reuses earlier paired
original measurements, handle drags, Play Mode, export and FBX runs.

The exported ControllerEditor.cs checks all tags in VisitAlgo (14431) before
drawing the extra controls (17666) or calling MapMapper (17757). The last
recognized tag still supplies the size. RC22 opened Quick Toggle on a scene
object drop onto `ce_Note,ce_Big`. RC23 suppresses it and still opens Quick
Toggle on `ce_Square Big`, which the original registers as editable.

In the open Unity editor a mixed drag of a scene object followed by two
clips assigned the first clip to both selected states. One Undo and Redo
affected both. Dropping the other clip onto an unselected state affected
only that state. Before the fix, Undo also reverted a preceding speed edit.
RC23 preserved the speed of 1.75. This Undo isolation is a deliberate fix.
The same build passed the style, rename, repeated transition, visual link,
Entry, Any State, Exit and nested layer checks. Gesture events are delivered
to the actual Animator window with SendEvent. This does not test movement of
the OS pointer between windows or establish the original DLL's live gestures.

## RC22 Scene view and RC21 Animation checks

At 420 × 330 points and 150% scaling the property hint covered the settings
gear at bottom left. The old title-only assertion missed it. The probe now
checks the gear against the hint and viewport. RC22 uses the anchored, resized
panel rectangles to decide when to stack. Compact and 700 × 600 floating views
at 150% and a docked view at 100% passed all nine anchors, drag, resize, reset,
picking, gizmo recovery and Escape. Custom toolbar layouts and views smaller
than a single panel are unverified.

RC21 passed the Yuna suite with 22,281 binding round trips. The scene and
manifests were clean after probe removal. RC22 changed two Scene panel files
and three package manifests. All 724 RC22 entries matched both installations.
The Yuna execution evidence is from RC21.

RC21 passed floating and docked row drops, the inspector and preview suite and
17 handle drags. With two Animation windows open, the override originally
disabled Preview and Record on the second window. The owner now controls
only its own playback permissions and property lookup. This deliberately
narrows the exported global getters. The non-owner retained both permissions
and could not see a Light property unique to the owner. Linking Timeline 1.7.7
removed the proxy and unlinking restored ordinary editing.

The motion probe moves a cloned chain for six seconds, applies pull 0.65,
restarts preview halfway through and checks motion on both sides of the
restart. The source stayed still and retained 0.65 after stopping. This
checks SDK activity and persistence, not numerical equivalence to a recorded
original trajectory.

## RC20 Animator style and context menu comparison

The RC20 package matched all 724 installed files in both projects. The open editor
passed the window suite, interactive clip import, special nodes, repeated transitions,
visual connection cancellation, nested layer selection, multi-rename and styles.
RC20 passed the Yuna integration suite including 22,281 binding round trips with a clean scene. Between RC19 and RC20 only
the graph and state command files, graph drawing and package versions changed.

The export at ControllerEditor.cs lines 8978 to 9080 hides Tiny and Dot from the
menu, sorts the seven remaining names and gives both plain note sizes a black fill.
The state creation loop at 17153 applies each recognized tag in order. The final tag
wins. The restored menu preserves other tags when toggling a style. The original
replaced the entire tag field. Additional shortcuts remain in Shift-right-click
State Actions. Unity accepted clicks 80% across the Big and Sticky nodes.
The geometry-only check had missed transparent note backgrounds. The regression
now checks the paper texture and records dimensions during native NodeUI repaint.

## RC19 avatar and folder import regression

The avatar project passed the headless integration suite on RC19. Yuna opened
and finished clean with 53 PhysBones, 22 colliders, 15 contacts, 104 controllers,
6,900 states, 10,798 transitions and 2,167 clips. All 13 templates, five controller
copies and 22,281 binding round trips passed. The project had no compatible
embedded animation fixture. That check uses the separate FBX project. After
removing both temporary probes, all 724 installed files matched the RC19 archive.

In the open test editor, Undo and Redo of a two-clip import initially restored
two parameters but only one Any State transition. Registering the transition
objects before assigning the array preserved both routes after Redo and reimport.

## RC18 package and live editor checks

RC18 contains 724 entries. The staged editor and the closed avatar project both
matched the archive byte for byte. All four SHA-256 checksums, three manifests
and upgrade timestamps for 17 changed entries passed. The next full avatar integration run used RC19.

One persistent Unity 2022.3.22f1 session ran the inspector suite, controller and
root overrides, floating and docked Animation rows, Scene panels and handle
gestures. The window suite reported zero errors.

### Scene overlay checks

The previous 46-point offset clipped the floating tool selector at 150% scaling.
The updated panels use camera-local bounds. In one running Unity editor, a docked
view at 100% and a floating view at 150% passed all nine anchor positions, including
the combined layout, resizing and double-click reset. Both panel titles accepted
drag events. The upper-right gizmo intercepted Enable Gizmos in the first run.
With placement adjusted to the visible Unity overlays, the picking toggle, Enable
Gizmos and Escape passed. The same editor ran all 17 property handle drags with Undo
and Redo. Custom overlay arrangements and very small views remain unverified.

## RC17 integration checks

Unity 2022.3.22f1 scanned 104 controllers, 6,900 states, 10,798 transitions and
2,167 clips in the avatar project. The scene remained clean. All 13 templates,
five controller copies and 22,281 clip binding round trips passed. The local SDK
export and reload used a separate synthetic rig with a skinned mesh, one FX
controller and one clip. No avatar was uploaded.

## 0.3.1 graph and preview checks

- Original Controller Editor lines 17651–17913 draw the coordinate editors, quick clip
  control, indicators and motion row independently of the Node Colors toggle. The restored
  graph follows those settings. Captures at 100% zoom showed both an empty state and a
  state with an assigned motion. F2 and keyboard input renamed two states uniquely.
  Batch tests cover selection scope, motion assignment, position edits and Undo.
  Quick Toggle batch tests cover duplicate targets, root inference, component cycling,
  Off presets, protection of the configured default clip, a new 30 fps animation
  and preservation of zero duration when merging into a keyed pose.
- In the Windows editor, the node probe cancelled the native Save panel, reopened it and
  saved a new clip. It captured a Hierarchy drag at StartDrag and sent the payload to
  the Animator through DragUpdated and DragPerform. At 390 × 205 the probe selected
  MeshRenderer in the picker, scrolled back to Hat and cycled both directions with
  Light also present. It clicked Off, switched to Advanced and clicked
  Confirm. It verified the controller subfolder and zero-valued Hat m_IsActive keys.
  The OS pointer crossing between windows remains unchecked.
- The original DLL opened Quick Toggle at 370 × 100 for a single target. At
  390 × 205 the original used the object selector slot for the component menu.
  Simple mode split the row 80/20 and Advanced split it 45/40/15. The restored
  picker keeps search and uses the first matching component index per distinct type.
  On RC22 the five-open test selected MeshRenderer on every pass. At (-2400, 880)
  the resized 390 × 205 utility and its 362 × 200 picker at (0, 536) matched
  the original ToggleCompare log on all three visits. On the 150% primary display
  the picker opened at (547.33, 394.67) for a utility at (280, 320) on both visits.
  Repeated opens on the same monitor gave the original 370 × 100 natural size.
  The first open after crossing to 150% measured 562.67 × 168.67, and returning
  to 100% gave 369 × 98. Both implementations call ShowUtility then set position.
  Original primary-display and cross-monitor measurements are unavailable.

- Unity 2022.3.22f1 received a double-click followed by two destination clicks and Escape.
  Both connections were created and Escape cleared the pending edge. Deleting and inserting
  a preceding layer kept the nested graph open.
- The original Controller Editor's ConnectMapper uses Ctrl+Shift+double-click for
  a graph-only connection. The Animator probe cancelled one with Escape, drew another
  between states and verified that the controller and transition edit map still
  contained exactly the three real transitions. The default Entry arrow has no asset.
- The registered collider, contact sender and contact receiver inspectors handled
  54 Scene view gestures in both Unity projects. All 54 active and peer value pairs
  matched. The checks cover height, radius, position, rotation, Shift, Alt during
  drag, global movement across different scales and local movement on a rotated
  peer. Another 24 drags cover every handle with mirrored non-uniform scale or
  a 60-degree rotation on the peer transform. Each edit was undone and redone. Early original runs missed the first
  drag. Allowing the first inspector three seconds to lay out resolved it.
- Set to Self assigns each selected collider its own transform. The preview test
  checks both dirty flags, one Undo, Redo, Apply All, Stop and prefab scene reload.
  A separate inspector test checked mixed bounds through repaint, clicked the
  mixed bounds and Set to Self buttons, and verified a single Undo for each.
- A prefab preview used same-named siblings with separate colliders. Apply All, Stop, save
  and scene reload preserved the chosen sibling, ignore list, collider and disabled checkbox.
  The Scene view passed the 15 property drags plus two additional scale cases and Undo/Redo.
- The original and candidate read the same FX controller with 10 layers and 9 parameters.
  On the first run the original declined the seven Dynamics commands while awaiting
  verification. After allowing time for window repaint, all seven commands ran. All seven
  Undo results matched. Moving a collider preserves its reference here, while the original
  drops it. The original source configures a default layer weight of 1, while the original
  window produced 0 before the Controller Editor controls became available.

## RC10 visual and source checks

- ADOverhaul 2022 lines 8143–8210 put update and verification items around the inspector callback.
  Removing those actions left three separators in the inspector and two in the window.
  RC10 builds two standalone commands. An inspector adds Switch Editor and one separator.
  Unity tests inspect menu counts for both cases and an empty callback.
- Controller Editor lines 9131–9142 list Legacy Dropdown, Settings, Expand Tabs and Collapse Tabs.
  The current window menu exposes those four commands. Lines 16605–16625 put layer defaults
  on New Layer. The named layer helper stays unchanged.
- Window captures at 560 points wide showed the state and transition sections, both settings tabs,
  and the Editor, Handles and Overlay foldouts. The ADOverhaul footer now reads the package
  version. Original Settings and ADOverhaul windows showed activation and verification screens.
  The original Controller Editor reported activation controls in its draw instructions.
  No screenshot of a license field is distributed. Licensed UI appearance remains unverified.
- Folder repathing deduplicates shared clips. Batch target repair edits shared controllers after
  confirmation and skips ambiguous targets. RC11 adds a separate option that assigns repaired copies per enabled avatar.
  Unpacking resolves a single unconditional entry into a direct state. Conditional entries,
  complex exits and machine behaviours still require review.

## RC8 scope audit

| Existing work | Evidence and decision |
| --- | --- |
| Layer views and creation | The original Controller Editor's `ReadMapper`, `AddNewLayerPrefix` and category navigation at lines 16842–16910 distinguish system category tags from ordinary tags and create layers inside the open category. The Animator uses nested category buttons. The separate layer browser retains its search and path picker. A sorted category click and F2 rename targeted controller index 2, the first visible row. Category lists do not reorder the underlying controller. |
| Templates, graph actions, defaults, editing and dynamics | Keep as restoration work. The table above identifies which behaviors have executable checks. Original strings and registrations alone provide no evidence of a runtime match. |
| Avatar rename, merge, repathing, layout, descriptor helpers and PhysBone table | Keep as optional workflows with the references below. Exclude them from original feature counts. A local regression test demonstrates the local workflow only. |
| Controller Audit, collision previews, clone isolation and reference preservation | Keep as quality-of-life and data protection measures. Do not attribute them to the original without evidence. The collider reference difference is deliberate. |
| Release packaging, upgrade timestamps and test tooling | Maintenance work. Exclude from feature comparisons. |

## Original DLL comparison

Two Unity 2022.3.22f1 editors opened the same copy of Aevryn FX (88 layers and
103 parameters) with the original DLLs and RC10 respectively. The three original
windows displayed license prompts. The test confirmed all four custom inspector
registrations, but could not compare licensed controls, graph gestures or layouts.
The original toolbar created a layer at weight 0 in this session. RC10 applies
the configured default there and leaves named layer creation at Unity's weight 0.
Programmatic state and transition defaults matched.

In isolated component fixtures all six conversions matched on output type,
location, radius, live collider reference count and Undo. Move To Empty created
a sibling in both editors. The original left zero live PhysBone references,
while RC10 retained one. Both restored the original reference on Undo.
Activation and updater services are excluded from the restoration.


## Competitor review

These comparisons use published feature descriptions. They extend the restoration
checklist and do not establish what the original DreadScripts tools shipped.

| Reference | Local coverage and remaining work |
| --- | --- |
| [VRLabs Layer Weight Tool](https://github.com/VRLabs/Layer-Weight-Tool) | Loaded avatar controls remap on insert and delete. The Layers tab snapshots targets before a reorder. RC8 suggests a unique target for a source layer named `Control <target>` without a snapshot. Applying a suggestion edits that shared controller with Undo. RC11 generates controller copies for enabled avatars, resolves each avatar’s own playable targets, reassigns base and special slots and supports grouped Undo. Source controllers must be saved first. |
| [VRLabs Avatars 3.0 Manager](https://github.com/VRLabs/Avatars-3.0-Manager) | Merge creates a copy or appends to an editable destination after confirmation. Both paths map names, offset playable controls and optionally sync expression entries. RC8 tests Undo and Redo of the in-place merge including transition routing and expression changes. |
| [AwA Parameter Renamer](https://awa-vr.github.io/vrc-docs/vpm-tools/parameter-renamer/) | Exact renames span playable controllers, menu graphs, expression parameters, contact receivers, PhysBone prefixes and Play Audio. Override controllers are rejected. The five generated PhysBone names follow prefix edits. |
| [Animation Repathing](https://github.com/hfcRed/Animation-Repathing) | Controller-wide prefix replacement and unique-name path repair preview numeric and object-reference curves. Unresolved paths, read-only clips and collisions are skipped. |
| [Statewright](https://csaf.itch.io/statewright) | Folder import, transition filtering and selective edits cover mute, solo, duration, exit flags, offsets, interruption and self transitions. No claim of identical filters or shortcuts. |
| [Arrange](https://csaf.itch.io/arrange/devlog/1715909/arrange-10-is-out-automatic-layout-for-unity-animator-state-machines) | Controller and folder previews show before and after graphs and estimated overlaps and crossings. Breadth-first layout preserves routing. It does not guarantee fewer crossings. |
| [nabe PhysBone Editor](https://jinxxy.com/nabe/PhysBoneEditor) | Searchable, sortable scalar table with checked-row edits, change highlights and per-cell restore. The inspector retains the full property set. |
| [Jiggle](https://booth.pm/ja/items/8986482) and [PhysBone Motion](https://github.com/Y0uKnow328/physbone-motion) | Simulation clone supports speed, saved clip ranges, scrubbing and a skeleton ghost. Play Mode capture restores selected top-level fields in a saved scene. Runtime-created objects and reference lists are excluded. |
| [Pumkin’s Avatar Tools](https://github.com/rurre/PumkinsAvatarTools/wiki) | Descriptor tools place the viewpoint between eye bones and assign visemes when one mesh contains all 15 recognized shapes. |
