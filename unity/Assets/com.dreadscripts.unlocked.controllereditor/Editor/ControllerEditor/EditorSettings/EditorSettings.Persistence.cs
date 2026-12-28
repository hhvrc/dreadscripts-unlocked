// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Ported region: the persistence half of the nested `EditorSettings` class, lines 1408-1592.
//
// SettingsPersistence.cs maps SaveSettings at line 1501 for deferral. WriteToPrefs handles serialization here.
//   LoadSettings()             -> Load(), line 1533
//   PromptClearSettings()      -> PromptClear(), line 1574
//   ClearSettings()            -> Clear(), line 1582
//   nonSerializedSettingFields -> nonSerializedSettingFields, line 1412
//   instance                   -> instance, line 1414
//   onSettingsCleared          -> onCleared, line 1416
//   private EditorSettings() body -> CacheNonSerializedSettingFields(), line 1496
//   "yOk0XCnENLMO6DIF8cYpSg==SettingsJSON" (inline at 1525, 1536 and 1538) -> prefsKey, line 1525
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// NOTES
// The caching of the NonSerializedSetting fields is the whole body of the decompiled parameterless
// constructor (1494-1499). EditorSettings.cs claims the constructor itself.
//
// The deferral half of SaveSettings (pendingSave, deferred and _InterpreterAlgo) and the envelope
// format and parser are in DreadScripts.Common.SettingsPersistence, shared with ADOverhaul.
// WriteToPrefs is subscribed to its onSave event by the static constructor in EditorSettings.cs.
// Callers that used to call SaveSettings() call SettingsPersistence.Save().
//
// ADOverhaul's Save, Load, PromptClear and Clear (ADOverhaul2022 ADOverhaul.cs, from lines 1596,
// 1628, 1669 and 1677) are the counterparts and use the key "No1lKII9IzcBAbihub6nCg==SettingsJSON".
// They stay separate types because the two products persist independent blocks.
//
// DELIBERATE DEVIATION
// The default state and transition templates are created with HideAndDontSave, so a scene change
// cannot unload them before the next save. ReleaseTemplates destroys the old ones in Clear and
// before an assembly reload. A destroyed template is replaced before its JSON is applied.
// Load applies the MAIN entry with FromJsonOverwrite on a new instance, where the export assigns
// the result of FromJson. For valid JSON the result is the same. The export depends on FromJson
// running the constructor, since nothing else fills nonSerializedSettingFields on that path.
// WriteToPrefs writes only if the settings or templates differ from the block last loaded or written,
// so a save by ADOverhaul leaves this block alone. The export writes on every save. Clear always writes.
// Load copies a damaged block to a separate EditorPrefs key and continues with the settings and
// templates it could read. The export throws on every access if the MAIN JSON is malformed or an entry
// name is repeated, and silently uses defaults if no entry can be found. If a template is malformed, it
// throws once and then continues with the templates it had not reached unset.
//
// Audit status: VERIFIED -- every method was diffed statement by statement against export/ on
// 2026-12-28. The key, envelope, entry pattern, per-field error handling on save and the order of the
// clear callback and save all match. Every difference is listed above. Source comparison only.

