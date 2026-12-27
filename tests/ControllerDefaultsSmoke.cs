// Copy into the ControllerEditor assembly in a disposable Unity project and run
// -executeMethod DreadScripts.ControllerEditor.ControllerDefaultsSmoke.Run
using System;
using System.Collections.Generic;
using System.Linq;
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

namespace DreadScripts.ControllerEditor
{
    public static class ControllerDefaultsSmoke
    {
        // Standalone template motions outlive the controller that references them.
        // Keep fixture imports out of the user's configured generated-assets folder.
        internal static void WithTemplateOutput(string parent, Action run)
        {
            string previous = EditorSettings.Instance.saveFolder;
            bool suppressed = SettingsPersistence.suppressSave;
            string guid = AssetDatabase.CreateFolder(parent, "TemplateOutput_" + Guid.NewGuid().ToString("N"));
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path) || !path.StartsWith(parent + "/TemplateOutput_", StringComparison.Ordinal))
                throw new InvalidOperationException("Could not create temporary template output folder");
            try
            {
                SettingsPersistence.suppressSave = true;
                EditorSettings.Instance.saveFolder.Value = path;
                run();
            }
            finally
            {
                EditorSettings.Instance.saveFolder.Value = previous;
                SettingsPersistence.suppressSave = suppressed;
                if (AssetDatabase.AssetPathToGUID(path) != guid || !AssetDatabase.DeleteAsset(path))
                    throw new InvalidOperationException("Could not remove temporary output " + path);
            }
            Debug.Log("Temporary standalone template outputs removed");
        }

        private static void CheckGraphCommands()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/GraphCommands.controller");
            var previous = Selection.objects;
            try
            {
                var graph = AnimatorController.CreateAnimatorControllerAtPath(path).layers[0].stateMachine;
                var a = graph.AddState("A");
                var b = graph.AddState("B");
                var c = graph.AddState("C");
                var nestedA = graph.AddStateMachine("Route A");
                var nestedB = graph.AddStateMachine("Route B");
                var routes = new[] { a.AddTransition(nestedA), a.AddTransition(nestedB),
                    a.AddExitTransition(), a.AddTransition(nestedA), a.AddTransition(b) };
                var grouped = ControllerEditor.GroupByDestination(routes);
                Check(grouped.Length == 4 && grouped[0].SequenceEqual(new[] { routes[0], routes[3] }) &&
                    grouped[1].Single().destinationStateMachine == nestedB && grouped[2].Single().isExit &&
                    grouped[3].Single().destinationState == b, "Merge separates submachines, Exit and states");
                routes[0].AddCondition(AnimatorConditionMode.If, 0, "First");
                routes[3].AddCondition(AnimatorConditionMode.IfNot, 0, "Second");
                var survivor = ControllerEditor.MergeRoute(grouped[0], a.RemoveTransition);
                Check(survivor == routes[0] && a.transitions.Length == 4 &&
                    survivor.conditions.Select(c => c.parameter).SequenceEqual(new[] { "First", "Second" }) &&
                    a.transitions.Any(t => t.isExit) && a.transitions.Any(t => t.destinationStateMachine == nestedB),
                    "Merge preserves other routes and appends conditions in order");
                foreach (var route in a.transitions) a.RemoveTransition(route);
                graph.RemoveStateMachine(nestedA);
                graph.RemoveStateMachine(nestedB);
                var testClip = new AnimationClip();
                Selection.objects = new UnityEngine.Object[] { a, b };
                var targets = HarmonyPatchManager.DropStates(graph, a);
                Check(targets.Length == 2 && HarmonyPatchManager.DropStates(graph, c).Single() == c,
                    "Drop selection scope");
                Undo.IncrementCurrentGroup();
                HarmonyPatchManager.AssignMotion(targets, testClip);
                var beforeMove = graph.states[0].position;
                HarmonyPatchManager.SetStatePosition(graph, a, new Vector2(123, -88));
                Check(a.motion == testClip && b.motion == testClip && !c.motion &&
                    graph.states[0].position == new Vector3(123, -88, 0), "Motion drop and coordinate edit");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(!a.motion && !b.motion && graph.states[0].position == beforeMove, "Undo node edits");
                UnityEngine.Object.DestroyImmediate(testClip);
                Debug.Log("State motion drop and coordinate Undo passed");
                var edge = a.AddTransition(b);
                edge.name = "Gate";
                edge.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                var any = graph.AddAnyStateTransition(c);
                var entry = graph.AddEntryTransition(a);
                bool Key(KeyCode code, bool shift = false) => ControllerEditor.GraphKey(graph, graph,
                    new Event { type = EventType.KeyDown, keyCode = code, control = code == KeyCode.A, shift = shift });
                Selection.objects = new UnityEngine.Object[] { entry };
                Check(Key(KeyCode.A) && Key(KeyCode.A, true) && Selection.objects.Length == 6 &&
                    Selection.Contains(any) && Selection.Contains(entry), "Mixed graph selection");
                Check(Key(KeyCode.A) && Selection.objects.Length == 3 && Key(KeyCode.A, true) &&
                    Selection.activeObject == entry, "Graph selection toggle");
                Selection.objects = new UnityEngine.Object[] { a, b, edge, entry };
                ControllerEditor.DeselectStateNodes(graph);
                Check(Selection.objects.Length == 2 && Selection.Contains(edge) && Selection.Contains(entry),
                    "State header deselect removed transitions or retained states");
                object Field(object item, string name) => AccessTools.Field(item.GetType(), name).GetValue(item);
                bool Checked(object item) => (bool)Field(item, "on");
                void Invoke(object item) => ((GenericMenu.MenuFunction)Field(item, "func"))();
                object[] EdgeMenu(AnimatorTransitionBase transition, bool shift = false)
                {
                    var menu = ControllerEditor.TransitionMenu(graph, graph, new[] { transition },
                        new Event { type = EventType.ContextClick, button = 1, shift = shift });
                    var items = menu.GetMenuItems().Cast<object>().ToArray();
                    var labels = items.Select(item => ((GUIContent)Field(item, "content"))?.text ?? "");
                    Check(labels.SequenceEqual(new[] { "Reverse Transitions", "Redirect Transitions",
                        "Replicate Transitions", @"From\To Any Transition", "", "(Replacing)" }) &&
                        (bool)Field(items[4], "separator"), "Edge menu order or separator");
                    return items;
                }

                var initialMenu = EdgeMenu(edge);
                bool replacing = Checked(initialMenu[5]);
                Check(Checked(EdgeMenu(any, true)[5]) != replacing, "Shift did not invert replacing");
                var entryMenu = EdgeMenu(entry);
                Invoke(entryMenu[3]);
                Check(graph.entryTransitions.Single() == entry && graph.anyStateTransitions.Single() == any,
                    "Entry conversion changed unrelated edges");
                Invoke(initialMenu[1]);
                Check(Checked(EdgeMenu(edge)[1]) && !Checked(EdgeMenu(edge)[2]) &&
                    ControllerEditor.GraphStatus == "Redirecting Transitions", "Redirect checkmark and caption");
                var unrelated = graph.AddStateMachine("Other");
                Check(!ControllerEditor.GraphKey(graph, unrelated, new Event { type = EventType.KeyDown, keyCode = KeyCode.Return }) &&
                    ControllerEditor.EditingGraph(graph) && !ControllerEditor.EditingGraph(unrelated),
                    "Another graph consumed the pending redirect");
                Selection.activeObject = c;
                Check(Key(KeyCode.Escape) && a.transitions.Single() == edge && ControllerEditor.GraphStatus == null,
                    "Cancel redirect");
                Invoke(EdgeMenu(edge, !replacing)[2]);
                Check(!Checked(EdgeMenu(edge)[1]) && Checked(EdgeMenu(edge)[2]) &&
                    ControllerEditor.GraphStatus == "Replicating Transitions", "Replicate checkmark and caption");
                Selection.activeObject = null;
                Check(Key(KeyCode.Return) && a.transitions.Single() == edge, "Empty replicate preserved source");
                Invoke(EdgeMenu(edge, replacing)[2]);
                Selection.activeObject = c;
                Check(Key(KeyCode.KeypadEnter) && c.transitions.Single().destinationState == b &&
                    c.transitions.Single().conditions.Single().parameter == "Gate", "Replicate from selected state");
                Check(a.transitions.Contains(edge) && !Checked(EdgeMenu(edge)[2]), "Replicate replaced its source or stayed active");
                Debug.Log("Transition menus, Shift inversion, mode checkmarks and cancellation passed");
                ControllerEditor.StartGraphEdit(graph, new AnimatorTransitionBase[] { edge, any, entry }, false, true);
                Selection.objects = new UnityEngine.Object[] { b, c };
                Check(Key(KeyCode.Return) && a.transitions.Length == 2 && !a.transitions.Contains(edge) &&
                    graph.anyStateTransitions.Length == 2 && graph.entryTransitions.Length == 2 &&
                    a.transitions.All(t => t.name == "Gate" && t.conditions.Length == 1), "Replace redirect");
                ControllerEditor.ReverseTransitions(graph, new[] { c.transitions.Single() }, true, true);
                Check(c.transitions.Length == 0 && b.transitions.Single().destinationState == c &&
                    Selection.activeObject == b.transitions.Single() && b.transitions.Single().name == "Gate",
                    "Reverse replacement and selection");
                ControllerEditor.StartMultiple(graph, new[] { c });
                Check(ControllerEditor.GraphStatus == "Making Transitions", "Multiple transition caption");
                Selection.activeObject = a;
                AccessTools.Method(typeof(ControllerEditor), "FinishGraphEdit").Invoke(null, new object[]
                    { graph, graph, new[] { new AnimatorGraphReflection.GraphNodeRef(b) } });
                Check(c.transitions.Single().destinationState == b, "Menu destination followed a different selection");
                c.RemoveTransition(c.transitions.Single());
                ControllerEditor.StartMultiple(graph, new[] { c });
                Selection.objects = new UnityEngine.Object[] { a, b };
                Check(Key(KeyCode.Return) && c.transitions.Length == 2 && Selection.objects.Length == 2,
                    "Make multiple transitions");
                var candidate = a.transitions.First(t => t.destinationState == b);
                candidate.canTransitionToSelf = false;
                ControllerEditor.ToggleAny(graph, graph, new[] { candidate });
                var converted = Selection.activeObject as AnimatorStateTransition;
                Check(converted && graph.anyStateTransitions.Contains(converted) &&
                    converted.conditions.Single().parameter == "Gate", "Convert to Any State");
                Undo.IncrementCurrentGroup();
                ControllerEditor.ToggleAny(graph, graph, new[] { converted });
                Check(Selection.objects.Length == 2 && Selection.objects.OfType<AnimatorStateTransition>().All(t =>
                    t.destinationState == b && t.name == "Gate" && !b.transitions.Contains(t)), "Expand Any State");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(graph.anyStateTransitions.Length == 3 && c.transitions.Length == 2, "Undo Any State expansion");
                Undo.PerformRedo();
                Check(graph.anyStateTransitions.Length == 2 && c.transitions.Length == 3, "Redo Any State expansion");
                var nested = graph.AddStateMachine("Nested");
                var inner = nested.AddState("Inner");
                var outside = graph.states.SelectMany(item => item.state.transitions).ToArray();
                var global = graph.AddAnyStateTransition(a);
                global.canTransitionToSelf = false;
                global.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                ControllerEditor.ToggleAny(graph, nested, new[] { global });
                Check(inner.transitions.Single().destinationState == a &&
                    inner.transitions.Single().conditions.Single().parameter == "Gate" &&
                    Selection.activeObject == inner.transitions.Single() && Selection.objects.Length == 1 &&
                    graph.states.SelectMany(item => item.state.transitions).SequenceEqual(outside) &&
                    !graph.anyStateTransitions.Contains(global), "Any State expansion escaped the open machine");
                var selfOnly = graph.AddAnyStateTransition(inner);
                selfOnly.canTransitionToSelf = false;
                ControllerEditor.ToggleAny(graph, nested, new[] { selfOnly });
                Check(graph.anyStateTransitions.Contains(selfOnly) && inner.transitions.Length == 1,
                    "Expansion removed an Any State route without an eligible local source");
                selfOnly.canTransitionToSelf = true;
                ControllerEditor.ToggleAny(graph, nested, new[] { selfOnly });
                Check(inner.transitions.Last().destinationState == inner && !graph.anyStateTransitions.Contains(selfOnly),
                    "Allowed Any State self transition was skipped");
                Debug.Log("Nested Any State expansion respected local sources and self-transition eligibility");
                var owner = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                var orphan = new AnimatorState { name = "Orphan" };
                var motion = new AnimationClip { name = "Protected child" };
                AssetDatabase.AddObjectToAsset(orphan, owner);
                AssetDatabase.AddObjectToAsset(motion, owner);
                orphan.motion = motion;
                EditorUtility.SetDirty(orphan);
                AssetDatabase.SaveAssetIfDirty(owner);
                var unused = ControllerAudit.UnusedAssets(owner, Array.Empty<UnityEngine.Object>());
                Check(unused.Contains(orphan) && unused.Contains(motion) && !unused.Contains(graph) &&
                    !unused.Contains(a) && !unused.Contains(a.transitions.First()), "Unused controller graph: " + string.Join(", ", unused.Select(o => o.name + "/" + o.GetType().Name)));
                var protectedSet = ControllerAudit.UnusedAssets(owner, new UnityEngine.Object[] { orphan });
                Check(!protectedSet.Contains(orphan) && !protectedSet.Contains(motion), "Referenced orphan dependency");
                Undo.IncrementCurrentGroup();
                AccessTools.Method(typeof(ControllerEditor), "RenameStates").Invoke(null,
                    new object[] { graph, new[] { a, b }, "Idle" });
                Check(a.name == "Idle" && b.name.StartsWith("Idle") && a.name != b.name, "Unique multi-state rename");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(a.name == "A" && b.name == "B", "Undo multi-state rename");
                a.name = "A (Wd ON)";
                b.name = "B (wd off)";
                a.writeDefaultValues = b.writeDefaultValues = c.writeDefaultValues = true;
                Check(ControllerAudit.BulkWriteDefaultsTargets(new[] { a, b, c }, false).Single() == c,
                    "Preserve Write Defaults exceptions");
                ControllerAudit.RemoveUnused(new UnityEngine.Object[] { orphan, motion }, Array.Empty<UnityEngine.Object>());
                Check(!orphan && !motion && a && graph, "Cleanup affected live objects");
                Undo.PerformUndo();
                Check(orphan && motion && orphan.motion == motion, "Cleanup Undo did not restore dependencies");
                Debug.Log("Controller cleanup reachability and Write Defaults exceptions passed");
                ControllerEditor.StartMultiple(graph, new[] { a }, new[] { nested }, fromAny: true, fromEntry: true);
                Selection.activeObject = b;
                Check(Key(KeyCode.Return) && Selection.objects.SequenceEqual(new UnityEngine.Object[]
                {
                    a.transitions.Last(), graph.anyStateTransitions.Last(), graph.entryTransitions.Last(),
                    graph.GetStateMachineTransitions(nested).Single()
                }) && Selection.objects.Cast<AnimatorTransitionBase>().All(t => t.destinationState == b),
                    "Mixed multiple-transition source order or destination");
                Debug.Log("Mixed transition creation selected state, Any State, Entry and child machine in order");
                var childRoute = graph.GetStateMachineTransitions(nested).Single();
                childRoute.name = "Child gate";
                childRoute.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                var entries = graph.entryTransitions;
                AnimatorGraphReflection.TransitionEditionInfo Context(AnimatorTransitionBase transition,
                    AnimatorStateMachine child = null) => new AnimatorGraphReflection.TransitionEditionInfo(
                        Activator.CreateInstance(AnimatorGraphReflection.TypeResolvers.transitionEditionContext.ResolvedType,
                            transition, null, child, graph, null), null);
                var entryInfo = Context(entries[0]);
                var defaultInfo = Context(null);
                var childInfo = Context(childRoute, nested);
                Check(entryInfo.isExplicitEntryTransition && entryInfo.sourceStateMachine == graph &&
                    defaultInfo.isDefaultTransition && !defaultInfo.isExplicitEntryTransition &&
                    childInfo.sourceType == AnimatorGraphReflection.GraphNodeRef.NodeType.machine &&
                    childInfo.sourceStateMachine == nested && childInfo.ownerStateMachine == graph &&
                    Context(graph.anyStateTransitions.First()).isAnyStateTransition, "Wrong transition context owner");
                var previousEdges = c.transitions;
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                ControllerEditor.StartGraphEdit(graph, new AnimatorTransitionBase[] { childRoute }, true, true);
                Selection.activeObject = c;
                Check(Key(KeyCode.Return), "Child replication ignored Return");
                var copy = c.transitions.Last();
                Check(copy.destinationState == b && copy.name == "Child gate" &&
                    copy.conditions.Single().parameter == "Gate" && Selection.activeObject == copy &&
                    graph.GetStateMachineTransitions(nested).Length == 0 && graph.entryTransitions.SequenceEqual(entries),
                    "Child replication lost its settings or replaced an Entry route");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(c.transitions.SequenceEqual(previousEdges) && graph.GetStateMachineTransitions(nested).Single().name == "Child gate" &&
                    graph.entryTransitions.SequenceEqual(entries), "Child replication Undo lost the source");
                Undo.PerformRedo();
                Check(c.transitions.Last().name == "Child gate" && graph.GetStateMachineTransitions(nested).Length == 0 &&
                    graph.entryTransitions.SequenceEqual(entries), "Child replication Redo changed another route");
                Debug.Log("Entry and child route ownership, replication, replacement, Undo and Redo passed");
                Debug.Log("Animator graph shortcuts and transition modes passed");
            }
            finally
            {
                Selection.objects = previous;
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static EditorCurveBinding CheckEmbeddedToggle(AnimatorState selected, AnimationClip original)
        {
            var embedded = (AnimationClip)selected.motion;
            var flags = embedded.hideFlags;
            var root = new GameObject("Toggle root");
            var avatar = new GameObject("Avatar");
            avatar.transform.SetParent(root.transform);
            avatar.AddComponent<Animator>();
            var child = new GameObject("Hat");
            child.transform.SetParent(avatar.transform);
            var outside = new GameObject("Sibling prop");
            outside.transform.SetParent(root.transform);
            var settings = EditorSettings.Instance;
            bool merge = settings.mergeQuickToggle.value;
            QuickToggleWindow window = null;
            var binding = EditorCurveBinding.FloatCurve("Hat", typeof(GameObject), "m_IsActive");
            AnimationCurve Read(AnimationClip clip) => AnimationUtility.GetEditorCurve(clip, binding);
            try
            {
                settings.mergeQuickToggle.value = true;
                window = QuickToggleWindow.CreateFor(new[] { selected }, new[] { outside, child, child });
                var rows = (List<ComponentQueue>)AccessTools.Field(typeof(QuickToggleWindow), "targets").GetValue(window);
                var hat = rows.Single();
                Check(hat.GameObject == child &&
                    (Transform)AccessTools.Field(typeof(QuickToggleWindow), "root").GetValue(window) == avatar.transform,
                    "Quick Toggle included sibling props or chose the scene parent as the binding root");
                rows.Clear();
                rows.Add(new ComponentQueue());
                bool CanConfirm() => (bool)AccessTools.Method(typeof(QuickToggleWindow), "ValidTargets").Invoke(window, null);
                Check(!CanConfirm(), "Quick Toggle accepted an entirely empty list");
                rows.Add(hat);
                rows.Add(new ComponentQueue(outside));
                window.OnCustomConfirm();
                Check(!CanConfirm() && Read(embedded) == null, "Quick Toggle partially wrote targets outside the root");
                rows.RemoveAt(2);
                embedded.hideFlags = flags | HideFlags.NotEditable;
                window.OnCustomConfirm();
                Check(!CanConfirm() && Read(embedded) == null, "Quick Toggle wrote a locked clip");
                embedded.hideFlags = flags & ~HideFlags.HideInHierarchy;
                Check(CanConfirm(), "Quick Toggle blocked a writable embedded clip or an empty add row");
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                window.OnCustomConfirm();
                Check(selected.motion == embedded && Read(embedded)?.Evaluate(0) == 1 && Read(original) == null,
                    "Quick Toggle replaced the embedded clip or wrote to its shared source");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(Read(embedded) == null && selected.motion == embedded, "Embedded Quick Toggle Undo");
                Undo.PerformRedo();
                Check(Read(embedded)?.Evaluate(0) == 1 && Read(original) == null, "Embedded Quick Toggle Redo");
                return binding;
            }
            finally
            {
                embedded.hideFlags = flags;
                settings.mergeQuickToggle.value = merge;
                if (window) UnityEngine.Object.DestroyImmediate(window);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CheckMotionOwnership()
        {
            string guid = AssetDatabase.CreateFolder("Assets", "MotionOwnership_" + Guid.NewGuid().ToString("N"));
            string folder = AssetDatabase.GUIDToAssetPath(guid);
            if (!folder.StartsWith("Assets/MotionOwnership_", StringComparison.Ordinal))
                throw new InvalidOperationException("Failed to create temporary motion folder");
            try
            {
                var owner = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Owner.controller");
                var other = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Other.controller");
                var selected = owner.layers[0].stateMachine.AddState("Selected");
                var peer = other.layers[0].stateMachine.AddState("Peer");
                string original = folder + "/Shared.anim";
                var clip = new AnimationClip { name = "Shared" };
                AssetDatabase.CreateAsset(clip, original);
                string clipGuid = AssetDatabase.AssetPathToGUID(original);
                selected.motion = peer.motion = clip;
                EditorUtility.SetDirty(selected);
                EditorUtility.SetDirty(peer);
                AssetDatabase.SaveAssetIfDirty(selected);
                AssetDatabase.SaveAssetIfDirty(peer);
                MotionEmbedMenu.EmbedMotion(selected);
                Check(selected.motion && selected.motion != clip && peer.motion == clip &&
                    AssetDatabase.GetAssetPath(selected.motion) == folder + "/Owner.controller" &&
                    AssetDatabase.LoadAllAssetsAtPath(folder + "/Owner.controller").Contains(selected.motion) &&
                    AssetDatabase.LoadMainAssetAtPath(folder + "/Owner.controller") == owner,
                    $"Shared embed failed: selected={AssetDatabase.GetAssetPath(selected.motion)}, " +
                    $"subAsset={AssetDatabase.IsSubAsset(selected.motion)}, peerOriginal={peer.motion == clip}");
                var embedded = (AnimationClip)selected.motion;
                Check(ControllerAudit.IsReferenced(owner, embedded) &&
                    !ControllerAudit.FileReferences(folder + "/Owner.controller", embedded, except: selected),
                    "Only the selected state references the embedded copy");
                var toggleBinding = CheckEmbeddedToggle(selected, clip);
                var parameter = new AnimatorControllerParameter
                    { name = "EmbeddedSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = .75f };
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), parameter.name);
                Check(ClipBindingEditor.CanEdit(embedded), "Controller clip rejected by Animation editing");
                var flags = embedded.hideFlags;
                embedded.hideFlags |= HideFlags.NotEditable;
                ControllerEditor.AnimateParameter(embedded, parameter);
                Check(!ClipBindingEditor.CanEdit(embedded) && AnimationUtility.GetEditorCurve(embedded, binding) == null,
                    "Locked embedded clip accepted a curve");
                embedded.hideFlags = flags;
                ControllerEditor.AnimateParameter(embedded, parameter);
                parameter.defaultFloat = 1;
                ControllerEditor.AnimateParameter(embedded, parameter);
                Check(AnimationUtility.GetEditorCurve(embedded, binding)?.Evaluate(0) == .75f &&
                    AnimationUtility.GetEditorCurve(clip, binding) == null, "Embedded Animate overwrote keys or changed the shared source");
                AssetDatabase.SaveAssetIfDirty(selected);
                MotionEmbedMenu.ExtractMotion(selected);
                Check(AnimationUtility.GetEditorCurve((AnimationClip)selected.motion, binding)?.Evaluate(0) == .75f,
                    "Extraction lost the embedded animation curve");
                string extracted = AssetDatabase.GetAssetPath(selected.motion);
                Check(extracted.StartsWith(folder + "/", StringComparison.Ordinal) && extracted != original &&
                    AssetDatabase.LoadMainAssetAtPath(extracted) == selected.motion,
                    $"Extract did not create a separate clip: {extracted}");
                AssetDatabase.SaveAssetIfDirty(selected);
                foreach (string file in new[] { "Owner", "Other" })
                    AssetDatabase.ImportAsset(folder + "/" + file + ".controller", ImportAssetOptions.ForceUpdate);
                Motion Read(string file) => AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    folder + "/" + file + ".controller").layers[0].stateMachine.states.Single().state.motion;
                Check(AssetDatabase.AssetPathToGUID(original) == clipGuid && Read("Other") == clip &&
                    Read("Owner") == AssetDatabase.LoadAssetAtPath<AnimationClip>(extracted),
                    "Shared references changed after motion reimport");
                Check(AnimationUtility.GetEditorCurve((AnimationClip)Read("Owner"), toggleBinding)?.Evaluate(0) == 1 &&
                    AnimationUtility.GetEditorCurve((AnimationClip)Read("Other"), toggleBinding) == null,
                    "Embedded toggle changed the shared source or failed to survive extraction");
                var tree = new BlendTree { name = "NestedRoot" };
                var innerTree = new BlendTree { name = "NestedChild" };
                string treePath = folder + "/NestedRoot.asset";
                AssetDatabase.CreateAsset(tree, treePath);
                AssetDatabase.AddObjectToAsset(innerTree, tree);
                innerTree.AddChild(clip);
                tree.AddChild(innerTree);
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(innerTree);
                AssetDatabase.SaveAssetIfDirty(tree);
                var ownerAgain = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/Owner.controller");
                var nestedState = ownerAgain.layers[0].stateMachine.AddState("Nested");
                nestedState.motion = tree;
                MotionEmbedMenu.EmbedMotion(nestedState);
                Check(nestedState.motion != tree && ((BlendTree)nestedState.motion).children.Single().motion == innerTree,
                    "Embedding a tree preserves its referenced sub-assets");
                MotionEmbedMenu.ExtractMotion(nestedState);
                var extractedTree = nestedState.motion as BlendTree;
                Check(extractedTree && AssetDatabase.IsMainAsset(extractedTree) &&
                    extractedTree.children.Single().motion == innerTree && innerTree.children.Single().motion == clip,
                    "Nested tree extraction lost a child motion");
                Debug.Log("Embedded Quick Toggle validation, merge, Undo, Redo and extraction passed");
                Debug.Log("Shared motion embed and same-name extraction survived reimport");
            }
            finally
            {
                if (AssetDatabase.AssetPathToGUID(folder) == guid) AssetDatabase.DeleteAsset(folder);
            }
        }

        private static void CheckMissingPreviewReferences()
        {
            var owner = new GameObject("Preview reference fixture");
            try
            {
                var preview = new GameObject("Preview");
                preview.transform.SetParent(owner.transform);
                var clone = preview.AddComponent<VRCPhysBone>();
                var original = owner.AddComponent<VRCPhysBone>();
                var deleted = new GameObject("Removed transform");
                deleted.transform.SetParent(owner.transform);
                int id = deleted.transform.GetInstanceID();
                using var source = new SerializedObject(clone);
                using var destination = new SerializedObject(original);
                var root = destination.FindProperty("rootTransform");
                root.objectReferenceValue = deleted.transform;
                var before = destination.FindProperty("ignoreTransforms");
                var after = source.FindProperty("ignoreTransforms");
                before.arraySize = after.arraySize = 2;
                before.GetArrayElementAtIndex(0).objectReferenceValue = deleted.transform;
                before.GetArrayElementAtIndex(1).objectReferenceValue = null;
                after.GetArrayElementAtIndex(0).objectReferenceValue = null;
                after.GetArrayElementAtIndex(1).objectReferenceValue = deleted.transform;
                UnityEngine.Object.DestroyImmediate(deleted);
                Check(!root.objectReferenceValue && root.objectReferenceInstanceIDValue == id,
                    "Fixture did not retain a missing transform ID");
                var copy = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul"), "CopyReferences");
                bool Stage(SerializedProperty from, SerializedProperty to) =>
                    (bool)copy.Invoke(null, new object[] { from, to, clone });
                Check(!Stage(after, before) && before.GetArrayElementAtIndex(0).objectReferenceInstanceIDValue == id,
                    "Unresolved list entry partially cleared the original list");
                after.GetArrayElementAtIndex(1).objectReferenceInstanceIDValue = 0;
                Check(Stage(after, before) && before.GetArrayElementAtIndex(0).objectReferenceInstanceIDValue == 0 &&
                    Stage(source.FindProperty("rootTransform"), root) && root.objectReferenceInstanceIDValue == 0,
                    "Explicit clear left a missing reference ID");
                Debug.Log("Preview missing scalar and list reference staging passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        private static void CheckColliderCommands()
        {
            var root = new GameObject("Collider probe");
            try
            {
                var bone = root.AddComponent<VRCPhysBone>();
                var child = new GameObject("Source");
                child.transform.parent = root.transform;
                child.transform.localPosition = new Vector3(.23f, .6f, .4f);
                child.transform.localScale = new Vector3(.5f, 1f, 2f);
                var collider = child.AddComponent<VRCPhysBoneCollider>();
                collider.radius = .123f;
                collider.rootTransform = root.transform;
                bone.colliders.Add(collider);
                var editor = AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneColliderEditor");
                void Invoke(string action) => AccessTools.Method(editor, action).Invoke(null, new object[] { new MenuCommand(collider) });
                Invoke("MoveToEmpty");
                var moved = bone.colliders.Single();
                Check(!collider && moved && moved.transform.parent == root.transform && moved.radius == .123f &&
                    moved.rootTransform == root.transform && moved.transform.position == child.transform.position &&
                    moved.transform.localScale == child.transform.localScale, "Collider move and links");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                collider = child.GetComponent<VRCPhysBoneCollider>();
                Check(collider && bone.colliders.Single() == collider && !moved, "Undo collider move");
                Undo.PerformRedo();
                Check(bone.colliders.Single() && bone.colliders.Single().radius == .123f, "Redo collider move");
                Undo.PerformUndo();
                foreach (var action in new[] { "ConvertToSender", "ConvertToReceiver" })
                {
                    collider = child.GetComponent<VRCPhysBoneCollider>();
                    Invoke(action);
                    var contact = child.GetComponent(action == "ConvertToSender" ? typeof(VRCContactSender) : typeof(VRCContactReceiver));
                    Check(!collider && contact && bone.colliders.Count == 0, action + " membership");
                    using var so = new SerializedObject(contact);
                    Check(so.FindProperty("rootTransform").objectReferenceValue == root.transform &&
                        Mathf.Approximately(so.FindProperty("radius").floatValue, .123f), action + " shape");
                    Undo.PerformUndo();
                    Check(!contact && bone.colliders.Single() == child.GetComponent<VRCPhysBoneCollider>(), action + " undo");
                }
                collider = child.GetComponent<VRCPhysBoneCollider>();
                using (var shape = new SerializedObject(collider))
                {
                    shape.FindProperty("shapeType").intValue = 2;
                    shape.ApplyModifiedPropertiesWithoutUndo();
                }
                Invoke("ConvertToSender");
                Check(collider && !child.GetComponent<VRCContactSender>(), "Never convert a plane into a box");

                var contactObject = new GameObject("Contact");
                contactObject.transform.SetParent(root.transform, false);
                var sender = contactObject.AddComponent<VRCContactSender>();
                var senderEditor = AccessTools.TypeByName("DreadScripts.ADOverhaul.ContactSenderEditor");
                var receiverEditor = AccessTools.TypeByName("DreadScripts.ADOverhaul.ContactReceiverEditor");
                void Convert(Type type, string action, Component component) =>
                    AccessTools.Method(type, action).Invoke(null, new object[] { new MenuCommand(component) });
                var size = new Vector3(.12f, .24f, .36f);
                bool hasBox;
                using (var so = new SerializedObject(sender))
                {
                    var box = so.FindProperty("size");
                    hasBox = box != null;
                    if (hasBox)
                    {
                        so.FindProperty("shapeType").intValue = 2;
                        box.vector3Value = size;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                if (hasBox)
                {
                    Convert(senderEditor, "ConvertToCollider", sender);
                    Check(sender && contactObject.GetComponents<VRCPhysBoneCollider>().Length == 0, "Never convert a box into a plane");
                }
                Convert(senderEditor, "ConvertToReceiver", sender);
                var receiver = contactObject.GetComponent<VRCContactReceiver>();
                Check(!sender && receiver, "Sender to receiver");
                using (var so = new SerializedObject(receiver))
                {
                    if (hasBox) Check(so.FindProperty("size").vector3Value == size, "Keep box dimensions");
                    so.FindProperty("shapeType").intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                Convert(receiverEditor, "ConvertToSender", receiver);
                sender = contactObject.GetComponent<VRCContactSender>();
                Check(sender && !receiver, "Receiver to sender");
                Convert(senderEditor, "ConvertToCollider", sender);
                Check(!sender && contactObject.GetComponents<VRCPhysBoneCollider>().Length == 1, "Sender to collider");
                Undo.PerformUndo();
                sender = contactObject.GetComponent<VRCContactSender>();
                Check(sender && contactObject.GetComponents<VRCPhysBoneCollider>().Length == 0, "Undo sender conversion");
                Convert(senderEditor, "ConvertToReceiver", sender);
                Convert(receiverEditor, "ConvertToCollider", contactObject.GetComponent<VRCContactReceiver>());
                Check(!contactObject.GetComponent<VRCContactReceiver>() && contactObject.GetComponents<VRCPhysBoneCollider>().Length == 1,
                    "Receiver to collider");
                Debug.Log("Collider move, contact conversions, reference repair and Undo passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void CheckScopedEdits()
        {
            var layers = new[] { new AnimatorControllerLayer(), new AnimatorControllerLayer { syncedLayerIndex = 3 },
                new AnimatorControllerLayer(), new AnimatorControllerLayer() };
            Check(AvatarTools.LayerRemovalOrder(layers, new[] { 1, 3 }).SequenceEqual(new[] { 1, 2 }),
                "Remove lower follower before renumbered leader");
            bool blocked = false;
            try { AvatarTools.LayerRemovalOrder(layers, new[] { 3 }); }
            catch (InvalidOperationException) { blocked = true; }
            Check(blocked, "Preserve unselected follower");

            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/ScopedEdits.controller");
            try
            {
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("Gate", AnimatorControllerParameterType.Bool);
                var root = controller.layers[0].stateMachine;
                var a = root.AddState("A");
                var b = root.AddState("B");
                var nested = root.AddStateMachine("Nested");
                var child = nested.AddState("Child");
                var edge = a.AddTransition(b);
                edge.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                var empty = a.AddExitTransition();
                var inner = child.AddExitTransition();
                inner.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                ControllerEditor.RewriteParameters(root, n => n == "Gate" ? "" : n,
                    recurse: false, removeEmptyRoutes: true);
                Check(a.transitions.Single() == empty && inner.conditions.Single().parameter == "Gate",
                    "Only remove newly empty transitions in this machine");

                ControllerEditor.AppendDriverParameter(new[] { a }, controller);
                using (var so = new SerializedObject(a.behaviours.Single()))
                {
                    var entry = so.FindProperty("parameters").GetArrayElementAtIndex(0);
                    UndoGroup.Run(() => ControllerEditor.RemoveDriverEntries(new[] { entry }, new[] { a }));
                }
                Check(a.behaviours.Length == 0, "Remove driver with last entry");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(a.behaviours.Length == 1, "Undo last driver entry removal");
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }

        private static void CheckDriverEditing()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/DriverEditing.controller");
            try
            {
                var c = AnimatorController.CreateAnimatorControllerAtPath(path);
                c.AddParameter("Hat", AnimatorControllerParameterType.Bool);
                var graph = c.layers[0].stateMachine;
                var states = new[] { graph.AddState("A"), graph.AddState("B") };
                ControllerEditor.AppendDriverParameter(states, c);
                foreach (var state in states)
                {
                    using var so = new SerializedObject(state.behaviours.Single());
                    Check(so.FindProperty("parameters").GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue == "Hat", "Driver default");
                }
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(states.All(state => state.behaviours.Length == 0), "Undo driver creation");
                Undo.PerformRedo();
                for (int i = 0; i < states.Length; i++)
                {
                    using var so = new SerializedObject(states[i].behaviours.Single());
                    var list = so.FindProperty("parameters");
                    list.arraySize = 2;
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = "A";
                    var b = list.GetArrayElementAtIndex(1-i);
                    b.FindPropertyRelative("name").stringValue = "B";
                    b.FindPropertyRelative("value").floatValue = i+3;
                    b.FindPropertyRelative("source").stringValue = "From" + i;
                    so.ApplyModifiedProperties();
                }
                ControllerEditor.AppendDriverParameter(states, c, true);
                for (int i = 0; i < states.Length; i++)
                {
                    using var so = new SerializedObject(states[i].behaviours.Single());
                    var entry = so.FindProperty("parameters").GetArrayElementAtIndex(2);
                    Check(entry.FindPropertyRelative("name").stringValue == "B" &&
                        entry.FindPropertyRelative("source").stringValue == "From" + i &&
                        entry.FindPropertyRelative("value").floatValue == i+3, "Reordered mixed driver templates");
                }
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                var third = graph.AddState("C");
                ControllerEditor.AppendDriverParameter(new[] { states[0], third }, c);
                using var existing = new SerializedObject(states[0].behaviours.Single());
                var entries = existing.FindProperty("parameters");
                Check(entries.arraySize == 3 && entries.GetArrayElementAtIndex(2).FindPropertyRelative("name").stringValue == "Hat" &&
                    string.IsNullOrEmpty(entries.GetArrayElementAtIndex(2).FindPropertyRelative("source").stringValue) &&
                    third.behaviours.Length == 1, "Missing driver fallback and append Undo");
                var missing = entries.GetArrayElementAtIndex(2);
                missing.FindPropertyRelative("name").stringValue = "";
                existing.ApplyModifiedPropertiesWithoutUndo();
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                ControllerEditor.CreateDriverTarget(c, new[] { missing }, AnimatorControllerParameterType.Float);
                existing.ApplyModifiedProperties();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                Check(c.parameters.Last().name == "New Parameter" &&
                    missing.FindPropertyRelative("name").stringValue == "New Parameter", "Create missing parameter");
                Undo.PerformUndo();
                existing.Update();
                Check(c.parameters.Length == 1 && string.IsNullOrEmpty(existing.FindProperty("parameters")
                    .GetArrayElementAtIndex(2).FindPropertyRelative("name").stringValue), "Undo missing parameter");
                var extra = states[0].AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
                using var secondary = new SerializedObject(extra);
                ControllerEditor.AppendDriverParameter(states, c, true);
                existing.Update();
                secondary.Update();
                using var other = new SerializedObject(states[1].behaviours.Single());
                Check(existing.FindProperty("parameters").arraySize == 4 &&
                    other.FindProperty("parameters").arraySize == 3 &&
                    secondary.FindProperty("parameters").arraySize == 0 &&
                    existing.FindProperty("parameters").GetArrayElementAtIndex(3).FindPropertyRelative("name").stringValue == "Hat",
                    "Extra driver must participate in matching but only primary drivers receive an entry");
                var left = existing.FindProperty("parameters");
                var right = other.FindProperty("parameters");
                left.arraySize = right.arraySize = 1;
                var pair = new[] { left, right };
                foreach (var list in pair)
                {
                    var entry = list.GetArrayElementAtIndex(0);
                    var op = entry.FindPropertyRelative("type");
                    op.enumValueIndex = Array.IndexOf(op.enumNames, "Copy");
                    entry.FindPropertyRelative("name").stringValue = "Hat";
                    entry.FindPropertyRelative("source").stringValue = "From";
                    entry.FindPropertyRelative("convertRange").boolValue = false;
                }
                var second = right.GetArrayElementAtIndex(0);
                second.FindPropertyRelative("destMax").floatValue = 18;
                bool Shared() => ControllerEditor.MatchingDriverRows(pair, c).Count() == 1;
                Check(Shared(), "Disabled conversion must ignore stale ranges");
                second.FindPropertyRelative("source").stringValue = "Other";
                Check(!Shared(), "Different Copy sources");
                second.FindPropertyRelative("source").stringValue = "From";
                second.FindPropertyRelative("convertRange").boolValue = true;
                Check(!Shared(), "Different conversion modes");
                var first = left.GetArrayElementAtIndex(0);
                first.FindPropertyRelative("convertRange").boolValue = true;
                Check(!Shared(), "Different active destinations");
                first.FindPropertyRelative("destMax").floatValue = 18;
                Check(Shared(), "Same Copy settings");
                second.FindPropertyRelative("sourceMin").floatValue = -6;
                Check(!Shared(), "Different active source ranges");
                Debug.Log("Driver Copy source and active range matching passed");
                Debug.Log("Driver addition, mixed templates and Undo passed");
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }

        private static void CheckBlendTreeCommands()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/BlendTreeRoundTrip.controller");
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            var editor = ScriptableObject.CreateInstance<ControllerEditor>();
            try
            {
                var menu = new GenericMenu();
                editor.AddItemsToMenu(menu);
                Check(menu.GetItemCount() >= 4, "Window menu commands");
                editor.SetTabs(false);
                Check(!EditorSettings.Instance.showStateSettings && !EditorSettings.Instance.editingTransitions, "Collapse tabs");
                editor.SetTabs(true);
                Check(EditorSettings.Instance.showStateSettings && EditorSettings.Instance.editingTransitions, "Expand tabs");
                ControllerEditor.AddBlankLayer(c);
                ControllerEditor.AddBlankLayer(c);
                Check(c.layers.Length == 3 && c.layers[1].name != c.layers[2].name &&
                    c.layers[1].defaultWeight == EditorSettings.Instance.defaultLayerWeight.Value, "Blank layer defaults");
                var blank = c.layers[1].stateMachine;
                Check(blank.entryPosition == EditorSettings.Instance.defaultEntryPosition.value &&
                    blank.anyStatePosition == EditorSettings.Instance.defaultAnyPosition.value &&
                    blank.exitPosition == EditorSettings.Instance.defaultExitPosition.value, "Blank layer node positions");
                Undo.PerformUndo();
                Check(c.layers.Length == 2 && c.layers[1].stateMachine, "Undo blank layer");
                c.AddParameter("Axis", AnimatorControllerParameterType.Float);
                var tree = new BlendTree { name = "Original", blendParameter = "Axis", useAutomaticThresholds = false };
                var a = new AnimationClip { name = "A" };
                var b = new AnimationClip { name = "B" };
                foreach (var asset in new UnityEngine.Object[] { tree, a, b }) AssetDatabase.AddObjectToAsset(asset,c);
                c.layers[0].stateMachine.AddState("Blend").motion = tree;
                tree.children = new[] { new ChildMotion { motion = a, timeScale = .75f, threshold = -1, mirror = true },
                    new ChildMotion { motion = b, timeScale = 1.5f, threshold = 3 } };
                var inner = HarmonyPatchManager.WrapTree(tree);
                Check(inner.blendParameter == "Axis" && tree.children.Single().motion == inner && inner.children.Length == 2,
                    "Root tree structure");
                Check(!HarmonyPatchManager.DropMotions(inner,0,new Motion[] { tree },true), "Cyclic motion dropped");
                var visited = new List<BlendTree>();
                Check(!tree.AnyBlendTree(t => { visited.Add(t); return false; }) &&
                    visited.SequenceEqual(new[] { tree, inner }), "Visit each blend tree once in parent-first order");
                Check(tree.AnyBlendTree(t => t == inner, includeNested: false, includeSelf: false),
                    "Direct children remain visible without recursion");
                var mixed = new Motion[] { b, tree };
                Check(!HarmonyPatchManager.DropMotions(inner, -1, mixed, true) && inner.children.Length == 2,
                    "Cyclic multi-drop appended a partial selection");
                Check(HarmonyPatchManager.DropMotions(inner, 0, mixed, false) && inner.children[0].motion == a,
                    "Leaf hover rejected the first motion or changed the tree");
                Check(HarmonyPatchManager.DropMotions(inner, 0, mixed, true), "Replace leaf");
                var first = inner.children[0];
                Check(first.motion == b && first.timeScale == .75f && first.threshold == -1 && first.mirror, "Leaf metadata");
                Undo.PerformUndo();
                Check(inner.children[0].motion == a, "Undo leaf replacement");
                Undo.PerformUndo();
                Check(tree.children.Length == 2 && tree.children[1].motion == b, "Undo root insertion");
                Undo.PerformRedo();
                inner = tree.children.Single().motion as BlendTree;
                Check(inner && inner.children[0].motion == a, "Redo root insertion");
                Check(HarmonyPatchManager.DropMotions(inner, -1, new Motion[] { b, a }, true), "Append motions");
                var appended = inner.children.Skip(2).ToArray();
                Check(appended.Length == 2 && appended[0].motion == b && appended[1].motion == a &&
                    appended.All(child => child.threshold == 0 && child.timeScale == 1 && child.directBlendParameter == "Axis"),
                    "Dropped motions lost order or tree parameter");
                Undo.PerformUndo();
                Check(inner.children.Length == 2 && inner.children[0].mirror, "Undo multi-drop changed existing children");
                Debug.Log("Blend Tree mixed leaf and atomic append defaults passed");
                AssetDatabase.SaveAssetIfDirty(c);
                var copyPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ReloadTree.controller");
                try
                {
                    Check(AssetDatabase.CopyAsset(path,copyPath), "Copy tree controller");
                    var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(copyPath);
                    var saved = (BlendTree)copy.layers[0].stateMachine.states.Single().state.motion;
                    var nested = (BlendTree)saved.children.Single().motion;
                    Check(nested.children.Length == 2 && nested.children[1].threshold == 3 && nested.children[0].mirror, "Reload wrapped tree");
                }
                finally { AssetDatabase.DeleteAsset(copyPath); }
                Debug.Log("Window commands, root tree, leaf replacement, cycle guard and Undo passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(editor); AssetDatabase.DeleteAsset(path); }
        }

        private static void CheckAvatarTools()
        {
            string name = "Tools" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", name);
            var folder = "Assets/" + name + "/";
            var go = new GameObject("Avatar tools test");
            try
            {
                var avatar = go.AddComponent<Descriptor>();
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(folder + "A.controller");
                var other = AnimatorController.CreateAnimatorControllerAtPath(folder + "B.controller");
                ctrl.AddParameter("Old", AnimatorControllerParameterType.Int);
                other.AddParameter("New", AnimatorControllerParameterType.Bool);
                ctrl.AddLayer("Clothes");
                var root = ctrl.layers[0].stateMachine;
                var a = root.AddState("A", new Vector3(1,1));
                var b = root.AddState("B", new Vector3(1,1));
                a.AddTransition(b).AddCondition(AnimatorConditionMode.Equals, 1, "Old");
                b.AddTransition(a);
                var audio = a.AddStateMachineBehaviour<VRCAnimatorPlayAudio>();
                audio.ParameterName = "Old";
                var control = b.AddStateMachineBehaviour<VRCAnimatorLayerControl>();
                control.playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX;
                control.layer = 1;
                avatar.baseAnimationLayers = new[] { new Descriptor.CustomAnimLayer { animatorController = ctrl, type = Descriptor.AnimLayerType.FX } };
                var before = ctrl.layers;
                ctrl.AddLayer("Inserted");
                ctrl.layers = new[] { ctrl.layers[0],ctrl.layers[2],ctrl.layers[1] };
                var renamed = ctrl.layers;
                string previousName = renamed[0].name;
                renamed[0].name = "Control Clothes";
                ctrl.layers = renamed;
                Check(AvatarTools.NamedTargets(avatar, ctrl).TryGetValue(control, out var proposed) &&
                    proposed == 2 && control.layer == 1, "Control name preview changed source or missed target");
                var repairs = AvatarTools.BatchTargets(new[] { avatar });
                Check(repairs.Count == 1 && repairs[control] == 2, "Batch repair preview");
                AvatarTools.RepairBatch(repairs);
                Undo.FlushUndoRecordObjects();
                Check(control.layer == 2, "Batch repair");
                Undo.PerformUndo();
                Check(control.layer == 1, "Batch repair Undo");
                AssetDatabase.SaveAssetIfDirty(ctrl);
                var copiesFolder = folder.TrimEnd('/');
                Check(AvatarTools.RepairCopies(new[] { avatar }, copiesFolder) == 1, "Generate repaired controller");
                var fixedController = (AnimatorController)avatar.baseAnimationLayers[0].animatorController;
                Check(fixedController != ctrl && control.layer == 1 &&
                    fixedController.layers[0].stateMachine.states.Last().state.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 2,
                    "Repaired controller isolation");
                Undo.PerformUndo();
                Check(avatar.baseAnimationLayers[0].animatorController == ctrl && fixedController, "Undo repaired assignment");
                var secondRoot = new GameObject("Other playable target");
                try
                {
                    var second = secondRoot.AddComponent<Descriptor>();
                    var alternate = AnimatorController.CreateAnimatorControllerAtPath(folder + "Alternate.controller");
                    alternate.AddLayer("One");
                    alternate.AddLayer("Two");
                    alternate.AddLayer("Clothes");
                    second.baseAnimationLayers = new[] { new Descriptor.CustomAnimLayer
                        { animatorController = alternate, type = Descriptor.AnimLayerType.FX } };
                    second.specialAnimationLayers = new[] { new Descriptor.CustomAnimLayer
                        { animatorController = ctrl, type = Descriptor.AnimLayerType.Sitting } };
                    var both = new[] { avatar, second };
                    Check(AvatarTools.BatchTargets(both).Count == 0, "In-place conflict should be skipped");
                    Check(AvatarTools.RepairCopies(both, copiesFolder) == 2, "Expected independent copies");
                    var firstCopy = (AnimatorController)avatar.baseAnimationLayers[0].animatorController;
                    var secondCopy = (AnimatorController)second.specialAnimationLayers[0].animatorController;
                    int Target(AnimatorController c) => c.layers[0].stateMachine.states.Last().state.behaviours
                        .OfType<VRCAnimatorLayerControl>().Single().layer;
                    Check(firstCopy != secondCopy && Target(firstCopy) == 2 && Target(secondCopy) == 3 &&
                        Target(ctrl) == 1 && second.baseAnimationLayers[0].animatorController == alternate,
                        "Per-avatar copies must respect distinct FX targets");
                    Undo.PerformUndo();
                    Check(avatar.baseAnimationLayers[0].animatorController == ctrl &&
                        second.specialAnimationLayers[0].animatorController == ctrl, "Grouped assignment Undo");
                }
                finally { UnityEngine.Object.DestroyImmediate(secondRoot); }
                Debug.Log("Repaired controller copies, separate playable targets and descriptor Undo passed");
                renamed[1].name = "Clothes";
                ctrl.layers = renamed;
                Check(!AvatarTools.NamedTargets(avatar, ctrl).ContainsKey(control), "Ambiguous control target");
                renamed[1].name = "Inserted";
                renamed[0].name = previousName;
                ctrl.layers = renamed;
                Check(!AvatarTools.NamedTargets(avatar, ctrl).ContainsKey(control), "Unnamed control target");
                AvatarTools.Remap(avatar, ctrl, before);
                Check(control.layer == 2, "Layer index repair");
                var expression = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                expression.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Old", valueType = VRCExpressionParameters.ValueType.Int } };
                var widthField = typeof(VRCExpressionParameters.Parameter).GetField("bitWidth");
                if (widthField?.FieldType == typeof(byte))
                {
                    var originalParameter = expression.parameters[0];
                    widthField.SetValue(originalParameter, (byte)3);
                    var copy = EditorUtils.Clone(originalParameter);
                    Check(!ReferenceEquals(copy, originalParameter) && (byte)widthField.GetValue(copy) == 3 &&
                        EditorUtils.ParameterBitCost(copy) == 3 && EditorUtils.CalcSyncedTotalCost(expression) == 3,
                        "Variable-width expression parameter cost or copy");
                    widthField.SetValue(copy, (byte)1);
                    Check(EditorUtils.ParameterBitCost(copy) == 2 && (byte)widthField.GetValue(originalParameter) == 3,
                        "SDK width clamping or independent copy");
                    widthField.SetValue(originalParameter, (byte)8);
                }
                AssetDatabase.CreateAsset(expression, folder + "Params.asset");
                avatar.expressionParameters = expression;
                var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
                menu.controls = new List<VRCExpressionsMenu.Control> { new VRCExpressionsMenu.Control { name = "Old", parameter =
                    new VRCExpressionsMenu.Control.Parameter { name = "Old" }, subMenu = menu } };
                AssetDatabase.CreateAsset(menu, folder + "Menu.asset");
                avatar.expressionsMenu = menu;
                var receiver = go.AddComponent<VRCContactReceiver>();
                receiver.parameter = "Old";
                var phys = go.AddComponent<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>();
                phys.parameter = "Old";
                ctrl.AddParameter("Old_IsGrabbed", AnimatorControllerParameterType.Bool);
                AvatarTools.Rename(avatar, "Old", "New");
                Check(phys.parameter == "New" && ctrl.parameters.Any(p => p.name == "New_IsGrabbed"), "PhysBone derived name");
                Check(menu.controls[0].parameter.name == "New" && menu.controls[0].name == "Old" &&
                    expression.parameters[0].name == "New" && receiver.parameter == "New" && audio.ParameterName == "New" &&
                    ctrl.parameters[0].name == "New" && a.transitions[0].conditions[0].parameter == "New", "Avatar rename");
                var plan = ControllerBatch.Arrange(root);
                Check(plan.Overlaps(plan.old) == 1 && plan.Overlaps(plan.positions) == 0, "Layout preview");
                plan.Apply();
                Check(root.states[0].position != root.states[1].position && a.transitions[0].destinationState == b, "Layout preserves routing");
                AssetDatabase.SaveAssetIfDirty(other);
                var merged = AvatarTools.Merge(ctrl,other,new Dictionary<string,string> { ["New"] = "Merged", ["New_IsGrabbed"] = "Merged_IsGrabbed" }, expression,folder + "Merged.controller");
                Check(merged.parameters.Any(p => p.name == "Merged") && other.parameters.Length == 1 &&
                    expression.parameters.Any(p => p.name == "Merged") && merged.layers[1].stateMachine.states.First().state.transitions.First().conditions[0].parameter == "Merged",
                    "Merge mapping and sync");
                Check(merged.layers[1].stateMachine.states.Last().state.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 3 &&
                    control.layer == 2, "Merge remaps copied playable controls only");
                var mapping = new Dictionary<string,string> { ["New"] = "Current", ["New_IsGrabbed"] = "Current_IsGrabbed" };
                int oldCount = other.layers.Length;
                Check(AvatarTools.Merge(ctrl, other, mapping, expression, null, inPlace: true) == other &&
                    other.layers.Length == oldCount + ctrl.layers.Length && expression.parameters.Any(p => p.name == "Current"),
                    "In-place merge");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(other.layers.Length == oldCount && other.parameters.Length == 1 &&
                    !expression.parameters.Any(p => p.name == "Current"), "In-place merge Undo");
                Undo.PerformRedo();
                var restoredTransition = other.layers[oldCount].stateMachine.states.First().state.transitions.First();
                Check(restoredTransition.conditions[0].parameter == "Current", "Redo parameter was " + restoredTransition.conditions[0].parameter);
                Check(expression.parameters.Any(p => p.name == "Current"), "Redo missing expression");
                Check(restoredTransition.destinationState == other.layers[oldCount].stateMachine.states.Last().state,
                    "Redo retained source destination");
                Check(restoredTransition.destinationState.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer == 3,
                    "Redo lost playable offset");
                var countAfterMerge = other.layers.Length;
                mapping["New"] = "Conflict";
                var conflict = ScriptableObject.CreateInstance<VRCExpressionParameters>();
                conflict.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Conflict", valueType = VRCExpressionParameters.ValueType.Bool } };
                bool rejected = false;
                try { AvatarTools.Merge(ctrl, other, mapping, conflict, null, inPlace: true); }
                catch (InvalidOperationException) { rejected = true; }
                finally { UnityEngine.Object.DestroyImmediate(conflict); }
                Check(rejected && other.layers.Length == countAfterMerge && other.parameters.All(p => p.name != "Conflict") &&
                    AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "B.controller") == other,
                    "In-place merge conflict rollback");
                Debug.Log("In-place controller merge, expression sync, conflict rollback and Undo/Redo passed");
                var clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, folder + "Paths.anim");
                var target = new GameObject("Target").transform;
                target.parent = go.transform;
                var binding = EditorCurveBinding.FloatCurve("Missing/Target",typeof(GameObject),"m_IsActive");
                AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,1,1));
                var folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder.TrimEnd('/'));
                a.motion = clip;
                other.layers[0].stateMachine.AddState("Shared clip").motion = clip;
                AssetDatabase.SaveAssetIfDirty(ctrl);
                AssetDatabase.SaveAssetIfDirty(other);
                var sources = ControllerBatch.FolderControllers(folderAsset, false);
                Check(sources.Contains(ctrl) && sources.Contains(other), "Folder controller discovery");
                var moves = ControllerBatch.Scan(sources.SelectMany(c => c.animationClips),go.transform,"","",true);
                Check(moves.Single().problem == null, "Automatic path preview");
                ControllerBatch.ApplyMoves(moves);
                Check(AnimationUtility.GetCurveBindings(clip).Single().path == "Target", "Apply path repair");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(AnimationUtility.GetCurveBindings(clip).Single().path == binding.path, "One Undo restores the original path");
                Undo.PerformRedo();
                Check(AnimationUtility.GetCurveBindings(clip).Single().path == "Target", "Redo restores the repaired path");
                AnimationUtility.SetEditorCurve(clip,binding,AnimationCurve.Constant(0,1,1));
                Check(ControllerBatch.Scan(new[] { clip },go.transform,"","",true).Single().problem == "Collision", "Path collision");
                Check(AvatarTools.Viewpoint(avatar,go.transform,target), "Descriptor viewpoint");
                Debug.Log("Avatar references, playable repair, merge sync, layout and path repair passed");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); AssetDatabase.DeleteAsset(folder.TrimEnd('/')); }
        }

        public static void CheckLayerAndParameterMenus()
        {
            string folder = "Assets/Conversion_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", folder.Substring(7));
            var avatar = new GameObject("Root");
            try
            {
                var descriptor = avatar.AddComponent<Descriptor>();
                descriptor.baseAnimationLayers = new Descriptor.CustomAnimLayer[4];
                Check(!AvatarSelection.HasMislabelledAction(descriptor), "Four playable layers");
                descriptor.baseAnimationLayers = new Descriptor.CustomAnimLayer[5];
                descriptor.baseAnimationLayers[3].type = descriptor.baseAnimationLayers[4].type = Descriptor.AnimLayerType.Action;
                Check(!AvatarSelection.HasMislabelledAction(descriptor), "Duplicate non-FX slots must not offer Action repair");
                descriptor.baseAnimationLayers[3].type = descriptor.baseAnimationLayers[4].type = Descriptor.AnimLayerType.FX;
                Check(AvatarSelection.HasMislabelledAction(descriptor), "Duplicate FX layer");
                string path = folder + "/Test.controller";
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                var picker = (System.Reflection.MethodInfo)AccessTools.Field(typeof(Common.ObjectPicker), "ShowMethod").GetValue(null);
                Check(picker != null && picker.GetParameters()[5].Name == "onObjectSelectorClosed" &&
                    picker.GetParameters()[6].Name == "onObjectSelectedUpdated", "Object picker callback order");
                descriptor.baseAnimationLayers[3].isDefault = true;
                descriptor.baseAnimationLayers[3].animatorController = controller;
                Check(descriptor.GetPlayableLayerController(Descriptor.AnimLayerType.FX, includeDefault: true) == controller &&
                    !descriptor.GetPlayableLayerController(Descriptor.AnimLayerType.FX, includeDefault: false),
                    "Controller picker accepts default slots while ADOverhaul skips them");
                descriptor.baseAnimationLayers[3].animatorController = null;
                descriptor.baseAnimationLayers[3].isDefault = false;
                controller.AddParameter(new AnimatorControllerParameter { name = "N", type = AnimatorControllerParameterType.Int, defaultInt = 2 });
                controller.AddParameter("Guard", AnimatorControllerParameterType.Bool);
                var destination = AnimatorController.CreateAnimatorControllerAtPath(folder + "/Copy.controller");
                destination.AddParameter(new AnimatorControllerParameter
                    { name = "Guard", type = AnimatorControllerParameterType.Bool, defaultBool = true });
                var added = EditorUtils.CopyParameters(controller, destination);
                Check(added.Length == 2 && added[0].name == "N" && added[0].defaultInt == 2 && added[1] == null,
                    "Copy reports only newly created parameters in source order");
                var existing = EditorUtils.CopyParameters(controller, destination, includeExisting: true);
                Check(destination.parameters.Length == 2 && existing[0].defaultInt == 2 && existing[1].defaultBool &&
                    !controller.parameters[1].defaultBool, "Repeat copy preserves both controllers' defaults");
                var root = controller.layers[0].stateMachine;
                var nested = root.AddStateMachine("Group");
                var start = nested.AddState("Start");
                var end = nested.AddState("End");
                var outside = root.AddState("Outside");
                var transition = start.AddTransition(end);
                transition.conditions = Array.Empty<AnimatorCondition>();
                transition.AddCondition(AnimatorConditionMode.If, 0, "Guard");
                transition.AddCondition(AnimatorConditionMode.NotEqual, 2, "N");
                transition.duration = .37f;
                nested.AddEntryTransition(end).AddCondition(AnimatorConditionMode.Equals, 2, "N");
                root.AddAnyStateTransition(outside).AddCondition(AnimatorConditionMode.Equals, 1, "N");
                root.AddStateMachineTransition(nested, outside).AddCondition(AnimatorConditionMode.Equals, 3, "N");
                ControllerEditor.ConvertParameter(controller, "N", AnimatorControllerParameterType.Float);
                Check(start.transitions.Length == 2, "Split NotEqual");
                Undo.PerformUndo();
                Check(start.transitions.Length == 1 && controller.parameters[0].type == AnimatorControllerParameterType.Int, "Undo split");
                Undo.PerformRedo();
                Check(start.transitions.Length == 2, "Redo split");
                ControllerEditor.ConvertParameter(controller, "N", AnimatorControllerParameterType.Int);
                var restored = start.transitions.Single();
                Check(restored.conditions.Any(c => c.parameter == "Guard" && c.mode == AnimatorConditionMode.If) &&
                    restored.conditions.Any(c => c.parameter == "N" && c.mode == AnimatorConditionMode.NotEqual &&
                        c.threshold == 2) && restored.destinationState == end && restored.duration == .37f,
                    "Float interval pair did not restore the guarded integer transition");
                Check(nested.entryTransitions.Single().conditions.Single().mode == AnimatorConditionMode.Equals &&
                    root.anyStateTransitions.Single().conditions.Single().threshold == 1 &&
                    root.GetStateMachineTransitions(nested).Single().conditions.Single().threshold == 3,
                    "Integer equality was not restored on machine transitions");
                Undo.PerformUndo();
                Check(start.transitions.Length == 2 && start.transitions.All(t => t) &&
                    controller.parameters[0].type == AnimatorControllerParameterType.Float, "Undo rejoin");
                Undo.PerformRedo();
                Check(start.transitions.Length == 1 && start.transitions[0], "Redo rejoin");
                ControllerEditor.ConvertParameter(controller, "N", AnimatorControllerParameterType.Float);
                start.transitions[1].duration = .19f;
                ControllerEditor.ConvertParameter(controller, "N", AnimatorControllerParameterType.Int);
                Check(start.transitions.Length == 2 && start.transitions[1].duration == .19f,
                    "Conversion merged transitions with different timing");
                Undo.PerformUndo();
                start.transitions[1].duration = .37f;
                var clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, folder + "/Test.anim");
                ControllerEditor.AnimateParameter(clip, controller.parameters[0]);
                foreach (string target in new[] { "Parent/Child", "Absent" })
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(GameObject), "m_IsActive"),
                        AnimationCurve.Constant(0, 1, 1));
                var tree = new BlendTree { blendParameter = "N" };
                AssetDatabase.AddObjectToAsset(tree, controller);
                tree.AddChild(clip);
                start.motion = tree;
                string usage = controller.layers[0].name + " -> " + start.name;
                Check(ControllerEditor.FloatUsage(controller, "N") == usage, "Conversion warning omitted layer or state");
                tree.blendParameterY = "InactiveAxis";
                Check(ControllerEditor.FloatUsage(controller, "InactiveAxis") == null, "Unused 1D axis triggered conversion warning");
                tree.blendType = BlendTreeType.FreeformCartesian2D;
                Check(ControllerEditor.FloatUsage(controller, "InactiveAxis") == usage, "Active 2D axis missed");
                tree.blendType = BlendTreeType.Direct;
                var directChildren = tree.children;
                directChildren[0].directBlendParameter = "DirectWeight";
                tree.children = directChildren;
                Check(ControllerEditor.FloatUsage(controller, "DirectWeight") == usage &&
                    ControllerEditor.FloatUsage(controller, "N") == null, "Direct tree used inactive blend axes");
                tree.blendType = BlendTreeType.Simple1D;
                new GameObject("Parent").transform.parent = avatar.transform;
                new GameObject("Child").transform.parent = avatar.transform.GetChild(0);
                var filtered = EditorUtils.CreateCombinedMask(controller, avatar.transform);
                Check(filtered.GetTransformPathSet().Contains("Parent/Child") && !filtered.GetTransformPathSet().Contains("Absent"), "Hierarchy mask");
                ControllerEditor.AssignMask(controller, 0, filtered, folder, cumulative: true);
                Check(AssetDatabase.GetAssetPath(filtered) == folder + "/" + controller.name + ".mask", "Cumulative mask filename");
                var mask = EditorUtils.CreateMaskForLayer(controller.layers[0], null);
                ControllerEditor.AssignMask(controller, 0, mask, folder);
                Check(AssetDatabase.GetAssetPath(mask) == folder + "/" + controller.layers[0].name + ".mask", "Layer mask filename");
                var originalLayer = controller.layers[0];
                controller.AddLayer("Source");
                var otherLayer = controller.layers[1];
                Check(ControllerEditor.MaskLayerIndex(new[] { otherLayer, originalLayer }, originalLayer.stateMachine) == 1 &&
                    ControllerEditor.MaskLayerIndex(new[] { otherLayer }, originalLayer.stateMachine) == -1 &&
                    ControllerEditor.MaskLayerIndex(new[] { originalLayer, originalLayer }, originalLayer.stateMachine) == -1,
                    "Delayed mask assignment must follow a unique state machine");
                controller.AddLayer("Synced");
                var layers = controller.layers;
                layers[2].syncedLayerIndex = 1;
                controller.layers = layers;
                ControllerEditor.InsertLayer(controller, layers[1], controller, 0);
                AssetDatabase.SaveAssetIfDirty(clip);
                AssetDatabase.SaveAssetIfDirty(controller);
                Check(AssetDatabase.CopyAsset(path, folder + "/Reload.controller"), "Copy converted controller");
                var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/Reload.controller");
                Check(copy.layers.Length == 4 && copy.layers[3].syncedLayerIndex == 2, "Remap synced layer");
                Check(copy.layers[0].avatarMask.GetTransformPathSet().IsSupersetOf(new[] { "Parent/Child", "Absent" }), "Persistent generic mask");
                root = copy.layers[0].stateMachine;
                nested = root.stateMachines.Single().stateMachine;
                var edges = nested.states.Single(x => x.state.name == "Start").state.transitions;
                Check(edges.Length == 2 && edges.All(e => e.destinationState.name == "End" && e.duration == .37f &&
                    e.conditions.Any(c => c.parameter == "Guard")) &&
                    edges[0].conditions.Last().mode == AnimatorConditionMode.Less &&
                    edges[1].conditions.Last().mode == AnimatorConditionMode.Greater, "Persisted split and guard");
                Check(new AnimatorTransitionBase[] { nested.entryTransitions.Single(), root.anyStateTransitions.Single(),
                    root.GetStateMachineTransitions(nested).Single() }.All(e => e.conditions.Count(c => c.parameter == "N") == 2), "Machine conversions");
                Check(AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "N")).Evaluate(0) == 2, "Animate default");
                ControllerEditor.ConvertParameter(copy, "Guard", AnimatorControllerParameterType.Int);
                Check(edges[0].conditions.Any(c => c.parameter == "Guard" && c.mode == AnimatorConditionMode.Equals && c.threshold == 1), "Bool to int");
                ControllerEditor.ConvertParameter(copy, "Guard", AnimatorControllerParameterType.Trigger);
                Check(edges[0].conditions.Any(c => c.parameter == "Guard" && c.mode == AnimatorConditionMode.If), "Int to trigger");
                var hits = TransitionSearch.Find(copy, "guard").Select(row => row.edge).ToArray();
                Check(hits.Length == 2, "Filtered nested transitions");
                TransitionSearch.Apply(hits, true, null, null);
                Check(edges.All(e => e.mute && e.duration == .37f) && !root.anyStateTransitions.Single().mute, "Selective transition edit");
                var imported = copy.layers[1].stateMachine;
                var found = ClipFolderImport.Scan(folder, imported);
                Check(found.Contains(clip), "Find animation in folder");
                ClipFolderImport.Import(copy, imported, new[] { clip, clip }, true);
                Check(imported.states.Length == 1 && imported.anyStateTransitions.Single().conditions.Length == 1 &&
                    !ClipFolderImport.Scan(folder, imported).Contains(clip), "Duplicate-safe import");
                ControllerEditor.RewriteParameters(imported, n => n == "N" ? "Renamed" : n, false, new HashSet<string> { "N" });
                var renamed = (AnimationClip)imported.states.Single().state.motion;
                Check(renamed != clip && AnimationUtility.GetEditorCurve(renamed, EditorCurveBinding.FloatCurve("", typeof(Animator), "Renamed")).Evaluate(0) == 2 &&
                    AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "N")) != null, "Animated rename isolation");
                Debug.Log("Transition search, folder import and animated rename passed");
                Debug.Log("Layer mask, insertion, animation and conversion round trip passed");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(avatar);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        // Invoke in a disposable project without -quit so Unity can repaint.
        public static void CheckPreviewStorage()
        {
            var prior = Selection.objects;
            try
            {
                CheckIgnoreCleanup();
                CheckPreviewPersistence();
                CheckPreviewSceneSave();
            }
            finally { Selection.objects = prior; }
        }

        static void CheckIgnoreCleanup()
        {
            var owner = new GameObject("Ignore cleanup");
            try
            {
                Transform Child(Transform parent)
                {
                    var child = new GameObject("Child").transform;
                    child.SetParent(parent, false);
                    return child;
                }
                var bone = owner.AddComponent<VRCPhysBone>();
                var root = bone.rootTransform = Child(owner.transform);
                var branch = Child(root);
                var nested = Child(branch);
                var sibling = Child(root);
                var outside = Child(owner.transform);
                var original = new[] { null, nested, sibling, outside, root, branch, owner.transform };
                bone.ignoreTransforms = new List<Transform>(original);
                var prune = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "PruneIgnoredTransforms");
                bool Run() => (bool)prune.Invoke(null, new object[] { bone });
                Undo.IncrementCurrentGroup();
                var editorType = prune.DeclaringType;
                var selection = AccessTools.Field(editorType, "selectedPhysBones");
                var previous = selection.GetValue(null);
                var setTool = AccessTools.Method(editorType, "SetToolMode");
                try
                {
                    selection.SetValue(null, new[] { bone });
                    setTool.Invoke(null, new object[] { 2, true });
                    setTool.Invoke(null, new object[] { 4, false });
                    Check(bone.ignoreTransforms.Count == original.Length, "Inactive inspector toggle pruned the ignore list");
                    setTool.Invoke(null, new object[] { 4, true });
                    Check(bone.ignoreTransforms.SequenceEqual(new[] { sibling, branch }), "Switching tools did not finish Ignore Selection");
                }
                finally
                {
                    AccessTools.Method(editorType, "ExitTool").Invoke(null, null);
                    selection.SetValue(null, previous);
                }
                Check(!Run(), "Ignore cleanup changed a clean list");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                // Undo can deserialize an empty Unity reference as a managed null placeholder.
                Check(bone.ignoreTransforms.Count == original.Length &&
                    bone.ignoreTransforms.Select((item, index) => item == original[index]).All(equal => equal),
                    "Ignore cleanup Undo: " + string.Join(",", bone.ignoreTransforms.Select(item =>
                        item ? item.GetInstanceID().ToString() : "null")));
                Undo.PerformRedo();
                Check(bone.ignoreTransforms.SequenceEqual(new[] { sibling, branch }), "Ignore cleanup Redo");
                Debug.Log("Ignore cleanup preserved independent branches through Undo and Redo");
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        static void CheckPreviewPersistence()
        {
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            var scalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
            var toggle = AccessTools.Method(dynamics, "ToggleTestMode");
            var apply = AccessTools.Method(dynamics, "ApplyPendingChanges");
            bool Testing() => (bool)AccessTools.Field(dynamics, "isTesting").GetValue(null);
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool standalone = string.IsNullOrEmpty(previous.path);
            if (standalone && previous.isDirty) throw new InvalidOperationException("Close unsaved scenes before testing");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, standalone ?
                    UnityEditor.SceneManagement.NewSceneMode.Single : UnityEditor.SceneManagement.NewSceneMode.Additive);
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewPersistence.unity");
            var prefab = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewPersistence.prefab");
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var root = new GameObject("Preview fixture");
                var child = new GameObject("Child");
                child.transform.SetParent(root.transform);
                root.AddComponent<VRCPhysBone>().pull = .1f;
                var childBone = child.AddComponent<VRCPhysBone>();
                childBone.pull = .2f;
                childBone.gravityCurve = new AnimationCurve(
                    new Keyframe(0, 1, 0, -.5f, .25f, .4f) { weightedMode = WeightedMode.Out },
                    new Keyframe(.493f, .3f), new Keyframe(.502f, .9f), new Keyframe(1, 1))
                    { postWrapMode = WrapMode.PingPong };
                child.AddComponent<VRCPhysBoneCollider>();
                var sibling = new GameObject("Child");
                sibling.transform.SetParent(root.transform);
                sibling.AddComponent<VRCPhysBoneCollider>();
                PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefab, InteractionMode.AutomatedAction);
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path), "Save preview fixture");
                var originals = root.GetComponentsInChildren<VRCPhysBone>();
                Selection.activeGameObject = root;
                toggle.Invoke(null, null);
                var map = (System.Collections.IDictionary)AccessTools.Field(dynamics, "originalToClone").GetValue(null);
                var clones = originals.Select(bone => (VRCPhysBone)map[bone]).ToArray();
                void Drag(float value, bool single) => scalar.Invoke(null, new object[] { clones, clones[0], "pull", value, 0f, 1f, true, single });
                Drag(.42f, false);
                var dirty = (System.Collections.IDictionary)AccessTools.Field(dynamics, "cloneHasUnappliedChanges").GetValue(null);
                Check(clones.All(clone => (bool)dirty[clone]), "Scene drag was not registered for Apply");
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                apply.Invoke(null, new object[] { new UnityEngine.Object[] { clones[0] } });
                Check(originals[0].pull == .42f && originals[1].pull == .2f, "Selected preview Apply");
                Check(scene.isDirty, "Selected Apply left the original scene clean");
                Check(!(bool)dirty[clones[0]] && (bool)dirty[clones[1]], "Apply cleared another target");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(originals[0].pull == .1f && clones[0].pull == .42f, "Undo must revert only the saved pull");
                Check(clones.All(clone => (bool)dirty[clone]), "Undo left Apply disabled for a changed clone");
                Undo.PerformRedo();
                Check(originals[0].pull == .42f && !(bool)dirty[clones[0]] && (bool)dirty[clones[1]],
                    "Redo did not restore the selected Apply flags");
                Debug.Log("Preview selected Apply Undo and Redo restored pending edits");
                Drag(.73f, true);
                // This edit to the original must survive a later Apply All to the same component.
                using (var changed = new SerializedObject(originals[1]))
                {
                    changed.FindProperty("radius").floatValue = .19f;
                    var links = changed.FindProperty("colliders");
                    links.arraySize = 1;
                    links.GetArrayElementAtIndex(0).objectReferenceValue = sibling.GetComponent<VRCPhysBoneCollider>();
                    changed.ApplyModifiedProperties();
                }
                var cloneRoot = clones[0].transform;
                var shapes = cloneRoot.GetComponentsInChildren<VRCPhysBoneCollider>(true);
                Check(shapes.Length == 2 && shapes.All(c => !c.rootTransform), "Expected two unset shape roots");
                Undo.IncrementCurrentGroup();
                AccessTools.Method(dynamics, "SetShapeRootsToSelf").Invoke(null, new object[] { shapes });
                Check(shapes.All(c => c.rootTransform == c.transform && (bool)dirty[c]), "Preview shape roots or dirty flags");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(shapes.All(c => !c.rootTransform), "Multi-shape self root Undo");
                Undo.PerformRedo();
                Check(shapes.All(c => c.rootTransform == c.transform), "Multi-shape self root Redo");
                clones[0].rootTransform = cloneRoot.GetChild(1);
                clones[0].ignoreTransforms = new List<Transform> { cloneRoot.GetChild(0) };
                clones[0].colliders.Clear();
                clones[0].colliders.Add(cloneRoot.GetChild(1).GetComponent<VRCPhysBoneCollider>());
                clones[0].enabled = false;
                apply.Invoke(null, new object[] { null });
                Check(originals[0].pull == .73f && originals[1].pull == .42f, "Repeated preview Apply All");
                Undo.IncrementCurrentGroup();
                var headerChanged = AccessTools.Method(dynamics, "HeaderChanged");
                bool HeaderPending() => (bool)headerChanged.Invoke(null, new object[] { clones[1] });
                bool enabledBefore = clones[1].enabled;
                originals[1].enabled = !enabledBefore;
                Check(!HeaderPending(), "Source-only checkbox change marked preview dirty");
                originals[1].enabled = enabledBefore;
                clones[1].enabled = !enabledBefore;
                Check(HeaderPending(), "Preview header change missed before inspector repaint");
                apply.Invoke(null, new object[] { null });
                Check(originals[1].enabled != enabledBefore && !HeaderPending(), "Apply All missed checkbox-only edit");
                clones[1].enabled = enabledBefore;
                apply.Invoke(null, new object[] { new UnityEngine.Object[] { clones[1] } });
                Check(originals[1].enabled == enabledBefore && !HeaderPending(), "Selected Apply missed checkbox-only edit");
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                Drag(.83f, true);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                bool Pending() => (bool)AccessTools.Property(dynamics, "HasUnappliedTestChanges").GetValue(null);
                Check(clones[0].pull == .73f && !(bool)dirty[clones[0]] && !Pending(), "Undo left a false Apply All prompt");
                Undo.PerformRedo();
                Check(clones[0].pull == .83f && (bool)dirty[clones[0]] && Pending(), "Redo did not restore Apply All");
                Debug.Log("Preview clone Undo and Redo restored Apply All state");

                // Pull was applied earlier. The source now owns a newer value while the
                // preview edits only the curve. Do not reapply that earlier pull.
                using (var sourceEdit = new SerializedObject(originals[1]))
                {
                    sourceEdit.FindProperty("pull").floatValue = .61f;
                    sourceEdit.ApplyModifiedProperties();
                }
                Undo.FlushUndoRecordObjects();
                Check(!(bool)dirty[clones[1]], "Original-only edit enabled preview Apply");
                using (var curveEdit = new SerializedObject(clones[1]))
                {
                    curveEdit.FindProperty("pullCurve").animationCurveValue = AnimationCurve.Linear(0, .15f, 1, .55f);
                    Check(curveEdit.ApplyModifiedProperties(), "External inspector curve edit failed");
                }
                Undo.FlushUndoRecordObjects();
                Check((bool)dirty[clones[1]], "External inspector curve edit did not enable Apply");
                Debug.Log("Preview detected external inspector curve and ignored source-only edits");
                Undo.IncrementCurrentGroup();
                apply.Invoke(null, new object[] { new UnityEngine.Object[] { clones[1] } });
                Check(originals[1].pull == .61f && Mathf.Abs(originals[1].pullCurve.Evaluate(.5f) - .35f) < .001f,
                    "Applying a curve overwrote an earlier applied field");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(originals[1].pull == .61f && (bool)dirty[clones[1]], "Curve Undo lost pending state");
                Undo.PerformRedo();
                Check(originals[1].pull == .61f && !(bool)dirty[clones[1]], "Curve Redo lost field isolation");

                // A temporary collider cannot be written to the prefab. Other edits on
                // that component must still get a fresh baseline, including across Undo.
                var temporary = new GameObject("Preview-only collider");
                temporary.transform.SetParent(clones[1].transform);
                var retry = clones[1];
                Check(retry.colliders.Count == 0, "Expected a source-only collider change");
                retry.colliders.Add(temporary.AddComponent<VRCPhysBoneCollider>());
                float gravity = retry.gravity;
                void ChangeGravity(float value) => scalar.Invoke(null,
                    new object[] { clones, retry, "gravity", value, -1f, 1f, true, true });
                void ApplyRetry() => apply.Invoke(null, new object[] { new UnityEngine.Object[] { retry } });
                ChangeGravity(.37f);
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                ApplyRetry();
                Check(originals[1].gravity == .37f && (bool)dirty[retry] &&
                    originals[1].colliders.Single() == sibling.GetComponent<VRCPhysBoneCollider>(),
                    "Partial Apply lost gravity, linked a temporary collider or cleared pending edits");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(originals[1].gravity == gravity && (bool)dirty[retry], "Partial Apply Undo lost pending edits");
                Undo.PerformRedo();
                Check(originals[1].gravity == .37f && (bool)dirty[retry], "Partial Apply Redo lost pending edits");
                ChangeGravity(gravity);
                ApplyRetry();
                Check(originals[1].gravity == gravity && (bool)dirty[retry], "Retry skipped the reverted gravity");
                retry.colliders.Clear();
                ApplyRetry();
                Check(!(bool)dirty[retry] && originals[1].colliders.Single() == sibling.GetComponent<VRCPhysBoneCollider>(),
                    "Resolving a failed reference overwrote a newer source collider");
                UnityEngine.Object.DestroyImmediate(temporary);

                bool SnappedCurve(VRCPhysBone bone)
                {
                    var curve = bone.gravityCurve;
                    return curve.length == 4 && Mathf.Approximately(curve[1].time, .5f) &&
                        Mathf.Approximately(curve[1].value, .2f) && Mathf.Approximately(curve[2].time, .502f) &&
                        Mathf.Approximately(curve[2].value, .9f) && curve[0].weightedMode == WeightedMode.Out &&
                        Mathf.Approximately(curve[0].outWeight, .4f) && Mathf.Approximately(curve[0].outTangent, -.5f) &&
                        curve.postWrapMode == WrapMode.PingPong;
                }
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                AccessTools.Method(scalar.DeclaringType, "ApplyCurveDrag").Invoke(null,
                    new object[] { retry, "gravity", "gravityCurve", .5f, -.1f, -1f, 1f });
                Check(SnappedCurve(retry) && (bool)dirty[retry] && !SnappedCurve(originals[1]),
                    "Snapped gravity edit was lost or leaked before Apply");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(Mathf.Approximately(retry.gravityCurve[1].time, .493f), "Snapped gravity Undo");
                Undo.PerformRedo();
                Check(SnappedCurve(retry) && (bool)dirty[retry], "Snapped gravity Redo");
                ApplyRetry();
                Check(SnappedCurve(originals[1]) && !(bool)dirty[retry], "Snapped gravity Apply");
                toggle.Invoke(null, null);
                Check(!Testing() && !clones[0], "Preview did not stop");
                Check(originals[0].pull == .73f, "Stop changed applied pull to " + originals[0].pull);
                bool dirtyOnStop = scene.isDirty;
                Debug.Log($"After Stop, scene dirty={dirtyOnStop}, pull={originals[0].pull}");
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene), "Save edited prefab overrides");
                if (!standalone) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, standalone ?
                    UnityEditor.SceneManagement.OpenSceneMode.Single : UnityEditor.SceneManagement.OpenSceneMode.Additive);
                var saved = scene.GetRootGameObjects().Single().GetComponentsInChildren<VRCPhysBone>();
                Check(saved[0].pull == .73f && saved[1].pull == .61f &&
                    Mathf.Abs(saved[1].pullCurve.Evaluate(.5f) - .35f) < .001f, "Preview values lost after scene reload");
                Debug.Log("Applying a curve preserved a newer source pull through Undo, Redo and reload");
                var savedRoot = saved[0].transform;
                Check(saved[1].radius == .19f &&
                    saved[1].colliders.Single() == savedRoot.GetChild(1).GetComponent<VRCPhysBoneCollider>(),
                    "Apply All overwrote an unrelated radius or source collider list");
                Check(SnappedCurve(saved[1]), "Snapped gravity key or adjacent tangent lost on reload");
                Debug.Log("Snapped gravity key and adjacent weighted tangent survived Undo, Redo, Apply, Stop and reload");
                Check(saved[1].gravity == gravity, "Partial Apply retry lost gravity on reload");
                Debug.Log("Partial preview Apply, Undo, Redo, retry and reload preserved gravity and source colliders");
                Debug.Log("Concurrent source radius and collider list survived Apply All and reload");
                Check(!saved[0].enabled && saved[0].rootTransform == savedRoot.GetChild(1) &&
                    saved[0].ignoreTransforms.Single() == savedRoot.GetChild(0) &&
                    saved[0].colliders.Single() == savedRoot.GetChild(1).GetComponent<VRCPhysBoneCollider>(),
                    "Preview references or enabled state lost after scene reload");
                var savedShapes = savedRoot.GetComponentsInChildren<VRCPhysBoneCollider>(true);
                Check(savedShapes.Length == 2 && savedShapes.All(c => c.rootTransform == c.transform),
                    "Set to Self did not survive Apply All, Stop and reload");
                Debug.Log("Multi-shape self roots, Undo, Redo and preview reload passed");
                Debug.Log("Preview duplicate sibling references and enabled state passed");
                Check(dirtyOnStop, "Preview changes did not mark the scene dirty before Stop");
                Debug.Log("Preview selected Apply, repeated Apply All, Stop and prefab scene reload passed");
            }
            finally
            {
                if (Testing()) toggle.Invoke(null, null);
                if (standalone)
                    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
                else
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                    if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                }
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.DeleteAsset(prefab);
            }
        }

        static void CheckPreviewSceneSave()
        {
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            var toggle = AccessTools.Method(dynamics, "ToggleTestMode");
            var apply = AccessTools.Method(dynamics, "ApplyPendingChanges");
            var scalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
            bool Testing() => (bool)AccessTools.Field(dynamics, "isTesting").GetValue(null);
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/PreviewSceneSave.unity");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var bone = new GameObject("Bone").AddComponent<VRCPhysBone>();
                var shape = new GameObject("Shape").AddComponent<VRCPhysBoneCollider>();
                var other = new GameObject("External").AddComponent<VRCPhysBoneCollider>();
                var hidden = new GameObject("Initially inactive");
                hidden.SetActive(false);
                bone.pull = .12f;
                bone.colliders.Add(shape);
                bone.colliders.Add(other);
                shape.rootTransform = bone.transform;
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path), "Initial cross-root save");
                Selection.objects = new UnityEngine.Object[] { bone.gameObject, shape.gameObject, hidden };
                toggle.Invoke(null, null);
                var map = (System.Collections.IDictionary)AccessTools.Field(dynamics, "originalToClone").GetValue(null);
                var clone = (VRCPhysBone)map[bone];
                var clonedShape = (VRCPhysBoneCollider)map[shape];
                bool linked = clone.colliders[0] == clonedShape && clone.colliders[1] == other &&
                    clonedShape.rootTransform == clone.transform;
                Debug.Log($"Preview links collider={clone.colliders[0] == clonedShape} external={clone.colliders[1] == other} root={clonedShape.rootTransform == clone.transform}");
                scalar.Invoke(null, new object[] { new[] { clone }, clone, "pull", .71f, 0f, 1f, true, true });
                apply.Invoke(null, new object[] { null });
                Check(bone.pull == .71f && bone.colliders[0] == shape && bone.colliders[1] == other,
                    "Apply changed original collider links");
                Check(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path), "Save while testing");
                Check(Testing() && clone && !bone.gameObject.activeSelf && !shape.gameObject.activeSelf, "Save interrupted preview");

                // Step synchronously so the SDK cannot drain its queues between assertions.
                clone.enabled = false;
                var manager = AccessTools.Field(dynamics, "testPhysBoneManager").GetValue(null);
                var tick = AccessTools.Method(dynamics, "TickTestSimulation");
                void Step() => tick.Invoke(null, null);
                var additions = (System.Collections.IList)AccessTools.Field(manager.GetType(), "collidersToAdd").GetValue(manager);
                var removals = (System.Collections.IList)AccessTools.Field(manager.GetType(), "collidersToRemove").GetValue(manager);
                Step();
                Check(additions.Contains(clonedShape), "Preview did not register the collider");
                clonedShape.enabled = false;
                Step();
                Check(!additions.Contains(clonedShape) && removals.Count == 1, "Disabled collider stayed registered");
                clonedShape.enabled = true;
                Step();
                Check(additions.Contains(clonedShape) && removals.Count == 0, "Collider did not rejoin preview");
                UnityEngine.Object.DestroyImmediate(clonedShape);
                Step();
                Step();
                Check(additions.Count == 0 && removals.Count == 1 && shape && Testing(),
                    "Destroyed preview collider did not queue exactly one removal");
                Debug.Log("Preview collider disable, re-enable and deletion queued one removal");
                toggle.Invoke(null, null);
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                var roots = scene.GetRootGameObjects().ToDictionary(go => go.name);
                Debug.Log("Saved preview roots " + string.Join(", ", roots.Select(p => p.Key + "=" + p.Value.activeSelf)));
                Check(roots.Count == 4 && roots["Bone"].activeSelf && roots["Shape"].activeSelf &&
                    roots["External"].activeSelf && !roots["Initially inactive"].activeSelf, "Preview leaked temporary activation state into scene");
                var saved = roots["Bone"].GetComponent<VRCPhysBone>();
                Check(saved.pull == .71f && saved.colliders[0] == roots["Shape"].GetComponent<VRCPhysBoneCollider>() &&
                    saved.colliders[0].rootTransform == saved.transform && saved.colliders[1] == roots["External"].GetComponent<VRCPhysBoneCollider>(),
                    "Save lost applied value or reference");
                Check(linked, "Cross-root preview links still point to deactivated originals");
                Debug.Log("Preview cross-root references, external collider and active-session scene save passed");
            }
            finally
            {
                if (Testing()) toggle.Invoke(null, null);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                if (scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                AssetDatabase.DeleteAsset(path);
            }
        }

        public static void RunWindows() => Start(EditorApplication.Exit);

        public static void Start(Action<int> complete)
        {
            try { CheckPreviewPersistence(); CheckPreviewSceneSave(); }
            catch (Exception ex) { Debug.LogException(ex); complete(1); return; }
            SettingsPersistence.suppressSave = true;
            int errors = 0;
            var messages = new HashSet<string>();
            Application.LogCallback capture = (message, trace, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                {
                    errors++;
                    messages.Add(message.Split('\n')[0]);
                }
            };
            Application.logMessageReceived += capture;
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/WindowSmoke.controller");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var state = machine.AddState("Test");
            var other = machine.AddState("Other");
            other.tag = "Existing,ce_Note Sticky";
            Check(ControllerEditor.StyleTag(other.tag) == "ce_Note Sticky" &&
                ControllerEditor.WithStyle(other.tag, "ce_Big") == "Existing,ce_Big" &&
                ControllerEditor.WithStyle(other.tag, "") == "Existing", "Preserve non-style tags");
            var expected = new[] { (100,100), (100,100), (200,200), (100,40), (40,40), (80,80), (400,80), (20,20), (10,10) };
            for (int i = 0; i < expected.Length; i++)
            {
                var style = HarmonyPatchManager.TaggedStyle("ce_" + ControllerEditor.StateStyleNames[i], new GUIStyle());
                Check(style.fixedWidth == expected[i].Item1 && style.fixedHeight == expected[i].Item2, "State style dimensions");
            }
            var transition = state.AddTransition(other);
            controller.AddParameter("Test", AnimatorControllerParameterType.Bool);
            transition.AddCondition(AnimatorConditionMode.If, 0, "Test");
            var driver = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
            state.AddStateMachineBehaviour(AnimatorTypeCache.TrackingControlType);
            other.AddStateMachineBehaviour(AnimatorTypeCache.TrackingControlType);
            var otherDriver = other.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
            foreach (var behaviour in new[] { driver, otherDriver })
            {
                using var serialized = new SerializedObject(behaviour);
                var entries = serialized.FindProperty("parameters");
                entries.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    var entry = entries.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("name").stringValue = (i == 0) == (behaviour == driver) ? "Test" : "Other";
                    entry.isExpanded = true;
                }
                serialized.ApplyModifiedProperties();
            }
            // The SDK performs this global lookup on inspector creation. Report
            // unrelated controller diagnostics separately before opening windows.
            var projectErrors = new List<string>();
            void CaptureProjectError(string message, string trace, LogType type)
            {
                if (type == LogType.Error && message.StartsWith("BlendTree ", StringComparison.Ordinal)
                    && message.Contains("does not exist.") && trace.Contains("FindStateMachineBehaviourContext")
                    && !message.Contains(controller.name))
                    projectErrors.Add(message);
            }
            Application.logMessageReceived += CaptureProjectError;
            try { AnimatorController.FindStateMachineBehaviourContext(driver); }
            finally { Application.logMessageReceived -= CaptureProjectError; }
            errors -= projectErrors.Count;
            foreach (string message in projectErrors.Distinct())
            {
                messages.Remove(message.Split('\n')[0]);
                Debug.Log("Project diagnostic " + message);
            }
            Debug.Log($"SDK lookup reported {projectErrors.Count} external BlendTree parameter errors");
            var settings = EditorSettings.Instance;
            settings.editingController.value = settings.editingStates.value = settings.editingTransitions.value = true;
            settings.showStateSettings.value = settings.showVRCDrivers.value = settings.showVRCTracking.value = true;
            settings.cosmeticGraphActive.value = settings.cosmeticNodesActive.value = settings.cosmeticTransitionsActive.value = true;
            var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
            var animator = EditorWindow.GetWindow(tool);
            AccessTools.Property(tool, "animatorController").SetValue(animator, controller);
            var editor = ScriptableObject.CreateInstance<ControllerEditor>();
            editor.ShowUtility();
            var audit = ScriptableObject.CreateInstance<ControllerAudit>();
            AccessTools.Field(typeof(ControllerAudit), "controller").SetValue(audit, controller);
            AccessTools.Field(typeof(ControllerAudit), "showAssets").SetValue(audit, true);
            AccessTools.Method(typeof(ControllerAudit), "Refresh").Invoke(audit, null);
            AccessTools.Field(typeof(ControllerAudit), "showDefaults").SetValue(audit,true);
            audit.ShowUtility();
            var prefs = ScriptableObject.CreateInstance<ControllerEditorWindow>();
            prefs.ShowUtility();
            foreach (var name in new[] { "browseLayers", "graphActionsExpanded", "parametersExpanded" })
                AccessTools.Field(typeof(ControllerEditor), name).SetValue(editor, true);
            var requestedScene = Environment.GetEnvironmentVariable("DREAD_TEST_SCENE");
            var originalScene = string.IsNullOrEmpty(requestedScene)
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(requestedScene);
            var components = originalScene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Component>(true)).Where(c => c).ToArray();
            var temporaryScene = string.IsNullOrEmpty(originalScene.path) ? originalScene : UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporaryScene);
            var root = new GameObject("Inspector test");
            var sample = new AnimationClip { name = "Binding test" };
            AssetDatabase.AddObjectToAsset(sample, controller);
            var sampleBinding = EditorCurveBinding.FloatCurve("", typeof(GameObject), "m_IsActive");
            AnimationUtility.SetEditorCurve(sample, sampleBinding, AnimationCurve.Constant(0, 1, 1));
            state.motion = sample;
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
            var animationWindow = EditorWindow.GetWindow<AnimationWindow>();
            ClipBindingEditor.Edit(sample, sampleBinding, root);
            var bindingWindow = EditorWindow.GetWindow<ClipBindingEditor>();
            var unrelated = new GameObject("Physbone Tester");
            var inactive = new GameObject("Inactive fixture");
            inactive.SetActive(false);
            var avatarTools = ScriptableObject.CreateInstance<AvatarTools>();
            var pathsWindow = ScriptableObject.CreateInstance<ControllerBatch>();
            AccessTools.Field(typeof(ControllerBatch), "controller").SetValue(pathsWindow, controller);
            var tableType = AccessTools.TypeByName("DreadScripts.ADOverhaul.DynamicsTable");
            var table = (EditorWindow)ScriptableObject.CreateInstance(tableType);
            var dynamics = AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul");
            void ToggleSimulation() => AccessTools.Method(dynamics, "ToggleTestMode").Invoke(null, null);
            int step = 0;
            double next = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            void Tick()
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + .8;
                try
                {
                    if (step >= 5 && step <= 8)
                    {
                        AccessTools.Field(typeof(AvatarTools),"tab").SetValue(avatarTools,step - 5);
                        avatarTools.Repaint();
                    }
                    switch (step++)
                    {
                        case 0: Selection.activeObject = state; break;
                        case 1:
                            AccessTools.Property(tool, "currentEditor").SetValue(animator,
                                AccessTools.Field(tool, "sParameterTab").GetValue(null));
                            Selection.objects = new UnityEngine.Object[] { state, other };
                            QuickToggleWindow.Open(new[] { state });
                            break;
                        case 2:
                            settings.displayCategoryView.value = settings.displayLayerCompactView.value = true;
                            settings.layerCompactView.value = true;
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 1);
                            AccessTools.Property(tool, "currentEditor").SetValue(animator,
                                AccessTools.Field(tool, "sLayerTab").GetValue(null));
                            Selection.activeObject = transition;
                            break;
                        case 3:
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 2);
                            Selection.activeObject = root;
                            foreach (var name in new[] { "VRCPhysBone", "VRCPhysBoneCollider", "VRCContactReceiver", "VRCContactSender" })
                                root.AddComponent(AccessTools.TypeByName(name));
                            break;
                        case 4:
                            AccessTools.Field(typeof(HarmonyPatchManager), "layerView").SetValue(null, 0);
                            settings.layerCompactView.value = false;
                            var descriptor = root.AddComponent<Descriptor>();
                            AccessTools.Field(typeof(AvatarTools),"avatar").SetValue(avatarTools,descriptor);
                            AccessTools.Field(typeof(AvatarTools),"source").SetValue(avatarTools,controller);
                            AccessTools.Field(typeof(AvatarTools),"destination").SetValue(avatarTools,controller);
                            avatarTools.ShowUtility();
                            pathsWindow.ShowUtility();
                            AccessTools.Field(typeof(ControllerBatch),"layout").SetValue(pathsWindow,true);
                            ((List<ControllerBatch.Plan>)AccessTools.Field(typeof(ControllerBatch),"plans").GetValue(pathsWindow))
                                .Add(ControllerBatch.Arrange(machine));
                            AccessTools.Field(tableType,"avatar").SetValue(table,root);
                            table.ShowUtility();
                            TransitionSearch.Open(controller);
                            Selection.activeObject = state;
                            break;
                        case 5:
                            Selection.activeObject = root;
                            break;
                        case 6:
                            var pb = AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor");
                            AccessTools.Method(pb, "SetPropertyEditTarget").Invoke(null, new object[] { 6 });
                            SceneView.RepaintAll();
                            break;
                        case 7:
                        case 8:
                        case 9:
                        case 10:
                            var componentName = new[] { "VRCPhysBone", "VRCPhysBoneCollider", "VRCContactSender", "VRCContactReceiver" }[step - 8];
                            var real = components.FirstOrDefault(c => c && c.GetType().Name == componentName);
                            if (!real && string.IsNullOrEmpty(requestedScene))
                            {
                                var fixture = new GameObject(componentName + " inspector fixture");
                                fixture.transform.SetParent(root.transform);
                                real = fixture.AddComponent(TypeCache.GetTypesDerivedFrom<Component>().First(t => t.Name == componentName));
                            }
                            Check(real, "Missing inspector fixture " + componentName + " in " + originalScene.path);
                            Selection.activeGameObject = real.gameObject;
                            Debug.Log("Inspecting " + componentName + " in " +
                                (string.IsNullOrEmpty(originalScene.path) ? "temporary scene" : originalScene.path));
                            break;
                        case 11:
                            ClipBindingEditor.Edit(sample, sampleBinding, root, anchor: new Rect(100, 100, 100, 20));
                            break;
                        case 12:
                            Selection.objects = new UnityEngine.Object[] { root, inactive };
                            ToggleSimulation();
                            Check(unrelated && !root.activeSelf, "Simulation isolation");
                            break;
                        case 13:
                            Check((bool)AccessTools.Field(dynamics, "isTesting").GetValue(null), "Simulation stopped");
                            ToggleSimulation();
                            Check(unrelated && root.activeSelf && !inactive.activeSelf, "Restore simulation roots");
                            Debug.Log("Simulation isolation passed");
                            Selection.objects = new UnityEngine.Object[] { root };
                            var joint = new GameObject("Animated joint").transform;
                            joint.SetParent(root.transform, false);
                            var motion = new AnimationClip();
                            AnimationUtility.SetEditorCurve(motion, EditorCurveBinding.FloatCurve("Animated joint",typeof(Transform),"m_LocalPosition.x"),
                                AnimationCurve.Constant(0,1,.25f));
                            ToggleSimulation();
                            var simulated = (Transform)AccessTools.Property(dynamics,"PreviewAvatar").GetValue(null);
                            Check(simulated && simulated != root.transform, "Single simulation clone, sources=" + ((GameObject[])AccessTools.Field(dynamics,"testSourceRoots").GetValue(null)).Length);
                            AccessTools.Field(tableType,"clip").SetValue(table,motion);
                            AccessTools.Field(tableType,"end").SetValue(table,1f);
                            AccessTools.Field(tableType,"playing").SetValue(table,true);
                            AccessTools.Method(tableType,"Tick").Invoke(table,null);
                            Check(Mathf.Approximately(simulated.Find("Animated joint").localPosition.x,.25f) &&
                                joint.localPosition.x == 0, "Playback isolation");
                            AccessTools.Method(tableType,"CaptureGhost").Invoke(table,null);
                            Check(((System.Collections.IList)AccessTools.Field(tableType,"ghost").GetValue(table)).Count > 0, "Ghost capture");
                            AccessTools.Field(tableType,"playing").SetValue(table,false);
                            AccessTools.Field(tableType,"clip").SetValue(table,null);
                            ToggleSimulation();
                            UnityEngine.Object.DestroyImmediate(motion);
                            Debug.Log("Motion sampling and ghost capture passed");
                            Selection.activeObject = null;
                            break;
                        case 14:
                            avatarTools.Close();
                            table.Close();
                            pathsWindow.Close();
                            EditorWindow.GetWindow<TransitionSearch>().Close();
                            QuickToggleWindow.CloseAll();
                            editor.Close();
                            prefs.Close();
                            audit.Close();
                            bindingWindow.Close();
                            animationWindow.Close();
                            animator.Close();
                            UnityEngine.Object.DestroyImmediate(unrelated);
                            UnityEngine.Object.DestroyImmediate(inactive);
                            UnityEngine.Object.DestroyImmediate(root);
                            UnityEngine.SceneManagement.SceneManager.SetActiveScene(originalScene);
                            if (temporaryScene != originalScene) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporaryScene, true);
                            return;
                        default:
                            EditorApplication.update -= Tick;
                            AssetDatabase.DeleteAsset(path);
                            foreach (string message in messages.Take(8)) Debug.Log("Window issue " + message);
                            Debug.Log($"Window smoke finished with {errors} errors");
                            Application.logMessageReceived -= capture;
                            SettingsPersistence.suppressSave = false;
                            if (errors == 0 && complete == (Action<int>)EditorApplication.Exit && Environment.GetEnvironmentVariable("DREAD_TEST_DRAG") == "1")
                                EditorApplication.delayCall += () => AccessTools.Method(
                                    AccessTools.TypeByName("DreadScripts.ControllerEditor.HandleGestureProbe"), "Run").Invoke(null, null);
                            else complete(errors == 0 ? 0 : 1);
                            return;
                    }
                    AccessTools.Field(typeof(ControllerEditorWindow), "selectedTab").SetValue(null, step == 1 ? 0 : 1);
                    AccessTools.Field(typeof(ControllerEditorWindow), "selectedDefaultsTab").SetValue(null, Math.Max(0, step - 2) % 3);
                    AccessTools.Field(typeof(ControllerAudit), "assetTab").SetValue(audit, step % 6);
                    audit.Repaint();
                    prefs.Repaint();
                    editor.Repaint();
                    animator.Repaint();
                }
                catch (Exception ex)
                {
                    EditorApplication.update -= Tick;
                    Application.logMessageReceived -= capture;
                    SettingsPersistence.suppressSave = false;
                    Debug.LogException(ex);
                    complete(1);
                }
            }
        }

        public static void Run()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/DefaultsSmoke.controller");
            SettingsPersistence.suppressSave = true;
            EditorWindow window = null;
            try
            {
                var settings = EditorSettings.Instance;
                settings.useLayerDefaults.value = settings.useTransitionDefaults.value = settings.useStateDefaults.value = true;
                settings.defaultLayerWeight.Value = .37f;
                settings.defaultTransition = null;
                ControllerEditorWindow.RebuildTransitionSerializedObject();
                settings.defaultTransition.hasExitTime = false;
                settings.defaultTransition.duration = .125f;
                settings.defaultTransition.canTransitionToSelf = false;
                settings.defaultState = new AnimatorState { writeDefaultValues = false, speed = 2f };
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                var tool = Type.GetType("UnityEditor.Graphs.AnimatorControllerTool, UnityEditor.Graphs");
                window = EditorWindow.GetWindow(tool);
                AccessTools.Property(tool, "animatorController").SetValue(window, controller);
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                var layer = controller.layers[1];
                Check(layer.defaultWeight == .37f, "Layer weight");
                var layerViewType = Type.GetType("UnityEditor.Graphs.LayerControllerView, UnityEditor.Graphs", true);
                var layerPanel = AccessTools.Field(tool, "m_LayerEditor").GetValue(window);
                var scrollField = AccessTools.Field(layerViewType, "m_LayerScroll");
                var addedScroll = (Vector2)scrollField.GetValue(layerPanel);
                Check(addedScroll.y > 0, "New layer did not scroll into view");
                AccessTools.Method(layerViewType, "ResetUI").Invoke(layerPanel, null);
                Check((Vector2)scrollField.GetValue(layerPanel) == addedScroll, "Layer reset lost scroll position");
                var toolbarHooks = Harmony.GetPatchInfo(AccessTools.DeclaredMethod(layerViewType, "OnToolbarGUI"));
                var rowHooks = Harmony.GetPatchInfo(AccessTools.DeclaredMethod(layerViewType, "OnDrawLayer"));
                bool Ours(Patch patch) => patch.PatchMethod.DeclaringType == typeof(HarmonyPatchManager);
                Check(!toolbarHooks.Prefixes.Any(Ours) && toolbarHooks.Postfixes.Count(Ours) == 1,
                    "Draw toolbar only after Unity reserves its add button");
                Check(rowHooks.Prefixes.Count(Ours) == 1 &&
                    rowHooks.Prefixes.Single(Ours).owner != "com.dreadscripts.controllereditor.tool",
                    "One layer index hook with independent ownership");
                Check(!rowHooks.Prefixes.Single(Ours).PatchMethod.GetParameters()[0].ParameterType.IsByRef,
                    "Layer index must not move the native row");
                Debug.Log("Animator layer toolbar and index hooks passed");
                settings.defaultState.name = "Custom State";
                var gui = AccessTools.Property(tool, "activeGraphGUI").GetValue(window);
                AccessTools.Method(gui.GetType(), "AddStateEmptyCallback").Invoke(gui, new object[] { Vector2.zero });
                var machine = (AnimatorStateMachine)AccessTools.Property(gui.GetType(), "activeStateMachine").GetValue(gui);
                var state = machine.states[0].state;
                Check(!state.writeDefaultValues && state.speed == 2f && state.name == "Custom State", "State defaults");
                AccessTools.Method(gui.GetType(), "AddStateEmptyCallback").Invoke(gui, new object[] { new Vector2(127, -64) });
                var secondEmpty = machine.states[1];
                Check(secondEmpty.state.name.StartsWith("Custom State") && secondEmpty.state.name != state.name &&
                    secondEmpty.position == new Vector3(130, -60, 0), "Unique empty state name and grid placement");
                machine.RemoveState(secondEmpty.state);
                Debug.Log("Animator unique empty state names and grid placement passed");
                var other = machine.AddState("Other");
                Check(other.speed == 1f, "Programmatic creation changed");
                var node = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.StateNode, UnityEditor.Graphs");
                var a = ScriptableObject.CreateInstance(node);
                var b = ScriptableObject.CreateInstance(node);
                AccessTools.Field(node, "state").SetValue(a, state);
                AccessTools.Field(node, "state").SetValue(b, other);
                AccessTools.Field(node, "graphGUI").SetValue(a, gui);
                AccessTools.Method(node, "Connect").Invoke(a, new object[] { b, null });
                var edge = state.transitions[0];
                Check(!edge.hasExitTime && edge.duration == .125f && edge.destinationState == other &&
                    edge.canTransitionToSelf, "State node connection did not enable self transitions");
                var anyNode = Type.GetType("UnityEditor.Graphs.AnimationStateMachine.AnyStateNode, UnityEditor.Graphs", true);
                var anySource = ScriptableObject.CreateInstance(anyNode);
                var exit = ScriptableObject.CreateInstance(
                    Type.GetType("UnityEditor.Graphs.AnimationStateMachine.ExitNode, UnityEditor.Graphs", true));
                try
                {
                    AccessTools.Field(anyNode, "graphGUI").SetValue(anySource, gui);
                    AccessTools.Method(anyNode, "Connect").Invoke(anySource, new object[] { b, null });
                    var anyEdge = machine.anyStateTransitions.Single();
                    Check(!anyEdge.canTransitionToSelf && !settings.defaultTransition.canTransitionToSelf &&
                        anyEdge.destinationState == other && anyEdge.duration == .125f,
                        "Any State lost the template self transition setting");
                    var originalFlags = anyEdge.hideFlags;
                    ControllerEditor.CopyTransitionSettings(settings.defaultTransition, anyEdge);
                    Check(anyEdge.hideFlags == originalFlags && anyEdge.destinationState == other,
                        "Pasting temporary defaults must preserve transition ownership and destination");
                    machine.RemoveAnyStateTransition(anyEdge);
                    AccessTools.Method(node, "Connect").Invoke(a, new object[] { exit, null });
                    var exitEdge = state.transitions.Single(t => t.isExit);
                    Check(exitEdge.canTransitionToSelf && exitEdge.duration == .125f,
                        "State to Exit connection did not enable self transitions");
                    state.RemoveTransition(exitEdge);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(anySource);
                    UnityEngine.Object.DestroyImmediate(exit);
                }
                Debug.Log("State node Connect and Any State template self transition checks passed");
                Check(HarmonyPatchManager.ArrowOffset(new Vector3(400, 0), 1) == new Vector3(100, 0) &&
                    HarmonyPatchManager.ArrowOffset(new Vector3(0, 100), -1) == new Vector3(0, -30),
                    "Transition arrow stays outside nodes");
                ControllerEditor.MoveAnyTransitions(machine, machine, new[] { edge }, null);
                Check(machine.anyStateTransitions.Contains(edge) && !state.transitions.Contains(edge), "Move to Any State");
                ControllerEditor.MoveAnyTransitions(machine, machine, new[] { edge }, state);
                Check(!machine.anyStateTransitions.Contains(edge) && state.transitions.Contains(edge) &&
                    edge.destinationState == other, "Move from Any State");
                Check(ControllerAudit.IsReferenced(controller, state), "Protect referenced sub-assets");
                Check(ControllerEditor.Related(machine, new[] { state, other }, true, true).Contains(edge), "Shared transitions");
                Check(ControllerEditor.Related(machine, new[] { other }, true, false).Contains(edge), "Incoming transitions");
                Check(ControllerEditor.Related(machine, new[] { state }, false, true).Contains(edge), "Outgoing transitions");
                var packed = ControllerEditor.Pack(machine, new[] { other });
                Check(packed.states.Single().state == other && edge.destinationState == other, "Pack state with incoming transition");
                Check(ControllerEditor.CanUnpack(machine, machine, packed), "Unpack enabled");
                ControllerEditor.Unpack(machine, machine, packed);
                Check(machine.states.Any(c => c.state == other) && edge.destinationState == other, "Unpack state");
                var sourceDriver = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
                using (var so = new SerializedObject(sourceDriver))
                {
                    var entries = so.FindProperty("parameters");
                    entries.arraySize = 2;
                    entries.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue = "First";
                    entries.GetArrayElementAtIndex(1).FindPropertyRelative("name").stringValue = "Second";
                    entries.GetArrayElementAtIndex(1).FindPropertyRelative("source").stringValue = "First";
                    so.ApplyModifiedProperties();
                    controller.AddParameter("First", AnimatorControllerParameterType.Float);
                    var view = Activator.CreateInstance(Type.GetType("UnityEditor.Graphs.ParameterControllerView, UnityEditor.Graphs"), new object[] { window });
                    AccessTools.Method(view.GetType(), "OnEnable").Invoke(view, null);
                    try
                    {
                        AccessTools.Method(view.GetType(), "RebuildList").Invoke(view, null);
                        var parameterList = (UnityEditorInternal.ReorderableList)AccessTools.Field(view.GetType(), "m_ParameterList").GetValue(view);
                        parameterList.list = (System.Collections.IList)AccessTools.Property(view.GetType(), "activeTree").GetValue(view);
                        var overlay = AccessTools.Property(view.GetType(), "renameOverlay").GetValue(view);
                        AccessTools.Field(overlay.GetType(), "m_UserData").SetValue(overlay, controller.parameters.Length - 1);
                        AccessTools.Field(overlay.GetType(), "m_OriginalName").SetValue(overlay, "First");
                        AccessTools.Field(overlay.GetType(), "m_Name").SetValue(overlay, "Changed");
                        AccessTools.Field(overlay.GetType(), "m_UserAcceptedRename").SetValue(overlay, true);
                        AccessTools.Method(view.GetType(), "RenameEnd").Invoke(view, null);
                    }
                    finally { AccessTools.Method(view.GetType(), "OnDisable").Invoke(view, null); }
                    so.Update();
                    entries = so.FindProperty("parameters");
                    Check(entries.GetArrayElementAtIndex(0).FindPropertyRelative("name").stringValue == "Changed" &&
                        entries.GetArrayElementAtIndex(1).FindPropertyRelative("source").stringValue == "Changed" &&
                        entries.GetArrayElementAtIndex(1).FindPropertyRelative("name").stringValue == "Second", "Parameter driver rename");
                    controller.RemoveParameter(controller.parameters.Length - 1);
                    Debug.Log("Animator rename updated driver targets and copy sources");
                    Check(ControllerEditor.DriverRows(new[] { entries }, false).Last().label == "Second", "Driver lookup");
                    entries.MoveArrayElement(1, 0);
                    Check(ControllerEditor.DriverRows(new[] { entries }, false).First().label == "Second", "Driver order");
                    entries.GetArrayElementAtIndex(1).FindPropertyRelative("name").stringValue = "Second";
                    Check(!ControllerEditor.DriverRows(new[] { entries }, false).Any() && ControllerEditor.DriverRows(new[] { entries }, true).Count() == 2, "Ambiguous driver");
                }
                using (var so = new SerializedObject(sourceDriver))
                {
                    var second = state.AddStateMachineBehaviour(AnimatorTypeCache.ParameterDriverType);
                    using var so2 = new SerializedObject(second);
                    var one = so.FindProperty("parameters");
                    var two = so2.FindProperty("parameters");
                    one.arraySize = 3;
                    two.arraySize = 2;
                    void Name(SerializedProperty list, int i, string name) =>
                        list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue = name;
                    Name(one,0,"A"); Name(one,1,"B"); Name(one,2,"A"); Name(two,0,"B"); Name(two,1,"A");
                    var rows = ControllerEditor.DriverRows(new[] { one, two },true).ToArray();
                    Check(rows.Length == 3 && rows[0].label == "A #1 (2/2 drivers)" && rows[1].label == "A #2 (1/2 drivers)" &&
                        rows[0].entries[1].propertyPath == two.GetArrayElementAtIndex(1).propertyPath &&
                        ControllerEditor.DriverRows(new[] { one, two },false).Single().label == "B", "Driver occurrence alignment");
                    foreach (var entry in rows[1].entries) entry.FindPropertyRelative("value").floatValue = 9;
                    Check(one.GetArrayElementAtIndex(2).FindPropertyRelative("value").floatValue == 9 &&
                        two.GetArrayElementAtIndex(1).FindPropertyRelative("value").floatValue != 9, "Partial driver edit isolation");
                    Debug.Log("Driver occurrence matching and subset edits passed");
                }
                Undo.IncrementCurrentGroup();
                ControllerEditor.PasteBehaviours(Array.Empty<AnimatorState>(), new[] { sourceDriver }, new[] { machine });
                Check(machine.behaviours.Single() != sourceDriver, "Independent machine behaviour");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(machine.behaviours.Length == 0, "Machine behaviour paste Undo");
                ControllerEditor.PasteBehaviours(new[] { other }, new[] { sourceDriver });
                Check(other.behaviours.Single() != sourceDriver, "Independent behaviour");
                using (var so = new SerializedObject(other.behaviours.Single()))
                    Check(so.FindProperty("parameters").arraySize == 2, "Pasted driver parameters");
                // Exercise the actual Animator command with a selected parent category.
                settings.categoryDelimiter.Value = "/";
                settings.displayCategoryView.value = true;
                controller.AddLayer("Wardrobe/Hats/Blue");
                var seed = controller.layers[2];
                seed.AddTag("ordinary");
                seed.AddTag("_category:Outfits/Hats");
                Check(ControllerEditor.LayerCategories(seed, true).SequenceEqual(new[] { "Outfits/Hats" }),
                    "User tags leaked into categories");
                Check(ControllerEditor.InCategory("Wardrobe/Hats", "Wardrobe") &&
                    !ControllerEditor.InCategory("WardrobeExtra", "Wardrobe"), "Category path boundary");
                var nameTree = ControllerEditor.BuildLayerTree(controller.layers, LayerViewViewType.CategoryByName);
                Check(nameTree.children.Last() == nameTree.baseCategoryNode &&
                    nameTree.FindNode("Wardrobe/Hats").layers.Single().layerIndex == 2, "Nested layer identity");
                var tagTree = ControllerEditor.BuildLayerTree(controller.layers, LayerViewViewType.CategoryByTag);
                Check(tagTree.FindNode("Outfits/Hats").layers.Single().layerIndex == 2 &&
                    tagTree.FindNode("ordinary") == null, "Tag tree leaked ordinary tags");
                var paths = new LayerPathNode("Root", "Root", "::", "Base");
                paths.AddLayer("Parent::Child::Item", seed, 2);
                paths.AddLayer("Parent::Other::Item", seed, 2);
                paths.AddLayer("Parent:: ", seed, 2);
                var walked = new List<string>();
                paths.WalkPath("Parent::Child", node => walked.Add(node.CategoryPath));
                Check(walked.SequenceEqual(new[] { "", "Parent", "Parent::Child" }) &&
                    paths.layers.Count == 1 && paths.FindNode("Parent").layers.Count == 1,
                    "Configured separator or duplicate category row");
                void SetPanel(string field, object value) =>
                    AccessTools.Field(typeof(HarmonyPatchManager), field).SetValue(null, value);
                void OpenCategory(int mode, string category)
                {
                    SetPanel("categoryController", controller);
                    SetPanel("categoryMode", mode);
                    SetPanel("layerView", mode);
                    SetPanel("openCategory", category);
                }
                foreach (bool enabled in new[] { false, true })
                {
                    OpenCategory(2, "Outfits/Hats");
                    settings.sortCategoryViewLayers.value = true;
                    settings.displayCategoryView.value = enabled;
                    Check((int)AccessTools.Field(typeof(HarmonyPatchManager), "layerView").GetValue(null) == 0 &&
                        AccessTools.Field(typeof(HarmonyPatchManager), "openCategory").GetValue(null) == null &&
                        !settings.sortCategoryViewLayers.value, "Category toggle retained a stale view or sort");
                }
                OpenCategory(1, "Wardrobe");
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[3].name == "Wardrobe/New Layer" &&
                    controller.layers[4].name.StartsWith("Wardrobe/New Layer") &&
                    controller.layers[3].name != controller.layers[4].name, "Category names and uniqueness");
                OpenCategory(2, "Outfits/Hats");
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[5].HasTag("_category:Outfits/Hats"), "New layer category tag");
                OpenCategory(0, null);
                for (int i = 5; i >= 2; --i) controller.RemoveLayer(i);
                Debug.Log("Nested layer categories, tag isolation and toolbar creation passed");
                AccessTools.Method(tool, "AddLayer").Invoke(window, new object[] { "Native" });
                Check(controller.layers[2].defaultWeight == 0f, "Named layer received toolbar defaults");
                controller.RemoveLayer(2);
                settings.useLayerDefaults.value = false;
                AccessTools.Method(tool, "AddNewLayer").Invoke(window, null);
                Check(controller.layers[2].defaultWeight == 0f, "Disabled layer defaults");
                var nested = machine.AddStateMachine("Nested");
                nested.AddAnyStateTransition(nested.AddState("Nested state"));
                machine.AddStateMachineTransition(nested, other);
                var states = new List<AnimatorState>();
                var any = new List<AnimatorStateTransition>();
                ControllerAudit.Collect(controller, states, any);
                Check(states.Count == 3 && any.Count == 1, "Nested audit");
                var inventory = new ControllerAssetInventory(controller);
                Check(inventory.states.Contains(state) && inventory.transitions.Contains(edge), "Sub-assets");
                Check(!inventory.ForTab(-1).Any() && !inventory.ForTab(6).Any() &&
                    ReferenceEquals(inventory.ForTab(0), inventory.stateMachines) &&
                    ReferenceEquals(inventory.ForTab(1), inventory.states) &&
                    ReferenceEquals(inventory.ForTab(2), inventory.transitions) &&
                    ReferenceEquals(inventory.ForTab(3), inventory.blendTrees) &&
                    ReferenceEquals(inventory.ForTab(4), inventory.behaviours) &&
                    ReferenceEquals(inventory.ForTab(5), inventory.others), "Sub-asset tab dispatch");
                var unknown = new AnimatorGraphReflection.GraphNodeRef();
                Check(!unknown.Node && unknown.nodeResolved, "Unknown graph node resolved as a state machine");
                Debug.Log("Six sub-asset tabs, unselected tab and unknown node fallback passed");
                Undo.IncrementCurrentGroup();
                ControllerAudit.ApplyWriteDefaults(new[] { state }, true);
                Undo.FlushUndoRecordObjects();
                Check(state.writeDefaultValues, "Write Defaults bulk edit");
                Undo.PerformUndo();
                Check(!state.writeDefaultValues, "Write Defaults undo");
                Undo.PerformRedo();
                Check(state.writeDefaultValues, "Write Defaults redo");

                controller.AddParameter("Gate", AnimatorControllerParameterType.Bool);
                edge.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                controller.AddParameter("GestureLeft", AnimatorControllerParameterType.Int);
                edge.AddCondition(AnimatorConditionMode.Equals, 1, "GestureLeft");
                var originalLayer = Array.Find(controller.layers, l => l.stateMachine == machine);
                ControllerEditor.CopySelectedLayers(controller, controller, new[] { originalLayer }, "_2", true);
                var copy = controller.layers[3].stateMachine;
                var copiedEdge = copy.states[0].state.transitions[0];
                Check(copiedEdge.destinationState == copy.states[1].state && copiedEdge.destinationState != other,
                    "Copy destination");
                Check(copiedEdge.conditions[0].parameter == "Gate_2" && edge.conditions[0].parameter == "Gate"
                    && Array.Exists(controller.parameters, p => p.name == "Gate_2"), "Parameter copy");
                Check(copiedEdge.conditions[1].parameter == "GestureLeft" &&
                    !Array.Exists(controller.parameters, p => p.name == "GestureLeft_2"), "Preserve VRChat names during suffix copy");
                Check(copy.stateMachines[0].stateMachine.anyStateTransitions[0].destinationState ==
                    copy.stateMachines[0].stateMachine.states[0].state, "Nested transition copy");
                var outgoing = copy.GetStateMachineTransitions(copy.stateMachines[0].stateMachine);
                Check(outgoing.Length == 1 && outgoing[0].destinationState == copy.states[1].state, "Nested outgoing edge");
                var parentTree = new BlendTree();
                var childTree = new BlendTree();
                parentTree.AddChild(childTree);
                Check(HarmonyPatchManager.ContainsTree(parentTree, childTree, new HashSet<BlendTree>()), "Tree cycle");
                UnityEngine.Object.DestroyImmediate(parentTree);
                UnityEngine.Object.DestroyImmediate(childTree);

                var end = machine.AddState("End");
                ControllerEditor.ConnectStates(new[] { state, other }, new[] { end });
                Check(other.transitions.Length == 1 && state.transitions.Length == 2, "Bulk connect");
                ControllerEditor.Redirect(new[] { edge }, end);
                Check(edge.destinationState == end && edge.conditions[0].parameter == "Gate", "Redirect");
                ControllerEditor.ReverseTransitions(machine, new[] { edge }, true);
                Check(end.transitions[0].destinationState == state &&
                    end.transitions[0].conditions[0].mode == AnimatorConditionMode.IfNot, "Reverse condition");
                ControllerEditor.Replicate(new[] { edge }, new[] { other });
                Check(other.transitions[1].destinationState == end && other.transitions[1].conditions[0].parameter == "Gate",
                    "Replicate conditions");
                var dragDelta = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "NodeDragDelta");
                float Delta(float weight, float movement, bool radius = false) =>
                    (float)dragDelta.Invoke(null, new object[] { .4f, weight, movement, radius });
                Check(Mathf.Approximately(Delta(.5f, .1f), .1f) && Mathf.Approximately(Delta(-.5f, .1f), -.1f),
                    "Curve weight changed scalar drag distance");
                Check(Mathf.Approximately(Delta(.5f, .3f, true), .2f) && Delta(0, .3f, true) == 0,
                    "Radius drag lost absolute value or divided by zero");
                var depthEdit = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "EditCurveAtDepth");
                var curveSource = AnimationCurve.Linear(0, 1, 1, 1);
                curveSource.postWrapMode = WrapMode.PingPong;
                object[] signedArgs = { curveSource, .5f, -1.25f, -1f, 1f, 0f };
                var signedCurve = (AnimationCurve)depthEdit.Invoke(null, signedArgs);
                Check(Mathf.Approximately(signedCurve.Evaluate(.5f), -.25f) && (float)signedArgs[5] == 0 &&
                    signedCurve.postWrapMode == WrapMode.PingPong, "Signed curve edit at zero gravity");
                object[] depthArgs = { curveSource, .5f, .4f, 0f, 1f, .4f };
                var edited = (AnimationCurve)depthEdit.Invoke(null, depthArgs);
                Check(edited.length == 3 && curveSource.length == 2 &&
                    Mathf.Approximately(edited.Evaluate(.5f) * (float)depthArgs[5], .8f) &&
                    Mathf.Approximately(edited.Evaluate(0) * (float)depthArgs[5], .4f), "PhysBone scalar rescaling");
                depthArgs[0] = edited;
                depthArgs[2] = -.6f;
                var replaced = (AnimationCurve)depthEdit.Invoke(null, depthArgs);
                Check(replaced.length == 3 && Mathf.Approximately(replaced.Evaluate(.5f) * (float)depthArgs[5], .2f),
                    "PhysBone replace depth key");
                var nodeWeight = AccessTools.Method(depthEdit.DeclaringType, "GetNodeWeight");
                var singleKey = new AnimationCurve(new Keyframe(.25f, .3f));
                Check((float)nodeWeight.Invoke(null, new object[] { .5f, singleKey, false }) == 1 &&
                    Mathf.Approximately((float)nodeWeight.Invoke(null, new object[] { .5f, singleKey, true }), .3f),
                    "Single-key radius and slider weights");
                AnimationCurve DragCurve(AnimationCurve input, float time) =>
                    (AnimationCurve)depthEdit.Invoke(null, new object[] { input, time, -.1f, 0f, 1f, .5f });
                var seeded = DragCurve(singleKey, .5f);
                Check(singleKey.length == 1 && seeded.length == 3 && seeded[0].value == 1 && seeded[2].value == 1 &&
                    Mathf.Approximately(seeded[1].value, .8f), "Single-key curve edit did not seed both endpoints");
                var closeKeys = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.493f, .3f),
                    new Keyframe(.502f, .9f), new Keyframe(1, 1));
                var snapped = DragCurve(closeKeys, .5f);
                Check(snapped.length == 4 && snapped[1].time == .5f && Mathf.Approximately(snapped[1].value, .24f) &&
                    snapped[2].value == .9f && closeKeys[1].time == .493f, "Drag missed the first nearby key");
                var exact = DragCurve(closeKeys, .502f);
                Check(exact.length == 4 && exact[1].value == .3f && Mathf.Approximately(exact[2].value, .72f),
                    "Drag moved an adjacent key onto an exact key");
                Debug.Log("PhysBone single-key sampling, endpoint seeding and depth snapping passed");
                Debug.Log("PhysBone per-joint curve editing passed");
                CheckGraphCommands();
                CheckMotionOwnership();
                ControllerEditor.CopyStates(controller, machine, machine.states, Array.FindIndex(controller.layers, l => l.stateMachine == machine));
                Check(Unsupported.HasStateMachineDataInPasteboard(), "State clipboard");
                var pasteTo = controller.layers[2].stateMachine;
                Unsupported.PasteToStateMachineFromPasteboard(pasteTo, controller, 2, new Vector3(300, 200));
                Check(pasteTo.states.Length == machine.states.Length, "State paste");
                var firstPaste = pasteTo.states.Select(c => c.state).ToArray();
                Check(Selection.objects.ToHashSet().SetEquals(firstPaste), "Paste selection");
                Unsupported.PasteToStateMachineFromPasteboard(pasteTo, controller, 2, new Vector3(600, 200));
                var repeated = pasteTo.states.Select(c => c.state).ToArray();
                Check(repeated.Length == 2 * firstPaste.Length &&
                    repeated.Select(s => s.name).Distinct().Count() == repeated.Length &&
                    Selection.objects.ToHashSet().SetEquals(repeated.Except(firstPaste)), "Repeat paste selection and names");
                Debug.Log("Animator repeated state paste and selection passed");
                AssetDatabase.SaveAssetIfDirty(controller);
                var fx = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/AvatarFX.controller");
                if (fx)
                {
                    states.Clear();
                    any.Clear();
                    ControllerAudit.Collect(fx, states, any);
                    Check(states.Count > 0, "Avatar FX audit");
                    Debug.Log($"Avatar FX audit found {states.Count} states and {any.Count} Any State transitions");
                }

                var cache = typeof(Editor).Assembly.GetType("UnityEditor.CustomEditorAttributes");
                var lookup = AccessTools.Method(cache, "FindCustomEditorTypeByType");
                foreach (var name in new[] { "PhysBone", "PhysBoneCollider", "ContactSender", "ContactReceiver" })
                {
                    var component = AccessTools.TypeByName("VRC" + name);
                    if (Application.isBatchMode)
                    {
                        var replacement = AccessTools.TypeByName("DreadScripts.ADOverhaul." + name + "Editor");
                        var toggle = AccessTools.Method(replacement, "ToggleEditorOverride");
                        toggle.Invoke(null, null);
                        try
                        {
                            var sdkEditor = (Type)lookup.Invoke(null, new object[] { component, false });
                            Check(sdkEditor?.Name == "VRC" + name + "Editor", $"SDK inspector for {component} was {sdkEditor}");
                        }
                        finally { toggle.Invoke(null, null); }
                    }
                    foreach (bool multi in new[] { false, true })
                    {
                        var inspector = (Type)lookup.Invoke(null, new object[] { component, multi });
                        Check(inspector?.FullName == "DreadScripts.ADOverhaul." + name + "Editor",
                            $"Inspector for {component} (multi={multi}) was {inspector}");
                    }
                }
                Check(AnimatorGraphReflection.GraphAccessors.ActiveStateMachine, "Active graph");
                var editor = EditorWindow.GetWindow<ControllerEditor>();
                Selection.activeObject = state;
                AccessTools.Method(typeof(ControllerEditor), "OnSelectionChange").Invoke(editor, null);
                Check(ControllerEditor.ActiveController == controller, "Controller selection");
                editor.Close();
                EditorWindow.GetWindow<ControllerEditorWindow>().Close();

                Check(DreadScripts.Common.LicenseFooter.BuildMenu(null).GetItemCount() == 2 && DreadScripts.Common.LicenseFooter.BuildMenu(m => { }).GetItemCount() == 2, "Empty hamburger section");
                Check(DreadScripts.Common.LicenseFooter.BuildMenu(m => m.AddItem(new GUIContent("Switch Editor"), false, () => { })).GetItemCount() == 4,
                    "Inspector hamburger section");
                Debug.Log("Hamburger menu standalone and inspector sections passed");
                var root = new GameObject("Dynamics smoke");
                try
                {
                    var collider = AccessTools.TypeByName("VRCPhysBoneCollider");
                    var from = root.AddComponent(collider);
                    var child = new GameObject("Target");
                    child.transform.parent = root.transform;
                    var dropped = new AnimationClip { frameRate = 30 };
                    var outside = new GameObject("Outside");
                    try
                    {
                        child.SetActive(false);
                        Undo.IncrementCurrentGroup();
                        var dropWarnings = new System.Collections.Generic.List<string>();
                        Check(HarmonyPatchManager.AddActiveCurves(dropped, root, new[] { root, child, outside, child }, dropWarnings.Add) == 2,
                            "Drop root, child, foreign and duplicate objects");
                        Check(dropWarnings.Count == 2 && dropWarnings[0].Contains(outside.name) &&
                            dropWarnings[1].Contains(child.name), "Drop warnings did not identify skipped objects");
                        var binding = EditorCurveBinding.FloatCurve("Target", typeof(GameObject), "m_IsActive");
                        var keys = AnimationUtility.GetEditorCurve(dropped, binding).keys;
                        Check(keys.Length == 2 && keys[0].time == 0 && keys[0].value == 0 &&
                            Mathf.Approximately(keys[1].time, 1f / 30) && keys[1].value == 0, "One-frame active curve");
                        child.SetActive(true);
                        Check(HarmonyPatchManager.AddActiveCurves(dropped, root, new[] { child }) == 0 &&
                            AnimationUtility.GetEditorCurve(dropped, binding).Evaluate(0) == 0, "Existing curve overwritten");
                        Undo.PerformUndo();
                        Check(AnimationUtility.GetCurveBindings(dropped).Length == 0, "Drop Undo");
                        Undo.PerformRedo();
                        Check(AnimationUtility.GetCurveBindings(dropped).Length == 2, "Drop Redo");
                        Debug.Log("Animation active curve drop and Undo passed");
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(outside);
                        UnityEngine.Object.DestroyImmediate(dropped);
                    }
                    var to = child.AddComponent(collider);
                    var defaultClip = new AnimationClip();
                    var previousMotion = settings.defaultState.motion;
                    settings.defaultState.motion = defaultClip;
                    var oldMerge = settings.mergeQuickToggle.value;
                    settings.mergeQuickToggle.value = true;
                    var temporary = new AnimatorState { name = "Hat OFF", motion = defaultClip };
                    QuickToggleWindow.Open(new[] { temporary }, new[] { child, child });
                    var toggle = Resources.FindObjectsOfTypeAll<QuickToggleWindow>()[0];
                    Check((Transform)AccessTools.Field(typeof(QuickToggleWindow), "root").GetValue(toggle) == root.transform &&
                        ((List<ComponentQueue>)AccessTools.Field(typeof(QuickToggleWindow), "targets").GetValue(toggle)).Count == 1,
                        "Dropped object root and deduplication");
                    settings.saveFolder.Value = "Assets";
                    toggle.OnCustomConfirm();
                    settings.defaultState.motion = previousMotion;
                    settings.mergeQuickToggle.value = oldMerge;
                    Check(temporary.motion != defaultClip && AnimationUtility.GetCurveBindings(defaultClip).Length == 0,
                        "Quick Toggle modified the default motion");
                    UnityEngine.Object.DestroyImmediate(defaultClip);
                    var generated = AssetDatabase.GetAssetPath(temporary.motion);
                    Check(temporary.motion is AnimationClip && generated.StartsWith("Assets/"), "Generated clip");
                    Check(AnimationUtility.GetCurveBindings((AnimationClip)temporary.motion).Single().path == "Target",
                        "Generated clip must animate the dropped child");
                    var offClip = (AnimationClip)temporary.motion;
                    Check(AnimationUtility.GetEditorCurve(offClip, AnimationUtility.GetCurveBindings(offClip).Single()).Evaluate(0) == 0,
                        "Off state must animate an active child to off");
                    var queue = new ComponentQueue(child);
                    var pose = new AnimationClip();
                    var marker = EditorCurveBinding.FloatCurve("Marker", typeof(GameObject), "m_IsActive");
                    AnimationUtility.SetEditorCurve(pose, marker, new AnimationCurve(new Keyframe(0, 1)));
                    QuickToggleWindow.WriteCurve(pose, root.transform, queue);
                    Check(pose.length == 0 && AnimationUtility.GetCurveBindings(pose).Length == 2,
                        "Merging into a pose must preserve its zero duration");
                    UnityEngine.Object.DestroyImmediate(pose);
                    var fresh = new AnimationClip { frameRate = 30 };
                    QuickToggleWindow.WriteCurve(fresh, root.transform, queue);
                    var curve = AnimationUtility.GetEditorCurve(fresh, AnimationUtility.GetCurveBindings(fresh).Single());
                    Check(curve.length == 2 && Mathf.Approximately(curve.keys[1].time, 1f / 30f),
                        "A new toggle clip must span one frame");
                    UnityEngine.Object.DestroyImmediate(fresh);
                    Debug.Log("Quick Toggle pose duration and 30 fps clip passed");
                    queue.Next(true);
                    Check(queue.ComponentIndex >= 0 && queue.target is Behaviour, "Simple target cycling");
                    queue.Previous(true);
                    Check(queue.ComponentIndex == -1 && queue.PropertyName == "m_IsActive", "Return to object toggle");
                    Debug.Log("Quick Toggle presets, target cycling and default motion protection passed");
                    Debug.Log("Quick Toggle dropped object binding passed");
                    toggle.Close();
                    AssetDatabase.DeleteAsset(generated);
                    UnityEngine.Object.DestroyImmediate(temporary);
                    var clip = new AnimationClip();
                    QuickToggleWindow.WriteCurve(clip, root.transform, new ComponentQueue(child) { value = 0 });
                    var bindings = AnimationUtility.GetCurveBindings(clip);
                    Check(bindings.Length == 1 && bindings[0].path == "Target" && bindings[0].propertyName == "m_IsActive"
                        && AnimationUtility.GetEditorCurve(clip, bindings[0]).Evaluate(0) == 0, "Toggle curve");
                    var moved = bindings[0];
                    moved.path = "Moved";
                    var curveType = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowCurve", true);
                    var nodeType = typeof(AnimationWindow).Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyNode", true);
                    var propertyType = nodeType.Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyPropertyNode", true);
                    var masterType = nodeType.Assembly.GetType("UnityEditorInternal.AnimationWindowHierarchyMasterNode", true);
                    var master = Activator.CreateInstance(masterType);
                    var row = Activator.CreateInstance(propertyType, bindings[0].type, 0, bindings[0].propertyName,
                        bindings[0].path, master, bindings[0], false, "Probe");
                    var curves = Array.CreateInstance(curveType, 1);
                    curves.SetValue(Activator.CreateInstance(curveType, clip, bindings[0], typeof(float)), 0);
                    var rowField = AccessTools.Field(nodeType, "curves");
                    rowField.SetValue(master, curves);
                    rowField.SetValue(row, curves);
                    settings.aw_active.value = settings.aw_enablePropertyEditing.value = true;
                    int CommandCount(params object[] nodes)
                    {
                        var menu = new GenericMenu();
                        HarmonyPatchManager.AnimationPropertyMenu(nodes, true, menu);
                        return menu.GetItemCount();
                    }
                    Check(CommandCount(master) == 0 && CommandCount(row) == 3, "Animation master row owned a property");
                    var unrelated = Array.CreateInstance(curveType, 1);
                    unrelated.SetValue(Activator.CreateInstance(curveType, clip, moved, typeof(float)), 0);
                    rowField.SetValue(master, unrelated);
                    Check(CommandCount(master, row) == 3, "Master row expanded a mixed selection");
                    rowField.SetValue(row, unrelated);
                    Check(CommandCount(row) == 0, "Stale animation row exposed another binding");
                    Debug.Log("Animation master, property and stale row targeting passed");
                    var narrow = HarmonyPatchManager.AnimationDropRects(new Rect(8, 50, 160, 40), 18);
                    var wide = HarmonyPatchManager.AnimationDropRects(new Rect(0, 12, 340, 40), 20);
                    Check(narrow.button == new Rect(-27, 60, 230, 20) && narrow.target == new Rect(0, 84, 160, 36) &&
                        wide.button == new Rect(55, 22, 230, 20) && wide.target == new Rect(0, 46, 340, 40),
                        "Animation drop area drifted from the Add Property button");
                    var screen = new Rect(-1920, 0, 1920, 1080);
                    var anchor = new Rect(-50, 990, 1, 1);
                    Check(EditorUtils.FitPopup(new Rect(-250, 900, 340, 200), anchor, screen) == new Rect(-340, 880, 340, 200) &&
                        EditorUtils.FitPopup(new Rect(100, 200, 340, 200), anchor, screen) == new Rect(-340, 790, 340, 200) &&
                        EditorUtils.FitPopup(new Rect(-760, 50, 340, 200), anchor, screen) == new Rect(-760, 50, 340, 200),
                        "Popup clipped, moved unnecessarily or opened below the display");
                    Check(ClipBindingEditor.MatchesPickerEntry("UnityEngine.MeshRenderer", "renderer", true) &&
                        !ClipBindingEditor.MatchesPickerEntry("UnityEngine.MeshRenderer", "engine", true) &&
                        ClipBindingEditor.MatchesPickerEntry("UnityEngine.MeshRenderer", "UnityEngine.Mesh", true) &&
                        ClipBindingEditor.MatchesPickerEntry("material._Color.r", "color", false),
                        "Picker search matched a hidden namespace or dropped a property segment");
                    var otherBinding = bindings[0];
                    otherBinding.path = "Other";
                    var otherDestination = otherBinding;
                    otherDestination.path = "OtherMoved";
                    AnimationUtility.SetEditorCurve(clip, otherBinding, AnimationCurve.Constant(0, 1, 1));
                    var sources = new[] { bindings[0], otherBinding };
                    Check(!ClipBindingEditor.MoveSelection(clip, sources, new[] { moved, moved }) &&
                        !ClipBindingEditor.MoveSelection(clip, sources, new[] { moved, bindings[0] }) &&
                        AnimationUtility.GetEditorCurve(clip, moved) == null, "Partial binding overwrite");
                    Check(ClipBindingEditor.MoveSelection(clip, sources, new[] { moved, otherDestination }),
                        "Multi-row binding edit");
                    Undo.PerformUndo();
                    Check(AnimationUtility.GetEditorCurve(clip, otherBinding).Evaluate(0) == 1 &&
                        AnimationUtility.GetEditorCurve(clip, bindings[0]).Evaluate(0) == 0, "Multi-row Undo");
                    Undo.PerformRedo();
                    Check(AnimationUtility.GetEditorCurve(clip, otherDestination).Evaluate(0) == 1, "Multi-row Redo");
                    Undo.PerformUndo();
                    var sceneBefore = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                    var rootCount = sceneBefore.rootCount;
                    var previewCount = UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount;
                    var available = ClipBindingEditor.BindingTypes(new EditorCurveBinding[][] { null });
                    Check(available.Contains(typeof(GameObject)) && available.Contains(typeof(Light)) &&
                        available.Contains(typeof(MeshRenderer)), "Unbound type choices");
                    Check(ClipBindingEditor.DiscoverBindings(typeof(Light)).Any(b => b.propertyName == "m_Intensity") &&
                        ClipBindingEditor.DiscoverBindings(typeof(MeshRenderer)).Any(b => b.propertyName == "m_Enabled") &&
                        ClipBindingEditor.DiscoverBindings(typeof(Transform)).Any(b => b.propertyName == "m_LocalPosition.x"),
                        "Unbound animation property discovery");
                    Check(sceneBefore.rootCount == rootCount &&
                        UnityEditor.SceneManagement.EditorSceneManager.previewSceneCount == previewCount, "Binding preview leaked");
                    Debug.Log("Unbound animation type and property discovery passed");
                    Debug.Log("Animation row commands, collision prevention and grouped Undo passed");
                    var flagVariant = EditorCurveBinding.DiscreteCurve(moved.path, moved.type, moved.propertyName);
                    Check(ClipBindingEditor.BindingKey(flagVariant) == ClipBindingEditor.BindingKey(moved),
                        "Discrete flag changed the property identity");
                    Check(!ClipBindingEditor.MoveSelection(clip, sources, new[] { moved, flagVariant }),
                        "Differently flagged destinations must not overwrite one another");
                    Check(ClipBindingEditor.MoveBinding(clip, bindings[0], moved, false), "Move float binding");
                    Check(AnimationUtility.GetEditorCurve(clip, moved).Evaluate(0) == 0, "Float keys");
                    var reference = EditorCurveBinding.PPtrCurve("Target", typeof(MeshRenderer), "m_Materials.Array.data[0]");
                    var material = new Material(Shader.Find("Standard"));
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    var shaderBinding = EditorCurveBinding.FloatCurve("", typeof(MeshRenderer), "material._Color.r");
                    Check(!string.IsNullOrEmpty(HarmonyPatchManager.MaterialLabel(shaderBinding, child)), "Shader property label");
                    var secondMaterial = new Material(Shader.Find("Unlit/Color"));
                    renderer.sharedMaterials = new[] { secondMaterial, material };
                    var properties = ClipBindingEditor.TargetBindings(child.transform, root, shaderBinding, false);
                    Check(properties.Any(b => b.propertyName == "material._Metallic") &&
                        renderer.sharedMaterials.SequenceEqual(new[] { secondMaterial, material }), "Secondary shader bindings");
                    renderer.sharedMaterial = material;
                    UnityEngine.Object.DestroyImmediate(secondMaterial);
                    Debug.Log("Secondary material animation properties passed");
                    AnimationUtility.SetObjectReferenceCurve(clip, reference, new[] { new ObjectReferenceKeyframe { value = material } });
                    var dest = reference;
                    dest.path = "Moved";
                    Check(ClipBindingEditor.MoveBinding(clip, reference, dest, false), "Move object binding");
                    Check(AnimationUtility.GetObjectReferenceCurve(clip, dest)[0].value == material, "Material reference");
                    UnityEngine.Object.DestroyImmediate(material);
                    UnityEngine.Object.DestroyImmediate(clip);
                    var radius = AccessTools.Field(collider, "radius");
                    var transform = AccessTools.Field(collider, "rootTransform");
                    radius.SetValue(from, .23f);
                    transform.SetValue(from, root.transform);
                    transform.SetValue(to, child.transform);
                    var bone = root.AddComponent(AccessTools.TypeByName("VRCPhysBone"));
                    var secondBone = child.AddComponent(bone.GetType());
                    var applyScalar = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "ApplyScalar");
                    var bones = Array.CreateInstance(bone.GetType(), 2);
                    bones.SetValue(bone, 0);
                    bones.SetValue(secondBone, 1);
                    var pull = AccessTools.Field(bone.GetType(), "pull");
                    pull.SetValue(bone, .1f);
                    pull.SetValue(secondBone, .3f);
                    void Drag(float next, bool same, bool single) => applyScalar.Invoke(null,
                        new object[] { bones, bone, "pull", next, 0f, 1f, same, single });
                    Drag(.2f, false, false);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .4f), "Relative drag");
                    Drag(.6f, true, false);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .6f), "Shift drag");
                    Drag(.7f, false, true);
                    Check(Mathf.Approximately((float)pull.GetValue(secondBone), .6f), "Alt drag");
                    var membership = AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.PhysBoneEditor"), "SetMembership");
                    using (var so = new SerializedObject(bone))
                    {
                        var list = so.FindProperty("colliders");
                        foreach (bool include in new[] { true, true, false })
                        {
                            membership.Invoke(null, new object[] { list, to, include });
                            so.ApplyModifiedProperties();
                            Check(list.arraySize == (include ? 1 : 0), "Collider membership");
                        }
                    }
                    using (var original = new SerializedObject(bone))
                    {
                        original.FindProperty("rootTransform").objectReferenceValue = child.transform;
                        foreach (string key in new[] { "ignoreTransforms", "colliders" })
                        {
                            var array = original.FindProperty(key);
                            array.arraySize = 1;
                            array.GetArrayElementAtIndex(0).objectReferenceValue = key == "colliders" ? to : child.transform;
                        }
                        original.ApplyModifiedProperties();
                        var copyMembership = AccessTools.Method(membership.DeclaringType, "CopyMembership");
                        Undo.IncrementCurrentGroup();
                        using (var recipient = new SerializedObject(secondBone))
                        {
                            foreach (string key in new[] { "ignoreTransforms", "colliders" })
                            {
                                copyMembership.Invoke(null, new object[] { bone, bones, key });
                                recipient.Update();
                                var copied = recipient.FindProperty(key);
                                Check(copied.arraySize == 1 && copied.GetArrayElementAtIndex(0).objectReferenceValue ==
                                    original.FindProperty(key).GetArrayElementAtIndex(0).objectReferenceValue,
                                    "Selected source copy failed for " + key);
                            }
                            Undo.FlushUndoRecordObjects();
                            Undo.PerformUndo();
                            recipient.Update();
                            original.Update();
                            foreach (string key in new[] { "ignoreTransforms", "colliders" })
                                Check(recipient.FindProperty(key).arraySize == 0 && original.FindProperty(key).arraySize == 1,
                                    "Membership Undo changed the source or left copied entries in " + key);
                        }
                        var simulationClone = UnityEngine.Object.Instantiate(root);
                        var clone = simulationClone.GetComponent(bone.GetType());
                        pull.SetValue(clone, .41f);
                        AccessTools.Method(AccessTools.TypeByName("DreadScripts.ADOverhaul.ADOverhaul"), "ApplyTestValues")
                            .Invoke(null, new object[] { clone, bone });
                        UnityEngine.Object.DestroyImmediate(simulationClone);
                        original.Update();
                        Check((float)pull.GetValue(bone) == .41f &&
                            original.FindProperty("rootTransform").objectReferenceValue == child.transform &&
                            original.FindProperty("ignoreTransforms").GetArrayElementAtIndex(0).objectReferenceValue == child.transform &&
                            original.FindProperty("colliders").GetArrayElementAtIndex(0).objectReferenceValue == to,
                            "Simulation writeback lost scene references");
                        Debug.Log("Simulation writeback survived clone destruction");
                    }
                    var copier = AccessTools.TypeByName("DreadScripts.ADOverhaul.DynamicsSettingsCopy");
                    AccessTools.Method(copier, "SelectSource").Invoke(null, new object[] { new MenuCommand(from) });
                    AccessTools.Method(copier, "Copy").Invoke(null, new object[] { new MenuCommand(to) });
                    Check((float)radius.GetValue(to) == .23f, $"Collider radius was {radius.GetValue(to)}");
                    Check((Transform)transform.GetValue(to) == child.transform, "Collider root changed");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
                CheckMissingPreviewReferences();
                var wrapper = machine.AddStateMachine("Wrapper");
                var inner = wrapper.AddState(other.name);
                wrapper.defaultState = inner;
                var sub = wrapper.AddStateMachine("Inner");
                var leaf = sub.AddState("Leaf");
                var innerRoute = wrapper.AddStateMachineTransition(sub, inner);
                var enter = state.AddTransition(wrapper);
                var leave = inner.AddExitTransition();
                var outRoute = machine.AddStateMachineTransition(wrapper, other);
                var anyInner = wrapper.AddAnyStateTransition(leaf);
                outRoute.AddCondition(AnimatorConditionMode.If, 0, "Gate");
                Check(!ControllerEditor.CanUnpack(machine, machine, wrapper), "Conditional route guard");
                outRoute.conditions = Array.Empty<AnimatorCondition>();
                ControllerEditor.Unpack(machine, machine, wrapper);
                Check(machine.stateMachines.Any(c => c.stateMachine == sub) &&
                    machine.GetStateMachineTransitions(sub).Contains(innerRoute), "Unpack nested routing");
                Check(inner.name != other.name && enter.destinationState == inner &&
                    !leave.isExit && leave.destinationState == other && machine.anyStateTransitions.Contains(anyInner),
                    "Unpack incoming, exit and Any State links");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(machine.stateMachines.Any(c => c.stateMachine == wrapper) && enter.destinationStateMachine == wrapper &&
                    leave.isExit && wrapper.GetStateMachineTransitions(sub).Contains(innerRoute), "Undo unpack");
                Undo.PerformRedo();
                Check(machine.GetStateMachineTransitions(sub).Contains(innerRoute) && leave.destinationState == other,
                    "Redo unpack");
                int layerIndex = Array.FindIndex(controller.layers, layer => layer.stateMachine == machine);
                var savedPath = AssetDatabase.GenerateUniqueAssetPath("Assets/UnpackPersistence.controller");
                try
                {
                    AssetDatabase.SaveAssetIfDirty(controller);
                    Check(AssetDatabase.CopyAsset(path, savedPath), "Persist unpacked controller");
                    AssetDatabase.ImportAsset(savedPath, ImportAssetOptions.ForceSynchronousImport);
                    var saved = AssetDatabase.LoadAssetAtPath<AnimatorController>(savedPath).layers[layerIndex].stateMachine;
                    var savedSub = saved.stateMachines.Single(c => c.stateMachine.name == sub.name).stateMachine;
                    var savedInner = saved.states.Single(c => c.state.name == inner.name).state;
                    Check(saved.GetStateMachineTransitions(savedSub).Single().destinationState == savedInner &&
                        savedInner.transitions.Single().destinationState.name == other.name &&
                        saved.anyStateTransitions.Any(t => t.destinationState == savedSub.defaultState),
                        "Unpacked routes survive reimport");
                }
                finally { AssetDatabase.DeleteAsset(savedPath); }
                var area = machine.AddStateMachine("Layout");
                var first = area.AddState("First", new Vector3(100, 100));
                var branch = area.AddStateMachine("Branch", new Vector3(300, 200));
                branch.AddState("Inside");
                var route = area.AddStateMachineTransition(branch, first);
                var mixed = ControllerEditor.Pack(area, new[] { first }, branch);
                Check(area.stateMachines.Single().position == new Vector3(200, 150) &&
                    mixed.GetStateMachineTransitions(branch).Contains(route), "Mixed selection pack");
                var movedGroups = area.stateMachines;
                movedGroups[0].position = new Vector3(500, 500);
                area.stateMachines = movedGroups;
                ControllerEditor.Unpack(machine, area, mixed);
                Check(area.states.Single().position == new Vector3(400, 450) &&
                    area.stateMachines.Single().position == new Vector3(600, 550), "Unpack around moved group");
                var simple = area.AddStateMachine("Entry override");
                simple.AddState("Default");
                var chosenEntry = simple.AddState("Explicit entry");
                simple.AddEntryTransition(chosenEntry);
                var incomingEntry = area.states.First().state.AddTransition(simple);
                ControllerEditor.Unpack(machine, area, simple);
                Check(incomingEntry.destinationState == chosenEntry, "Unconditional entry was lost");
                Debug.Log("Batch layer repair, shared folder clip and unconditional entry passed");
                var complex = area.AddStateMachine("Conditional");
                var target = complex.AddState("Target");
                var subgroup = complex.AddStateMachine("Subgroup");
                complex.AddEntryTransition(target).AddCondition(AnimatorConditionMode.If, 0, "Gate");
                Check(!ControllerEditor.CanUnpack(machine, area, complex), "Entry protection");
                ControllerEditor.UnpackContents(area, complex);
                Check(area.states.Any(c => c.state == target) && area.stateMachines.Any(c => c.stateMachine == subgroup),
                    "Unpack contents only");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Check(area.stateMachines.Any(c => c.stateMachine == complex) && complex.entryTransitions.Length == 1 &&
                    complex.states.Single().state == target, "Undo contents-only unpack");
                var externalPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ReferenceProbe.controller");
                try
                {
                    var animation = new AnimationClip { name = "External reference" };
                    AssetDatabase.AddObjectToAsset(animation, controller);
                    AssetDatabase.SaveAssetIfDirty(controller);
                    var consumer = AnimatorController.CreateAnimatorControllerAtPath(externalPath);
                    consumer.layers[0].stateMachine.AddState("Uses clip").motion = animation;
                    AssetDatabase.SaveAssetIfDirty(consumer);
                    AssetDatabase.ImportAsset(externalPath, ImportAssetOptions.ForceSynchronousImport);
                    Check(ControllerAudit.MayReference(externalPath, controller, animation), "External reference guard");
                }
                finally { AssetDatabase.DeleteAsset(externalPath); }
                CheckLayerAndParameterMenus();
                CheckAvatarTools();
                CheckScopedEdits();
                CheckDriverEditing();
                CheckBlendTreeCommands();
                CheckColliderCommands();
                Debug.Log("Controller defaults smoke passed");
            }
            finally
            {
                if (window) window.Close();
                AssetDatabase.DeleteAsset(path);
                SettingsPersistence.suppressSave = false;
            }
        }
    }
}
