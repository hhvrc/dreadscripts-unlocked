# DreadScripts Unlocked

Three Unity Editor tools for VRChat avatar work: **Controller Editor**, **Avatar Dynamics
Overhaul** and **HierarchyPlus**.

The first two were discontinued. They were paid tools that validated a licence against a server on every project load. That server
was shut down permanently, which left everyone who had bought them holding software that refuses to
run. This is those tools rebuilt from the shipped assemblies, with the licence check gone.

HierarchyPlus was free, never had a licence check, and its author released the source under
GPL-3.0. It is ported here so all three come from one listing.

The originals are the work of their author, who has asked not to be named here. This is a
community restoration and is not affiliated with or endorsed by them.

## Install

In the VRChat Creator Companion: **Settings → Packages → Add Repository**, and paste

```
https://hhvrc.github.io/dreadscripts-unlocked/index.json
```

Then, in Manage Project for any Avatars project on Unity 2022.3, add whichever you want:

| Package | |
|---|---|
| **DreadScripts - Controller Editor** | Controller Editor |
| **DreadScripts - Avatar Dynamics Overhaul** | Avatar Dynamics Overhaul |
| **DreadScripts - HierarchyPlus** | HierarchyPlus |

Each needs `com.vrchat.avatars` 3.x and a small shared package, and VCC resolves both for you.
Installing HierarchyPlus from VCC removes the original and VRLabs packages it replaces. Remove copies
under `Assets` yourself, or every row is drawn twice.

Up to 0.1.0 the first two tools were one package, **DreadScripts - Unlocked**. If a project has it, add
the tools you use from the list above: VCC removes the old package as it installs them.

## What they do

**Controller Editor** replaces most of the friction in working with animator controllers. A layer
list with category and compact views, tagging and alphabetical sorting; multi-editing of transition
conditions and parameter drivers across a selection; copy and paste of layers, states, transitions
and conditions between controllers; a quick-toggle builder; state styling; drag-and-drop of motions
into blend trees; and a set of animation-window improvements including shader property names for
renderers.

**Avatar Dynamics Overhaul** rebuilds the PhysBone and collider inspectors. Scene-view editing of
radius, endpoints and limits with real handles instead of number fields, curve editing in the scene,
multi-object apply across a selection, collider and ignore-transform picking by clicking in the
scene, and a test mode that runs the dynamics without entering play mode.

**HierarchyPlus** draws component icons on the right of each Hierarchy row. Click an icon to toggle
that component or GameObject, or drag across several. It also adds tag and layer labels, row colors
and guide lines. Settings are under **DreadTools → HierarchyPlus**. It has everything in VRLabs' 1.3
and keeps your settings from it.

The first two shipped as separate products and shared much of their code. Here each is its own package again,
and the code they shared is a separate package that HierarchyPlus uses too.

## What is different from the originals

**No licence check.** The activation, verification and transfer flow is gone, along with
the hardware fingerprinting that read disk and board serials. Opening either settings window can
request the shared `DreadBanner.png` image from `raw.githubusercontent.com` when it is missing
from the editor session cache.

Also removed, because each existed only to talk to a server that is gone: the update check, the bug
reporter, and the supporter window.
[`reverse-engineering/vendor-backend/EXCLUDED.md`](reverse-engineering/vendor-backend/EXCLUDED.md)
is the complete list, with the reason for each.

The restoration also fixes defects found during testing. The Animator hooks target
Unity 2022.3 editor internals and may need updates for other versions.

## Editor workflows

Open **DreadTools → Controller Editor → Window** with **Ctrl+T**. Select an Animator
controller and use the state and transition sections to edit the current selection.
Creation defaults apply to new items made in the Animator. Review existing items
separately in Controller Audit.

- **Layers** provides category and compact views, filtering and layer templates.
  Choose **Blank Layer** in the template menu to use the configured weight and mask.
  Right-click a layer or use its menu to copy, paste, duplicate, tag or build a mask.
  Generic masks include every animated path. **From Animator** filters paths against
  the selected hierarchy. Choose **Target Animator**, then **Use Once** or **Always Use**.
  The base layer also offers cumulative masks.
  Insert and delete commands remap Animator Layer Control indices for unambiguous
  playable assignments in loaded avatars. Check shared controllers and unloaded avatars separately.
  The Lipsync template uses the avatar's viseme mapping to generate animation clips.
  The action bar copies layers, adds and removes tags, and rewrites or removes
  parameter references. Review the scope before applying. Removing conditions
  can make a transition unconditional.
