---
kind: fixed
---
Find hidden unused sub-assets and keep the ones in use

## Release Note
Find hidden unused sub-assets and keep the ones in use
Cleanup now finds hidden unused states, transitions and blend trees. It keeps anything used by open scenes, the open prefab or unsaved assets, and leaves hidden animation clips for you to remove one at a time.

## Notices
- warning: **Cleanup unused Sub-Assets can now delete more than before.** It includes hidden objects that it used to skip. Check the list in the dialog and keep a backup of the controller.
