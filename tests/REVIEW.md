# RC29 review triage

21 Opus and 5 Fable reviews covered the worktree. Independent agreement helps
prioritize a test. Only the [coverage log](COVERAGE.md) records live results.
Some findings describe behavior inherited from the original.

## Reproduced and fixed

- ADOverhaul discarded pending edits when leaving a nested tool. The preview
  button probe now sends repeated keydowns, releases the key and clicks Stop.
- Layer copying walked an already copied blend tree a second time. The template
  fixture counts created objects and checks shared references.
- Condition removal matched by value. The new condition probe exercises unequal
  thresholds, duplicates and Undo. Row lists now rebuild from the selection.
- An upgrade could leave a renamed script behind. The verifier now rejects
  obsolete paths when supplied the previous bundle.

## RC30 follow-up

The [coverage log](COVERAGE.md) records passing live checks for two-window
Entry drags, controller and layer switching, synced layer persistence and
clip switching under overrides. The remaining cases below extend those checks.

## Highest priority experiments

| Area | What to test next | Pass criterion |
| --- | --- | --- |
| Graph ownership | RC33 verified menus and motion drops. RC34 verified coordinates, default node styling, layer framing, duplication and nested selection. Check simultaneous edits to the same controller in two windows. | Only the second controller changes. |
| Preview lifetime | RC32 verified automatic variant saves and independent source edits. Check deeper nesting and pending edits during mode switches. | The saved root retains its active state and unrelated edits survive. Compare explicit restart and Ctrl+E with pending edits. |
| Asset ownership | Run the new shared motion and same-name extraction probe. Import a template referring to a tree already in the destination. | Record whether existing GUIDs, references or tree parameters change. Separate intentional move semantics from accidental overwrites. |
| Transitions | Merge same-condition edges with distinct destinations, split nested Any State edges and convert a parameter on selected transitions. | Destinations, owning machines and conditions survive Undo and reimport. Verify All, Shared and Focused rows after a deletion. |
| Animation | Override the root, select another state with auto-switch enabled and add a property whose two roots differ. | Compare active clip and first key with the original. The RC30 Yuna probe checked moved and restored keys on cloned clips. Repeat via UI. |
| Scene input | Place a transform handle under Apply All and click. Toggle off the final shape tool. Test docked and floating views at different scales. | Only the button reacts. Native tools return to their previous visibility. Check measured anchor positions, not just panel presence. |
| Mixed values | After the passing mixed opacity repaint test, edit one vector component and drag capsule height below the minimum. | Untouched channels stay distinct and height remains valid. |
| Settings | Switch scenes after saving defaults. Run the defaults smoke test with non-default preferences and force an early failure. | Both packages retain their own settings. Snapshot and restore preferences before running this probe in a personal project. |

## Maintenance priorities

1. Share scene panel dragging and bounds calculations once the input cases
   above are covered. Keep each panel's controls and layout independent.
2. Consolidate duplicate type lookup and icon cache helpers in Common. Preserve
   assembly lookup precedence, missing-type behavior and both independent installs.
   Object picker callbacks need ordering tests before sharing code.
3. Centralize IMGUI measurement in the disposable probes. Require explicit
   completion markers and record the package build for each run.
4. Exercise the previous bundle in CI, validate default dependency pins and
   compare the release commit with the tested commit. A package-only validation
   does not establish that Unity compiled it. Test reruns with different ZIP
   compressor versions before changing checksum policy.
5. Keep the README accurate about the automatic banner request. Refresh
   stale source audit instructions and verify the checker visits actual files.