- **Parameters** edits defaults and order. Click a parameter to load it into the action bar.
  Click the type button or right-click a parameter row in the Animator to convert it.
  The small **i** and **f** inside numeric fields indicate integer and float values.
  Renaming a parameter in the Animator updates matching VRChat driver targets and copy sources.
  Converting to a trigger or boolean can lose numeric distinctions. Check dependent
  drivers, blend trees and expression assets. **Animate** adds a missing float curve
  to the editable clip open in the Animation window. Renaming through the action bar
  creates a local copy of affected clips and preserves the original assets.
  Choose **Remove…** to prepare removal, then review and confirm with **Apply**.
- **Graph actions** copies states, pins sources, connects states and redirects transitions.
  **Find transitions** searches layers, transition names, endpoints and conditions.
  Only checked visible rows receive the enabled changes. **Import clips** scans a
  project folder recursively, skips clips already in the current state machine and
  optionally creates Any State triggers on a root machine.
  Right-click a blend tree to choose **Add Root Tree**. Drop a motion on an existing
  clip to replace just that slot with the first motion. Drop several onto a tree
  to append them in order with speed 1, threshold 0 and the tree's blend parameter.
  Select states and press **Ctrl+Shift+G**, Shift-right-click a state or choose **State actions** to align or group
  states, select related transitions, apply styles and copy behaviours. The Styles menu lists seven styles.
  Choose the active style again to clear it. Tiny and Dot still render on existing
  states. The last recognized style tag wins and editing preserves unrelated tags.
  Changing a tag can affect runtime tag checks. Packing changes state paths. Check scripts that rely on full paths. Unpacking is
  available for nested groups with a default entry and at most one unconditional
  exit route. Name conflicts get numbered suffixes. Disabled entries explain which
  routing rules or behaviours prevent a safe unpack. **Group actions** also packs mixed
  selections and unpacks several groups around their current positions. **Unpack contents
  only** removes the group and can discard its routing and behaviours. Review the warning
  before confirming. Undo restores the original group.
- Right-click a state transition to reverse it, redirect it, replicate it or move it
  between a state and Any State. Ctrl-double-click empty space to create a state using
  creation defaults. Alternate Double Click switches which gesture needs Ctrl.
- **VRC Parameter Drivers** matches entries by target, operation and relevant value,
  range or chance. Repeated entries match once each, even in a different order.
  Edit the target, operation and value inline. Narrow docks use foldouts instead.
  **Copy** matches the source and destination, plus both ranges when **Convert Range**
  is enabled. Choosing a Boolean or trigger target for **Add** changes the operation
  to **Set**. For integer **Random**, use **Prevent Repeats** to avoid consecutive duplicates.
  **Add Parameter** creates missing drivers and appends to the first driver on each state.
  It copies the last entry shared by all drivers, including additional drivers on the same state.
  With no shared entry, it uses the first controller parameter. **Local Only** switches
  a mixed selection on, then switches all selected drivers off on the next click.
  Choose **Include unmatched and repeated entries** to edit mixed values by name and occurrence.
  In that view each row shows how many drivers it affects.
  **Add Tracking to Selected States** fills in missing tracking controls. Click a body
  part or **All** to enable tracking, right-click for animation and repeat to clear.
  Changes affect every tracking control on the selected states.

In the Animator layer toolbar, choose **Category By Name** or **Category By Tag**.
Click a category to open it, then click its selected button again to go up one level.
The small number is the layer's zero-based controller index, even in a sorted view.
Press **F2** to rename the selected layer. Use **Default View** to drag layers into
a new order, including in compact mode. Category views preserve controller order.

In the Animator graph, **Ctrl+double-click** a state or sub-state machine to start
connecting transitions. Click successive destinations and press **Escape** to stop.
Entry and Any State use a plain double-click. **Alternate Double Click** swaps the
Ctrl and normal gestures for states and sub-state machines.

To draw a temporary connection, **Ctrl+Shift+double-click** a node and click
its destination. **Escape** cancels the pending connection. This arrow disappears
when Unity rebuilds the graph and does not add a transition to the controller.

Select one or more states and press **F2** to rename them. **Enter** commits and **Escape**
cancels. Drop a motion on a selected state to assign it to the selected states, or drop
scene objects to open Quick Toggle. When node decorations are enabled, edit the coordinates
at the lower left or click **+** at the upper left to choose a new clip path.

Quick Toggle starts at **Off** or **On** when all selected state names contain that word.
Use the target arrow to choose a component, or scroll over the target to cycle through
components. Advanced mode adds a searchable property list and numeric values.
New clips go under `Animation Clips/<controller>` in the configured save folder.
The default state’s motion starts in **Replace** mode to protect the shared clip.

