// Copy into the ControllerEditor assembly in a disposable Unity project and run
// -executeMethod DreadScripts.ControllerEditor.AuditFixesSmoke.Run
//
// Regressions for the defects fixed in audit round 3. Every case runs even if an earlier one
// fails. Run then throws with the failed IDs, so batch mode exits with an error.
//
// Not covered here because they need a live Animator or Scene view, or real GUI events:
//   A2 layer browser context, B3 node colours, B5 rename overlay, B9 category menu,
//   B13 edge selection inside a blend tree, C2 toggle rows, C4 panel border, C5 title cursor,
//   C6 Restart button, C7 link cursors, C8 edge colours, C9 edge menu while redirecting,
//   C10 destroyed objects in a drop.
// Covered in part. The rest of these also needs GUI events:
//   A7 the curve key loop, node drag and endpoint handles. B1 a running simulation and Undo.
//   B4 the "In" and "Out" buttons. B6 the menu item that calls UnpackSelection.
//   B12 handle order and the tool selector after a reload. C1 quick clip creation.
//   B16 the disabled buttons in ClipFolderImport, TransitionSearch and ControllerAudit, and the
//   single controller preview in ControllerBatch.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DreadScripts.Common;
using HarmonyLib;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Descriptor = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;
using Object = UnityEngine.Object;

namespace DreadScripts.ControllerEditor
{
    public static class AuditFixesSmoke
    {
        private static string folder;

        public static void Run()
        {
            var failed = new List<string>();
            var selection = Selection.objects;
            bool suppressed = SettingsPersistence.suppressSave;
            string guid = AssetDatabase.CreateFolder("Assets", "AuditFixes_" + Guid.NewGuid().ToString("N"));
            folder = AssetDatabase.GUIDToAssetPath(guid);
            if (!folder.StartsWith("Assets/AuditFixes_", StringComparison.Ordinal))
                throw new InvalidOperationException("Could not create the temporary folder");
            void Case(string id, Action check)
            {
                try
                {
                    check();
                    Debug.Log(id + " passed");
                }
                catch (Exception error)
                {
                    failed.Add(id);
                    Debug.LogException(new Exception(id + " failed: " + error.Message, error));
                }
            }

            try
            {
                // Only the settings cases below may write preferences, and only inside a PrefsGuard.
                SettingsPersistence.suppressSave = true;
                Case("A1", CheckMergeKeepsTags);
                Case("A3", CheckOverlappingRename);
                Case("A4", CheckGraphEditKeepsTags);
                Case("A5", CheckToolsSaveSeparately);
                Case("A6", CheckBoolToTrigger);
                Case("A7", CheckDraggedPhysBone);
                Case("A8", CheckDamagedSettings);
                Case("A9", CheckFailedWriter);
                Case("B1", CheckCommitUpdatesSimulation);
                Case("B2", CheckHiddenAssets);
                Case("B4", CheckLayerWideLinks);
                Case("B6", CheckUnpackSelection);
                Case("B7", CheckNewLayerInBaseCategory);
                Case("B8", CheckNewLayerMachineName);
                Case("B10", CheckTagActions);
                Case("B11", CheckOnlyUsedParameters);
                Case("B12", CheckDuplicateMembership);
                Case("B14", CheckAvatarTools);
                Case("B15", CheckBatchPreviews);
                Case("B16", CheckLockedAssets);
                Case("C1", CheckTabsSaveOnce);
                Case("C3", CheckVerticalResize);
                Case("C11", CheckNaNRanges);
            }
            finally
            {
                Selection.objects = selection;
                SettingsPersistence.suppressSave = suppressed;
                if (AssetDatabase.AssetPathToGUID(folder) != guid || !AssetDatabase.DeleteAsset(folder))
                    failed.Add("cleanup of " + folder);
            }
            if (failed.Count > 0) throw new Exception("Audit fixes smoke failed: " + string.Join(", ", failed));
            Debug.Log("Audit fixes smoke passed");
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        // ---- Fixtures ----

        private static AnimatorController NewController(string name) =>
            AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath($"{folder}/{name}.controller"));

        // Some fixes have no older entry point outside GUI code. A missing member is then the failure.
        private static object Call(Type type, string name, object target, params object[] args)
        {
            var method = AccessTools.Method(type, name) ?? throw new MissingMethodException(type.FullName, name);
            try { return method.Invoke(target, args); }
            catch (TargetInvocationException error) { throw new Exception($"{name} threw: {error.InnerException}", error.InnerException); }
        }

        private static Type Dynamics(string name) => AccessTools.TypeByName("DreadScripts.ADOverhaul." + name) ??
            throw new TypeLoadException("DreadScripts.ADOverhaul." + name);

        private static AnimatorStateTransition AddTag(AnimatorStateMachine root, string name)
        {
            var tag = root.AddAnyStateTransition((AnimatorState)null);
            tag.isExit = tag.mute = true;
            tag.name = name;
            return tag;
        }

