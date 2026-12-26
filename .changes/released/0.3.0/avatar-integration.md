---
kind: fixed
---
Resolve the ComboGesture clip ID collision and restore layer templates

## Release Note
Use controller templates alongside ComboGesture
The smoothed float template now references its own clip. The Lipsync template generates clips from the target avatar's viseme mapping. Layer copies retain transitions leaving nested state machines. Controller Audit can browse sub-assets.
Animation Properties checks duplicate curves before moving bindings. The condition editor can open the parameter dropdown before the Animator window initializes.
