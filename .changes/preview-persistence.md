---
kind: fixed
---
Keep applied PhysBone edits when leaving scene testing

## Release Note
Scene handles and table edits now register changes for both Apply commands. Applying records prefab instance overrides and marks the original scene dirty immediately, even when you stop testing in the same frame.