        private static bool Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return true; }
            return false;
        }

        /// <summary>Restores static fields on dispose.</summary>
        private sealed class Statics : IDisposable
        {
            private readonly List<(FieldInfo field, object value)> saved = new List<(FieldInfo, object)>();

            internal Statics(Type type, params string[] names)
            {
                foreach (string name in names)
                {
                    var field = AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);
                    saved.Add((field, field.GetValue(null)));
                }
            }

            internal void Set(string name, object value) => saved.Single(s => s.field.Name == name).field.SetValue(null, value);

            internal T Get<T>(string name) => (T)saved.Single(s => s.field.Name == name).field.GetValue(null);

            public void Dispose()
            {
                foreach (var (field, value) in saved) field.SetValue(null, value);
            }
        }

        /// <summary>Changes settings without running their callbacks or saving, and puts them back on dispose.</summary>
        private sealed class SettingValues : IDisposable
        {
            private readonly List<(FieldInfo field, object setting, object value)> saved = new List<(FieldInfo, object, object)>();

            internal void Set(object setting, object value)
            {
                var field = AccessTools.Field(setting.GetType(), "_value");
                saved.Add((field, setting, field.GetValue(setting)));
                field.SetValue(setting, value);
            }

            public void Dispose()
            {
                for (int i = saved.Count - 1; i >= 0; i--) saved[i].field.SetValue(saved[i].setting, saved[i].value);
            }
        }

        /// <summary>Points the tool at a controller and accepts its dialogs. Dispose undoes both.</summary>
        private sealed class ToolContext : IDisposable
        {
            private const string HarmonyId = "DreadScripts.AuditFixesSmoke";
            private readonly Statics statics;
            private readonly Harmony harmony = new Harmony(HarmonyId);
            private readonly ControllerEditor editor;

            internal ToolContext(AnimatorController controller)
            {
                statics = new Statics(typeof(ControllerEditor), "activeWindow", "currentController", "rootStateMachine",
                    "activeStateMachine", "exitTransitionNames", "parameterNames", "boolParameterNames", "floatParameterNames",
                    "selectedStateTransitions", "selectedTransitions", "selectedAction", "actionScope", "actionSourceName",
                    "actionReplacementName", "actionFilterText", "matchWholeWord");
                try
                {
                    editor = ScriptableObject.CreateInstance<ControllerEditor>();
                    var root = controller.layers[0].stateMachine;
                    ControllerEditor.ActiveController = controller;
                    AccessTools.Property(typeof(ControllerEditor), "RootStateMachine").SetValue(null, root);
                    AccessTools.Property(typeof(ControllerEditor), "ActiveStateMachine").SetValue(null, root);
                    harmony.Patch(AccessTools.Method(typeof(EditorUtility), nameof(EditorUtility.DisplayDialog),
                            new[] { typeof(string), typeof(string), typeof(string), typeof(string) }),
                        prefix: new HarmonyMethod(typeof(AuditFixesSmoke), nameof(ConfirmDialog)));
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            internal void Set(string name, object value) => statics.Set(name, value);

            internal string[] TagStrip => statics.Get<string[]>("exitTransitionNames");

            internal void Apply(ControllerAction action, ActionMode scope, string source, string replacement = "",
                string tag = "", bool wholeWord = true)
            {
                Set("selectedAction", action);
                Set("actionScope", scope);
                Set("actionSourceName", source);
                Set("actionReplacementName", replacement);
                Set("actionFilterText", tag);
                Set("matchWholeWord", wholeWord);
                Call(typeof(ControllerEditor), "ApplyControllerAction", editor);
            }

            public void Dispose()
            {
                try { harmony.UnpatchAll(HarmonyId); }
                finally
                {
                    try { if (editor) Object.DestroyImmediate(editor); }
                    finally { statics.Dispose(); }
                }
            }
        }

        private static bool ConfirmDialog(ref bool __result)
        {
            __result = true;
            return false;
        }

        /// <summary>
        /// Lets a case replace the saved preferences of both tools. Dispose puts back the original keys
        /// and loaded settings. A copy on disk covers a killed editor, which never reaches Dispose.
        /// </summary>
        private sealed class PrefsGuard : IDisposable
        {
            private const string BackupPath = "Library/AuditFixesSmoke.prefs.json";

            [Serializable]
            private sealed class Backup
            {
                public List<string> keys = new List<string>();
                public List<string> values = new List<string>();
            }

            internal readonly string editorKey, dynamicsKey;
            private readonly Type dynamics;
            private readonly Backup backup = new Backup();
            private readonly List<Statics> statics = new List<Statics>();
            private readonly EditorSettings original;

            internal PrefsGuard()
            {
                if (File.Exists(BackupPath))
                    throw new InvalidOperationException("An earlier run stopped before it restored your preferences. " +
                        $"Restore the EditorPrefs keys in {Path.GetFullPath(BackupPath)}, then delete that file.");
                Check(!SettingsPersistence.deferred, "Settings are being saved by another caller");
                dynamics = Dynamics("ADOSettings");
                string Key(Type type) => (string)AccessTools.Field(type, "prefsKey").GetRawConstantValue();
                editorKey = Key(typeof(EditorSettings));
                dynamicsKey = Key(dynamics);

                // Loading both tools adds their save callbacks before those are recorded.
                original = EditorSettings.Instance;
                _ = Dynamic;
                foreach (string key in AllKeys)
                    if (EditorPrefs.HasKey(key))
                    {
                        backup.keys.Add(key);
                        backup.values.Add(EditorPrefs.GetString(key));
                    }
                statics.Add(new Statics(typeof(SettingsPersistence), "onSave", "pendingSave"));
                statics.Add(new Statics(typeof(EditorSettings), Fields(typeof(EditorSettings), "instance")));
                statics.Add(new Statics(dynamics, Fields(dynamics, "settingsInstance")));
                File.WriteAllText(BackupPath, JsonUtility.ToJson(backup));
                SettingsPersistence.suppressSave = false;
            }

            // The record of the last written block came with the A5 fix.
            private static string[] Fields(Type type, string instance) =>
                AccessTools.Field(type, "lastBlock") != null ? new[] { instance, "lastBlock" } : new[] { instance };

            // Damaged blocks are copied to numbered keys beside the main one.
            private static IEnumerable<string> Keys(string key) => new[] { key, key + ".Damaged" }
                .Concat(Enumerable.Range(2, 98).Select(i => key + ".Damaged" + i));

            private IEnumerable<string> AllKeys => Keys(editorKey).Concat(Keys(dynamicsKey));

            private object Dynamic
            {
                get
                {
                    try { return AccessTools.Property(dynamics, "instance").GetValue(null); }
                    catch (TargetInvocationException error) { throw error.InnerException; }
                }
            }

            internal BoolSetting DynamicToggle => (BoolSetting)AccessTools.Field(dynamics, "editorAnimatedFoldouts").GetValue(Dynamic);

            internal int CopiesOf(string key, string block) =>
                Keys(key).Skip(1).Count(k => EditorPrefs.HasKey(k) && EditorPrefs.GetString(k) == block);

            /// <summary>Stores these blocks, removes any damaged copies and makes both tools load again.</summary>
            internal void Load(string editorBlock, string dynamicsBlock)
            {
                Unload();
                foreach (string key in AllKeys) EditorPrefs.DeleteKey(key);
                if (editorBlock != null) EditorPrefs.SetString(editorKey, editorBlock);
                if (dynamicsBlock != null) EditorPrefs.SetString(dynamicsKey, dynamicsBlock);
            }

            internal void Unload()
            {
                var field = AccessTools.Field(typeof(EditorSettings), "instance");
                if (field.GetValue(null) is EditorSettings current && current != original)
                {
                    EditorSettings.ReleaseTemplate(current.defaultState);
                    EditorSettings.ReleaseTemplate(current.defaultTransition);
                }
                field.SetValue(null, null);
                AccessTools.Field(dynamics, "settingsInstance").SetValue(null, null);
            }

            public void Dispose()
            {
                SettingsPersistence.suppressSave = true;
                try { Unload(); }
                finally
                {
                    try
                    {
                        foreach (string key in AllKeys)
                        {
                            int index = backup.keys.IndexOf(key);
                            if (index >= 0) EditorPrefs.SetString(key, backup.values[index]);
                            else if (EditorPrefs.HasKey(key)) EditorPrefs.DeleteKey(key);
                        }
                    }
                    finally
                    {
                        foreach (var item in statics) item.Dispose();
                    }
                }
                Check(AllKeys.Where(EditorPrefs.HasKey).ToHashSet().SetEquals(backup.keys) &&
                    backup.keys.Select(key => EditorPrefs.GetString(key)).SequenceEqual(backup.values),
                    "Preferences were not restored. The originals are in " + Path.GetFullPath(BackupPath));
                File.Delete(BackupPath);
            }
        }

        /// <summary>Reports one asset as not open for edit, the way a version control plugin does.</summary>
        private sealed class EditLock : UnityEditor.AssetModificationProcessor
        {
            private static string lockedPath;

            // Unity finds this method by name.
            private static bool IsOpenForEdit(string[] paths, List<string> notEditable, StatusQueryOptions options)
            {
                if (lockedPath == null || !paths.Contains(lockedPath)) return true;
                notEditable.Add(lockedPath);
                return false;
            }

            internal static void With(Object asset, Action run)
            {
                lockedPath = AssetDatabase.GetAssetPath(asset);
                try
                {
                    Check(!AssetDatabase.IsOpenForEdit(asset), "Fixture asset is not locked");
                    run();
                }
                finally { lockedPath = null; }
            }
        }

        // ---- A. Edits the wrong thing or loses data ----

        private static void CheckMergeKeepsTags()
        {
            var controller = NewController("Merge");
            var root = controller.layers[0].stateMachine;
            var target = root.AddState("Target");
            var tags = new[] { AddTag(root, "First"), AddTag(root, "Second") };
            var edges = new[] { root.AddAnyStateTransition(target), root.AddAnyStateTransition(target) };
            edges[0].AddCondition(AnimatorConditionMode.If, 0, "P");
            edges[1].AddCondition(AnimatorConditionMode.If, 0, "Q");
            using var context = new ToolContext(controller);
            context.Set("selectedStateTransitions", tags.Concat(edges).ToList());
            context.Set("selectedTransitions", new List<AnimatorTransitionBase>());
            Call(typeof(ControllerEditor), "MergeTransitions", null);
            var left = root.anyStateTransitions;
            Check(tags.All(tag => tag && left.Contains(tag)), "Merge deleted a layer tag");
            Check(left.Length == 3 && edges[0].conditions.Select(c => c.parameter).SequenceEqual(new[] { "P", "Q" }),
                "Merge did not join the real Any State transitions");
        }

        private static void CheckOverlappingRename()
        {
            var controller = NewController("Rename");
            foreach (var (name, value) in new[] { ("A", .25f), ("AA", .75f) })
                controller.AddParameter(new AnimatorControllerParameter
                    { name = name, type = AnimatorControllerParameterType.Float, defaultFloat = value });
            var root = controller.layers[0].stateMachine;
            var edge = root.AddState("From").AddTransition(root.AddState("To"));
            edge.AddCondition(AnimatorConditionMode.Greater, .1f, "A");
            edge.AddCondition(AnimatorConditionMode.Less, .9f, "AA");
            using var context = new ToolContext(controller);
            context.Apply(ControllerAction.ReplaceParameter, ActionMode.CurrentController, "A", "AA", wholeWord: false);
            var defaults = controller.parameters.ToDictionary(p => p.name, p => p.defaultFloat);
            Check(defaults.Count == 2 && defaults.TryGetValue("AA", out float first) && first == .25f &&
                defaults.TryGetValue("AAAA", out float second) && second == .75f,
                "Overlapping rename lost a parameter: " + string.Join(", ", defaults.Select(p => $"{p.Key}={p.Value}")));
            Check(edge.conditions.Select(c => c.parameter).SequenceEqual(new[] { "AA", "AAAA" }), "Overlapping rename missed a condition");
        }

        private static void CheckGraphEditKeepsTags()
        {
            var root = NewController("GraphEdit").layers[0].stateMachine;
            var target = root.AddState("Target");
            var tag = AddTag(root, "Keep");
            foreach (bool replicate in new[] { true, false })
            {
                string mode = replicate ? "Replicate" : "Redirect";
                ControllerEditor.StartGraphEdit(root, new AnimatorTransitionBase[] { tag }, replicate, true);
                try
                {
                    Selection.objects = new Object[] { target };
                    Check(ControllerEditor.GraphKey(root, root, new Event { type = EventType.KeyDown, keyCode = KeyCode.Return }),
                        mode + " did not finish");
                }
                finally { Call(typeof(ControllerEditor), "CancelGraphEdit", null); }
                Check(tag && root.anyStateTransitions.SequenceEqual(new[] { tag }) && target.transitions.Length == 0,
                    mode + " treated a layer tag as a transition");
            }
            ControllerEditor.MoveAnyTransitions(root, root, new[] { tag }, target);
            Check(root.anyStateTransitions.Contains(tag) && target.transitions.Length == 0, "Moving Any State transitions took a layer tag");
        }

        private static void CheckToolsSaveSeparately()
        {
            const string newer = "Saved by another Unity process";
            using var guard = new PrefsGuard();
            guard.Load(null, null);
            var toggle = EditorSettings.Instance.mergeQuickToggle;
            var other = guard.DynamicToggle;

            EditorPrefs.SetString(guard.dynamicsKey, newer);
            toggle.Toggle();
            Check(EditorPrefs.GetString(guard.dynamicsKey) == newer, "Saving Controller Editor overwrote ADOverhaul's preferences");
            string saved = EditorPrefs.GetString(guard.editorKey);
            Check(saved.Length > 0, "Controller Editor did not save its own change");
            toggle.Toggle();
            Check(EditorPrefs.GetString(guard.editorKey) != saved, "Changing a setting back was not saved");

            EditorPrefs.SetString(guard.editorKey, newer);
            other.Toggle();
            Check(EditorPrefs.GetString(guard.editorKey) == newer, "Saving ADOverhaul overwrote Controller Editor's preferences");
            Check(EditorPrefs.GetString(guard.dynamicsKey) != newer, "ADOverhaul did not save its own change");
        }

        private static void CheckBoolToTrigger()
        {
            var controller = NewController("Trigger");
            controller.AddParameter("Gate", AnimatorControllerParameterType.Bool);
            var root = controller.layers[0].stateMachine;
            var from = root.AddState("From");
            var off = from.AddTransition(root.AddState("Off"));
            var on = from.AddTransition(root.AddState("On"));
            off.AddCondition(AnimatorConditionMode.IfNot, 0, "Gate");
            on.AddCondition(AnimatorConditionMode.If, 0, "Gate");
            ControllerEditor.ConvertParameter(controller, "Gate", AnimatorControllerParameterType.Trigger);
            Check(controller.parameters.Single().type == AnimatorControllerParameterType.Trigger, "Parameter was not converted");
            Check(off.conditions.Single().mode == AnimatorConditionMode.IfNot && on.conditions.Single().mode == AnimatorConditionMode.If,
                "Bool to Trigger inverted a negated condition");
        }

        private static void CheckDraggedPhysBone()
        {
            var owner = new GameObject("Two PhysBones");
            try
            {
                var selected = owner.AddComponent<VRCPhysBone>();
                var dragged = owner.AddComponent<VRCPhysBone>();
                selected.pull = .1f;
                dragged.pull = .3f;
                Call(Dynamics("PhysBoneEditor"), "ApplyScalar", null, new[] { selected }, dragged, "pull", .7f, 0f, 1f, false, false);
                Check(Mathf.Approximately(dragged.pull, .7f), $"The dragged PhysBone kept pull {dragged.pull}");
                Check(Mathf.Approximately(selected.pull, .1f), "Dragging one PhysBone edited the other on its GameObject");
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static void CheckDamagedSettings()
        {
            using var guard = new PrefsGuard();
            string separator = SettingsPersistence.FormatEntry("", "").Substring(2);
            string broken = SettingsPersistence.FormatEntry(SettingsPersistence.MainEntry, "{broken");

            // Save one block with a changed setting, then damage it in several ways.
            guard.Load(null, null);
            bool initial = EditorSettings.Instance.mergeQuickToggle.value;
            EditorSettings.Instance.mergeQuickToggle.Toggle();
            string block = EditorPrefs.GetString(guard.editorKey);
            string main = block.Substring(0, block.IndexOf(separator, StringComparison.Ordinal) + separator.Length);

            foreach (var (name, damaged, readable) in new[]
            {
                ("an unreadable main entry", broken, false),
                ("an unreadable template", main + SettingsPersistence.FormatEntry("defaultState", "{broken"), true),
                ("a cut-off entry", main + "defaultState[{", true),
                ("a repeated entry", main + main, true)
            })
            {
                guard.Load(damaged, null);
                EditorSettings settings;
                try { settings = EditorSettings.Instance; }
                catch (Exception error) { throw new Exception($"Loading settings with {name} threw", error); }
                Check(settings.defaultState && settings.defaultTransition, "Missing template after " + name);
                Check(settings.mergeQuickToggle.value == (readable ? !initial : initial), "Wrong setting after " + name);
                settings.mergeQuickToggle.Toggle();
                Check(EditorPrefs.GetString(guard.editorKey) != damaged, "Settings were not saved after " + name);
                Check(guard.CopiesOf(guard.editorKey, damaged) == 1, $"The next save lost a block with {name}");
            }

            // The block stays in place until a setting changes, so each reload reads it again.
            guard.Load(broken, null);
            for (int i = 0; i < 2; i++)
            {
                _ = EditorSettings.Instance;
                guard.Unload();
            }
            Check(guard.CopiesOf(guard.editorKey, broken) == 1, "Every reload copied the same damaged block");

            guard.Load(null, broken);
            BoolSetting toggle;
            try { toggle = guard.DynamicToggle; }
            catch (Exception error) { throw new Exception("ADOverhaul could not load damaged settings", error); }
            toggle.Toggle();
            Check(EditorPrefs.GetString(guard.dynamicsKey) != broken && guard.CopiesOf(guard.dynamicsKey, broken) == 1,
                "ADOverhaul's next save lost the damaged block");
        }

        private static void CheckFailedWriter()
        {
            // Both real writers are replaced, so this case writes no preferences.
            using var statics = new Statics(typeof(SettingsPersistence), "onSave", "pendingSave");
            int saved = 0;
            Action writers = () => throw new InvalidOperationException("Expected writer failure");
            writers += () => saved++;
            statics.Set("onSave", writers);
            try
            {
                SettingsPersistence.suppressSave = false;
                try { SettingsPersistence.Save(); }
                catch (Exception error) { throw new Exception("A failed writer escaped Save", error); }
            }
            finally { SettingsPersistence.suppressSave = true; }
            Check(saved == 1, "A failed writer stopped the other tool's save");
        }

        // ---- B. Wrong result ----

        private static void CheckCommitUpdatesSimulation()
        {
            var owner = new GameObject("Simulation update");
            try
            {
                void Commit(Component target, string path, float value)
                {
                    using var serialized = new SerializedObject(target);
                    serialized.FindProperty(path).floatValue = value;
                    Check((bool)Call(Dynamics("ADOverhaul"), "CommitEdits", null, serialized), "Fixture edit was not committed");
                }
                var bone = owner.AddComponent<VRCPhysBone>();
                bone.configHasUpdated = false;
                Commit(bone, "pull", .42f);
                Check(bone.pull == .42f && bone.configHasUpdated, "A committed edit did not reach the PhysBone simulation");
                var tail = new GameObject("Tail").transform;
                tail.SetParent(owner.transform);
                new GameObject("Tip").transform.SetParent(tail);
                var chain = (List<Transform>)Call(Dynamics("ADOverhaul"), "ChainOf", null, bone);
                bone.InitTransforms(true);
                Check(chain.Count == 3 && chain.SequenceEqual(bone.bones.Select(b => b.transform)), "ChainOf differs from the SDK");
                bone.ignoreTransforms.Add(tail);
                chain = (List<Transform>)Call(Dynamics("ADOverhaul"), "ChainOf", null, bone);
                bone.InitTransforms(true);
                Check(chain.Count == 1 && chain.SequenceEqual(bone.bones.Select(b => b.transform)), "ChainOf ignored the ignore list");
                var contact = owner.AddComponent<VRCContactReceiver>();
                contact.InitShape(true);
                Commit(contact, "radius", .27f);
                Check(Mathf.Approximately(contact.shape.radius, .27f), "A committed edit did not reach the contact shape");
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static void CheckHiddenAssets()
        {
            var controller = NewController("Hidden");
            var root = controller.layers[0].stateMachine;
            T Hide<T>(T asset) where T : Object
            {
                asset.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(asset, controller);
                return asset;
            }
            var state = root.AddState("State");
            var nested = root.AddStateMachine("Nested machine");
            var inner = nested.AddState("Inner");
            var tree = Hide(new BlendTree { name = "Tree" });
            var treeClip = Hide(new AnimationClip { name = "Tree clip" });
            var overrideClip = Hide(new AnimationClip { name = "Override clip" });
            var mask = Hide(new AvatarMask { name = "Mask" });
            tree.AddChild(treeClip);
            state.motion = tree;
            var layers = controller.layers;
            layers[0].avatarMask = mask;
            var synced = new AnimatorControllerLayer { name = "Synced", defaultWeight = 1, syncedLayerIndex = 0 };
            synced.SetOverrideMotion(state, overrideClip);
            controller.layers = layers.Append(synced).ToArray();
            var live = new Dictionary<string, Object>
            {
                ["nested machine"] = nested,
                ["state in a nested machine"] = inner,
                ["machine transition"] = root.AddStateMachineTransition(nested, state),
                ["state transition"] = state.AddTransition(inner),
                ["Any State transition"] = root.AddAnyStateTransition(state),
                ["entry transition"] = root.AddEntryTransition(state),
                ["layer tag"] = AddTag(root, "Tag"),
                ["behaviour"] = state.AddStateMachineBehaviour<VRCAnimatorPlayAudio>(),
                ["blend tree"] = tree,
                ["blend tree clip"] = treeClip,
                ["synced override motion"] = overrideClip,
                ["embedded mask"] = mask
            };
            var orphanClip = Hide(new AnimationClip { name = "Orphan clip" });
            var orphan = Hide(new AnimatorState { name = "Orphan" });
            orphan.motion = orphanClip;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            foreach (var pair in live)
                Check(pair.Value && AssetDatabase.GetAssetPath(pair.Value) == AssetDatabase.GetAssetPath(controller),
                    "Fixture is missing its " + pair.Key);
            Check(controller.layers[1].GetOverrideMotion(state) == overrideClip, "Fixture lost its override motion");
            // The old filter used this native result. If it is true here, the old code found hidden orphans too.
            Debug.Log("IsSubAsset for a hidden state: " + AssetDatabase.IsSubAsset(orphan));

            var unused = ControllerAudit.UnusedAssets(controller, Array.Empty<Object>());
            foreach (var pair in live) Check(!unused.Contains(pair.Value), "Cleanup would delete a live " + pair.Key);
            Check(unused.Contains(orphan) && unused.Contains(orphanClip), "Cleanup skips hidden orphans");
            Check(unused.Length == 2, "Cleanup would also delete " + string.Join(", ", unused.Select(o => $"{o.name}/{o.GetType().Name}")));
            Check(!ControllerAudit.IsReferenced(controller, orphan), "A hidden orphan counts as referenced");
            Check(ControllerAudit.IsReferenced(controller, overrideClip), "A synced override motion counts as unreferenced");

            ControllerAudit.RemoveUnused(unused, Array.Empty<Object>());
            AssetDatabase.SaveAssetIfDirty(controller);
            Check(!orphan && !orphanClip, "Cleanup kept a hidden orphan");
            foreach (var pair in live) Check(pair.Value, "Cleanup deleted a live " + pair.Key);
            Check(root.GetStateMachineTransitions(nested).Single() == live["machine transition"] &&
                controller.layers[1].GetOverrideMotion(state) == overrideClip && controller.layers[0].avatarMask == mask,
                "Cleanup broke a live reference");
        }

        private static void CheckLayerWideLinks()
        {
            var controller = NewController("Links");
            var root = controller.layers[0].stateMachine;
            var outside = root.AddState("Outside");
            var open = root.AddStateMachine("Open");
            var sibling = root.AddStateMachine("Sibling");
            sibling.AddState("Other");
            var target = open.AddState("Target");
            var fromState = outside.AddTransition(target);
            var fromMachine = root.AddStateMachineTransition(sibling, target);
            var toState = root.AddAnyStateTransition(target);
            var toMachine = root.AddAnyStateTransition(open);
            AddTag(root, "Tag");
            using var context = new ToolContext(controller);
            var incoming = (ILookup<AnimatorState, AnimatorTransitionBase>)Call(typeof(ControllerEditor), "IncomingTransitions", null,
                open, new[] { target }, new AnimatorTransitionBase[] { toState });
            Check(incoming[target].ToHashSet().SetEquals(new AnimatorTransitionBase[] { fromState, fromMachine, toState }),
                "\"In\" missed a transition from another machine");
            foreach (var machine in new[] { root, open })
            {
                var shown = (IEnumerable<AnimatorTransitionBase>)Call(typeof(ControllerEditor), "AnyStateTransitionsShown", null, machine);
                Check(shown.ToHashSet().SetEquals(new[] { toState, toMachine }),
                    $"\"Out\" for Any State is wrong in {machine.name}");
            }
        }

        private static void CheckUnpackSelection()
        {
            var root = NewController("Unpack").layers[0].stateMachine;
            var groups = new[] { root.AddStateMachine("One"), root.AddStateMachine("Two") };
            var states = groups.Select(group => group.AddState(group.name + " state")).ToArray();
            var kept = root.AddStateMachine("Kept");
            Undo.FlushUndoRecordObjects();
            Undo.IncrementCurrentGroup();
            Call(typeof(ControllerEditor), "UnpackSelection", null, root, root, groups, null);
            Check(root.states.Select(c => c.state).ToHashSet().SetEquals(states) && root.stateMachines.Single().stateMachine == kept,
                "Unpack did not handle every selected machine");
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Check(root.states.Length == 0 && root.stateMachines.Length == 3, "Unpacking a selection took more than one Undo step");
        }

        // Runs with fixed category names, whatever the user has set.
        private static SettingValues CategorySettings()
        {
            var values = new SettingValues();
            var settings = EditorSettings.Instance;
            values.Set(settings.displayCategoryView, true);
            values.Set(settings.useLayerDefaults, false);
            values.Set(settings.categoryBaseName, "Base");
            values.Set(settings.categoryDelimiter, "/");
            return values;
        }

        private static void CheckNewLayerInBaseCategory()
        {
            var controller = NewController("BaseCategory");
            controller.AddLayer("A/One");
            using var values = CategorySettings();
            using var view = new Statics(typeof(HarmonyPatchManager), "categoryController", "categoryMode", "layerView", "openCategory");
            int count = controller.layers.Length;
            controller.AddLayer("New Layer");
            view.Set("categoryController", controller);
            view.Set("categoryMode", (int)LayerViewViewType.CategoryByName);
            view.Set("layerView", (int)LayerViewViewType.CategoryByName);
            view.Set("openCategory", "A/Base");
            // Any object works as the Animator window, because the hook skips a window with no layer list.
            Call(typeof(HarmonyPatchManager), "AfterNewLayer", null, new object(), (controller, count));
            string name = controller.layers.Last().name;
            Check(name == "A/Base/New Layer", "A new layer in A/Base was named " + name);
        }

        private static void CheckNewLayerMachineName()
        {
            var controller = NewController("MachineName");
            controller.AddLayer("New Layer");
            using var values = CategorySettings();
            var layers = controller.layers;
            ControllerEditor.FileNewLayer(controller, layers[1], "A", false);
            controller.layers = layers;
            var layer = controller.layers[1];
            Check(layer.name == "A/New Layer" && layer.stateMachine.name == layer.name,
                $"Layer {layer.name} has a state machine named {layer.stateMachine.name}");
        }

        private static void CheckTagActions()
        {
            var controller = NewController("Tags");
            var root = controller.layers[0].stateMachine;
            AddTag(root, "Repeated");
            AddTag(root, "Other");
            AddTag(root, "Repeated");
            using var context = new ToolContext(controller);
            Check(context.TagStrip.Length == 3, "Fixture tags are not shown");
            context.Apply(ControllerAction.RemoveTag, ActionMode.CurrentLayer, "Repeated");
            Check(root.anyStateTransitions.Select(t => t.name).SequenceEqual(new[] { "Other" }), "Remove Tag left a repeated tag");
            Check(context.TagStrip.SequenceEqual(new[] { "Other" }), "The tag strip still shows a removed tag");
            context.Apply(ControllerAction.TagCurrentLayerWith, ActionMode.CurrentLayer, "", tag: "Added");
            Check(context.TagStrip.SequenceEqual(new[] { "Other", "Added" }), "The tag strip does not show an added tag");
        }

        private static void CheckOnlyUsedParameters()
        {
            var controller = NewController("Scoped");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Bool);
            controller.AddParameter("SpeedSpare", AnimatorControllerParameterType.Bool);
            var root = controller.layers[0].stateMachine;
            var edge = root.AddState("From").AddTransition(root.AddState("To"));
            edge.AddCondition(AnimatorConditionMode.If, 0, "Speed");
            using (var context = new ToolContext(controller))
                context.Apply(ControllerAction.ReplaceParameter, ActionMode.CurrentLayer, "Speed", "Rate", wholeWord: false);
            string[] Names(AnimatorController owner) => owner.parameters.Select(p => p.name).ToArray();
            Check(edge.conditions.Single().parameter == "Rate", "Scoped replace missed a condition");
            Check(Names(controller).SequenceEqual(new[] { "Speed", "SpeedSpare", "Rate" }),
                "Scoped replace added an unused parameter: " + string.Join(", ", Names(controller)));

            var source = NewController("TreeSource");
            foreach (string name in new[] { "Axis", "StaleY", "StaleWeight" })
                source.AddParameter(name, AnimatorControllerParameterType.Float);
            var clip = new AnimationClip { name = "Clip" };
            AssetDatabase.CreateAsset(clip, folder + "/TreeClip.anim");
            var tree = new BlendTree { name = "Tree", blendType = BlendTreeType.Simple1D, blendParameter = "Axis", blendParameterY = "StaleY" };
            AssetDatabase.AddObjectToAsset(tree, source);
            tree.AddChild(clip);
            var children = tree.children;
            children[0].directBlendParameter = "StaleWeight";
            tree.children = children;
            source.layers[0].stateMachine.AddState("Tree").motion = tree;
            Check(tree.blendParameterY == "StaleY" && tree.children[0].directBlendParameter == "StaleWeight", "Fixture tree lost its unused slots");
            var destination = NewController("TreeDestination");
            ControllerEditor.CopySelectedLayers(source, destination, source.layers, "", true);
            Check(Names(destination).SequenceEqual(new[] { "Axis" }),
                "Unused blend tree slots counted as used: " + string.Join(", ", Names(destination)));
        }

        private static void CheckDuplicateMembership()
        {
            var owner = new GameObject("Membership");
            try
            {
                var bone = owner.AddComponent<VRCPhysBone>();
                var repeated = owner.AddComponent<VRCPhysBoneCollider>();
                var other = owner.AddComponent<VRCPhysBoneCollider>();
                using var serialized = new SerializedObject(bone);
                var list = serialized.FindProperty("colliders");
                list.arraySize = 3;
                for (int i = 0; i < 3; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = i == 1 ? other : repeated;
                Call(Dynamics("PhysBoneEditor"), "SetMembership", null, list, repeated, false);
                Check(list.arraySize == 2 && list.GetArrayElementAtIndex(0).objectReferenceValue == repeated &&
                    list.GetArrayElementAtIndex(1).objectReferenceValue == other, "Removing a repeated collider did not remove the last copy");
            }
            finally { Object.DestroyImmediate(owner); }
        }

        private static Descriptor AvatarWith(GameObject owner, AnimatorController controller)
        {
            var avatar = owner.AddComponent<Descriptor>();
            avatar.baseAnimationLayers = new[] { new Descriptor.CustomAnimLayer
                { animatorController = controller, type = Descriptor.AnimLayerType.FX } };
            return avatar;
        }

        private static void CheckAvatarTools()
        {
            var owner = new GameObject("Avatar");
            VRCExpressionParameters expressions = null;
            try
            {
                var controller = NewController("Avatar");
                controller.AddParameter("Tail_IsGrabbed", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Ray_Hit", AnimatorControllerParameterType.Bool);
                var avatar = AvatarWith(owner, controller);
                owner.transform.position = new Vector3(1, 2, 3);
                owner.transform.localScale = Vector3.one * 2;
                var eyes = new[] { new GameObject("Left").transform, new GameObject("Right").transform };
                foreach (var eye in eyes) eye.SetParent(owner.transform);
                eyes[0].position = new Vector3(.9f, 4, 3.2f);
                eyes[1].position = new Vector3(1.1f, 4, 3.2f);
                Check(AvatarTools.Viewpoint(avatar, eyes[0], eyes[1]) &&
                    Vector3.Distance(avatar.ViewPosition, new Vector3(0, 2, .2f)) < .001f,
                    "Viewpoint on a scaled avatar was " + avatar.ViewPosition.ToString("F3"));
                owner.transform.rotation = Quaternion.Euler(0, 90, 0);
                Check(AvatarTools.Viewpoint(avatar, eyes[0], eyes[1]) &&
                    Vector3.Distance(avatar.ViewPosition, new Vector3(0, 2, .2f)) < .001f,
                    "Viewpoint on a rotated avatar was " + avatar.ViewPosition.ToString("F3"));

                var source = NewController("MergeSource");
                source.AddParameter("GestureLeft", AnimatorControllerParameterType.Int);
                source.AddParameter("Custom", AnimatorControllerParameterType.Bool);
                var target = NewController("MergeTarget");
                target.AddParameter("Unsaved", AnimatorControllerParameterType.Bool);
                Check(Throws<InvalidOperationException>(() => AvatarTools.Merge(source, target,
                    source.parameters.ToDictionary(p => p.name, p => p.name), null, folder + "/Unsaved.controller")) &&
                    !File.Exists(folder + "/Unsaved.controller"), "Merge copied a destination with unsaved edits");
                AssetDatabase.SaveAssets();
                expressions = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                expressions.parameters = Array.Empty<VRCExpressionParameters.Parameter>();
                var merged = AvatarTools.Merge(source, target, source.parameters.ToDictionary(p => p.name, p => p.name),
                    expressions, folder + "/Merged.controller");
                Check(merged.parameters.Any(p => p.name == "GestureLeft"), "Merge lost a built-in controller parameter");
                Check(expressions.parameters.Select(p => p.name).SequenceEqual(new[] { "Custom" }),
                    "Merge synced a VRChat built-in: " + string.Join(", ", expressions.parameters.Select(p => p.name)));

                var bone = owner.AddComponent<VRCPhysBone>();
                bone.parameter = "Tail";
                Check(Throws<InvalidOperationException>(() => AvatarTools.Rename(avatar, "Tail_IsGrabbed", "Held")) &&
                    controller.parameters.Any(p => p.name == "Tail_IsGrabbed") && bone.parameter == "Tail",
                    "Rename detached a parameter that a PhysBone generates");

                var receiver = owner.AddComponent<VRCContactReceiver>();
                receiver.parameter = "Touch";
                receiver.collisionTags = new List<string> { "Hand" };
                controller.AddParameter("Touch_SenderType", AnimatorControllerParameterType.Int);
                controller.AddParameter("Touch_PointSeparation", AnimatorControllerParameterType.Float);
                controller.AddParameter("Touch_CollisionTag_Hand", AnimatorControllerParameterType.Bool);
                using (var advanced = new SerializedObject(receiver))
                {
                    var flags = advanced.FindProperty("advancedParameters");
                    if (flags == null) Debug.LogWarning("This SDK has no advanced contact parameters, so their rename was not checked");
                    else
                    {
                        flags.intValue = 1 | int.MinValue;
                        advanced.ApplyModifiedPropertiesWithoutUndo();
                        Check(Throws<InvalidOperationException>(() => AvatarTools.Rename(avatar, "Touch_SenderType", "Kind")),
                            "Rename detached a parameter that a contact receiver generates");
                        AvatarTools.Rename(avatar, "Touch", "Poke");
                        var now = controller.parameters.Select(p => p.name).ToArray();
                        Check(receiver.parameter == "Poke" && now.Contains("Poke_SenderType") && now.Contains("Poke_CollisionTag_Hand"),
                            "Rename missed a name that a contact receiver generates");
                        Check(now.Contains("Touch_PointSeparation"), "Rename followed an advanced parameter that is switched off");
                    }
                }

                var raycastType = AccessTools.TypeByName("VRC.SDK3.Avatars.Components.VRCRaycast");
                if (raycastType == null)
                {
                    Debug.LogWarning("B14: this SDK has no VRCRaycast, so its rename was not checked");
                    return;
                }
                using var raycast = new SerializedObject(owner.AddComponent(raycastType));
                raycast.FindProperty("parameter").stringValue = "Ray";
                raycast.ApplyModifiedPropertiesWithoutUndo();
                AvatarTools.Rename(avatar, "Ray", "Beam");
                raycast.Update();
                Check(raycast.FindProperty("parameter").stringValue == "Beam" && controller.parameters.Any(p => p.name == "Beam_Hit") &&
                    controller.parameters.All(p => p.name != "Ray_Hit"), "Rename missed a VRCRaycast or its generated parameter");
            }
            finally
            {
                if (expressions) Object.DestroyImmediate(expressions);
                Object.DestroyImmediate(owner);
            }
        }

        private static void CheckBatchPreviews()
        {
            var root = NewController("Missing").layers[0].stateMachine;
            var first = root.AddState("First");
            var second = root.AddState("Second");
            var missing = first.AddTransition(second);
            second.AddTransition(first);
            Object.DestroyImmediate(missing, true);
            Check(first.transitions.Length == 1 && !first.transitions[0], "Fixture has no missing transition");
            ControllerBatch.Plan plan;
            try { plan = ControllerBatch.Arrange(root); }
            catch (Exception error) { throw new Exception("A missing transition stopped the layout preview", error); }
            Check(plan.positions.Count == 2 && plan.edges.Count == 1, "Layout preview lost a state or transition");

            var clip = new AnimationClip { name = "Prefix" };
            AssetDatabase.CreateAsset(clip, folder + "/Prefix.anim");
            foreach (var binding in new[] { EditorCurveBinding.FloatCurve("", typeof(Animator), "Animated"),
                EditorCurveBinding.FloatCurve("Hips", typeof(GameObject), "m_IsActive") })
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, 1, 1));
            var moves = ControllerBatch.Scan(new[] { clip }, null, "", "Armature", false);
            Check(moves.Any(m => m.before.path == "Hips" && m.after.path == "Armature/Hips"), "An empty prefix did not move a normal path");
            Check(moves.Count == 1, "An empty prefix moved a root Animator curve");
        }

        private static void CheckLockedAssets()
        {
            var owner = new GameObject("Locked avatar");
            try
            {
                var controller = NewController("Locked");
                controller.AddParameter("Old", AnimatorControllerParameterType.Bool);
                var root = controller.layers[0].stateMachine;
                var state = root.AddState("State", new Vector3(17, 23));
                var control = state.AddStateMachineBehaviour<VRCAnimatorLayerControl>();
                control.layer = 0;
                var avatar = AvatarWith(owner, controller);
                var plan = ControllerBatch.Arrange(root);
                EditLock.With(controller, () =>
                {
                    Check(Throws<InvalidOperationException>(plan.Apply) && root.states[0].position == new Vector3(17, 23),
                        "Graph layout edited a locked controller");
                    Check(Throws<InvalidOperationException>(() => AvatarTools.Rename(avatar, "Old", "New")) &&
                        controller.parameters.Single().name == "Old", "Rename edited a locked controller");
                    Check(Throws<InvalidOperationException>(() => AvatarTools.RepairBatch(
                        new Dictionary<VRCAnimatorLayerControl, int> { [control] = 1 })) && control.layer == 0,
                        "Layer control repair edited a locked controller");
                });
                controller.AddLayer("Moved");
                controller.AddLayer("Followed");
                control.layer = 2;
                control.playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX;
                EditLock.With(controller, () =>
                {
                    Check(Throws<InvalidOperationException>(() => AvatarTools.RemoveLayer(controller, 1)) &&
                        controller.layers.Length == 3 && control.layer == 2, "Deleting a layer edited a locked layer control");
                    Check(Throws<InvalidOperationException>(() => ControllerEditor.InsertLayer(controller, controller.layers[0], controller, 0)) &&
                        controller.layers.Length == 3 && control.layer == 2, "Inserting a layer edited a locked layer control");
                });
                var expressions = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                expressions.parameters = Array.Empty<VRCExpressionParameters.Parameter>();
                AssetDatabase.CreateAsset(expressions, folder + "/Locked.asset");
                var target = NewController("LockedTarget");
                string output = folder + "/LockedMerge.controller";
                EditLock.With(expressions, () => Check(Throws<InvalidOperationException>(() => AvatarTools.Merge(controller, target,
                        new Dictionary<string, string> { ["Old"] = "Old" }, expressions, output)) &&
                    expressions.parameters.Length == 0 && !File.Exists(output), "Merge edited locked expression parameters"));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        // ---- C. Minor ----

        private static void CheckTabsSaveOnce()
        {
            var settings = EditorSettings.Instance;
            using var window = new Statics(typeof(ControllerEditor), "activeWindow");
            using var values = new SettingValues();
            using var statics = new Statics(typeof(SettingsPersistence), "onSave", "pendingSave");
            foreach (var setting in new[] { settings.editingTransitions, settings.editingStates, settings.editingController,
                settings.showTransitionSettings, settings.showTransitionConditions, settings.showTransitionsCount,
                settings.showStateCount, settings.showStateSettings, settings.showVRCDrivers, settings.showVRCTracking })
                values.Set(setting, false);
            var editor = ScriptableObject.CreateInstance<ControllerEditor>();
            int saves = 0;
            try
            {
                // The counter replaces the real writers, so this case writes no preferences.
                statics.Set("onSave", (Action)(() => saves++));
                SettingsPersistence.suppressSave = false;
                editor.SetTabs(true);
            }
            finally
            {
                SettingsPersistence.suppressSave = true;
                Object.DestroyImmediate(editor);
            }
            Check(settings.editingTransitions && settings.showVRCTracking, "Expand Tabs did not expand every tab");
            Check(saves == 1, $"Expand Tabs saved {saves} times");
        }

        private static void CheckVerticalResize()
        {
            foreach (var zone in new[] { PositionFlag.Top, PositionFlag.Bottom })
            {
                object[] args = { zone, default(MouseCursor) };
                Check((bool)AccessTools.Method(typeof(ResizeHandle), "TryGetZoneCursor").Invoke(null, args) &&
                    (MouseCursor)args[1] == MouseCursor.ResizeVertical, $"The {zone} grip is inert");
            }
            ResizeHandle Drag(PositionFlag zone, float y, bool uniform = false)
            {
                var handle = new ResizeHandle(uniform);
                Call(typeof(ResizeHandle), "ApplyDragDelta", handle, zone, new Vector2(0, y), PositionFlag.Left);
                return handle;
            }
            var top = Drag(PositionFlag.Top, -10);
            Check(top.topOffset == 10 && top.bottomOffset == 0, "Dragging the top grip up did not grow the top");
            var bottom = Drag(PositionFlag.Bottom, 10);
            Check(bottom.bottomOffset == 10 && bottom.topOffset == 0, "Dragging the bottom grip down did not grow the bottom");
            var scaled = Drag(PositionFlag.Top, -10, true);
            Check(scaled.topOffset == 10 && scaled.rightOffset == 10, "Uniform resize from the top grip did not grow the width");
        }

        private static void CheckNaNRanges()
        {
            Check(!float.NaN.IsOutside(0f, 1f), "NaN is outside a range");
            Check(!.5f.IsOutside(float.NaN, 1f), "A value is outside a range that starts at NaN");
            Check(!.5f.IsBetween(float.NaN, 1f), "A value is inside a range that starts at NaN");
            Check(.5f.IsBetween(0f, 1f) && !.5f.IsOutside(0f, 1f) && 2f.IsOutside(0f, 1f) && !(-1f).IsBetween(0f, 1f), "Ordinary ranges changed");
        }
    }
}
