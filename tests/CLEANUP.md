# v0.3.3 code review follow-up

Base 306bc36. Checked boxes track source work. Runtime checks are separate.

- [x] Transition destination grouping, submachines, Exit and nested Any State ownership
- [x] Synced-layer parameter and behaviour traversal
- [x] Animator ownership and selection
- [x] Contact tag drag state and capsule height bounds
- [x] Preference code, unused reflection and private API dependencies
- [x] Shape conversion, texture caching and cursor state
- [x] Clip editing, binding queries and equal-time key policy
- [x] Independent hook installation, layer geometry and picker constants
- [x] Preview pending flags, collider restart and activation
- [x] Offline assembly compilation, package validation and regression tests
- [ ] Deferred Unity checks for multi-window focus, gesture continuity, Undo, save and reload

## Additional review findings

- [x] Share driver and Play Audio rename logic across both entry points
- [x] Strict parameter insertion, tree ownership and legacy merge code
- [x] Condition paste targets and header counts
- [x] Legacy editor overrides and menu item lookup
- [x] Contact capabilities, rotation fields and shared drag controls
- [x] Scene viewport, anchor commit and collider restart paths
- [x] Cosmetic toggles, preference envelope and unused fields
- [x] Layer categories, inspector state and parameter budgets

## Offline verification

- [x] Checked removed script GUIDs and named references before pruning. Removed 42 unused private Controller Editor fields and two ADOverhaul fields. Kept the live layer scroll, state rename overlay and lazy reflection handles.
- [x] Added route grouping coverage in ControllerDefaultsSmoke and synced override rename, Undo, Redo and reimport checks in SyncedLayerProbe. Updated the pending-change assertion to use the derived property.
- [x] Standalone .NET checks exercised route grouping, equal-time keys, preference delimiters and capsule arithmetic with stand-ins for Unity objects.
- [x] Replaced all three v0.3.3 package directories in a disposable staging folder. Overlay extraction leaves 177 obsolete paths. Use VPM or replace the folders together for manual upgrades.

## Deferred editor verification

- [ ] Merge routes to two submachines, a state and Exit. Split nested Any State and Entry routes. Verify selection, conditions, Undo, Redo and reimport.
- [ ] Exercise Add and Paste with graph, asset-only and focused selection. Verify the Shared and All rows refresh.
- [ ] Rename and remove parameters across synced override trees, clips, Play Audio and drivers. Verify the source controller remains unchanged during copies.
- [ ] Alternate two Animator windows, paste and nudge. Verify Make Multiple retains its sources while Entry and Any State track live selection.
- [ ] Exercise compact scrolling, category browsing, menu order, graph colors, edge selection, blend-tree gestures and picker placement across monitors.
- [ ] Reorder collision tags across repaints. Check all six shape conversions and mixed rotations, prefab overrides and reversal.
- [ ] Drag capsule caps through the center and back with normal, Shift and Alt gestures. Repeat on different radii and scales.
- [ ] Test both overlay anchors, invalid preview selection, destroyed clones, collider restart, Apply One and Apply All through scene and prefab saves.
- [ ] Round-trip existing preferences, clear settings, and reload icons across a domain reload. Check cursor state and graph hooks.

## Whole-package duplication and forwarding review

- [x] Reviewed Common, Controller Editor and ADOverhaul for repeated behavior, unused implementations and forwarding methods. The shipped source went from 303 C# files at 306bc36 to 230.
- [x] Removed both utility reflection partials. Shared type lookup lives in Common. Animator graph bindings stay with the feature that uses them.
- [x] Consolidated button, toggle, dropdown, drag and Undo handling. Removed unused texture loaders and scene handle code.
- [x] Replaced pass-through accessors for layer categories, Quick Toggle settings, cosmetics, clip switching and serialized changes with direct calls. Removed the scene dirtying accessor, because its callers only change assets.
- [x] Kept deferred patch installation for animation overrides and removed unused patch overloads.
- [x] Protected pending preview edits on restart, warned about temporary preview contact changes and corrected Base layer parameter choices.
- [x] Checked two disposable Unity 2022.3.22f1 batch runs. ControllerDefaultsSmoke and SyncedLayerProbe passed in both. In the second run Bee initially referenced seven retired Common sources, regenerated its build graph and rebuilt all three assemblies successfully.
- [x] Verified Entry and child route ownership, Undo and Redo, missing preview references, synced follower copy and reimport, and synced tree and driver rename without source mutation.
- [x] Ran 26 Python tests. Verified all 577 archive entries, three manifests and four checksums, then compiled the extracted packages without probes. Replacing the three 0.3.3 folders removes 177 retired paths and adds 30 new paths.

## Remaining focused checks

