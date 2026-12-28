# Unity regression tests

## Reuse one open editor

For interactive testing, keep one disposable Unity project open with a saved scratch
scene and a docked Scene tab. These tests change selection, use Undo and open or close
individual tool windows. Keep them out of the avatar project and release archives.

- Put `LiveParityRunner.cs`, `HierarchyDropProbe.cs`, `SpecialNodeProbe.cs`, `Editor/SimulationTraceProbe.cs`, `Editor/CollisionProbe.cs` and `Editor/AnimationOwnershipProbe.cs`
  in `Assets/Editor`. The ownership test uses Unity Timeline (tested with 1.7.7).
- Put `SceneOverlayProbe.cs`, `PreviewButtonProbe.cs`, `PrefabPreviewProbe.cs`, `MixedOpacityProbe.cs` and `PhysBoneMotionProbe.cs` in the ADOverhaul editor assembly.
- Put `TemplateImportProbe.cs`, `AnimatorOwnershipProbe.cs`, `ConditionRemovalProbe.cs`,
  `SyncedLayerProbe.cs`, `ControllerDefaultsSmoke.cs`, `AuditFixesSmoke.cs`, `HandleGestureProbe.cs`, `AnimationRowProbe.cs`,
  `DriverInspectorProbe.cs`, `DriverCopyProbe.cs`, `ClipFolderProbe.cs`, `NodeStyleProbe.cs`, `AnimatorGestureProbe.cs` and `AnimationOverrideProbe.cs` in the Controller Editor assembly.
- On Windows also put `NativeMenuObserver.cs`, `DisplayFitProbe.cs` and `QuickTogglePlacementProbe.cs` in that assembly. Its `quick`
  command uses a 100% display at negative X and a 150% primary display. It opens
  Quick Toggle at (-2400, 880) and (280, 320), then selects MeshRenderer five
  times across both displays. Use `--quick-placement ORIGINAL RESTORED` with the
  original ToggleCompare log and the isolated live command log. The primary
  display check uses measured restored button offsets. The `display` command verifies
  both directions of cross-display placement and leaves an already fitted window in place.
  Pass the isolated log to the verifier with `--display-fit`.

After Unity logs `Parity session ready`, send a single command from PowerShell.

```powershell
Set-Content -LiteralPath "$project/Library/DreadLive.txt" -Value overlay
```

Wait for `Live probe finished 0` before the next test. A result of 1 indicates failure.
The commands are `gui` for the inspector and preview suite, `handle` for PhysBone drags,
`apply` for preview button clicks, Undo, an external inspector edit and overlay collisions (`--preview-buttons`),
`drivers` and `drivercopy` for shared driver edits and narrow Copy controls,
`conversion` for transition round trips, layer masks and menu actions,
`motion` for six seconds of SDK simulation across Apply and Restart (`--physbone-motion`),
`overlay` and `dock` for the floating and docked Scene panel, `compact` for the
420 × 330 Scene view (`--compact-overlay`), `over` for animation
overrides, `ownership` for two Animation windows and Timeline, `folder` for clip imports, `styles` for rendered Animator nodes and menus,
`prefab` for saves and stage cleanup (`--prefab-preview LOG`),
`autosave` for automatic variant saves (`--prefab-autosave LOG`),
`previewstorage` for ignore cleanup, concurrent source edits, partial Apply retries, collider removal after disable and re-enable, snapped gravity keys, adjacent weighted tangents and Undo (`--preview-storage LOG`),
`collision` and `capsule` for five-phase sphere and offset capsule tests (keep the Scene view in the foreground),
`opacity` for mixed gizmo values (stage `MixedOpacityProbe.cs` in ADOverhaul and pass `--opacity LOG`),
`twoanimators` for simultaneous Entry drags and cancellation in separate Animator windows (stage `AnimatorOwnershipProbe.cs` and
`NativeMenuObserver.cs` in Controller Editor and pass `--two-animators LOG`),
`twoanimatorsfields` for layer selection, framing, nested paths, duplicate and coordinate Undo (`--animator-fields LOG`),
`twoanimatorsnative` on the 100% left display and `twoanimatorsprimary` on the
150% primary display for the five-command transition menu and native popup placement (`--edge-popups LEFT_LOG PRIMARY_LOG`),
`sync` for synced layer deletion, clipboard and copy (stage `SyncedLayerProbe.cs` in Controller Editor and pass `--synced-layers LOG`),
`conditions` for mixed and duplicate removal (stage `ConditionRemovalProbe.cs` in Controller Editor and pass `--conditions LOG`),
`special` for Entry, Any State and Exit, `gestures` for state and transition gestures,
and `rows` and `drows` for floating and docked Animation rows. Pass the log segment for
each completed run to the verifier with the corresponding option, such as `--animation-ownership`.
Use `refresh` after editing the sources if Unity has not imported them automatically.
It calls AssetDatabase.Refresh and has no probe result. Tests can be run repeatedly
in the same process. The standalone entry points below still exit after one run.

