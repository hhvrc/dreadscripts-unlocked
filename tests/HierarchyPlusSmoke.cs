// Copy into the DreadScripts.HierarchyPlus assembly in a disposable Unity project and run
// -batchmode -quit -executeMethod DreadScripts.HierarchyPlus.HierarchyPlusSmoke.Run
// Pass -hplusBlob FILE to write the settings it saves for HierarchyPlusProbe.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    public static class HierarchyPlusSmoke
    {
        private const string Key = "HierarchyPlusSettingsJSON";
        private const string Original =
            "BAQAAB+LCAAAAAAAAAqVk99OwjAUxt+l1wvpIEbdnS6gJMJuuDPElPXAKl1r+mfTEBLvfUufxBa2ADIGLMuabb/v62m/09HDcPy6QhmjFMQwlWLy9QEaRe7bW0G4BRShEehswLgBhdbTAClZJpTGkkuFohVyD9y5CdCiGmcoCjs4QMS/41u8vbr3d7jb6/bWG32/AHFogCsDvDHArQapVyYCKnFYicNKXM/uxhqelPIKOFNwmffCMgovTIDeX0y7hvk9ZsJcpxgQCvRSmYvByUCQGQfq2TrJOeEa6mXq/jFglIVqxpbfW+dYCgOfJuYsXTZAdUgNNgdluGjOIj6QFmgXw+maXdNtto6JhWveFrM90HfpaUedyfKJ5JDM3iE1/ug0QFZDbLWR+VnS200UEXouVf6fqYvz0FiKR8hIwaRVntMNZpyJZWyV9gk8ywLUsdl6+vv9s73/ALFphgoEBAAA";

        public static void Run()
        {
            // EditorPrefs belong to the user, not to this project.
            bool existed = EditorPrefs.HasKey(Key);
            string previous = EditorPrefs.GetString(Key, string.Empty);
            try
            {
                CheckSettings();
                CheckIcons();
                Debug.Log("HierarchyPlus smoke passed");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
            finally
            {
                if (existed) EditorPrefs.SetString(Key, previous);
                else EditorPrefs.DeleteKey(Key);
                if (FindBackup() is string backup) EditorPrefs.DeleteKey(backup);
                HierarchySettings.Load();
            }
        }

        private static void CheckSettings()
        {
            EditorPrefs.DeleteKey(Key);
            HierarchySettings.Load();
            HierarchySettings settings = HierarchySettings.Instance;
            Check(settings.IconsActive && settings.ColorsActive && settings.hiddenIconTypes[0].Value == "MeshFilter", "Defaults");
            settings.rowOddColor.value = settings.rowOddColor;
            settings.enabled.value = true;
            Check(!EditorPrefs.HasKey(Key), "Assigning the same value doesn't save");

            settings.rowColoringOddEnabled.value = true;
            settings.rowOddColor.value = new Color(1, 0, 0, 0.5f);
            settings.rowEvenColor.value = new Color(0, 0, 1, 0.5f);
            settings.guideLinesColor.value = Color.green;
            settings.iconFadedTintColor.value = new Color(1, 0, 1, 0.4f);
            settings.colorOneEnabled.value = true;
            settings.colorOne.value = new Color(0.8f, 1, 0.8f, 1);
            settings.showTransformIcon.value = true;
            settings.showNonBehaviourIcons.value = false;
            settings.alwaysShowIcons.value = false;
            settings.iconBackgroundOverlapOnly.value = false;
            settings.displayDefaultLayerLabel.value = true;
            settings.displayLayerIndex.value = true;
            settings.tagLabelWidth.Value = 60;
            ArrayUtility.Add(ref settings.hiddenIconTypes, new StringSetting("Light [\u00e6]"));
            settings.hiddenIconTypes[1].Value = "Light";

            string blob = EditorPrefs.GetString(Key);
            HierarchySettings.Load();
            HierarchySettings loaded = HierarchySettings.Instance;
            Check(loaded != settings && JsonUtility.ToJson(loaded) == JsonUtility.ToJson(settings), "Settings survive a reload");
            Check(EditorPrefs.GetString(Key) == blob, "Loading doesn't save");

            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-hplusBlob");
            if (index >= 0) File.WriteAllText(arguments[index + 1], blob);

            loaded.rowOddColor.Reset();
            Check(((Color)loaded.rowOddColor).Equals(new Color(0.5f, 0.5f, 1, 0.07f)), "Reset works after loading");

            EditorPrefs.SetString(Key, "damaged");
            HierarchySettings.Load();
            Check(HierarchySettings.Instance.enabled, "Damaged settings fall back to the defaults");
            Check(FindBackup() != null, "Damaged settings are backed up");

            // Saved by the original 1.0.2 DLL with the tool turned off.
            EditorPrefs.SetString(Key, Original);
            HierarchySettings.Load();
            settings = HierarchySettings.Instance;
            Check(!settings.enabled && settings.alwaysShowIcons && settings.tagLabelWidth.Value == 75,
                "Settings from the original load, with defaults for newer ones");
            SettingsPersistence.Save();
            Check(EditorPrefs.GetString(Key) == Original, "A save by another tool leaves the settings alone");
        }

        private static string FindBackup()
        {
            for (int i = 1; i < 10; i++)
            {
                string key = Key + ".Damaged" + (i == 1 ? "" : i.ToString());
                if (EditorPrefs.GetString(key) == "damaged") return key;
            }

            return null;
        }

        private static void CheckIcons()
        {
            ComponentIcons.Refresh();
            GUIContent missing = ComponentIcons.ForComponent(null);
            Check(missing.tooltip == "Missing Script" && missing.image && missing.image.name == "Missing",
                "The custom icon folder was found");

            var gameObject = new GameObject("Icon test", typeof(Light));
            try
            {
                Check(ComponentIcons.ForComponent(gameObject.GetComponent<Light>()).tooltip == "Light", "Built-in icon");
                Texture plain = ComponentIcons.ForGameObject(gameObject).image;
                var icon = (Texture2D)EditorGUIUtility.IconContent("sv_icon_dot3_pix16_gizmo").image;
                EditorGUIUtility.SetIconForObject(gameObject, icon);
                Check(plain && ComponentIcons.ForGameObject(gameObject).image == icon, "Custom GameObject icon");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Failed: " + name);
            Debug.Log("Passed: " + name);
        }
    }
}
