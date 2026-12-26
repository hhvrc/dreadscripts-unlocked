---
kind: fixed
---
Refresh changed package files on upgrade and restore missing editor commands

## Release Note
Keep Unity’s compiled tools current during in-place upgrades
Changed package files now get reproducible, content-dependent timestamps. The editor restores root blend-tree insertion, leaf replacement, blank layers, tab controls and per-state Write Defaults. Collider moves preserve loaded PhysBone references, and conversions to contacts clean up those lists.