## HierarchyPlus

Copy `HierarchyPlusSmoke.cs` into the HierarchyPlus editor assembly of a disposable project and run
`DreadScripts.HierarchyPlus.HierarchyPlusSmoke.Run` in batch mode. It checks settings and icons.

To compare with VRLabs, copy `Editor/HierarchyPlusProbe.cs` to `Assets/Editor` in one project with
`reverse-engineering/packages/com.dreadscripts.hierarchyplus` plus its icons, and one with the port. The header lists the
arguments. Use the same color space in both, since the VRChat SDK switches a project to linear.

`rows.txt` and `settings.txt` must be identical. In `hierarchy.png` only the dots for hidden icons differ,
because the port draws them once. VRLabs sometimes misses the GameObject icon until Refresh Icons is
clicked. In the settings window, indented rows are a few pixels off and the credit text differs.

The probe runs a visible editor and closes the docked Hierarchy. Unity then saves that as the
user's last layout. Close other editors and back up
`%APPDATA%/Unity/Editor-5.x/Preferences/Layouts/current` first.

## Original and restored PhysBone trajectories

For collision comparison put the same `Editor/CollisionProbe.cs` in the original
project's `Assets/Editor` folder. Run `CollisionProbe.Run` in batch mode without
`-quit`. Compare the two runs with `--collision ORIGINAL_LOG RESTORED_LOG`.
Repeat with `CollisionProbe.RunCapsule` and the live `capsule` command.
Use `--capsule ORIGINAL_LOG RESTORED_LOG` for this pair.
Run `CollisionProbe.RepeatCapsule` in both batch projects without `-quit`
for five starts per editor. Compare with `--repeat-capsule ORIGINAL_LOG RESTORED_LOG`.
Both logs must contain the five response ranges, settling frames and contact
overlap counts. Keep the last 30 samples stable within half a degree.
The original DLL can throw once on collider initialization. The verifier
reports the known original stack separately and rejects it on the restored side.

Use matching Unity and VRChat Dynamics versions. Copy `Editor/SimulationTraceProbe.cs`
to `Assets/Editor` in the disposable original project. Invoke `SimulationTraceProbe.Run`
with `-batchmode -nographics` without `-quit`. Send `trace` to the restored live
editor with the project visible and in front. The probe opens a temporary
Scene view and waits for ten player frames before it records. A stalled
background editor can run update callbacks without advancing those frames.
The fixture uses two joints with pull 0.2 and
0.65, drives their parent horizontally at 1 Hz for eight seconds and records
two more seconds at rest. It requests player-loop updates and, in graphics mode,
repaints the Scene view and sends local mouse movement. It never moves the OS cursor.

Pass `--simulation-traces ORIGINAL_LOG ORIGINAL_CSV RESTORED_LOG RESTORED_CSV`
to `verify_unity_run.py`. The projects write `Library/Simulation-original.csv`
and `Library/Simulation-restored.csv` respectively. Preserve each CSV with
its matching log. Use the live command's log segment. See `COVERAGE.md` for
the numerical tolerances and startup and background-editor limitations.
For fresh paired runs include `--simulation-startup` to check seconds 1 to 3
as well. Archived captures with missing startup samples support only the
steady-state and settling comparison. Each one-second window must meet the
RMS tolerance independently, including the first second after the drive stops.

### Editor focus and pending PhysBone changes

