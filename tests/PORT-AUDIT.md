# Original export audit

Compared the working tree with 306bc36 and the ControllerEditor and ADOverhaul2022 C# exports. ADOverhaul2019 is reference material only. Twelve reviewers traced entry points, helper call chains and tests. These are source findings. Runtime behavior, indirect callbacks and computed reflection names remain possible blind spots.

## Removal inventory

Each name below is a baseline filename without the .cs suffix. Recover any of these via `git ls-tree -r --name-only 306bc36 -- unity/Assets` and `git show 306bc36:<path>`. All 88 paths are grouped below. Dormant means no reachable caller was found in the inspected code. It does not rule out a future use.

### Shared or replaced

| Baseline files | Current ownership and evidence |
| --- | --- |
| ADOEditorUtility.Colors, EditorUtils.Colors, ADOverhaul.Logging, ControllerEditor.Logging, CustomLogType | Common EditorPalette and EditorLog handle the tool names, RGB values and severities. |
| EditorUtils.Pickers, EditorUtils.Enums | Common ObjectPicker and EnumExtensions retain the original metadata GUIDs. Object lists commit on close. Animation previews receive both callbacks. Field and asset pickers only receive live changes. |
| ADOverhaul.Window | Its only remaining bridge called RefreshSceneAvatars. ADOverhaulWindow.OnEnable now passes the same selection, descriptors and RefreshAvatarTables callback directly. |
| ADOEditorUtility.AnimatorControllers | Common AnimatorParameters.TryAddParameter and AddNewParameter share name lookup and default creation. Controller Editor retains its type mismatch warning. The no-out overloads only discarded the result flag. |
| ADOEditorUtility.BannerDownloader, ADOEditorUtility.Icons, CachedIcon, CachedTextureContent, EditorUtils.Buttons | Common ToolBanner, CachedIcon, ToolContents and ToolStyles. Both tools use the same six trimmed icons and eight additional icon definitions. ADO refreshes from the skin first. Controller Editor tries the session copy first. Each tool owns its mutable GUIContent and GUIStyle instances. |
| EditorUtils.ContactTags, EditorUtils.ReservedParameterNames | Common AvatarVocabulary. ADOEditorUtility.cs reservedAvatarParameters has 23 names. EditorUtils.cs adds five scaling names. Both defaultCollisionTags arrays contain the same 23 tags. |
| ADOEditorUtility.DragAndDrop, EditorUtils.DragAndDrop, EditorUtils.RectDrawing, EditorUtils.Separators, ADOEditorUtility.Textures | Common DropArea, SharedEditorUtils and EditorGuiUtils. Preserve the alpha blending argument on the ADO picker. The two SliceLeft offsets have different meanings and remain local. |
| ADOEditorUtility.Reflection, EditorUtils.Reflection, EditorUtils.Types, ReflectionAccessor, ReflectionCache, ReflectionRestoreScope | EditorTypeLookup and feature-owned bindings replace lookup helpers. Original ADOverhaul.cs uses ReflectionRestoreScope around CopySerialized. ApplyTestValues and CopyReferences now resolve preview references individually. Reinstating the scope would discard valid edits. |
| SceneViewExtensions, ADOEditorUtility.ShapeSnapshot, ADOEditorUtility.ToggleState | Unity 2022 cameraViewport, Common PhysBoneColliderSnapshot and PhysBoneEditor.Scene.SetMembership replace these uses. CycleToggleState was live in the original, including mixed selection. |
| EditorUtils.Contacts, TempGameObjectHierarchy | ADOverhaul retains all six conversion commands. EditorUtils.AvatarMasks writes mask paths directly instead of constructing a temporary hierarchy. |
| ControllerMerge, ParameterRewriter, EditorUtils.AnimatorGraph, EditorUtils.ReorderableLists | CopySelectedLayers and RewriteParameters cover template copies and renames. GraphActions handles dangling routes. ParameterConversion checks condition sets. HarmonyPatchManager.Graph maps category selection. Differences are tracked below. |
| BehaviourPropertyMultiEditor, VRCFullOptions, VRCHalfOptions | ControllerEditor.StateSection handles MatchingDriverRows, DriverOperations and serialized edits. Last-entry deletion still differs. |
| EditorUtils.Events, EventExtensions, EventWrapper, EventCommands | EditorUtils.Fields and HarmonyPatchManager.Graph handle click and command paths. Validation no longer performs the delete. Native layer view relies on Unity. |
| HarmonyPatchManager.Patching, HarmonyPatchManager.MethodOf | The live swap is in ApplyDeferredPatch. The MethodOf overloads were unused. The original AddNodePost body is empty. Animation hook installation now reports per-target failures and avoids duplicate lifecycle subscriptions. |

### Dormant chains or intentionally excluded

