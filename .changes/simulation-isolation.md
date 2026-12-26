---
kind: fixed
---
Protect scene objects during PhysBone simulation

## Release Note
Stop simulation without changing unrelated objects
Test mode leaves objects named Physbone Tester alone. It restores each root’s active state, restores the previous manager and handles SDK versions without a collider Start callback. A queued update can no longer restart a stopped simulation.