Keep the test editor open. Send `idleapply` while it is unfocused and the
player loop is stationary. It holds each change across editor updates,
applies pull 0.65 to the selected clone, restarts, applies 0.35 to all and
checks the source again one second after Stop. Use `--idle-apply LOG`.
The separate `motion` command requests frames while focused and checks
both swing directions in two one-second intervals on either side of Restart.

Use `idle` with Unity unfocused for 15 seconds. For `wake`, start unfocused,
bring the same editor forward around second 3 and keep it focused through
second 9. Both probes request frames from seconds 4 to 9 and after second
12. Only `wake` also sends local Scene mouse events during those intervals.
Pass `--focus-traces IDLE_LOG IDLE_CSV WAKE_LOG WAKE_CSV` with the live
log segments and `Library/Idle-restored.csv` and `Library/Wake-restored.csv`.
Each row records elapsed seconds, input position, two angles, player frame,
editor focus and frame request. This diagnoses a paused player loop and
tests resumption. Only `--simulation-traces` checks active settling accuracy.

## Layer templates

Send `template` to the live runner and use `--templates LOG`. The probe
opens Parameter Rename for Toggle/Simple, checks the proposed unique
name, sets the mapping and clicks Confirm. It checks Undo, Redo, asset
reimport, cancellation and a custom animated parameter shared across
states. The standalone motion fixture uses a temporary generated assets
folder, preserves a pre-existing file and verifies rollback on a late
animated parameter collision. All 13 bundled controllers are imported into temporary assets.
The probe temporarily redirects standalone template clips, restores output
preferences and checks cleanup. Include the final asset inventory in the report.
An inactive avatar with 15 synthetic blend shapes supplies the lip-sync
descriptor. No existing avatar asset is edited.

## Animator mouse gestures

Copy `SpecialNodeProbe.cs` to `Assets/Editor` in each disposable project.
Run `-executeMethod SpecialNodeProbe.Run` with graphics and without `-quit`.
Pass the restored log to `--special-nodes`. The probe checks the Entry, Any State
and Exit gestures and records the native context-menu entries before display.
It counts native BeginDrag calls on ordinary Exit clicks and double-clicks
with both a regular state and Exit selected.
It completes each temporary link, checks controller isolation, creates two
real routes each from Entry and Any State, and exercises the shared and
directional selection callbacks. It repeats them through the regular state
menu with each special node selected alongside Target. Selecting Entry and
Any State together checks that Out appends Entry first and Shared appends
Any State first. A fresh log must cover all 14 selection cases in order
within each callback. It checks the Exit Undo owner while switching
controllers with Entry or a regular state selected, then closes the graph and reimports the
controller to check the real routes and the one explicit Exit transition.
Use the entire log so Unity errors from event dispatch are included.
An original log that shows only stock Unity entries cannot establish plugin behavior.

Use `-executeMethod DreadScripts.ControllerEditor.AnimationRowProbe.RunDocked`
to run the Animation row checks beside the Scene tab in the disposable project.
Pass the log to `--docked-rows`.

Copy `AnimatorGestureProbe.cs` into the Controller Editor assembly in a disposable project
and run `-executeMethod DreadScripts.ControllerEditor.AnimatorGestureProbe.Run` with graphics
enabled and without `-quit`, or send `gestures` to the live runner. The probe drops a
scene object and two motions together, checks selection scope and Undo isolation,
and tests a cosmetic tag preceding a size tag against Square Big. It sends F2,
text input, Escape and mouse events to its own Animator window. The success
markers are `Visual connection, cancellation and controller isolation passed` and
`Repeated transition drag, Escape and nested layer selection passed`. The probe checks
that double-clicking a destination transfers the pending source without adding an edge,
that the graph has the temporary arrow and that only real transitions enter the edit map.
Pass this log to the evidence verifier with `--gestures`.

Close Animation in the disposable project and send `switchclips` to the live
runner with Auto-Switch Clip enabled. The probe sends mouse events to both
measured Animator nodes and checks the selected state, displayed clip and both
overrides after each click. Pass its log with `--switch-clips`. The separate
`over` command records a transform edit at 0.5 seconds with only Override Root
active and checks the key time, value and Animator-relative binding.

## Scene panels and animation controls