- [ ] Check preview restart with Apply All, Cancel, Discard and unresolved references. Confirm temporary contact edits are clearly marked.
- [ ] Check Base and non-default avatar layer selection with multiple parameter types in the live picker.
- [ ] Verify special node selection during graph refresh in multiple Animator windows.
- [ ] Exercise animated synced clip overrides and tagged follower deletion in both layer orders.
- [ ] Verify contact conversion rollback and parameter creation across multiple selected assets.

## Porting risk review against 306bc36

The baseline contains 303 shipped C# files. This cleanup consolidates or retires 88 paths and adds fifteen.
Use the original path with `git show 306bc36:<path>` to recover a previous implementation.
Keep the reference outside Assets until its callers, dependencies and behavior have been checked.
The third headless run includes the contact inspector, logging, palette and style consolidation.
The two earlier batch passes apply to the earlier revision only.

### What the percentages mean

- `python reverse-engineering/tooling/port_status.py -v` recognized 35 of 65 portable files (53.8%). ADOverhaul matched 7/11 and Controller Editor matched 28/54. Shared code, renamed implementations and deleted utilities affect this inventory.
- `python reverse-engineering/tools/port-coverage.py` matched 3,877 of 36,767 export code lines to port annotations (10.5%). It reported 325 stale claims. Line numbers move on re-export and consolidated implementations may lack claims.
- Neither measure establishes functional completeness. Track feature entry points, replacement implementations and tests separately. A missing name or zero local references alone is insufficient evidence for retirement.

### Original call paths reviewed

These checks use ADOverhaul2022 and ControllerEditor under reverse-engineering/export. Names and line numbers refer to the current snapshot. Checked items indicate a source trace, not runtime equivalence.

- [x] The exported TryEvaluateTangent and TryGetTangentAt have declarations only. Their surrounding-key and Catmull-Rom calculations have no caller outside those chains in the two source trees. Keep them recoverable for future curve features.
- [x] ControllerEditor.cs around 14937 calls TryFindMatchingBinding to reject duplicate active-object curves. HarmonyPatchManager.AddActiveCurves checks type, property and path via a set and ControllerDefaultsSmoke covers repeated drops. The separate clip overload has no direct caller in this snapshot.
- [x] ADOverhaul.cs around 6559 uses ReflectionRestoreScope during Apply. ADOverhaul.MultiObjectApply now resolves references in CopyReferences and TryResolveReference. The implementation permits valid remapped edits and preserves unresolved values. Recheck with real prefab saves.
- [x] BehaviourPropertyMultiEditor participates in the original driver list. ControllerEditor.StateSection uses MatchingDriverRows and DriverRows over serialized entries. ControllerDefaultsSmoke.CheckDriverEditing covers matching and ambiguity. Verify the complete interaction in the live driver inspector.
- [x] The original AddNodePost callback at ControllerEditor.cs around 15086 has an empty body. Its registration alone does not justify restoring the patch overload.
- [x] The original DeletePressed handles both SoftDelete and Delete. HarmonyPatchManager.Graph handles those commands for the category list and delegates native list handling to Unity.
- [x] Traced the expression menu picker through MenuClipboardState. No feature entry point was found in either tree.
- [x] Compared the collider snapshot, mixed selection toggle and driver option replacements. Runtime checks remain open.
- [x] Indexed all 88 removed baseline paths in [the feature audit](PORT-AUDIT.md), including the ten files merged into Common during this pass.
- [x] Matched shared parameter and collision tag lists to both exports in order. Exercised the settings envelope with nested JSON, repeated keys and an empty store using an offline EditorPrefs stand-in.
- [ ] Verify indirect consumers, graph selection timing, remaining feature differences and SDK compatibility listed in the audit.

### Unity 2022.3 source and offline verification

- [x] Removed the unused editor version check. Both manifests already require 2022.3.
- [x] Exercised layer removal ordering offline across 42,172 cases including protected leaders, reversed index order and cycles.
- [x] Compiled the packages and smoke probes against cached Unity 2022.3.22f1 references. Compiled the extracted packages separately without the probes.
- [x] Updated the [feature audit](PORT-AUDIT.md) with source fixes and outstanding editor checks.

### Shared logic and third headless pass

- [x] Moved animator parameter lookup and creation into Common. Kept the Controller Editor mismatch warning and the different rounding rules for editing and creation. Removed both discard-only overloads and PhysBoneEditor.TargetObject.
- [x] Consolidated collider and ignored-transform membership, selected-state queries, transition splitting, settings constructors and label width handling.
- [x] Ran ControllerDefaultsSmoke.Run and SyncedLayerProbe.Start in one disposable Unity 2022.3.22f1 batch session. Both passed with process exit 0. Bee initially referenced the retired CustomLogType.cs, regenerated its inputs and rebuilt all three assemblies in the same session.
- [x] Added a repeat-copy test for source order, existing names and preservation of different defaults. The smoke suite also exercised driver removal and Undo, scoped edits, nested blend trees and shape conversions.
- [x] After the batch pass, moved progress bar cleanup into finally and corrected layer-copy comments. Verified offline compilation, the staged archives and the 26 Python tests. The exception path has not been exercised in Unity.

