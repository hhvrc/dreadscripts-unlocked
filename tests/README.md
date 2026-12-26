# Unity regression tests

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
3. Let Unity import the project. Close it before running each command.

```powershell
& $unity -batchmode -nographics -quit -projectPath $project -logFile $batchLog -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.Run
& $unity -projectPath $project -logFile $guiLog -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.RunWindows
```

The graphics run also tests PhysBone preview persistence on a temporary prefab instance.
It edits two bones, applies one, edits again, applies all, then stops with one
unapplied drag. It checks scene dirtiness and both values after saving and reopening.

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
changes. Place the three package directories under `Assets/DreadParityTest_72f8/` instead
of directly under `Assets`. Copy both test scripts into the Controller Editor assembly.
Use a scene with a configured VRChat viseme mesh. Supply project-relative paths.

```powershell
$env:DREAD_TEST_SCENE = "Assets/Avatars/Example.unity"
$env:DREAD_TEST_CONTROLLERS = "Assets/Avatars/Example"
& $unity -batchmode -nographics -quit -projectPath $project -logFile $batchLog -executeMethod DreadScripts.ControllerEditor.AvatarProjectProbe.Run
```

The report in `Library/DreadParityTest_72f8.txt` gives inventory counts, per-template
results, copied controller checks and clip round trips. The scan covers standalone
`.controller` and `.anim` assets under Assets, excluding the staged tools. The deeper
copy test covers controllers under the specified folder. It checks layer counts, state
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

RunWindows accepts DREAD_TEST_SCENE to open a saved scene explicitly. It exercises a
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

The graph suite checks the nine original tag style dimensions and preserves unrelated
comma-separated tags. It covers mixed selection grouping, centering around a moved
group, native contents-only unpack and Undo, moves to and from Any State, and detection
of a saved external controller referencing a clip sub-asset.

### Play Mode writeback

Stage `Dynamics/DynamicsPlayProbe.cs` inside the ADOverhaul editor assembly of a disposable project.
Run Unity with `-batchmode -nographics -executeMethod DreadScripts.ADOverhaul.DynamicsPlayProbe.Run`
and omit `-quit`. The probe creates a temporary saved scene with two identically named children,
enters Play Mode, captures separate pull values, returns to Edit Mode, verifies both values and
Undo, and removes its fixture on success.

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

Omit `--previous` for an initial install. For an upgrade, extract over the older candidate without clearing Unity’s Library. The timestamp check flags changed entries that retained their old modification time.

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