In a disposable graphics project, stage `SceneOverlayProbe.cs` in the ADOverhaul editor
assembly. Run `DreadScripts.ADOverhaul.SceneOverlayProbe.Run` and `RunDocked`. Supply the
two logs to `--scene-overlays` in that order. Keep the Scene tab docked for the second run.
The checks use the camera viewport and the controls Unity actually drew.
Each run checks both settings gears, hides hints while editing a property,
then checks the bottom-left Collision Selection gear against the selector's
inner bounds. Use fresh logs for floating, docked and compact runs. The
probe restores the previous hint, overlay and gizmo settings on cleanup.

Stage `MaskAnimatorProbe.cs` and `AnimationOverrideProbe.cs` in the Controller Editor
assembly. The entry points are `DreadScripts.ControllerEditor.MaskAnimatorProbe.Run` and
`DreadScripts.ControllerEditor.AnimationOverrideProbe.Run`. Supply the logs to
`--mask-animator` and `--animation-overrides`. Run with graphics and without `-quit`.

## Animation window rows

Copy `AnimationRowProbe.cs` and, on Windows, `NativeMenuObserver.cs` into the Controller Editor assembly in a disposable project.
Run `-executeMethod DreadScripts.ControllerEditor.AnimationRowProbe.Run` with graphics
enabled and without `-quit`. The probe measures a real Animation window row, sends
drop and context events, invokes both menu callbacks and tests Shift-preview.
It then renames the target and searches for MeshRenderer to verify that an unresolved
path can be edited while preserving the curve path and value.
The probe also drops a clip and two GameObjects together. A row takes the
first GameObject. The target below Add Property takes both GameObjects,
checks both keys on each curve and undoes the additions together.
Pass its log to the verifier with `--rows`.

The Windows live commands `nativeleft`, `nativeprimary` and `nativedock` exercise
the two property commands four times through native menus. First the probe
opens the full menu, records its labels and native bounds, and dismisses it
with Escape. For each subsequent selection it limits the menu to one command
and sends Down and Enter to the editor GUI thread while the popup is visible.
Leave the pointer on the primary display to exercise cross-display fitting
when the simulated click is on the left monitor.
Use `--native-rows LEFT PRIMARY DOCKED` with one log per run. The verifier
checks the three full menus, 100% at negative X and 150% at positive X, all twelve isolated menu
origins and all twelve picker positions, including docked rows. Each native
picker must open at the measured row bottom plus 60 GUI points in the
fixtures with room below. The display probe also checks a wide row that
crosses the monitor boundary.

### Native Hierarchy drags

In the open disposable editor, run `dragadd` and `dragrow` separately. Each
opens a temporary Hierarchy and Animation window on the negative-X display.
Wait for `Native drag ready`. Drag Hat from the Hierarchy onto the label below
Add Property for `dragadd`, or onto the existing active curve for `dragrow`.
Use the two screen points in the log for the placement check. The probe
observes Unity's original drag start, update and perform. It never sets the
payload or sends input. It checks both keys, the path, the curve count and
Undo, then removes its temporary assets. The timeout is 75 seconds.
Pass the log segments with stack traces enabled to
`--hierarchy-drops ADD RETARGET`. The verifier checks that each drop landed
within two physical pixels of the measured target center.

Repeat with `dragaddprimary` and `dragrowprimary` on the 150% primary
display and `dragadddock` and `dragrowdock` for an Animation tab beside
Scene. For the docked pair, drag from the Hierarchy on the opposite display.
Supply the six logs in command order to
`--hierarchy-layouts LEFT_ADD LEFT_ROW PRIMARY_ADD PRIMARY_ROW DOCK_ADD DOCK_ROW`.
The verifier checks both display scales, window placement, docking, target
coordinates and the resulting edits and Undo.

## Preview panel input

The Apply button probe clicks the Testing and Editing titles while both
panels are visible. Each press must capture a different nonzero control ID
and each release must clear it. The verifier requires a fresh log with
`Preview and shape headers captured and released distinct controls`.

## Blend Tree interaction

