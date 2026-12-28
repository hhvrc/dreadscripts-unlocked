// Reconstructed from: reverse-engineering/export/HierarchyPlus/DreadScripts/HierarchyPlus/SavedSettings.cs
//
//   mapper -> instance, line 735
//   hiddenIconTypes -> hiddenIconTypes, line 739
//   rowOddColor -> rowOddColor, line 745
//   rowEvenColor -> rowEvenColor, line 748
//   colorOne -> colorOne, line 751
//   colorTwo -> colorTwo, line 754
//   colorThree -> colorThree, line 757
//   guideLinesColor -> guideLinesColor, line 760
//   iconTintColor -> iconTintColor, line 763
//   iconFadedTintColor -> iconFadedTintColor, line 766
//   enabled -> enabled, line 769
//   colorsEnabled -> colorsEnabled, line 772
//   iconsEnabled -> iconsEnabled, line 775
//   enableContextClick -> enableContextClick, line 778
//   colorOneEnabled -> colorOneEnabled, line 781
//   colorTwoEnabled -> colorTwoEnabled, line 784
//   colorThreeEnabled -> colorThreeEnabled, line 787
//   guideLinesEnabled -> guideLinesEnabled, line 790
//   rowColoringOddEnabled -> rowColoringOddEnabled, line 793
//   rowColoringEvenEnabled -> rowColoringEvenEnabled, line 796
//   showGameObjectIcon -> showGameObjectIcon, line 799
//   useCustomGameObjectIcon -> useCustomGameObjectIcon, line 802
//   showTransformIcon -> showTransformIcon, line 805
//   showNonBehaviourIcons -> showNonBehaviourIcons, line 808
//   linkCursorOnHover -> linkCursorOnHover, line 811
//   OrderReponse -> Instance, line 815
//   ConnectReponse -> Instance, line 838
//   CompareGetter -> Write, line 854
//   CheckGetter -> Load, line 886
//   ResetGetter -> Compress, line 969
//   CancelGetter -> Decompress, line 986
//   ExcludeGetter -> ColorsActive, line 1001
//   TestGetter -> IconsActive, line 1010
//   DefineGetter -> RowColoringActive, line 1019
//   Invocation -> NOT PORTED, line 18 -- batched saving that nothing uses
//   RefComposerFilter -> NOT PORTED, line 58 -- batched saving that nothing uses
//   GetterDispatcherDic -> NOT PORTED, line 723 -- marks separately saved fields, and no field has it
//   m_Task -> NOT PORTED, line 727 -- never set
//   _Candidate -> NOT PORTED, line 729 -- part of batched saving
//   _Writer -> NOT PORTED, line 731 -- part of batched saving
//   _Tokenizer -> NOT PORTED, line 733 -- always empty, see GetterDispatcherDic
//   m_Iterator -> NOT PORTED, line 737 -- only raised by ConcatGetter
//   InitReponse -> NOT PORTED, line 821 -- part of batched saving
//   UpdateReponse -> NOT PORTED, line 827 -- part of batched saving
//   constructor -> NOT PORTED, line 847 -- only filled _Tokenizer
//   CallGetter -> NOT PORTED, line 949 -- no button or menu clears the settings
//   ConcatGetter -> NOT PORTED, line 957 -- only called by CallGetter
//
// The setting types are the shared ones in DreadScripts.Common:
//
//   MapperContextStructBuilder._value -> _value, line 106, in ValueSettings.cs
//   MapperContextStructBuilder._Predicate -> NOT PORTED, line 108 -- no setting passes a change callback
//   MapReponse -> value, line 111, in ValueSettings.cs
//   InsertReponse -> value, line 117, in ValueSettings.cs
//   MapperContextStructBuilder (constructor) -> BoolSetting, line 127, in ValueSettings.cs
//   CloneReponse -> NOT PORTED, line 134 -- no callers
//   LogoutReponse -> DrawCheckbox, line 139, in ValueSettings.cs
//   ManageReponse -> DrawCheckbox, line 144, in ValueSettings.cs
//   PopReponse -> DrawButton, line 156, in ValueSettings.cs
//   RegisterReponse -> DrawButton, line 161, in ValueSettings.cs
//   PrintReponse -> NOT PORTED, line 171 -- no callers
//   AwakeReponse -> NOT PORTED, line 176 -- only called by PrintReponse
//   implicit operator bool -> the BoolSetting conversion, line 181, in ValueSettings.cs
//   MapperContextStructBuilder.PrintSpecification -> NOT PORTED, line 186 -- only colors have a reset button
//   TestAttributeClass -> FloatSetting, line 193, in ValueSettings.cs
//   Container._value -> _value, line 424, in ValueSettings.cs
//   Container._Database -> NOT PORTED, line 426 -- no setting passes a change callback
//   UpdateParameter -> Value, line 429, in ValueSettings.cs
//   AddParameter -> Value, line 435, in ValueSettings.cs
//   Container (constructor) -> StringSetting, line 445, in ValueSettings.cs
//   Container.PrintSpecification -> NOT PORTED, line 452 -- only colors have a reset button
//   Container.ToString -> NOT PORTED, line 457 -- no callers
//   ReadParameter -> NOT PORTED, line 462 -- no callers
//   QueryParameter -> Draw, line 467, in ValueSettings.cs
//   Container implicit operator string -> NOT PORTED, line 472 -- no callers
//   CallbackResolverImporter.m_Class -> NOT PORTED, line 481 -- no setting passes a change callback
//   r -> r, line 484, in CompositeSettings.cs
//   g -> g, line 487, in CompositeSettings.cs
//   b -> b, line 490, in CompositeSettings.cs
//   a -> a, line 493, in CompositeSettings.cs
//   ListParameter -> value, line 496, in CompositeSettings.cs
//   CloneParameter -> value, line 502, in CompositeSettings.cs
//   CallbackResolverImporter (component constructor) -> NOT PORTED, line 512 -- no callers
//   CallbackResolverImporter (constructor) -> ColorSetting, line 523, in CompositeSettings.cs
//   SetParameter -> NOT PORTED, line 533 -- no callers
//   EnableParameter -> Draw, line 538, in CompositeSettings.cs
//   CallbackResolverImporter.PrintSpecification -> Reset, line 554, in CompositeSettings.cs
//   implicit operator Color -> the ColorSetting conversion, line 559, in CompositeSettings.cs
//   DatabaseReponseContainer -> NOT PORTED, line 715 -- the base class only held the default for Reset
//   Test -> NOT PORTED, line 75 -- icon groups that nothing uses
//   Worker -> NOT PORTED, line 241 -- integer and enum setting that nothing uses
//   ModelResolverImporter -> NOT PORTED, line 310 -- vector setting that nothing uses
//   Object -> NOT PORTED, line 566 -- asset setting that only Test uses
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// guiXOffset is from the published 1.1.0 source. The background, drag, label and alwaysShowIcons
// settings are from the VRLabs source in reverse-engineering/packages/com.dreadscripts.hierarchyplus.
// The key, compression, JSON and field order are unchanged, so settings from the original and from
// the VRLabs releases carry over.
//
// DELIBERATE DEVIATION
// - Saving goes through SettingsPersistence, and an unchanged block is not written again. The original
//   color setter rewrote EditorPrefs on every GUI event while a color was visible.
// - Damaged settings are copied to another EditorPrefs key before the defaults replace them.
//
// LICENCE
// GPL-3.0-only, as the original. See LICENSE in this package.
//
// Audit status: VERIFIED -- compared with the export, the published 1.1.0 SavedSettings.cs and the VRLabs
// SavedSettings.cs on 2026-12-28. Defaults, key and saved format match.

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.HierarchyPlus
{
    /// <summary>The tool's settings, stored in EditorPrefs and shared by all projects.</summary>
    [Serializable]
    internal sealed class HierarchySettings
    {
        private const string PrefsKey = "HierarchyPlusSettingsJSON";

        private static HierarchySettings instance;

        /// <summary>The settings as last loaded or written, before compression.</summary>
        private static string lastBlock;

        static HierarchySettings() => SettingsPersistence.onSave += Write;

        // The field names are the saved format.
        [SerializeField] internal StringSetting[] hiddenIconTypes = { new StringSetting("MeshFilter") };

        [SerializeField] internal ColorSetting rowOddColor = new ColorSetting(new Color(0.5f, 0.5f, 1, 0.07f));
        [SerializeField] internal ColorSetting rowEvenColor = new ColorSetting(new Color(0, 0, 0, 0.07f));
        [SerializeField] internal ColorSetting colorOne = new ColorSetting(Color.white);
        [SerializeField] internal ColorSetting colorTwo = new ColorSetting(Color.white);
        [SerializeField] internal ColorSetting colorThree = new ColorSetting(Color.white);
        [SerializeField] internal ColorSetting guideLinesColor = new ColorSetting(Color.white);
        [SerializeField] internal ColorSetting iconTintColor = new ColorSetting(Color.white);
        [SerializeField] internal ColorSetting iconFadedTintColor = new ColorSetting(new Color(1, 1, 1, 0.5f));
        [SerializeField] internal ColorSetting iconBackgroundColor = new ColorSetting(new Color(0.22f, 0.22f, 0.22f));

        [SerializeField] internal BoolSetting enabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting colorsEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting iconsEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting enableContextClick = new BoolSetting(true);
        [SerializeField] internal BoolSetting enableDragToggle = new BoolSetting(true);
        [SerializeField] internal BoolSetting colorOneEnabled = new BoolSetting(false);
        [SerializeField] internal BoolSetting colorTwoEnabled = new BoolSetting(false);
        [SerializeField] internal BoolSetting colorThreeEnabled = new BoolSetting(false);
        [SerializeField] internal BoolSetting guideLinesEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting rowColoringOddEnabled = new BoolSetting(false);
        [SerializeField] internal BoolSetting rowColoringEvenEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting showGameObjectIcon = new BoolSetting(true);
        [SerializeField] internal BoolSetting useCustomGameObjectIcon = new BoolSetting(true);
        [SerializeField] internal BoolSetting showTransformIcon = new BoolSetting(false);
        [SerializeField] internal BoolSetting showNonBehaviourIcons = new BoolSetting(true);
        [SerializeField] internal BoolSetting linkCursorOnHover = new BoolSetting(false);
        [SerializeField] internal BoolSetting alwaysShowIcons = new BoolSetting(true);
        [SerializeField] internal BoolSetting iconBackgroundColorEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting iconBackgroundOverlapOnly = new BoolSetting(true);
        [SerializeField] internal BoolSetting labelsEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting enableLabelContextClick = new BoolSetting(true);
        [SerializeField] internal BoolSetting tagLabelEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting displayUntaggedLabel = new BoolSetting(false);
        [SerializeField] internal BoolSetting layerLabelEnabled = new BoolSetting(true);
        [SerializeField] internal BoolSetting displayLayerIndex = new BoolSetting(false);
        [SerializeField] internal BoolSetting displayDefaultLayerLabel = new BoolSetting(false);

        [SerializeField] internal FloatSetting guiXOffset = new FloatSetting(0);
        [SerializeField] internal FloatSetting tagLabelWidth = new FloatSetting(75);
        [SerializeField] internal FloatSetting layerLabelWidth = new FloatSetting(75);

        internal static HierarchySettings Instance
        {
            get
            {
                if (instance == null) Load();
                return instance;
            }
        }

        internal bool ColorsActive => enabled && colorsEnabled;
        internal bool IconsActive => enabled && iconsEnabled;
        internal bool LabelsActive => enabled && labelsEnabled;
        internal bool RowColoringActive => rowColoringOddEnabled || rowColoringEvenEnabled;

        private static string BuildBlock() =>
            SettingsPersistence.FormatEntry(SettingsPersistence.MainEntry, JsonUtility.ToJson(instance));

        private static void Write()
        {
            // Another tool can request a save before these settings are loaded.
            if (instance == null) return;
            string block = BuildBlock();
            if (block == lastBlock) return;
            EditorPrefs.SetString(PrefsKey, Compress(block));
            lastBlock = block;
        }

        internal static void Load()
        {
            HierarchySettings loaded = null;
            string stored = EditorPrefs.GetString(PrefsKey, string.Empty);
            bool damaged = false;
            if (!string.IsNullOrWhiteSpace(stored))
            {
                try
                {
                    var entries = SettingsPersistence.ParseEntries(Decompress(stored), out damaged);
                    if (entries.TryGetValue(SettingsPersistence.MainEntry, out string main))
                        loaded = JsonUtility.FromJson<HierarchySettings>(main);
                }
                catch (Exception)
                {
                    damaged = true;
                }
            }

            // Assigned after the backup, so that no save can replace damaged settings without a copy.
            if (damaged) SettingsPersistence.BackUpDamaged(PrefsKey);
            instance = loaded ?? new HierarchySettings();
            lastBlock = BuildBlock();
        }

        /// <summary>Base64 of the uncompressed byte length followed by the gzipped text.</summary>
        private static string Compress(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            using var output = new MemoryStream();
            output.Write(BitConverter.GetBytes(bytes.Length), 0, sizeof(int));
            using (var gzip = new GZipStream(output, CompressionMode.Compress, true))
                gzip.Write(bytes, 0, bytes.Length);
            return Convert.ToBase64String(output.ToArray());
        }

        private static string Decompress(string stored)
        {
            byte[] bytes = Convert.FromBase64String(stored);
            using var input = new MemoryStream(bytes, sizeof(int), bytes.Length - sizeof(int));
            using var gzip = new GZipStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}
