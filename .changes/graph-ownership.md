---
kind: fixed
---
Keep Animator rename and transition gestures in their originating graph

## Release Note
Animator graph selection
F2 uses the state machine shown by the receiving graph. Transition menus use the clicked nodes, and keystrokes in a different state machine leave pending edits alone. Arrow position and incoming and outgoing animation follow each graph's selected nodes independently of transition colors. Cosmetic changes refresh open Animator windows. Pending transition and visual drags belong to their own Animator. Double-clicking a destination during a transition chain starts the next drag there. Transition selection now includes special nodes selected alongside regular states and follows the original command order. The edge menu returns to the original five commands. Make Multiple Transitions selects new routes in state, Any State, Entry and child-machine order. Expanding Any State creates routes only in the open state machine. Replicate Transitions recognizes routes from child machines. The sub-asset browser opens without a preselected category. With transition defaults enabled, drawing a connection from a state enables Can Transition To Self. Any State connections keep the saved setting. The Animator footer centers transition mode captions in a box above the controller path.
