---
kind: fixed
---
Restore Animator graph commands and protect existing animation curves

Undoing a drop below Add Property keeps the previous Animation window property edit intact.

Undoing a motion drop in the Animator preserves the preceding state edit. A cosmetic-only tag keeps node editing controls hidden even when a later tag changes the displayed size.

Double-clicking Exit no longer starts dragging the previous Animator selection. Single-click dragging and Ctrl+Shift visual links still work.

Make Multiple Transitions now follows Make Transition in the node menu. Shared transition selection appears before outgoing and incoming commands on Entry, Any State and Exit.

Add driver parameters across selected states, including states missing a driver. Edit targets, operations and typed values inline. Local Only and tracking edits cover every matching behaviour on the selected states. Entries with different orders keep their individual values when copied.

Resizing the driver panel now keeps Unity layout and repaint in sync when switching between stacked and inline controls. Driver popups use the original target, operation and value bounds.

Copy rows now distinguish different sources and active conversion ranges. The editor warns about unsupported trigger conversions and exposes Prevent Repeats for integer Random operations.

## Release Note
Set Type can find components even when an animation target is missing. Set Property Name includes shader properties from secondary material slots.

Animation window rows support direct target drops, Shift-preview and searchable Set Property Name and Set Type commands. Multi-row changes share one Undo and reject conflicting destinations.

Blend Tree drops now target the correct repeated clip after empty slots. Appending clips uses Unity's Add Motion defaults for thresholds and Direct blend parameters. Right-clicking a tree opens the menu with Add Root Tree.

Ctrl+Shift+double-click a node, then click another node to draw a temporary connection without adding a controller transition. Escape cancels the gesture.

Rename states with F2, edit node coordinates and drop motions or scene objects on states. Toggle states and transitions independently, redirect or replicate transitions to a selection, and convert Any State transitions in both directions. New empty states snap to the graph grid and keep unique names. Pasting selects the new states. The Animator footer highlights the controller. Dropping objects below Add Property adds missing active-state curves without overwriting existing keys.

With multiple Animator windows open, transition menus, state selection and motion drops now use the controller under the pointer.