Copy `NativeMenuObserver.cs` and `BlendGestureProbe.cs` into the Controller Editor assembly of a disposable project.
Run `-executeMethod DreadScripts.ControllerEditor.BlendGestureProbe.Run` with graphics
enabled and without `-quit`. The probe targets a repeated clip after an empty slot,
ignores a trailing cyclic motion on a leaf and appends two clips to the root.
It checks zero thresholds, unit speed and the tree parameter with a different
first controller parameter. A right-click must retain both native creation
callbacks and their original tree argument before Add Root Tree. On Windows the probe measures the native
menu and dismisses it. It intercepts the next invocation to run Add Root Tree. Pass its log to the verifier with `--blend`.

## Native clip dialog and Quick Toggle

A fresh batch run must log `Embedded Quick Toggle validation, merge, Undo, Redo and extraction passed`.
The motion ownership fixture drops a sibling prop before a duplicate avatar target,
checks the binding root, rejects invalid rows and locked clips, then merges with a
blank add row. It checks the embedded clip through Undo, Redo and extraction while
leaving the shared source unchanged.

On Windows, copy `NodeInteractionProbe.cs` into the Controller Editor assembly of a
disposable project. Run `-executeMethod DreadScripts.ControllerEditor.NodeInteractionProbe.Run`
with graphics enabled and without `-quit`. The probe answers the test process’s
**New Animation Path** dialog twice, first cancelling and then saving a uniquely named clip.
It starts a drag on a real Hierarchy row, captures the payload at Unity’s native drag
boundary, and sends DragUpdated and DragPerform to the Animator window. Require
`Native quick clip cancel and save passed`, `Target picker opened at`,
`Quick Toggle wheel, Off, Advanced and Confirm passed`
and `Hierarchy drag to Animator Quick Toggle passed`. The probe uses a 390 × 205 panel
and checks that switching modes preserves the Off value in the generated clip.
Pass the log to the evidence verifier with `--nodes`.

## Side-by-side comparison

Use two disposable projects with the same Unity and SDK versions. Install the
original DLLs in one and the candidate packages in the other. In each project
copy `Editor/SideBySideProbe.cs` under `Assets/Editor` and put a controller with
at least one top-level state at `Assets/AvatarFX.controller`. The probe clears
Undo history and creates test assets. Never run it in a working project.

