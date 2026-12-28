---
kind: fixed
---
Protect layer tags, conditions and parameters during controller edits

## Release Note
Protect layer tags, conditions and parameters during controller edits
Merge, Redirect and Replicate no longer remove layer tags. Current layer actions use the layer you just selected. Converting Bool to Trigger keeps negated conditions, and partial parameter renames no longer drop parameters. Undo during a state rename no longer leaves the rename open.
