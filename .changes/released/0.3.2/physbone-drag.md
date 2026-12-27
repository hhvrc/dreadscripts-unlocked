---
kind: fixed
---
Restore weighted PhysBone joint drag behavior

## Release Note
PhysBone curve handles
Dragging a joint with a fractional weight no longer amplifies changes to the base property. Radius handles keep their separate distance calculation. Alt-dragging gravity edits the signed curve even at zero gravity. Alt-dragging near a key now starts from its stored value. Single-key curves use the original radius and slider defaults.