```powershell
foreach ($project in $original, $candidate) {
    Start-Process $unity -ArgumentList "-projectPath `"$project`" -logFile `"$project/probe.log`" -executeMethod SideBySideProbe.Run"
}
```

On a dedicated Windows desktop, set `DREAD_CAPTURE_UI=1` for the restored project
to capture focused floating windows as PNGs in its root. The probe moves them to
a secondary 2560×1440 display and skips capture unless the entire window is
inside that display. Keep other windows clear.
The probe skips license prompts and original assemblies. Review files before sharing.

Wait for both editors to exit and compare their project-root `comparison.txt`
files. Require a final Finished line, no diagnostics or failed steps, and seven
command results with Undo. The GUI markers are a fixed allowlist. A license
prompt means the window's editing behavior remains unverified. Inspector class
names and draw counts alone cannot establish functional parity.

Run `python tests/compare_runs.py "$original/comparison.txt" "$candidate/comparison.txt"`.
It exits nonzero on differences, including the two documented in COVERAGE.md.
License warnings still require a separate run with activated originals.

## Candidate regression suite

Use a disposable Unity 2022.3 project with the VRChat Avatars SDK. Tests create temporary
assets, use the Animator clipboard, change selection and close editor windows. Run them with the project closed in other Unity instances.

1. Copy all three package folders from `unity/Assets` into the test project's `Assets`.
2. Copy `ControllerDefaultsSmoke.cs` into the Controller Editor package under
   `Editor/ControllerEditor` so it compiles in the same assembly. Optionally copy an
   avatar FX controller containing states to `Assets/AvatarFX.controller`.
3. Use the live runner above for an open project. The following standalone commands each need exclusive access to their project.

```powershell
& $unity -batchmode -nographics -quit -projectPath $project -logFile $batchLog -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.Run
& $unity -projectPath $project -logFile $guiLog -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.RunWindows
```

The graphics run also tests PhysBone preview persistence on a temporary prefab instance.
It edits two bones, applies one, edits again, applies all, then stops with one
unapplied drag. It checks scene dirtiness and both values after saving and reopening.
Another temporary scene tests links between selected roots and a collider outside
the selection. It saves during preview, stops without another save, then checks
the active and inactive roots, links and applied pull on disk.

The first run should log `Controller defaults smoke passed` and return zero. It checks
Animator creation, nested controller traversal and copying, parameter remapping, state
paste, transition edits, generated curves, binding moves, inspector registration and
collider copying and membership. The optional FX fixture is read only.

The second run needs a graphics session. It opens the Animator, Controller Editor,
settings and Quick Toggle. It switches selection between states, a transition and
dynamics components with and without an avatar descriptor. Expect
`Window smoke finished with 0 errors`. This detects editor errors during repaint.
It does not simulate dragging every handle, compare pixels or perform a VRChat upload.

## Avatar project integration

The optional `AvatarProjectProbe` checks the loaded avatar scene and uses scratch assets for
changes. Use the installed packages or stage the three package directories under
`Assets/DreadParityTest_72f8/`. Copy `AvatarProjectProbe.cs` and `ControllerDefaultsSmoke.cs`
into the Controller Editor assembly for this run and remove the temporary copies afterwards.
Use a scene with a configured VRChat viseme mesh and at least two PhysBones.
On a temporary scene copy the probe selects every root with a PhysBone and
edits two pull values on separate roots when available. It applies one, undoes,
checks pending flags, applies all and saves during preview. It stops without
resaving, reopens the copy and compares every pull value and root activation
state. The binding test requires a forward and return comparison of all
numeric and object keys on cloned clips. The verifier matches the number
checked to the inventory total. Supply project-relative paths.

```powershell
$env:DREAD_TEST_SCENE = "Assets/Avatars/Example.unity"
$env:DREAD_TEST_CONTROLLERS = "Assets/Avatars/Example"
& $unity -batchmode -nographics -quit -projectPath $project -logFile $batchLog -executeMethod DreadScripts.ControllerEditor.AvatarProjectProbe.Run
```

The report in `Library/DreadParityTest_72f8.txt` gives inventory counts, per-template
results, copied controller checks and clip round trips. The scan covers standalone
`.controller` and `.anim` assets under Assets, excluding the staged tools. The deeper
copy test covers controllers under the specified folder. Each scratch copy
also receives Toggle/Simple with a renamed parameter and Force On. Reimport
checks the original layers, parameters, existing state names and Write Defaults,
then the three added states and four mapped transition conditions. It checks layer counts, state
identity, transition counts, destination references and renamed conditions after reimport.
The binding test moves each binding on an in-memory clip clone, moves it back and verifies
that the original binding exists. The scene is never saved. The UI test uses the last
open scene and exercises a component of each available type in addition to its fixtures.
Before opening the windows, the test runs the SDK's global behaviour lookup. It reports
missing blend tree parameters in other controllers separately as project diagnostics.
Errors during window interaction still fail the run.

These checks cover the restored workflows. They cannot establish identical behaviour to
an unavailable original build or compatibility with every other editor extension.

## Local avatar export

Use a disposable project copy. SDK preprocessors can write generated assets and change
project settings. Put the script from the Editor subdirectory in an Editor folder outside
the tool assemblies. Set DREAD_TEST_SCENE to the saved scene path and DREAD_TEST_AVATAR
to the exact descriptor GameObject name. Invoke AvatarExportProbe.Run with -batchmode
and -quit and a graphics device. Success requires the SDK callback and an existing
bundle file. Unity reopens the bundle and checks its avatar descriptor, skinned meshes,
animators and playable controllers. The probe does not upload content or launch the client.
To check the local SDK pipeline independently of avatar assets, use
`-executeMethod AvatarExportProbe.RunFixture`. This creates a disposable scene
with a skinned triangle, a descriptor and an FX controller, then deletes its
temporary assets. This check cannot validate a specific avatar's export.

RunWindows accepts DREAD_TEST_SCENE to open a saved scene explicitly. A requested
scene must contain a PhysBone, collider, contact sender and receiver. Without a
requested scene, the probe creates temporary objects for missing inspectors. It exercises a
multi-state driver selection and a tagged state. Run also checks connected transition
selection, grouping, behaviour copying, reordered parameters and scalar drag modifiers.
See [restoration coverage](COVERAGE.md) for outstanding comparisons.

The nested unpack regression uses an incoming machine link, nested outgoing route,
exit state, Any State transition and name collision. It checks the conditional route
guard and verifies Undo and Redo. The GUI pass cycles the native Animator layer view
through compact, name, tag and default modes and opens an anchored property popup.
The batch suite resolves a material colour binding against the Standard shader.

The simulation test selects a disposable root with dynamics components and an inactive
second root. It starts the SDK simulation, allows editor updates, then checks that the
original active states and an unrelated object named Physbone Tester survive teardown.

## Scene gesture checks

Copy HandleGestureProbe.cs into the Controller Editor assembly. Run
DreadScripts.ControllerEditor.HandleGestureProbe.Run with a graphics device and
without -quit, or set DREAD_TEST_DRAG=1 when invoking RunWindows to run it after
the inspector checks. The fixture creates its own Scene view and sends MouseMove,
MouseDown, MouseDrag and MouseUp events to all 15 property bindings. It checks each value
and Undo/Redo. Pull is also tested at non-uniform and mirrored scales. It never sends desktop input.

Copy `ShapeGestureProbe.cs` into the same assembly in a disposable project. Start
Unity with graphics enabled and `-executeMethod DreadScripts.ControllerEditor.ShapeGestureProbe.Run`
without `-quit`. The probe drives height and rotation on capsules and radius and
position on spheres. It checks paired colliders, Shift-edited contacts, Alt during
drags, scaled global pivots and rotated local pivots, including Undo and Redo.
Cases 30 through 53 exercise all four handles with mirrored non-uniform scale
or a rotated peer transform on each of the three component types. Cases 54
through 56 Shift-drag the radius of two capsules with different starting
radii and verify both heights after drag, Undo and Redo. Both logs must
include all 57 cases.
For a comparison, put the same probe in Assets/Editor in the original project.
Use the same Unity version, monitor and display scale for both runs. Pass the
logs to the verifier with `--shapes` and `--original-shapes`.

Copy `NativeMenuObserver.cs`, `DriverFieldProbe.cs` and `TrackingInspectorProbe.cs` into `Assets/Editor`
in both disposable projects. Run each with graphics and without `-quit`, using
`-executeMethod DriverFieldProbe.Run` and
`-executeMethod DreadScripts.ControllerEditor.TrackingInspectorProbe.Run`.
The probes send clicks and keystrokes to both editors. Pass the paired logs to
`--driver-fields ORIGINAL RESTORED` and `--tracking-fields ORIGINAL RESTORED`.
The driver test intercepts Unity's menu before display and dispatches the requested
item through its selection callback. The verifier compares six anchor rectangles,
checks choices and verifies saved values. Final native menu placement still needs visual inspection.
The restored tracking test also undoes creation on a state without a behaviour.
On Windows, run `DriverFieldProbe.RunNative` in both projects at the same display
scale. Use `--native-menus ORIGINAL RESTORED` to check the native popup bounds.
Stage one copy of the observer per project. When testing blend trees, keep the
observer in the Controller Editor assembly so both probes can access it.

Copy `DriverDockProbe.cs` into the restored Controller Editor assembly. Use a
disposable project with Inspector beside Scene in the main Unity editor layout.
Run `-executeMethod DreadScripts.ControllerEditor.DriverDockProbe.Run` with graphics
and without `-quit`. Pass the log to `--driver-dock`. The probe changes the real
Inspector split, edits the selected drivers at two widths and restores the split.

Copy `DriverCopyProbe.cs` into the restored Controller Editor assembly. Run
`-executeMethod DreadScripts.ControllerEditor.DriverCopyProbe.Run` with graphics and
without `-quit`. Pass the log to `--driver-copy`. The probe checks which fields
appear in a 290-pixel utility window and edits a conversion range across two states.

Copy `DriverMatchProbe.cs` into `Assets/Editor` in both disposable projects. Run
`-batchmode -nographics -quit -executeMethod DriverMatchProbe.Run` in each.
The seven row counts cover matching and mismatched Set values, Boolean chance,
numeric ranges, trigger values, reversed duplicates and unequal duplicate counts.
The original test uses the exported build's private method signatures.
Pass both logs to `verify_unity_run.py --driver-matches ORIGINAL RESTORED`.

Copy `DriverInspectorProbe.cs` into the restored Controller Editor assembly in a disposable project.
Run `-executeMethod DreadScripts.ControllerEditor.DriverInspectorProbe.Run` with graphics
and without `-quit`. Pass its log to `verify_unity_run.py --drivers`. The probe clicks
Local Only on a mixed selection, adds and removes a shared entry and undoes both edits.

Copy `ShapeInspectorProbe.cs` into the restored Controller Editor assembly and run
`-executeMethod DreadScripts.ControllerEditor.ShapeInspectorProbe.Run` with graphics
enabled and without `-quit`. The probe locates the bounds and root controls in the
collider inspector's draw instructions, clicks both and verifies Undo. Pass its log
with `--shape-inspector`.

The graph suite checks the nine original tag style dimensions and preserves unrelated
comma-separated tags. It covers mixed selection grouping, centering around a moved
group, native contents-only unpack and Undo, moves to and from Any State, and detection
of a saved external controller referencing a clip sub-asset.

### Play Mode writeback

Stage `Dynamics/DynamicsPlayProbe.cs` inside the ADOverhaul editor assembly of a disposable project.
Run Unity with `-batchmode -nographics -executeMethod DreadScripts.ADOverhaul.DynamicsPlayProbe.Run`
and omit `-quit`. The probe creates a temporary saved scene with two identically named children,
runs at least 30 seconds and 100 updates, then captures distinct pull values,
a curve and a vector. It verifies writeback, Undo, Redo and saved scene reload
before removing its fixture.

### Embedded motion fixture

In a disposable project, set `FBX_TEST` to an unused absolute path ending in
`Assets/DreadProbeAnimation/MovingCube.fbx`. Run Blender with
`--background --factory-startup --python-exit-code 1 --python tests/make_fbx_fixture.py`.
With the Controller Editor probe scripts staged, invoke
`DreadScripts.ControllerEditor.AvatarProjectProbe.TestFbx` in Unity batch mode.
This checks embedded motion discovery, Any State import and duplicate prevention.


## Candidate and reference checks

Extract the combined candidate into the staging directory before adding the probe scripts.
After Unity compiles, run these checks from the repository root. The first compares package
and bundle contents, manifests, checksums and every staged file. The second reads original
and restored assembly metadata with Unity's Mono.Cecil without initializing a vendor plugin.

```powershell
python tests/verify_candidate.py vpm/dist/0.3.0-rc.6 --stage "$project/Assets/DreadParityTest_72f8" --previous vpm/dist/0.3.0-rc.5/DreadScripts-0.3.0-rc.5.zip
& ./tests/compare_menus.ps1 -UnityEditor $unity -Project $project
```

Omit `--previous` for an initial install. For upgrades that retain every source path, extract over the older candidate without clearing the Unity Library. The timestamp check flags changed entries that retained their old modification time.

For the cleanup after 0.3.3, replace the three package directories together as VPM does. Overlay extraction leaves 177 retired files behind. Check the new inventory with `--stage` after replacing the directories.

The menu comparison covers attributed commands, priority, shortcut and validator registrations.
Runtime context menus and callback behavior need separate interaction tests.

Run `python tests/test_packaging.py` to check that unchanged packages rebuild identically
and that editing a script without changing its length or source modification time changes
the extracted timestamp. After the Unity probes, validate the raw results before removing
the disposable project.

```powershell
python tests/verify_unity_run.py --inventory "$project/Library/DreadParityTest_72f8.txt" --batch $batchLog --gui $guiLog --play $playLog --export $exportLog --fbx $fbxLog
```

Use the graphics run with `DREAD_TEST_DRAG=1` and a scene containing all four component
types. The verifier requires all 17 gesture results, all 13 templates, controller copy and
binding results, a successful Play Mode transfer, embedded FBX import and bundle reload.
It rejects failed windows even if the Unity process itself exits successfully.


The six required logs above cover the base suite. The verifier lists omitted
checks on partial runs. Add `--full` to require every comparison, including
startup motion, native Windows menu captures, the original shape gesture
log, and all display layouts. `--hierarchy-layouts` includes both basic drop
checks. `--native-rows` includes floating and docked row checks. Use isolated
logs from the intended run. A failure anywhere in a combined log invalidates
that evidence even if a later command succeeded.
