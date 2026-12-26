# Restoration coverage

The comparison uses the shipped Controller Editor and ADOverhaul 2022 UI strings,
reconstructed classes and Unity 2022.3 graph methods. A string establishes that a
control existed. It does not establish its exact layout, defaults or side effects.

| Workflow | Implementation and verification | Remaining comparison |
| --- | --- | --- |
| Menu registrations | The assembly check compares all original Controller Editor and ADOverhaul 2022 menu attributes, including validators, priorities and shortcut strings. | Dynamic menus are outside the attribute check. |
| Blend trees | Root insertion, leaf replacement, cycle rejection, child metadata and saved-copy round trips have regression checks, including Undo and Redo. | Native graph popup placement and drag targeting. |
| State and transition defaults | Creation hooks and regression checks cover enabled and disabled defaults, transition conditions and nested states. | Other Unity versions |
| Graph actions | Graph actions and Shift-right-click provide transition selection, alignment, packing, behaviour clipboard, Any State actions and nine style tags. Tests cover linked states, grouping and independent behaviour copies. | Dimensions checked against all nine exported styles. Pixel rendering and shortcut conflicts still require comparison. |
| Nesting | Unpacking tests cover nested machines, incoming links, Any State, unconditional exits, duplicate names and Undo/Redo. | Contents-only mode matches the native move operation for complex groups. It does not preserve group-level behaviour or routing. |
| Animation | Animation Properties supports per-row retargeting, path and property edits, shader names and drag previews. Tests exercise binding moves on clip copies. | Native menu and Shift-drop open an anchored popup. Shader labels use the renderer material. Exact placement remains unverified. |
| Layers and audit | Layer browser, templates, controller copies, Write Defaults Undo/Redo, sub-asset visibility and guarded deletion. | Native toolbar grouping and compact mode need visual comparison. Removal checks saved dependencies. Runtime references and unsaved edits remain outside the scan. |
| Layer and parameter menus | Saved-copy tests cover hierarchy filtering, blend tree masks, synced layer insertion, parameter defaults, split transitions with Undo/Redo, nested and entry transitions and isolated curve renaming. | Numeric-to-boolean and trigger conversions can lose distinctions. Cross-controller references and expression assets need manual review. |
| Graph tools | Filtered transition edits and duplicate-safe folder imports with Any State triggers have regression tests, including a Blender-generated animated FBX. | Interactive folder selection still needs manual comparison. |
| SDK behaviours | Shared driver entries match unique names within the corresponding driver. Tracking controls support per-part and all-body actions. | Repeated-name matching, reordered entries and subset counts have regression tests. Field-by-field interaction still needs comparison. |
| Dynamics | Scene tool and property overlays, endpoint, radius, scalar, curve, collider, ignore-list and contact tools. Tests cover scalar modifiers, membership, component copying, simulation start/stop, writeback after clone destruction and all 15 property drags with Undo/Redo, plus non-uniform and mirrored pull drags. Collider moves and contact conversion check shape, references and Undo. | Other handle gestures and simulation accuracy still need comparison. |
| Avatar tools | Tests exercise a cyclic menu, Play Audio, receiver, PhysBone prefix, derived names, layer repair, merge offsets, expression sync, collision checks and state-machine layout. Aevryn provided 15 matching visemes and 88 machines for preview. | Other viseme naming conventions and avatars with custom overrides. |
| Dynamics table | Tests sample a clip on a clone, verify source isolation, capture a ghost and transfer two settings through actual Play Mode exit with Undo. | Long-running playback and arbitrary third-party runtime changes. |
| Avatar export | The export probe invokes the installed SDK’s local builder and checks the reopened bundle for skinned meshes, animators and playable controllers. | In-client playback and SDK upload validation |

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
| Layer views and creation | The original Controller Editor's `ReadMapper`, `AddNewLayerPrefix` and category navigation at lines 16842–16910 distinguish system category tags from ordinary tags and create layers inside the open category. RC8 restores those semantics with a path picker. Tree gestures and exact layout remain unverified. |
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
