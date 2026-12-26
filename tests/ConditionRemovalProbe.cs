// Stage alongside Controller Editor in the disposable project.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    public static class ConditionRemovalProbe
    {
        public static void Start(Action<int> done)
        {
            var a = new AnimatorStateTransition();
            var b = new AnimatorStateTransition();
            int result = 1;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                a.AddCondition(AnimatorConditionMode.Greater, 1, "A");
                a.AddCondition(AnimatorConditionMode.Greater, 2, "B");
                a.AddCondition(AnimatorConditionMode.Greater, 1, "A");
                b.AddCondition(AnimatorConditionMode.Greater, 8, "A");
                b.AddCondition(AnimatorConditionMode.Greater, 4, "C");
                Undo.IncrementCurrentGroup();
                var row = new ConditionMultiEditor(a, 2);
                row.AddMatch(b, 0);
                row.RemoveFromAll();
                Undo.FlushUndoRecordObjects();
                Check("AB", "C");
                Undo.PerformUndo();
                Check("ABA", "AC");
                Undo.PerformRedo();
                Check("AB", "C");
                Debug.Log("Mixed and duplicate condition removal, Undo and Redo passed");
                result = 0;
            }
            catch (Exception error) { Debug.LogException(error); }
            finally
            {
                Undo.RevertAllDownToGroup(group);
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
            done(result);

            void Check(string expectedA, string expectedB)
            {
                string left = string.Concat(a.conditions.Select(c => c.parameter));
                string right = string.Concat(b.conditions.Select(c => c.parameter));
                if (left != expectedA || right != expectedB)
                    throw new Exception($"Expected {expectedA}/{expectedB}, got {left}/{right}");
            }
        }
    }
}
