---
kind: fixed
---
Preserve edited PhysBone references through preview Apply

## Release Note
Saving a scene during PhysBone testing now preserves the original active and inactive avatars. References between selected roots follow their simulated copies. References outside the selection stay connected to their original objects.

Undo and Redo now refresh both Apply buttons during preview. You can reapply a value after undoing Apply Changes. The Scene view keeps editing hints and shape controls clear of the preview buttons when there is room.

Apply and Apply All now transfer enabled state and map edited roots, ignore lists and colliders to the original hierarchy. Scene shape drags mark the preview as edited. Property handles support editing curves at individual joints.

Set to Self assigns each selected collider or contact its own transform. Mixed collider bounds stay unchanged until you click the bounds control.

Escape and Enter leave the active PhysBone tool or shape editor without discarding pending preview edits, including when held down. Opening Gizmos uses serialized sliders for mixed bone and limit opacity values.

Saving during PhysBone preview in Prefab Mode now keeps the prefab active and preserves pending edits until Apply. Stopping restores prior visibility. Closing Prefab Mode ends preview without an extra save prompt.

Apply Changes and Apply All preserve edits to other source fields made while testing, including when Prefab Mode Auto Save is on.

Finishing Ignore Transforms selection removes missing transforms, entries outside the bone hierarchy and redundant descendants. Undo restores the previous list.