using System;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal partial class EditorSettings
    {
        /// <summary>
        /// The EditorPrefs key the whole settings block lives under.
        /// </summary>
        /// <remarks>
        /// The opaque prefix is a base64 blob baked into the shipped build, not something derived at
        /// runtime, so it is reproduced verbatim: change it and every existing installation loses
        /// its settings. ADOverhaul uses a different one for its own block.
        /// </remarks>
        private const string prefsKey = "yOk0XCnENLMO6DIF8cYpSg==SettingsJSON";

        /// <summary>
        /// Raised after <see cref="Clear"/> has replaced the instance, for anything holding derived
        /// state that has to be rebuilt against the new one.
        /// </summary>
        internal static Action onCleared;

        private static FieldInfo[] nonSerializedSettingFields;

        private static EditorSettings instance;

        /// <summary>The settings as last loaded or written, or null if the next save must write.</summary>
        private static string lastBlock;

        /// <summary>
        /// Collects the fields marked <see cref="NonSerializedSettingAttribute"/>, which are
        /// persisted one envelope entry each instead of riding in the main JSON block.
        /// </summary>
        /// <remarks>
        /// The cache is static but is filled from the instance constructor, which is the shipped
        /// arrangement and the reason <see cref="Load"/> is ordered the way it is.
        /// </remarks>
        private static void CacheNonSerializedSettingFields()
        {
            nonSerializedSettingFields = typeof(EditorSettings)
                .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Where(f => f.IsDefined(typeof(NonSerializedSettingAttribute), false))
                .ToArray();
        }

        /// <summary>
        /// Stores the whole block in <see cref="EditorPrefs"/> if it changed. Subscribed to
        /// <see cref="SettingsPersistence.onSave"/>, which is what decides when it may run.
        /// </summary>
        private static void WriteToPrefs()
        {
            if (instance == null) return;
            SettingsPersistence.Write(prefsKey, BuildBlock(), ref lastBlock);
        }

        /// <summary>Serializes the settings and templates into the stored form.</summary>
        /// <remarks>
        /// <para>
        /// The stored form is an envelope of <c>name[payload]</c> entries separated by
        /// three zero-width spaces: one <c>MAIN</c> entry holding
        /// <see cref="JsonUtility.ToJson(object)"/> of the settings object, then one entry per
        /// <see cref="NonSerializedSettingAttribute"/> field holding
        /// <see cref="EditorJsonUtility.ToJson(object)"/> of that field's value. The extra layer
        /// exists because only <see cref="EditorJsonUtility"/> can write a reference to a Unity
        /// object, and it can only be given one object at a time.
        /// </para>
        /// <para>
        /// A field that fails to serialize is logged and skipped, so one bad reference cannot cost
        /// the user the rest of their settings.
        /// </para>
        /// </remarks>
        private static string BuildBlock()
        {
            StringBuilder envelope = new StringBuilder(SettingsPersistence.FormatEntry(SettingsPersistence.MainEntry, JsonUtility.ToJson(instance)));

            foreach (FieldInfo field in nonSerializedSettingFields)
            {
                try
                {
                    string json = EditorJsonUtility.ToJson(field.GetValue(instance));
                    envelope.Append(SettingsPersistence.FormatEntry(field.Name, json));
                }
                catch (Exception e)
                {
                    Debug.LogError(e);
                }
            }

            return envelope.ToString();
        }

        /// <summary>
        /// Builds <see cref="instance"/> from <see cref="EditorPrefs"/>, or from the field
        /// initialisers if there is nothing stored.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Entries are looked up by name rather than by position, so a settings block written by an
        /// older version simply leaves the newer settings at their defaults.
        /// </para>
        /// <para>
        /// A damaged block is copied to its own EditorPrefs key first. Whatever can still be read is
        /// used, and the rest gets its defaults.
        /// </para>
        /// <para>
        /// The loop over <see cref="nonSerializedSettingFields"/> assumes the cache is already
        /// filled, which holds because the instance constructor runs first.
        /// </para>
        /// </remarks>
        private static void Load()
        {
            var entries = SettingsPersistence.ReadEntries(prefsKey, out bool damaged);
            var loaded = new EditorSettings();

            if (entries.TryGetValue(SettingsPersistence.MainEntry, out string main))
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(main, loaded);
                }
                catch (Exception)
                {
                    loaded = new EditorSettings();
                    damaged = true;
                }
            }

            foreach (FieldInfo field in nonSerializedSettingFields)
            {
                entries.TryGetValue(field.Name, out string json);
                if (!InitializeTemplate(loaded, field, json)) damaged = true;
            }

            // Assigned after the backup, so that no save can replace a damaged block without a copy.
            if (damaged) SettingsPersistence.BackUpDamaged(prefsKey);
            instance = loaded;
            lastBlock = BuildBlock();
        }

        private static void ReleaseTemplates()
        {
            if (instance == null) return;
            ReleaseTemplate(instance.defaultState);
            ReleaseTemplate(instance.defaultTransition);
        }

        internal static void ReleaseTemplate(UnityEngine.Object value)
        {
            if (value && value.hideFlags == HideFlags.HideAndDontSave && !EditorUtility.IsPersistent(value))
                UnityEngine.Object.DestroyImmediate(value);
        }

        // Defaults are editor-only objects. A scene change must not unload them
        // before the next preferences save.
        // Returns false if the JSON could not be read and the template has its default values.
        private static bool InitializeTemplate(EditorSettings target, FieldInfo field, string json = null)
        {
            bool valid = true;
            var value = field.GetValue(target) as UnityEngine.Object;
            if (!value) value = (UnityEngine.Object)Activator.CreateInstance(field.FieldType);
            try
            {
                if (json != null) EditorJsonUtility.FromJsonOverwrite(json, value);
            }
            catch (Exception)
            {
                valid = false;
                UnityEngine.Object.DestroyImmediate(value);
            }
            if (!value) value = (UnityEngine.Object)Activator.CreateInstance(field.FieldType);
            value.hideFlags = HideFlags.HideAndDontSave;
            field.SetValue(target, value);
            return valid;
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
            ReleaseTemplates();
            instance = new EditorSettings();
            lastBlock = null;
            foreach (FieldInfo field in nonSerializedSettingFields)
            {
                InitializeTemplate(instance, field);
            }

            onCleared?.Invoke();
            SettingsPersistence.Save();
        }
    }
}
