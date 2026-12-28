// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   instance -> settingsInstance, line 1436
//   onCleared -> same, line 1438
//   Load -> same, line 1617
//   PromptClear -> same, line 1658
//   Clear -> same, line 1666
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Save is split. Its deferral half (savePending, deferred and the suppress flag at lines
// 1598-1603 and 1622-1625) lives in Common.SettingsPersistence.Save, which raises onSave.
// Serialize is the remaining write and is subscribed by the static constructor in ADOSettings.cs.
// That state is now shared with Controller Editor, so a deferral or suppression opened by either
// tool holds back both, and one Save call runs every subscriber.
// The nonSerializedFields loops in Save, Load and Clear are dropped. Neither build marks any
// ADOSettings field with NonSerializedSettingAttribute, so the loops write and read nothing.
// Serialize writes only if the settings differ from the block last loaded or written, so a save by
// Controller Editor leaves this block alone. The export writes on every Save. Clear always writes.
// Load copies a damaged block to a separate EditorPrefs key and continues with the settings it could
// read. The export throws from every Instance() call when the MAIN JSON is malformed or an entry name
// is repeated (line 1642), and silently uses defaults when no entry can be found.
// The key literal repeated at lines 1620, 1631 and 1633 is the prefsKey constant.
//
// 2019 vs 2022
// Load, PromptClear and Clear are token-identical (2019 lines 1627, 1668 and 1676). Save differs
// only in which branch of the deferred test the decompiler printed first (2019 line 1595). Both
// builds use the same key.
//
// NOTES
// Save (line 1596) is claimed by SettingsPersistence.cs for its deferral half. Its write half is here:
//   Save -> Serialize
// The envelope written is MAIN[json] followed by three zero width spaces, and the read pattern is
// the shipped one. Both were compared character for character with lines 1605 and 1638.
// Historical port notes and mappings are archived at Git revision 306bc36.
//
// Audit status: VERIFIED -- Serialize, Load, PromptClear, Clear and the three fields were diffed
// statement by statement against export lines 1447-1449 and 1596-1687 in the 2022 build and
// against the 2019 counterparts. The deferral half was read in Common.SettingsPersistence and
// matches lines 1568-1577 and 1596-1626. Every difference is listed above, including the 2026-12-28
// changes to Serialize, Load and Clear. Source comparison only. EditorPrefs round trips were not run.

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

        /// <summary>The settings as last loaded or written, or null if the next save must write.</summary>
        private static string lastBlock;

        // Only Controller Editor uses additional non-serialized settings entries.
        private static string BuildBlock() =>
            SettingsPersistence.FormatEntry(SettingsPersistence.MainEntry, JsonUtility.ToJson(settingsInstance));

        /// <summary>Saves the current settings as the main entry in EditorPrefs if they changed.</summary>
        private static void Serialize()
        {
            if (settingsInstance == null) return;
            SettingsPersistence.Write(prefsKey, BuildBlock(), ref lastBlock);
        }

        /// <summary>Loads the main settings entry or creates default settings if none can be read.</summary>
        private static void Load()
        {
            var entries = SettingsPersistence.ReadEntries(prefsKey, out bool damaged);
            ADOSettings loaded = null;
            if (entries.TryGetValue(SettingsPersistence.MainEntry, out string main))
            {
                try
                {
                    loaded = JsonUtility.FromJson<ADOSettings>(main);
                }
                catch (Exception)
                {
                    damaged = true;
                }
            }

            // Assigned after the backup, so that no save can replace a damaged block without a copy.
            if (damaged) SettingsPersistence.BackUpDamaged(prefsKey);
            settingsInstance = loaded ?? new ADOSettings();
            lastBlock = BuildBlock();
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
            lastBlock = null;

            onCleared?.Invoke();
            SettingsPersistence.Save();
        }
    }
}
