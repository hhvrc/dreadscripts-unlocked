---
kind: fixed
---
Restore Animation window overrides and curve merging

## Release Note
Override Controller and Override Root let you choose a clip source and a separate binding hierarchy. Moving a property onto an existing curve keeps destination-only keys and prefers the moved keys at matching times. Undo restores both curves.

Redo now restores all Any State trigger transitions after importing multiple clips from a folder.

Controller overrides affect only the Animation window that opened them. Timeline takes control of the window when editing a sequence clip and releases the temporary Animator.
