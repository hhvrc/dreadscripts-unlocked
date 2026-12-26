---
kind: fixed
---
Restore Animator layer controls and prevent duplicate indices

## Release Note
The Animator shows one layer index beneath the drag handle. The layer view selector, compact toggle and category sort control leave space for Unity’s add button and a separate template dropdown. When the original Controller Editor draws the layer list, the restoration defers to its controls.

Compact mode keeps Unity’s native drag and rename controls. Nested category buttons group layers by name or tag. F2, type-to-select and layer clipboard commands use the controller index even when categories are sorted.

The mask picker offers Use Once and Always Use for the target Animator. Deleted controllers no longer cause repeated Layers panel errors.

Restore native state menu ordering, the seven visible style choices and opaque black note backgrounds. Existing Tiny and Dot tags still render.

Layer templates open Parameter Rename before importing. Unique Parameters avoids existing names. Hold Ctrl or Shift when opening the menu to reuse names. Write Defaults can preserve the template settings or force them on or off for the imported states. Renames update template placeholders, transition conditions and animated parameters without changing the source clips.

Templates keep unchanged shared motions linked. Modified standalone clips and blend trees get unique files under Animation Clips in the generated assets folder. Embedded clips remain inside the controller. Failed imports roll back the generated copies.

Layer copies keep shared nested blend trees without duplicating child assets. Removing a condition now uses its position on each selected transition, supports Undo and Redo, and refreshes the remaining rows.

Deleting an earlier layer now keeps synced followers attached to the correct source. Copying synced layers preserves nested motion and behaviour overrides through Undo and Redo. Paste follows the source after other layers move.

Transition drags stay with their Animator window and cancel when switching controllers or layers. Auto-Switch Clip works with Animation window root and controller overrides.

Auto-Frame follows the clicked layer in its own Animator window. Duplicating a layer uses that window’s controller, and inserting or removing earlier layers preserves the open state machine. The category picker suggests an unused name.