**Ctrl+A** toggles states and **Ctrl+Shift+A** toggles transitions.
Right-click a state, sub-state machine, Entry or Any State for **Make Multiple Transitions**.
Right-click an edge for
**Redirect Transitions** or **Replicate Transitions**. Select the targets and press
**Enter** to apply or **Escape** to cancel. Hold **Shift** while opening the edge menu
to invert **(Replacing)** for that operation. **Ctrl** inverts the threshold adjustment
setting for **Reverse Transitions**.

**DreadTools → Controller Editor → Animation Properties** moves numeric and object-reference
curves to a different path or property. Assign an avatar root to retarget by object and look
up shader property descriptions. Drop an object on a row to preview a new path and select
**Apply** to commit it. In Unity's Animation window, drop GameObjects from the animated
hierarchy on **[Drag & Drop GameObjects]** below **Add Property**. This adds active-state
keys at frames 0 and 1 and leaves existing active-state curves untouched. Drop an object
onto a single curve to retarget it. Shift-drag or choose **Edit Property** to preview first.
Moving onto an existing curve merges the keys. The moved curve wins at shared times.
Use **Property Merge Log** to control console warnings. Undo restores both curves.
Right-click selected curves to search **Set Property Name** or **Set Type**. A batch edit
with overlapping sources and destinations or repeated targets leaves the selection unchanged.
If a target is missing, **Set Type** still lets you search component types. Unity
discovers properties on a temporary object without changing the avatar or curve path.
For a renderer with multiple materials, **Set Property Name** includes properties
from each shader.
Material curves show shader descriptions when a target renderer is available.
**Choose property** lists compatible numeric or object-reference bindings on that target.

In the Animation window, **[Override Controller]** selects a controller without adding an
Animator to the avatar. Playback, preview and recording stay disabled in that window
during the override. Other Animation windows keep their own selection and controls.
Editing a Timeline clip in the same window releases the override.
**[Override Root]** sets the hierarchy for property lookup and path edits. Clear the fields
or turn off **Overriding** in Controller Editor to return to the current selection.

The Controller Editor window menu provides **Expand Tabs**, **Collapse Tabs**, **Legacy Dropdown**
and **Settings**. Use **Write Defaults by state** in Controller Audit to filter and edit individual states.

Open **DreadTools → Controller Editor → Controller Audit** and choose a controller to check
Write Defaults, states without motions and Any State transitions across nested state machines.
The **Controller sub-assets** panel finds states, transitions, behaviours and blend trees
by name and opens them in the Inspector. Refresh after editing the graph. Removal checks
controller references and saved project dependencies. It cannot detect unsaved edits or
runtime lookups. Cancel the scan to keep the sub-asset. Changing Write Defaults across the controller requires
confirmation and supports Undo. Bulk actions skip states marked **(WD On)** or **(WD Off)**,
regardless of capitalization. **Cleanup unused Sub-Assets** checks the controller graph
and saved project references before listing proposed deletions for confirmation.

### Avatar tools

Open **DreadTools → Controller Editor → Avatar tools** and choose a scene descriptor.

- **Rename** updates exact matches in assigned playable controllers, parameter drivers,
  Play Audio, expressions, nested menus, contact receivers and PhysBone parameter prefixes.
  It edits shared assets. The preview lists controllers in scope and matching serialized
  references outside them. Matching PhysBone prefixes also update the five generated parameter names.
- **Merge** creates a new copy or appends to the current destination after confirmation.
  In-place changes affect every avatar sharing the controller. Choose the playable type and edit
  each source name to resolve collisions. Equal names and types share a parameter.
  Optional expression sync adds all missing non-trigger source parameters to the selected
  expression asset. It leaves the descriptor’s assigned controllers alone.
- **Layers** remembers targets before a native reorder. Use **Repair remembered indices**
  afterward, or choose the intended target manually. Keep the window open during the edit.
  For layers named `Control Clothes`, the tool can recover a unique target named `Clothes`.
  Review named repairs across loaded avatars before applying them. Conflicting shared
  targets are skipped. The batch edits shared controllers and supports Undo.
  To preserve shared sources, save your controllers and choose **Create repaired copies
  for enabled avatars**. Select a folder under Assets. Each affected avatar gets its
  own repaired controllers, including when two avatars need different target indices.
  Undo restores the assignments and leaves the copies in the selected folder.
- **Descriptor** places the viewpoint between humanoid eyes or assigns a complete set
  of 15 recognized viseme shapes on one mesh.

