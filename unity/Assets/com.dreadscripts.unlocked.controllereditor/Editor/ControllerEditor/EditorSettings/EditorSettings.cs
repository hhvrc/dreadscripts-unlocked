// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
// Ported region: the `[Serializable] private class EditorSettings` nested in the static
// ControllerEditor class, lines 437-1593. Lifted to a top-level type, as this package does with
// every type the decompiled god-class carries as a nested member.
//
//   EditorSettings                    -> EditorSettings, line 436
//   [SpecialName] GetInstance()       -> Instance (property), line 1484
//   private EditorSettings()          -> EditorSettings(), line 1493
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// NOTES
// The setting types, change and defer scopes and deferred save handling live in
// Common/Settings/, shared with ADOverhaul. The settings fields are in EditorSettings.Fields.cs.
// The EditorPrefs key, JSON envelope and singleton storage are in EditorSettings.Persistence.cs.
// The decompiled GetValue()/SetValue(x) pairs are the `value` property on the Common types.
//
// DELIBERATE DEVIATION
// The static constructor has no counterpart in the export, where SaveSettings writes directly.
// It subscribes WriteToPrefs to the shared SettingsPersistence.onSave event. It also releases the
// two hidden default templates before an assembly reload, because they are now created with
// HideAndDontSave and would otherwise outlive the domain that refers to them.
//
// NOT PORTED
// Three BoolSettings that only served the vendor's licence check:
// a_VerifyOnDisplay (line 1166, default false), a_VerifyOnProjectLoad (line 1169, default true)
// and a_HasSucceededLastVerification (line 1452, default false). Every use in the export is in the
// licence verification, activation and reset code or its two "Verify" menu items. JsonUtility
// ignores keys without a matching field, so blocks written by the shipped build still load.
//
// Audit status: VERIFIED -- the type declaration, instance accessor and constructor were diffed
// against export/ on 2026-12-27. The constructor's body is in CacheNonSerializedSettingFields and
// matches. Defaults and all uses of the three omitted settings were checked. The static
// constructor is the only addition. Fields and persistence have their own audits.

using System;
using UnityEditor;
using UnityEngine;
using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    /// <summary>
    /// Every persisted preference of the Controller Editor window, as one serializable block.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A single instance, reachable through <see cref="Instance"/>, holds the lot. Each field is a
    /// <see cref="SettingBase"/> that writes the whole block out the moment it is assigned, so
    /// there is no explicit save step anywhere in the tool -- see
    /// <see cref="SettingsPersistence"/> for how that is kept affordable, and
    /// <see cref="WriteToPrefs"/> for where it lands.
    /// </para>
    /// <para>
    /// This is the twin of ADOverhaul's <c>ADOSettings</c>: the same design, the same framework, the
    /// same envelope format, differing only in the EditorPrefs key and the settings themselves. The
    /// two products shipped separate assemblies with separate persisted blocks, so they stay
    /// separate types here.
    /// </para>
    /// </remarks>
    [Serializable]
    internal partial class EditorSettings
    {
        static EditorSettings()
        {
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseTemplates;
            // The framework's Save() fans out to whoever is listening; this is where this product's
            // serializer joins in. Running from the static constructor is enough because nothing can
            // reach a setting -- and so nothing can request a save -- without first touching this
            // type through Instance.
            SettingsPersistence.onSave += WriteToPrefs;
        }

        /// <summary>
        /// The one settings block, loaded from <see cref="EditorPrefs"/> on first use.
        /// </summary>
        internal static EditorSettings Instance
        {
            get
            {
                if (instance == null)
                {
                    Load();
                }

                return instance;
            }
        }

        /// <remarks>
        /// Private so that the singleton is the only way in. The constructor's one job is to fill the
        /// static <see cref="nonSerializedSettingFields"/> cache, which every save and load then
        /// reads -- see <see cref="Load"/> for why that coupling is more delicate than it looks.
        /// </remarks>
        private EditorSettings()
        {
            CacheNonSerializedSettingFields();
        }
    }
}
