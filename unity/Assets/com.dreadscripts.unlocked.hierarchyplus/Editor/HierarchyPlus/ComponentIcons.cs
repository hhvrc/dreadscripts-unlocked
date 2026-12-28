// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/HierarchyPlus.cs
//
//   CustomLogType -> NOT PORTED, line 14 -- EditorLog uses LogType
//   iconCache -> typeIcons, line 130
//   customIconCache -> customIcons, line 132
//   defaultTextures -> genericScriptIcons, line 134
//   GetGameObjectIconMethod -> NOT PORTED, line 136 -- EditorGUIUtility.GetIconForObject is public in Unity 2022.3
//   gameObjectContent -> gameObjectIcon, line 138
//   missingScriptContent -> missingScriptIcon, line 140
//   defaultContent -> defaultIcon, line 142
//   iconFolderPath -> NOT PORTED, line 144 -- FindIconFolder returns the path
//   DrawIcon -> ForGameObject, line 638
//   GetIcon -> ForComponent, line 669
//   InitializeAll -> Refresh, line 791
//   InitializeIconFolderPath -> FindIconFolder, line 799
//   InitializeSpecialIcons -> Refresh, line 816
//   InitializeCustomIcons -> LoadCustomIcons, line 848
//   CustomLog -> Write, line 866, in EditorLog.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - GameObject icons use the public GetIconForObject. The original only looks for a non-public
//   method, which Unity 2022.3 does not have, so custom GameObject icons never show there.
// - Icons load when the first row is drawn. The original loads them on domain reload, which on the
//   first import can be before the images are imported.
// - The icon folder is found through the assembly definition, so it also works under Assets.
// - Two icons with the same name no longer throw.
//
// NOTES
// Icons in subfolders are found, as in the VRLabs source, which also added most of the icons.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the export and the published 1.1.0 and VRLabs
// HierarchyPlus.cs on 2026-12-28. The differences are listed above.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>Finds the icon and tooltip for a component or GameObject.</summary>
    /// <remarks>
    /// An image in the package's CustomIcons folder named after a component type replaces that type's
    /// icon. The names GameObject, Default and Missing replace the built-in fallbacks.
    /// </remarks>
    internal static class ComponentIcons
    {
        private const string IconFolder = "CustomIcons";

        private static readonly Dictionary<Type, GUIContent> typeIcons = new Dictionary<Type, GUIContent>();
        private static readonly Dictionary<string, GUIContent> customIcons = new Dictionary<string, GUIContent>();
        private static Texture[] genericScriptIcons;
        private static GUIContent gameObjectIcon;
        private static GUIContent missingScriptIcon;
        private static GUIContent defaultIcon;

        internal static void Refresh()
        {
            typeIcons.Clear();
            LoadCustomIcons();

            genericScriptIcons = new[] { "cs Script Icon", "d_cs Script Icon", "dll Script Icon" }
                .Select(name => EditorGUIUtility.IconContent(name)?.image)
                .ToArray();

            gameObjectIcon = CustomOr("GameObject", typeof(GameObject));
            gameObjectIcon.tooltip = "GameObject";
            defaultIcon = CustomOr("Default", typeof(MonoScript));
            missingScriptIcon = new GUIContent(customIcons.TryGetValue("Missing", out GUIContent missing) ? missing : defaultIcon)
            {
                tooltip = "Missing Script"
            };
        }

        internal static GUIContent ForGameObject(GameObject gameObject)
        {
            if (gameObjectIcon == null) Refresh();
            if (!HierarchySettings.Instance.useCustomGameObjectIcon) return gameObjectIcon;

            Texture2D icon = EditorGUIUtility.GetIconForObject(gameObject);
            return icon ? new GUIContent(gameObjectIcon) { image = icon } : gameObjectIcon;
        }

        /// <param name="component">The component, or null for a missing script.</param>
        internal static GUIContent ForComponent(Component component)
        {
            if (gameObjectIcon == null) Refresh();
            if (component == null) return missingScriptIcon;

            Type type = component.GetType();
            if (customIcons.TryGetValue(type.Name, out GUIContent icon)) return icon;
            if (typeIcons.TryGetValue(type, out icon)) return icon;

            Texture2D thumbnail = AssetPreview.GetMiniThumbnail(component);
            if (!thumbnail || genericScriptIcons.Contains(thumbnail))
            {
                // Every type without an icon of its own shares this one, so only the tooltip changes.
                defaultIcon.tooltip = type.Name;
                return defaultIcon;
            }

            icon = new GUIContent(thumbnail, type.Name);
            typeIcons.Add(type, icon);
            return icon;
        }

        private static GUIContent CustomOr(string name, Type fallback) =>
            customIcons.TryGetValue(name, out GUIContent icon)
                ? icon
                : new GUIContent(AssetPreview.GetMiniTypeThumbnail(fallback));

        private static void LoadCustomIcons()
        {
            customIcons.Clear();
            string folder = FindIconFolder();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                EditorLog.HierarchyPlus.Write(
                    $"Custom icons are disabled because the folder \"{folder}\" wasn't found.", LogType.Warning);
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                if (texture) customIcons[texture.name] = new GUIContent(texture, texture.name);
            }
        }

        private static string FindIconFolder()
        {
            // <package>/Editor/DreadScripts.HierarchyPlus.asmdef
            string definition = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(
                typeof(ComponentIcons).Assembly.GetName().Name) ?? string.Empty;
            string[] parts = definition.Replace('\\', '/').Split('/');
            return string.Join("/", parts.Take(Math.Max(0, parts.Length - 2)).Append(IconFolder));
        }
    }
}
