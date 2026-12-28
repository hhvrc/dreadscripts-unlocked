---
kind: fixed
---
Keep avatar selections aligned and preserve nested motion references

## Release Note
Keep avatar selections aligned and preserve nested motion references
Avatar dropdowns now skip destroyed descriptors without selecting the wrong avatar. ADOverhaul handles four-layer descriptors safely and supports Undo when repairing a duplicate FX slot. Embedding and extracting nested blend trees preserves child references without triggering Unity assertions.
