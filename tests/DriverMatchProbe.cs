using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Run in disposable projects with the original DLL and with the restored assembly.
public static class DriverMatchProbe
{
    public static void Run()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var editor = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("DreadScripts.ControllerEditor.ControllerEditor")).First(t => t != null);
        var original = editor.GetMethod("CallAnnotation", flags);
        var path = AssetDatabase.GenerateUniqueAssetPath("Assets/DriverComparison.controller");
        try
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Hat", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            var graph = controller.layers[0].stateMachine;
            var states = new List<AnimatorState> { graph.AddState("A"), graph.AddState("B") };
            var type = TypeCache.GetTypesDerivedFrom<StateMachineBehaviour>().Single(t => t.Name == "VRCAvatarParameterDriver");
            using var a = new SerializedObject(states[0].AddStateMachineBehaviour(type));
            using var b = new SerializedObject(states[1].AddStateMachineBehaviour(type));
            var lists = new[] { a.FindProperty("parameters"), b.FindProperty("parameters") };
            if (original != null)
            {
                // The DLL has several obfuscated controller and selection caches. The fixture
                // has only one controller and selection, and exits immediately after the test.
                foreach (var field in editor.GetFields(flags).Where(f => !f.IsInitOnly))
                {
                    if (field.FieldType == typeof(AnimatorController)) field.SetValue(null, controller);
                    if (field.FieldType == typeof(List<AnimatorState>)) field.SetValue(null, states);
                }
            }
            int Count(string name, string mode, float[] left, float[] right)
            {
                for (int i = 0; i < 2; i++)
                {
                    var values = i == 0 ? left : right;
                    lists[i].arraySize = values.Length;
                    for (int j = 0; j < values.Length; j++)
                    {
                        var entry = lists[i].GetArrayElementAtIndex(j);
                        entry.FindPropertyRelative("name").stringValue = name;
                        var op = entry.FindPropertyRelative("type");
                        op.enumValueIndex = Array.IndexOf(op.enumNames, mode);
                        foreach (string field in new[] { "chance", "value", "valueMax" })
                            entry.FindPropertyRelative(field).floatValue = values[j];
                    }
                    lists[i].serializedObject.ApplyModifiedPropertiesWithoutUndo();
                }
                if (original != null)
                {
                    original.Invoke(null, null);
                    var listType = editor.GetMethod("PopAnnotation", flags).ReturnType;
                    return ((IList)editor.GetFields(flags).Single(f => f.FieldType == listType).GetValue(null)).Count;
                }
                var rows = (IEnumerable)editor.GetMethod("MatchingDriverRows", flags)
                    .Invoke(null, new object[] { lists, controller });
                return rows.Cast<object>().Count();
            }
            var one = new[] { 1f };
            var zero = new[] { 0f };
            var counts = new[] {
                Count("Hat", "Set", one, one), Count("Hat", "Set", one, zero),
                Count("Hat", "Random", one, zero), Count("Speed", "Random", one, zero),
                Count("Jump", "Set", one, zero), Count("Hat", "Set", new[] { 1f, 0f }, new[] { 0f, 1f }),
                Count("Hat", "Set", new[] { 1f, 1f }, one)
            };
            Debug.Log("Driver matches " + string.Join(",", counts));
            if (!counts.SequenceEqual(new[] { 1, 0, 0, 0, 1, 2, 1 })) throw new Exception("Driver comparison failed");
        }
        finally { AssetDatabase.DeleteAsset(path); }
    }
}