### Follow-up duplication review

- [x] Shared the same-file reference scan across motion ownership checks and sub-asset removal. Kept the selected-state exclusion specific to motion operations. Removed the redundant outer Undo group for path repair.
- [x] Reused shape toggle drawing and avatar parameter reset logic. Removed the duplicate avatar popup return value. Preserved the separate preview writeback and reference failure paths.
- [x] Shared graph host and breadcrumb lookups, category selection and pending drag registration. Kept the parameterless category reset callback required by settings.
- [x] Shared setting callbacks, save deferral, panel inset math and texture cache conversions. Verified nested deferral, throwing callbacks and a single flush per scope offline using the shipped SettingsPersistence with EditorGUI and EditorPrefs stand-ins.
- [x] Consolidated condition edits, tracking click handling and partial driver selection. Tracking removal looks up each behaviour index once. Compiled the changes with the smoke probes.
- [ ] Verify mixed condition edits, tracking removal and Undo, then save and reload settings in each editor.
- [x] Verified ownership exclusion and single-step path repair Undo/Redo in Unity 2022.3.22f1.
- [ ] Verify category clicks, drag gestures, toolbar layer defaults and shape toggle appearance in an interactive session.

- [x] Combined condition list construction, clipboard buttons, matching selection and parameter popup fields. Driver append uses the existing rollback helper.
- [x] Replaced indirect calls for condition matching, parameter names, popup opening, state machine refresh, GUI state storage, split panes, distance callbacks and avatar selection. Transition labels read Unity properties directly. Retained enum text conversion and behavior-specific adapters.

### Cross-package review and headless validation

- [x] Checked the installed Unity 2022.3.22f1 ObjectSelector metadata. Both products now call Common.ObjectPicker directly with the original callback order.
- [x] Combined avatar popup indexing, playable layer enumeration and Action repair. Both tools use the same filtered array for labels and values. Controller Editor accepts default slots while ADOverhaul skips them.
- [x] Shared eight additional icons, enum flags, component lookup and left-side layout. The sole ADOverhaul slice caller uses no offset. The shared version measures absolute offsets in pixels from the current origin.
- [x] Clip import and parameter conversion share UndoGroup. Kept Unpack Contents separate because it changes selection after collapsing the Undo group.
- [x] Both batch runs passed the smoke and synced-layer suites. The first logged two native assertions during nested motion copying. Switched embed and extract to CloneSerialized. The follow-up passed without native assertions or script errors.
- [ ] Exercise live object selection, Escape, destroyed descriptor rows and the Action repair button with Undo in an interactive editor.

### Controller, inspector and asset simplification review

- [x] Reviewed eight Claude passes plus two follow-ups. Removed redundant controller array reads, parallel edge collection, untyped picker row arrays, positional shape-property arrays and inspector installation duplicates.
- [x] Consolidated inspector and scene tool transitions. Switching off Ignore Selection cleans the transform list before changing tools. Inactive toggle repaints leave it alone.
- [x] Ran the controller smoke, synced-layer and MovingCube FBX probes in one Unity 2022.3.22f1 headless session. The four editor switches restored the SDK and custom inspectors. The extracted FBX clip remained editable after reimport and the source retained its flags.
- [x] After that session, restored direct Ignore Copy entry cleanup and ran 96 offline mode cases against the production transition method with a cleanup counter. Recompiled all assemblies.
- [ ] Check shape foldouts, mixed shape selection, picker icons, graph edge selection order, and live preview writeback in an interactive session.
- [x] Corrected missing provenance, obsolete declarations and source mapping blocks. All 230 files pass check-headers.py with zero errors and warnings. Source attribution is tested separately from runtime parity.
- [ ] Reconcile stale export line references separately. An unaudited header does not establish behavior parity.

### Header and simplification review after e19f263

- [x] Six reviewers covered SDK bindings, dynamics, layer and parameter operations, conditions, UI and lifecycle. Confirmed the header-only C# changes did not modify executable lines.
- [x] Shared strict parameter creation and default conversion across merge and copy. Preserved focused condition reads and the different refresh rules for shared and all rows.
- [x] Used the same owner grouping for focused and multi-selection splits. Preserved target flags when pasting transition defaults.
- [x] Skipped idle shape snapshots and unchanged writeback. Restored alpha blending on the common scene panel.
- [x] One disposable Unity 2022.3.22f1 batch passed controller smoke, synced layers and FBX extraction. The new transition paste assertion passed. All 27 Python tests and 577 candidate entries passed verification.
- [ ] Exercise focused split and invert, shape handles and panel transparency in the interactive editor.
- [ ] Review the tracking editor allocated on selection changes, repeated DynamicsTable scans and the section-height cache. Check indirect consumers before retiring SDK wrappers or serialized state.
