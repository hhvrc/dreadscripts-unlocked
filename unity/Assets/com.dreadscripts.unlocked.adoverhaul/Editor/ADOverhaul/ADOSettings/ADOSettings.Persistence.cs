// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
// Historical port notes and mappings are archived at Git revision 306bc36.
// Audit status: UNAUDITED -- recheck against the export before verifying.

using System;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ADOverhaul
{
    internal partial class ADOSettings
    {
        /// <summary>
        /// The EditorPrefs key the whole settings block lives under.
        /// </summary>
        /// <remarks>
        /// The opaque prefix is a base64 blob baked into the shipped build, not something derived at
        /// runtime, so it is reproduced verbatim: change it and every existing installation loses its
        /// settings. Both the 2019 and the 2022 build use this same key. ControllerEditor uses a
        /// different one for its own block.
        /// </remarks>
        private const string prefsKey = "No1lKII9IzcBAbihub6nCg==SettingsJSON";
        /// <summary>
        /// Raised after <see cref="Clear"/> has replaced the settingsInstance, for anything holding derived
        /// state that has to be rebuilt against the new one.
        /// </summary>
        /// <remarks>
        /// Nothing in either shipped build subscribes; it exists as the seam the settings window
        /// would have used. Kept because it is the only notification a caller gets that
        /// <see cref="instance"/> now refers to a different object.
        /// </remarks>
        internal static Action onCleared;
        private static ADOSettings settingsInstance;

        // Only Controller Editor uses additional non-serialized settings entries.
        /// <summary>Saves the current settings as the main entry in EditorPrefs.</summary>
        private static void Serialize() =>
            EditorPrefs.SetString(prefsKey, SettingsPersistence.FormatEntry(SettingsPersistence.MainEntry, JsonUtility.ToJson(instance)));

        /// <summary>Loads the first main settings entry or creates default settings if none are available.</summary>
        private static void Load()
        {
            foreach (var entry in SettingsPersistence.ReadEntries(prefsKey))
            {
                if (entry.name != SettingsPersistence.MainEntry) continue;
                settingsInstance = JsonUtility.FromJson<ADOSettings>(entry.json);
                break;
            }
            settingsInstance ??= new ADOSettings();
        }

        /// <summary>Asks first, then <see cref="Clear"/>.</summary>
        internal static void PromptClear()
        {
            if (EditorUtility.DisplayDialog("Clearing Settings", "Are you sure you want to clear the settings?", "Clear", "Cancel"))
            {
                Clear();
            }
        }

        /// <summary>
        /// Throws the settings away and starts again from the field initialisers, then saves, so the
        /// stored block is replaced rather than merely orphaned.
        /// </summary>
        internal static void Clear()
        {
            settingsInstance = new ADOSettings();

            onCleared?.Invoke();
            SettingsPersistence.Save();
        }
    }
}
