---
kind: fixed
---
Include checkbox and external inspector edits in PhysBone preview Apply

## Release Note
Preview change detection
Apply Changes and Apply All Changes detect component checkbox edits and Undo-backed preview edits made through other inspectors. Changes made only on the original component no longer trigger a preview checkbox prompt. When a preview-only reference cannot be saved, retrying Apply now saves reversions to previously applied values and keeps unrelated source references intact. Preview skips project assets and cannot start during the transition to Play Mode. Applying a cleared reference now removes the stored ID of a deleted object. A different missing reference keeps the affected field pending. Deleting an enabled PhysBone or collider during preview now tells the simulation manager to remove it.
