// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   ADOSettings                       -> ADOSettings, line 736
//   [SpecialName] Instance()          -> instance (property), line 1570
//   private ADOSettings()             -> ADOSettings(), line 1579
//   [SpecialName] StateColors()       -> StateColors (property), line 1680
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The `[Serializable] private class ADOSettings` nested in the static ADOverhaul class spans
// export lines 746-1694 and is lifted to a top-level type. This file holds the type declaration,
// the singleton accessor, the constructor and StateColors. Its siblings hold the rest:
// ADOSettings.Fields.cs the settings fields (export 1451-1560), ADOSettings.Persistence.cs the
// EditorPrefs key, Save, Load, PromptClear and Clear (export 1596-1687), ADOSettings.ChangeHooks.cs
// the gizmo change hook. The settings framework nested in the same class (SettingsChangeScope,
// SettingsDeferScope, the seven setting types, NonSerializedSettingAttribute, export 748-1437, and
// IsDeferred, SetDeferred and the deferral statics, export 1439-1443 and 1563-1577) lives in
// Editor/Common/Settings/ and is not claimed here.
// Decompiled call sites read GetValue() and SetValue(x) where the Common port exposes a value
// property; AddSerializer() (export 8050) is the outer class's shorthand for Instance().
//
// DELIBERATE DEVIATION
// The private constructor is empty. The export's constructor fills nonSerializedFields by
// reflecting over fields that carry NonSerializedSettingAttribute. No field of ADOSettings carries
// that attribute in either build (the only uses are the attribute's declaration, export 1435, and
// that reflection query, export 1592; 2019 lines 1434 and 1591), so the cache is always empty and
// the Save, Load and Clear loops over it never run. ADOSettings.Persistence.cs drops the cache and
// the loops accordingly.
// The static constructor has no decompiled counterpart. It subscribes Serialize to
// SettingsPersistence.onSave, which is how the Common framework reaches this product's EditorPrefs
// write; the export's nested Save() wrote the key directly.
// StateColors reads .value where the export relies on ColorSetting's implicit Color conversion
// (export 1295-1298, which returns GetValue()). Same three colours in the same order.
// The backing field is settingsInstance, declared in ADOSettings.Persistence.cs; the export names
// it instance (export 1447) alongside the Instance() accessor.
//
// NOT PORTED
// Three BoolSettings that only drive the licence check: a_HasSucceededLastVerification (export
// 1485), a_VerifyOnDisplay (1488) and a_VerifyOnProjectLoad (1491). ADOSettings.Fields.cs carries
// their MAP entries. Every reader in the 2022 export is in the licence path: the response handlers
// StartServer 4700, RemoveServer 4708, EnableWatcher 4921, DisableWatcher 4950, VisitWatcher 4972
// and RateWatcher 5023; the two menu callbacks DeleteWatcher 4856-4857 and DefineWatcher
// 4862-4863; DisableConfiguration 6707 and 6712 (the [InitializeOnLoadMethod] hook);
// VisitConfiguration 6723; AssetConfiguration 6732 and 6808; PopConfiguration 6831; the two
// "Verify/..." items of ShowContextMenu 7783-7791; and LoginIdentifier 8305. JsonUtility ignores
// keys with no matching field, so a block written by the shipped build still loads.
//
// 2019 vs 2022
// Same class in both builds (2019 lines 745-1693: Instance() 1579, constructor 1588, StateColors()
// 1689). The members ported here are identical apart from parameter names. Save() has its two
// arms in the opposite order in 2019 and names the suppression flag _ParamStruct where 2022 has
// _ProxyIdentifier; neither is part of this file.
//
// Audit status: VERIFIED -- re-diffed on 2026-12-27 against export lines 746-747, 1447, 1580-1594
// and 1690-1693 of the current 2022 snapshot and against 2019 lines 745, 1579-1593 and 1689-1692.
// Every member declared here matches except for the deviations listed above. The unported readers
// were located by a search of both exports for the three field names.

using System;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// Every persisted preference of ADOverhaul, as one serializable block.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A single settingsInstance, reachable through <see cref="instance"/>, holds the lot. Each field is a
    /// <see cref="SettingBase"/> that writes the whole block out the moment it is assigned, so there
    /// is no explicit save step anywhere in the tool -- see <see cref="SettingsPersistence"/> for how
    /// that is kept affordable, and <see cref="Serialize"/> for where it lands.
    /// </para>
    /// <para>
    /// No ADOverhaul field uses <see cref="NonSerializedSettingAttribute"/>. The port omits
    /// the original reflection cache and the persistence loops that would traverse it.
    /// </para>
    /// </remarks>
    [Serializable]
    internal partial class ADOSettings
    {
        static ADOSettings()
        {
            // The framework's Save() fans out to whoever is listening; this is where this product's
            // serializer joins in. Running from the static constructor is enough because nothing can
            // reach a setting -- and so nothing can request a save -- without first touching this
            // type through instance.
            SettingsPersistence.onSave += Serialize;
        }

        /// <summary>
        /// The one settings block, loaded from <see cref="UnityEditor.EditorPrefs"/> on first use.
        /// </summary>
        internal static ADOSettings instance
        {
            get
            {
                if (settingsInstance == null)
                {
                    Load();
                }

                return settingsInstance;
            }
        }

        /// <summary>Creates settings with the field defaults. Callers use the shared instance.</summary>
        private ADOSettings() { }

        /// <summary>
        /// The three membership colours in the order the membership-state codes index them:
        /// 0 = not a member (<see cref="inactiveColor"/>), 1 = a member (<see cref="activeColor"/>),
        /// 2 = a member of some of the multi-edited targets but not all (<see cref="mixedColor"/>).
        /// </summary>
        /// <remarks>
        /// A fresh array on every read, including once per handle drawn in the scene GUI. Ported as
        /// shipped; the allocation is what the original did and the order is the contract that
        /// <c>PhysBoneEditor.membershipStates</c> is indexed against.
        /// </remarks>
        internal Color[] StateColors
        {
            get
            {
                return new Color[3]
                {
                    inactiveColor.value,
                    activeColor.value,
                    mixedColor.value
                };
            }
        }
    }
}
