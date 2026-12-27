---
kind: fixed
---
Restore live Animation window override selection and drop feedback

## Release Note
Animation window interactions
The controller and root pickers update the preview while you browse. Switching controllers reuses the preview Animator. GameObject drops flag existing active curves and objects outside the animation root without overwriting existing keys. Row drops apply on the next editor update even when the Animation tab is in the background. Property and type pickers and Shift previews stay on the originating display. Writable controller-embedded clips support parameter animation, row edits and GameObject drops. Type search matches visible names and accepts qualified names. Pickers that grow after measuring their rows stay inside the source display. Dropping a mixed selection on a binding uses its first GameObject. Dropping below Add Property adds active curves for all eligible GameObjects in one Undo step. The Animation window only offers binding edits and row drops on the matching property. Selecting a group or master row no longer includes unrelated curves. Set Property Name and Set Type now open relative to the clicked Animation row, including when multiple properties are selected.