Open **DreadTools → Controller Editor → Batch paths and layout**. For animation paths,
choose a controller or a folder of controllers and set the path prefix to replace.
Clips shared by several controllers are scanned once. An empty source prefix includes
the root. Automatic repair needs a hierarchy and a unique transform name. Check the
preview before applying changes to shared clips. For layout, preview a controller or
folder, inspect the before and after diagrams, then apply one machine or the entire batch.
Overlap and line-crossing counts are estimates based on node positions. Routing is unchanged.

### Dynamics

Open **DreadTools → PhysBone table and motion** and choose a scene root. Filter by path,
click a column to sort, or check rows for a bulk edit. Yellow fields differ from the
baseline. Use the adjacent arrow to restore one value. **New baseline** resets the comparison.

Select a single scene root for simulation. Pick a clip, set a range and speed, then loop
or scrub. Save and recall one range per clip. **Capture ghost** draws the current skeleton
in the Scene view. Sampling runs on the clone. The table edits the root shown in its field.
In Play Mode, check the visible rows to keep and choose **Capture checked**. Exit Play Mode,
then apply or discard the capture. This transfers supported numeric values, booleans,
enums, vectors, curves and the filters behind **Other** permissions. Use the same saved scene, hierarchy order and component
order. The capture lasts for the editor session. Undo restores the previous values.

On a PhysBone, collider, contact sender or receiver, choose **ADOverhaul → Use as settings source**
from the component menu. On another component of the same type, choose **Copy values from source**.
This reads the current source values, including curves, strings and permission filters. Object references
and lists stay with the destination.

Use the collider component menu to move a collider to a new sibling or convert it
to a contact sender or receiver. Moving repairs loaded PhysBone references. Conversion
removes the old collider from those lists. Undo restores the component and references.
The inspector menu also provides **Switch Editor**.

Use **ADO Tool** in the Scene view to select a PhysBone tool. The picking icon controls
whether scene clicks can change selection while editing. Drag either panel title to move
it to another anchor. Drag the free edge to resize a panel and double-click that edge
to reset its width. The gear opens ADOverhaul settings.
In the PhysBone inspector, use the edit buttons to activate endpoint, property, curve or
membership handles. Press Enter or Escape to leave the active scene tool. For endpoints and scalars,
Shift applies the same value to the selection and Alt limits the change to the dragged bone.
With one PhysBone selected, hold Alt during a joint drag to edit its curve at that depth.
Drag curve keys horizontally to adjust time or vertically to adjust value. Alt reveals a
starting curve on an empty binding. Shift copies the edited curve to the selection.
Test mode simulates duplicates. **Apply Changes** copies edited settings from the
selected duplicates to their originals. **Apply All Changes** includes edits on
other duplicates too. Stop testing, then save the Unity scene to keep the changes
on disk. Stop discards any edits made since the last Apply. Apply maps edited roots, ignored transforms and colliders back to their original
objects, including same-named siblings. Preview-only references that cannot be mapped
leave the original field unchanged and the edit pending.

See [the feature comparison](tests/COVERAGE.md) and [Unity test instructions](tests/README.md)
for coverage and outstanding differences.

## Running the original builds instead

If you would rather run the assemblies you bought, [`drm_server/`](drm_server/) is a local server
that answers the dead validation endpoint. It needs a hosts-file entry and a self-signed
certificate; see [`drm_server/README.md`](drm_server/README.md).

You do not need it for the packages above.

## How this was made

Almost all of this was written by Claude, with me directing it, making the calls and pulling it back
when it went wrong. The tooling is the part worth explaining, because building that was most of the
work — the porting at the end was the easy bit.

**First the assemblies had to be made readable at all.** They were commercially obfuscated: no
usable names, strings encrypted at runtime, control flow flattened into state machines that decompile
into unreadable dispatch loops. Getting from that to something a person could reason about took
several rounds of building a thing, finding where it fell short on the real binaries, and rebuilding
it — string decryption driven from the transform constants recovered per method, control-flow
tracing for the dispatch loops the decompiler could not resolve, and a way to record what a member
*is* once you work it out.

That last piece shaped everything after it. Naming is applied to the **assembly metadata** before
decompilation rather than edited into the decompiled text, so one decision updates the declaration,
every call site and the filename together — and the decompiled source stays a regenerable artefact
instead of something hand-edited and therefore impossible to reproduce.

Names come from evidence, not shape. `ReflectVisitor` reflects nothing and visits nothing; it draws
the transition section, which you can only establish by reading what it touches and who calls it.
Roughly 1,800 members were named this way.

