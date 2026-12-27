// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Audit status: UNAUDITED

using DreadScripts.Common;
using UnityEditor;
using UnityEditor.AnimatedValues;
using UnityEditorInternal;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal abstract class ContactEditor : Editor
    {
        private readonly LicenseFooter footer = new LicenseFooter();
        private ReorderableList collisionTagList;
        private SerializedProperty collisionTags;

        protected void BeginContactSession(AnimBool[] foldouts)
        {
            ADOverhaul.ResetFoldouts(foldouts, Repaint);
            ADOverhaul.BeginShapeInspectorSession(serializedObject);
        }

        protected void OnDisable()
        {
            ADOverhaul.SetShapeEditOverlayActive(false);
        }

        protected void BeginContactInspector(AnimBool shapeFoldout)
        {
            serializedObject.Update();
            collisionTags = serializedObject.FindProperty("collisionTags");
            collisionTagList = ADOverhaul.CollisionTags(collisionTagList, collisionTags, DrawCollisionTagRow);
            ADOverhaul.WarnIfPreviewContact(targets);
            ADOverhaul.DrawFoldoutBox("Shape", shapeFoldout, null, () =>
                ADOverhaul.DrawShapeProperties(serializedObject, isPhysBoneCollider: false));
        }

        protected void DrawFiltering(AnimBool foldout, System.Action options = null)
        {
            ADOverhaul.DrawFoldoutBox("Filtering", foldout, null, () =>
            {
                ADOverhaul.DrawTargetAvatarSelector();
                ADOverhaul.DrawOptionalField(serializedObject, "contentTypes");
                if (options == null)
                {
                    ADOverhaul.DrawOptionalField(serializedObject, "localOnly");
                    using (new GUILayout.VerticalScope()) collisionTagList.DoLayoutList();
                    return;
                }

                using (new GUILayout.HorizontalScope()) options();
                collisionTagList.DoLayoutList();
            });
        }

        protected void EndContactInspector(GenericMenu.MenuFunction switchEditor)
        {
            serializedObject.ApplyModifiedProperties();
            footer.Draw();
            ADOverhaul.DrawToolHeader(extraMenuItems: menu =>
                menu.AddItem(new GUIContent("Switch Editor"), false, switchEditor));
        }

        private void DrawCollisionTagRow(Rect rect, int index, bool active, bool focused)
        {
            ADOverhaul.DrawCollisionTagElement(collisionTags, rect, index);
        }
    }
}
