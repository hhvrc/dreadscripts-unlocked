// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   EditorSettings.SettingsChangeScope -> SettingsChangeScope, line 450
//   EditorSettings.SettingsChangeScope.IsChanged -> changed, line 459
//   EditorSettings.SettingsDeferScope -> SettingsDeferScope, line 490
//   EditorSettings.savingDisabled -> suppressSave, line 1405
//   EditorSettings.pendingSave -> pendingSave, line 1407
//   EditorSettings.deferred -> deferred, line 1409
//   EditorSettings.GetDeferred -> deferred, line 1467
//   EditorSettings.SetDeferred -> SetDeferred, line 1473
//   EditorSettings.SaveSettings (deferral half) -> Save, line 1500
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   ADOSettings.SettingsChangeScope -> SettingsChangeScope, line 737
//   ADOSettings.SettingsChangeScope.IsChanged -> changed, line 746
//   ADOSettings.SettingsDeferScope -> SettingsDeferScope, line 777
//   ADOSettings.savingDisabled -> suppressSave, line 1428
//   ADOSettings.savePending -> pendingSave, line 1430
//   ADOSettings.deferred -> deferred, line 1432
//   ADOSettings.IsDeferred -> deferred, line 1552
//   ADOSettings.SetDeferred -> SetDeferred, line 1558
//   ADOSettings.Save (deferral half) -> Save, line 1585
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// - FormatEntry and ReadEntries share the entry format and regex from both save and load methods. Each
//   tool still owns its EditorPrefs key, serializer, load, clear and singleton.
// - SettingsChangeScope restores deferral if onChanged or Save throws. Both exports would leave it on.
// - The save state is shared, and onSave runs every subscribed serializer. The exports kept separate
//   state and only saved the tool that changed. Write skips a block that is the same as when that tool
//   loaded or last wrote it, so a save by one tool leaves the other tool's stored block alone.
// - Save logs an exception from one serializer and runs the next. In the exports it reaches the caller.
// - ReadEntries reports a damaged block, and BackUpDamaged copies it to a separate EditorPrefs key
//   before the tool continues. The exports throw on a repeated entry name and ignore text between
//   entries. ReadEntries keeps the first entry of a repeated name.
//
// NOTES
// ParseEntries is split from ReadEntries for HierarchyPlus. Its own save code is mapped in HierarchySettings.cs.
//
// Audit status: VERIFIED -- on 2026-12-28 both copies were diffed, again after ParseEntries was split out. The split
// changes nothing for the two tools, and HierarchyPlus loads with the same regex (SavedSettings.cs 902). Deferral, pending saves, suppression,
// scope order, entry format and regex match. The other differences are listed above. Source comparison
// only.

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>
    /// The save side of the settings framework: who writes settings to disk, and when they are
    /// allowed to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every setting writes itself out the moment it changes, which for a value driven by a slider
    /// or a colour field means once per repaint. The deferral flag is what makes that affordable:
    /// while it is set, saves are collapsed into a single pending one that is flushed when the flag
    /// is cleared — see <see cref="SettingsDeferScope"/>.
    /// </para>
    /// <para>
    /// In the shipped builds these were static members of each product's own settings class, so the
    /// two products had independent flags. Sharing one framework across both means one flag: a
    /// defer scope opened while drawing one product's settings also defers the other's writes, and
    /// the flush at the end of it asks both to save. Each product's serializer writes under its own
    /// EditorPrefs key, and <see cref="Write"/> skips a product whose settings did not change.
    /// Without that check, a save would overwrite newer preferences of the other product written by
    /// a second Unity process.
    /// </para>
    /// </remarks>
    internal static class SettingsPersistence
    {
        /// <summary>Entry name for the main settings object in each tool’s preferences.</summary>
        internal const string MainEntry = "MAIN";
        /// <summary>Three zero-width spaces terminate each serialized settings entry.</summary>
        private const string Separator = "\u200B\u200B\u200B";
        /// <summary>Matches a setting name and its bracketed JSON payload up to the entry separator.</summary>
        private const string EntryPattern = @"(\w+)\[(.*?)\]" + Separator;

        internal static string FormatEntry(string name, string json) => name + "[" + json + "]" + Separator;

        /// <summary>Reads the stored entries by name. The first entry of a repeated name wins.</summary>
        /// <param name="damaged">
        /// Set when the block has text outside its entries, a repeated name, or no main entry.
        /// </param>
        internal static Dictionary<string, string> ReadEntries(string key, out bool damaged) =>
            ParseEntries(EditorPrefs.GetString(key, string.Empty), out damaged);

        /// <inheritdoc cref="ReadEntries"/>
        /// <remarks>For HierarchyPlus, which compresses its block before storing it.</remarks>
        internal static Dictionary<string, string> ParseEntries(string stored, out bool damaged)
        {
            var entries = new Dictionary<string, string>();
            int length = 0;
            damaged = false;
            foreach (Match match in Regex.Matches(stored, EntryPattern))
            {
                length += match.Length;
                if (entries.ContainsKey(match.Groups[1].Value)) damaged = true;
                else entries.Add(match.Groups[1].Value, match.Groups[2].Value);
            }

            damaged |= length != stored.Length || stored.Length > 0 && !entries.ContainsKey(MainEntry);
            return entries;
        }

        /// <summary>
        /// Copies a damaged block to its own EditorPrefs key, so that the next save cannot lose it.
        /// </summary>
        /// <remarks>
        /// The damaged block stays in place until the user changes a setting, so this runs again
        /// after each domain reload. A block that already has a copy is neither copied nor logged
        /// again, and a different damaged block gets a new key.
        /// </remarks>
        internal static void BackUpDamaged(string key)
        {
            string stored = EditorPrefs.GetString(key, string.Empty);
            string backup = key + ".Damaged";
            for (int i = 2; EditorPrefs.HasKey(backup); i++)
            {
                if (EditorPrefs.GetString(backup) == stored) return;
                backup = key + ".Damaged" + i;
            }

            EditorPrefs.SetString(backup, stored);
            Debug.LogWarning($"The settings stored in EditorPrefs under \"{key}\" are damaged. " +
                $"Settings that could not be read use their defaults. The damaged data was copied to \"{backup}\".");
        }

        /// <summary>Stores a block unless it is the same as the one last loaded or written.</summary>
        /// <param name="lastBlock">The tool's settings as last loaded or written, or null to always write.</param>
        internal static void Write(string key, string block, ref string lastBlock)
        {
            if (block == lastBlock) return;
            EditorPrefs.SetString(key, block);
            lastBlock = block;
        }

        /// <summary>
        /// Invoked to actually serialize settings. Each product's settings class subscribes its own
        /// writer, which is what decides the EditorPrefs key and the JSON envelope.
        /// </summary>
        internal static event Action onSave;

        private static bool pendingSave;

        /// <summary>
        /// Suppresses saving outright. Never assigned in either shipped build — it survives as the
        /// escape hatch it presumably was during development, and is kept so that the save path is
        /// a faithful transcription.
        /// </summary>
        internal static bool suppressSave { get; set; }

        /// <summary>
        /// Whether saves are currently being collapsed rather than written through.
        /// </summary>
        internal static bool deferred { get; private set; }

        /// <summary>
        /// Turns deferral on or off. Turning it off flushes a save that was requested while it was
        /// on.
        /// </summary>
        /// <remarks>
        /// The flush is conditional on the flag having actually been set beforehand, so that
        /// restoring an already-false flag — which is what the outermost scope does on dispose —
        /// cannot trigger a save on its own.
        /// </remarks>
        internal static void SetDeferred(bool value)
        {
            bool wasDeferred = deferred;
            deferred = value;
            if (wasDeferred && !deferred && pendingSave)
            {
                Save();
            }
        }

        /// <summary>
        /// Writes settings out, or records that they need writing if saves are deferred.
        /// </summary>
        internal static void Save()
        {
            pendingSave = false;
            if (deferred)
            {
                pendingSave = true;
                return;
            }

            if (suppressSave)
            {
                return;
            }

            if (onSave == null) return;
            foreach (Action writer in onSave.GetInvocationList())
            {
                // One tool's failure must not stop the other tool's save.
                try
                {
                    writer();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }

    /// <summary>
    /// Defers saving for the duration of a block of settings GUI, and saves once at the end if the
    /// user changed anything in it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The saved-once-at-the-end guarantee is what lets settings be drawn with sliders: the
    /// individual writes each control makes while being dragged are swallowed by the deferral, and
    /// one write happens on dispose.
    /// </para>
    /// <para>
    /// <see cref="SettingsDeferScope"/> restores the previous deferral state, so these scopes nest.
    /// </para>
    /// </remarks>
    internal class SettingsChangeScope : IDisposable
    {
        private readonly Action onChanged;

        private readonly SettingsDeferScope deferScope;

        private readonly EditorGUI.ChangeCheckScope changeCheck;

        /// <param name="onChanged">
        /// Invoked before the save when something in the scope was edited, for callers that need to
        /// rebuild derived state.
        /// </param>
        public SettingsChangeScope(Action onChanged = null)
        {
            this.onChanged = onChanged;
            deferScope = new SettingsDeferScope();
            changeCheck = new EditorGUI.ChangeCheckScope();
        }

        /// <summary>
        /// Whether anything drawn inside the scope has been edited.
        /// </summary>
        /// <remarks>
        /// Reading this ends the change check, so a caller that tests it mid-scope will not see
        /// edits made after the test. That is also why <see cref="Dispose"/> reads it before
        /// disposing the inner scope rather than after.
        /// </remarks>
        internal bool changed
        {
            get
            {
                return changeCheck.changed;
            }
        }

        public void Dispose()
        {
            using (deferScope)
            {
                bool wasChanged = changeCheck.changed;
                changeCheck.Dispose();
                if (!wasChanged) return;
                onChanged?.Invoke();
                SettingsPersistence.Save();
            }
        }

        /// <summary>Lets the scope be tested directly: <c>using (var scope = ...) if (scope)</c>.</summary>
        public static implicit operator bool(SettingsChangeScope scope)
        {
            return scope.changeCheck.changed;
        }
    }

    /// <summary>
    /// Collapses every save made inside the block into one, without watching for GUI changes.
    /// </summary>
    /// <remarks>
    /// For code that assigns several settings in a row — restoring a preset, applying a batch of
    /// defaults — where the intermediate states are not worth a write each.
    /// </remarks>
    internal class SettingsDeferScope : IDisposable
    {
        private readonly bool previousDeferred;

        public SettingsDeferScope()
        {
            previousDeferred = SettingsPersistence.deferred;
            SettingsPersistence.SetDeferred(true);
        }

        public void Dispose()
        {
            SettingsPersistence.SetDeferred(previousDeferred);
        }
    }
}
