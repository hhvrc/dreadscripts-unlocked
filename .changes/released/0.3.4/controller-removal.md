---
kind: fixed
---
Protect controller references during removal

## Release Note
Protect controller references during removal
Tagged layers are removed after their synced followers. Removing a parameter only deletes transitions that lose their last condition as a result. Removing the final driver entry also removes its attached driver.