| Baseline files | Trace |
| --- | --- |
| MenuControlTreeItem, MenuExpressionTreeView, MenuSelector, EditorUtils.MenuClipboard, EditorUtils.ExpressionMenus, EditorUtils.ParameterCostTracker | EditorUtils.cs MenuClipboardState.DrawCounter calls MenuSelector.Open. No outside instantiation, menu attribute or callback path was found. ParameterCostTracker also only references itself. This is separate from live avatar menu traversal. |
| ADOEditorUtility.AnimationCurves, ADOEditorUtility.SpindleHandles, BoneTransformData, PhysBoneChainData, SelectionPool | Tangent and spindle routines only call within their own chains. CE bone types are mutually dependent with no construction path. ADO uses BoneChainTree and ExclusiveSelectionState. Quick Toggle still creates curves. |
| AxisControlSettings, TransformControlSettings, OptionState, OrientationState, EditorUtils.SceneHandles, EditorUtils.SceneViewFraming, EditorUtils.TransformGeometry, EditorUtils.Transforms, EditorUtils.Vectors | CE TransformHandles, FrameAvatar and MirrorTransform have no external callers in the export. ADO has its own live scene handles. |
| EditorUtils.Constraints, EditorUtils.GameObjects, GameObjectRef, EditorUtils.SerializedProperties, CenteredHorizontalScope, ChangeCallbackScope, BatchOperationContext, WriteDefaultSetSettings | Standalone declarations or utility-only chains with no identified feature caller. ADO retains its serialized array implementation. |
| EditorPrefsConfig, Json, RemoteTexture | EditorPrefsConfig had no identified consumer and was the local JSON helper's caller. The separate supporter transport is excluded. Settings still use the original preference keys and envelope. |
| AutoSizedPopupWindow, ColorHashUtils, TemporaryTransform | Only internal references to the popup and temporary transform were found. ColorFromString is declaration-only. |
| ADOEditorUtility.Tasks | HandleTask is used by the original request handlers. The legacy network integration is excluded. |

### Partial or unresolved

| Baseline files | Follow-up |
| --- | --- |
| ADOEditorUtility.Cursors, EditorUtils.Cursors, EditorUtils.DelayedCalls, RemoteTextureView | Link and pan cursors remain. SceneViewPanel registers the drag cursor after the panel controls using screen coordinates. ToolBanner shares optional artwork and session caching. Compare CE style initialization timing and banner visibility before closing these paths. |
| EditorUtils.Callbacks, EditorUtils.Dirtying, EditorUtils.SetDirty, EditorUtils.Validation | TypeResolver uses Type.GetType directly. Original DelayCall and MarkDirty have live callers including window repaint and write defaults. Check delayed repaint, asset persistence and prefab overrides across all replacement paths. No external ValidateCanAddControls caller was identified by that name. |

## Follow-up by feature

- [x] Restore batch path repair for writable clip sub-assets. Scan and Apply now share the same policy. Leave stricter ownership checks in the Animation window.
- [x] Explain a blocked preview apply if the original has been deleted. Keep the preview open with pending edits.
- [x] Preserve VRChat names during suffix copies. Honor explicit mappings. Smoke suite passed. The separate avatar project probe was not run in this pass.
- [x] Isolate animation patch failures and send deferred trigger failures to the existing retry banner. Verify with a missing target and repeated retries when Unity testing resumes.
- [x] Refresh edges before selecting replacement routes in the active graph. Retain delayed refresh when the matching graph is unavailable.
- [x] Limit current-machine changes to that machine. Remove tagged followers before their leaders and protect the base layer and external references. Only remove routes that lose their last condition during parameter removal.
- [x] Remove the attached driver when its last entry goes away. Display invalid legacy operations without rewriting them on repaint.
- [x] Guard Box and Plane conversions even when both SDK enums use value 2. Share shape creation, contact field copying and rollback. Expose optional size and global collision fields.
- [x] Restore Ignore Copy pruning, signed root weight limits and the Alt hint. Share panel dragging and reset link cursor handling.
- [x] Use the same path, type and property collision key in both clip workflows. Preserve binding flags. Report asset rename failures and distinguish file renames from undoable embedded edits.
- [x] Share the footer and artwork, expire dismissed announcements after seven days, release generated textures on reload and clean up temporary defaults on reset and reload.
- [x] Keep intentional differences visible. Graph edits stay in the starting machine. Float-to-int rejoining is stricter. Category views show controller indices. Tracking removal applies to all selected targets.

## Headless verification

- [x] ControllerDefaultsSmoke and SyncedLayerProbe passed in the disposable SDK project. Coverage includes repeat parameter copies, driver Undo, shape conversions and synced overrides. Live editor interactions remain separate.
- [x] Traced the earlier removal of CopyLayers and CopyLayersAndParameters. The interactive copy action uses CopyLayer and its own parameter mapping. Keep the original batch helpers recoverable in 306bc36 if a bulk entry point needs them.

## Pending editor verification

- [ ] Exercise Redirect, Reverse, From/To Any, nested split, clipboard and Undo in multiple Animator windows. Confirm conditions remain editable.
- [ ] Verify tagged deletion, driver removal and multiple tracking controls through Undo, Redo and reimport.
- [ ] Check all six contact conversions, rollback, prefab overrides, tag dragging, mixed rotations, root gestures and both overlay anchors.
- [ ] Check weighted tangents, discrete bindings, nested blend trees, template conflicts, rename failures and animation hook retries.
- [ ] Verify icon and banner restoration, popup cleanup, cursor priority, duplicate preferences, help links and template survival across scene changes and reloads.