**More tooling followed as the gaps showed up**, and the pattern that kept proving right was to
derive facts rather than record them:

- Port status is computed by diffing the decompiled tree against the package, so it cannot drift the
  way a hand-kept checklist does.
- Every ported file carries a machine-checked header naming the decompiled members it is responsible
  for. A checker confirms each claimed member exists and that no two files claim the same one —
  which caught members ported twice under different names, something the C# compiler cannot see.
- Names decided while porting but recorded only in a file header get harvested back into the maps.
  That gap had swallowed about a third of the naming work before anyone noticed.

**Only then did the actual porting happen**, and by that point I could have Claude run it as
multi-agent workflows — dispatching a batch of sub-agents per wave, each with a disjoint set of
files, the decompiled source as ground truth, and an instruction to report rather than guess, then
checking the results itself before anything landed. Disjoint sets are what makes that safe: two
agents never edit the same file, and shared state stays single-owner. When one needed something
outside its set it said so instead of reaching for it — which is how a `private` member that three
files needed got widened once, deliberately, instead of three times by accident.

Everything was then audited file by file against the source it claims to come from. That pass is
where the interesting failures were: headers asserting things the source contradicts, notes naming
blockers that had been resolved long before, deviations that existed but were written down nowhere.

The result is that every line here is traceable — what it came from, what changed, and why. Where the
port deviates from the original, a decompiler artefact corrected or a shipped bug reproduced, the
file says so at the top.

[`reverse-engineering/`](reverse-engineering/README.md) has all of it: the pipeline, the maps, the
notes, the open questions, and the binaries themselves, so none of the above has to be taken on
trust.

## Restoration status

All three editor packages are implemented for Unity 2022.3. The port includes
intentional fixes and additions, so the presence of a source file does
not establish identical behavior. [Restoration coverage](tests/COVERAGE.md)
records which interactions were compared with the original DLLs, which
were checked against exported code, and which still need live testing.

The current candidate needs fresh checks of Animator menus and graph
interactions, Animation window drops and picker placement, PhysBone preview
persistence and avatar integration. Earlier Unity runs used older candidates.
[Testing instructions](tests/README.md) describe the probes and how to
distinguish partial checks from a full evidence run.

## Layout

```
unity/                    the restored packages, one folder each under Assets/
vpm/                      the VPM listing VCC installs from
drm_server/               local stand-in for the shut-down validation endpoint
reverse-engineering/      how all of the above was produced
```

## Legal and ethical context

Controller Editor and Avatar Dynamics Overhaul were sold, then discontinued, and the server they validated against was shut down
permanently — which left every copy unable to run, including paid ones. This restores them. The
products are no longer sold and the licensing is no longer enforced by anyone, because there is
nothing left running to enforce it.

Those restored packages are derived work and this repository claims no licence over them; see the
`NOTICE` in each package and the table below.

## Licences

Not one licence, because not all of this is the same kind of thing. Each directory below carries the
licence that applies to it.

| Path | Licence | |
|---|---|---|
| `unity/Assets/com.dreadscripts.unlocked.hierarchyplus/` | **GPL-3.0** | Derived from source its author released under GPL-3.0 |
| other `unity/Assets/com.dreadscripts.unlocked*/` | **not ours to license** | The restored packages, derived from the original author's work |
| `drm_server/` | MIT | |
| `vpm/` | MIT | |
| `reverse-engineering/tooling/` | **GPL-3.0** | The pipeline |
| `reverse-engineering/tools/` | **GPL-3.0** | `IlRename`, `SourceAnalysis`, the checkers |
| `reverse-engineering/binaries/` | **not ours to license** | The vendor's compiled products, included so the analysis can be checked |
| `reverse-engineering/export/` | **not ours to license** | Decompiler output — a build artefact regenerated from the binaries |
| `reverse-engineering/packages/`, and HierarchyPlus in the two above | **GPL-3.0** | Published by the original author |
| everything else | MIT | Notes, maps, documentation |

The pipeline is GPL-3.0 and is wholly this project's work, so it is ours to license that way.

The restored packages other than HierarchyPlus are not. They reconstruct the original author's code deliberately faithfully —
reproducing its bugs on purpose, because that is what a restoration is — so the expression in it
stays theirs. Claiming MIT over it would be granting something we do not hold. The same is true of
`binaries/`, which is the author's own build, and `export/`, which is that build mechanically
transformed. All three carry a `NOTICE` saying so plainly rather than a licence implying otherwise.

What this project *did* contribute to the package — the naming, the structure, the provenance
headers, the corrections — is recorded per file, so it is visible without being overstated.
