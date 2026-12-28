// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//   EditorSettings.BoolSetting -> BoolSetting, line 507
//   EditorSettings.BoolSetting.GetValue -> BoolSetting.value, line 515
//   EditorSettings.BoolSetting.SetValue -> BoolSetting.value, line 521
//   EditorSettings.BoolSetting.Toggle -> Toggle, line 538
//   EditorSettings.BoolSetting.Draw(string) -> Draw, line 543
//   EditorSettings.BoolSetting.Draw(GUIContent) -> Draw, line 548
//   EditorSettings.BoolSetting.DrawButton(string) -> DrawButton, line 557
//   EditorSettings.BoolSetting.DrawButton(GUIContent) -> DrawButton, line 562
//   EditorSettings.BoolSetting.Reset -> Reset, line 577
//   EditorSettings.FloatSetting -> FloatSetting, line 584
//   EditorSettings.FloatSetting.GetValue -> FloatSetting.Value, line 592
//   EditorSettings.FloatSetting.SetValue -> FloatSetting.Value, line 598
//   EditorSettings.FloatSetting.Draw(string, bool) -> DrawField, line 615
//   EditorSettings.FloatSetting.Draw(string, float) -> DrawFieldWithLabelWidth, line 620
//   EditorSettings.FloatSetting.Draw(GUIContent, bool) -> DrawField, line 627
//   EditorSettings.FloatSetting.Draw(GUIContent, float) -> DrawFieldWithLabelWidth, line 643
//   EditorSettings.FloatSetting.DrawSlider(string) -> DrawSlider, line 650
//   EditorSettings.FloatSetting.DrawSlider(GUIContent) -> DrawSlider, line 655
//   EditorSettings.FloatSetting.DrawNormalizedSlider(string) -> DrawNormalizedSlider, line 667
//   EditorSettings.FloatSetting.DrawNormalizedSlider(GUIContent) -> DrawNormalizedSlider, line 672
//   EditorSettings.FloatSetting.Reset -> Reset, line 677
//   EditorSettings.EnumSetting -> EnumSetting, line 694
//   EditorSettings.EnumSetting.IntValue -> IntValue, lines 697-707
//   EditorSettings.EnumSetting.GetEnumValue -> GetEnumValue, line 714
//   EditorSettings.EnumSetting.DrawIntField(GUIContent) -> DrawIntField, line 719
//   EditorSettings.EnumSetting.DrawIntField(string) -> DrawIntField, line 728
//   EditorSettings.EnumSetting.DrawEnumPopup(GUIContent) -> DrawEnumPopup, line 733
//   EditorSettings.EnumSetting.DrawEnumPopup(string) -> DrawEnumPopup, line 742
//   EditorSettings.EnumSetting.FromEnum -> FromEnum, line 747
//   EditorSettings.StringSetting -> StringSetting, line 875
//   EditorSettings.StringSetting.GetValue -> StringSetting.Value, line 883
//   EditorSettings.StringSetting.SetValue -> StringSetting.Value, line 889
//   EditorSettings.StringSetting.Draw(string) -> Draw, line 906
//   EditorSettings.StringSetting.Draw(GUIContent) -> Draw, line 911
//   EditorSettings.StringSetting.Reset -> Reset, line 927
//   EditorSettings.StringSetting.ToString -> ToString, line 932
// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   ADOSettings.BoolSetting -> BoolSetting, line 794
//   ADOSettings.BoolSetting.GetValue -> BoolSetting.value, line 802
//   ADOSettings.BoolSetting.SetValue -> BoolSetting.value, line 808
//   ADOSettings.BoolSetting.Toggle -> Toggle, line 825
//   ADOSettings.BoolSetting.Draw -> Draw, line 830
//   ADOSettings.BoolSetting.DrawContent -> Draw, line 835
//   ADOSettings.BoolSetting.DrawButton -> DrawButton, line 847
//   ADOSettings.BoolSetting.DrawButtonContent -> DrawButton, line 852
//   ADOSettings.BoolSetting.Reset -> Reset, line 867
//   ADOSettings.FloatSetting -> FloatSetting, line 874
//   ADOSettings.FloatSetting.GetValue -> FloatSetting.Value, line 882
//   ADOSettings.FloatSetting.SetValue -> FloatSetting.Value, line 888
//   ADOSettings.FloatSetting.DrawField -> DrawField, line 905
//   ADOSettings.FloatSetting.DrawFieldWithLabelWidth -> DrawFieldWithLabelWidth, line 910
//   ADOSettings.FloatSetting.DrawFieldContent -> DrawField, line 917
//   ADOSettings.FloatSetting.DrawFieldWithLabelWidthContent -> DrawFieldWithLabelWidth, line 929
//   ADOSettings.FloatSetting.DrawSlider -> DrawSlider, line 936
//   ADOSettings.FloatSetting.DrawSliderContent -> DrawSlider, line 941
//   ADOSettings.FloatSetting.DrawNormalizedSlider -> DrawNormalizedSlider, line 953
//   ADOSettings.FloatSetting.DrawNormalizedSliderContent -> DrawNormalizedSlider, line 958
//   ADOSettings.FloatSetting.Reset -> Reset, line 963
//   ADOSettings.EnumSetting -> EnumSetting, line 980
//   ADOSettings.EnumSetting.IntValue -> IntValue, lines 983-993
//   ADOSettings.EnumSetting.GetEnumValue -> GetEnumValue, line 1000
//   ADOSettings.EnumSetting.DrawIntFieldContent -> DrawIntField, line 1005
//   ADOSettings.EnumSetting.DrawIntField -> DrawIntField, line 1010
//   ADOSettings.EnumSetting.DrawEnumPopupContent -> DrawEnumPopup, line 1015
//   ADOSettings.EnumSetting.DrawEnumPopup -> DrawEnumPopup, line 1027
//   ADOSettings.EnumSetting.FromEnum -> FromEnum, line 1032
//   ADOSettings.StringSetting -> StringSetting, line 1160
//   ADOSettings.StringSetting.GetValue -> StringSetting.Value, line 1168
//   ADOSettings.StringSetting.SetValue -> StringSetting.Value, line 1174
//   ADOSettings.StringSetting.Reset -> Reset, line 1191
//   ADOSettings.StringSetting.ToString -> ToString, line 1196
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// DELIBERATE DEVIATION
// Callbacks and the callback-then-save sequence moved to SettingBase. Reset controls go through
// SettingBase.DrawResetButton instead of each tool's icon and button style.
//
// NOTES
// ADOverhaul omits a null style and uses Unity's overload without one. ControllerEditor and this port
// pass that control's default EditorStyles value. In Unity 2022.3 the two are the same for float, int,
// enum and flags fields, but not for toggles. Unity's Toggle overload without a style limits the click
// area to the checkbox, and the styled one used by BoolSetting.Draw makes the rest of the row clickable.
// ADOverhaulWindow (DrawToggle) and HierarchyPlus (DrawCheckbox) draw theirs without a style, as they did.
// ADOverhaul's StringSetting has no draw methods.
// DrawCheckbox and the DrawButton overload with a style serve HierarchyPlus, which mapped its copies here.
// Current exports render ControllerEditor's slider reset and string setter as plain if statements. The
// body comments about loops there describe an older snapshot.
//
// Audit status: VERIFIED -- on 2026-12-28 every body was diffed against both copies, and DrawCheckbox and the
// DrawButton overload with a style against HierarchyPlus (SavedSettings.cs 139-168). Values, guards, casts,
// conversions, label widths, button content and tint restoration match. The reset icon
// is chosen in SettingBase.cs.

using System;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    /// <summary>A persisted <see cref="bool"/> setting.</summary>
    [Serializable]
    internal class BoolSetting : SettingBase
    {
        [SerializeField]
        private bool _value;

        internal bool value
        {
            get
            {
                return _value;
            }
            set
            {
                // Guarded so that redrawing a toggle the user did not touch costs nothing.
                if (_value != value)
                {
                    _value = value;
                    CommitChange();
                }
            }
        }

        internal BoolSetting(bool defaultValue, Action onChange = null)
            : base(defaultValue, onChange)
        {
            _value = defaultValue;
        }

        internal void Toggle()
        {
            value = !_value;
        }

        internal void Draw(string label, GUIStyle style = null, params GUILayoutOption[] options)
        {
            Draw(new GUIContent(label), style, options);
        }

        /// <inheritdoc cref="Draw(string, GUIStyle, GUILayoutOption[])"/>
        internal void Draw(GUIContent label, GUIStyle style = null, params GUILayoutOption[] options)
        {
            style ??= EditorStyles.toggle;

            value = EditorGUILayout.Toggle(label, value, style, options);
        }

        /// <summary>Draws a toggle that only reacts to clicks on the checkbox, not on the rest of the row.</summary>
        internal void DrawCheckbox(string label)
        {
            value = EditorGUILayout.Toggle(label, value);
        }

        /// <summary>
        /// Draws the setting as a button that stays held down while it is on.
        /// </summary>
        /// <param name="offContent">
        /// Shown instead of <paramref name="content"/> while the setting is off, for buttons that
        /// label themselves with what they will do rather than with what they are.
        /// </param>
        /// <param name="toolbarStyle">Draws with toolbar chrome rather than the plain button skin.</param>
        /// <param name="onColor">Background tint while on; the current tint if omitted.</param>
        /// <param name="offColor">Background tint while off; the current tint if omitted.</param>
        internal void DrawButton(string content, string offContent = null, bool toolbarStyle = false, Color? onColor = null, Color? offColor = null, params GUILayoutOption[] options)
        {
            DrawButton(
                string.IsNullOrEmpty(content) ? GUIContent.none : new GUIContent(content),
                string.IsNullOrEmpty(offContent) ? GUIContent.none : new GUIContent(offContent),
                toolbarStyle,
                onColor,
                offColor,
                options);
        }

        /// <inheritdoc cref="DrawButton(string, string, bool, Color?, Color?, GUILayoutOption[])"/>
        internal void DrawButton(GUIContent content, GUIContent offContent = null, bool toolbarStyle = false, Color? onColor = null, Color? offColor = null, params GUILayoutOption[] options)
        {
            DrawButton(content, offContent, toolbarStyle ? EditorStyles.toolbarButton : GUI.skin.button, onColor, offColor, options);
        }

        /// <inheritdoc cref="DrawButton(string, string, bool, Color?, Color?, GUILayoutOption[])"/>
        internal void DrawButton(GUIContent content, GUIContent offContent, GUIStyle style, Color? onColor, Color? offColor, params GUILayoutOption[] options)
        {
            onColor ??= GUI.backgroundColor;
            offColor ??= GUI.backgroundColor;

            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = value ? onColor.Value : offColor.Value;
            value = GUILayout.Toggle(
                value,
                !value && offContent != null ? offContent : content,
                style,
                options);
            GUI.backgroundColor = previousBackground;
        }

        public static implicit operator bool(BoolSetting setting)
        {
            return setting._value;
        }

        internal override void Reset()
        {
            value = (bool)defaultValue;
        }
    }

    /// <summary>A persisted <see cref="float"/> setting, drawable as a field or a slider.</summary>
    /// <remarks>
    /// Also the storage for <see cref="EnumSetting"/>, which is why the int conversion below exists:
    /// enums are persisted as the float they round-trip through rather than as a second field type.
    /// </remarks>
    [Serializable]
    internal class FloatSetting : SettingBase
    {
        [SerializeField]
        private float _value;

        internal float Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    CommitChange();
                }
            }
        }

        internal FloatSetting(float defaultValue, Action onChange = null)
            : base(defaultValue, onChange)
        {
            _value = defaultValue;
        }

        /// <param name="showReset">Draws the revert button at the right of the row.</param>
        internal void DrawField(string label, bool showReset = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            DrawField(new GUIContent(label), showReset, style, options);
        }

        /// <inheritdoc cref="DrawField(string, bool, GUIStyle, GUILayoutOption[])"/>
        internal void DrawField(GUIContent label, bool showReset = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            using (new GUILayout.HorizontalScope())
            {
                if (style == null)
                {
                    style = EditorStyles.numberField;
                }

                Value = EditorGUILayout.FloatField(label, Value, style, options);
                if (showReset && DrawResetButton())
                {
                    Reset();
                }
            }
        }

        /// <summary>
        /// Draws the field with an explicit label width, for settings rows narrower than the
        /// inspector's default label column.
        /// </summary>
        /// <remarks>
        /// The width is reset to zero rather than to whatever it was, matching the shipped builds;
        /// zero restores Unity's own default, so this is only correct when the caller was not
        /// already inside a label-width override of its own.
        /// </remarks>
        internal void DrawFieldWithLabelWidth(string label, float labelWidth, bool showReset = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            DrawFieldWithLabelWidth(new GUIContent(label), labelWidth, showReset, style, options);
        }

        /// <inheritdoc cref="DrawFieldWithLabelWidth(string, float, bool, GUIStyle, GUILayoutOption[])"/>
        internal void DrawFieldWithLabelWidth(GUIContent label, float labelWidth, bool showReset = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            EditorGUIUtility.labelWidth = labelWidth;
            DrawField(label, showReset, style, options);
            EditorGUIUtility.labelWidth = 0f;
        }

        internal void DrawSlider(string label, float min, float max, bool showReset = true, params GUILayoutOption[] options)
        {
            DrawSlider(new GUIContent(label), min, max, showReset, options);
        }

        /// <inheritdoc cref="DrawSlider(string, float, float, bool, GUILayoutOption[])"/>
        internal void DrawSlider(GUIContent label, float min, float max, bool showReset = true, params GUILayoutOption[] options)
        {
            using (new GUILayout.HorizontalScope())
            {
                Value = EditorGUILayout.Slider(label, Value, min, max, options);

                // DEOBF-BUG(resolved): the ControllerEditor export has `while` rather than `if`
                // here, which would spin forever on the click; ADOverhaul's copy of the same method
                // has `if`, so the `while` is a de4dot control-flow-recovery fault. Same fault
                // confirmed against the original IL on AnimatorTypeCache.ParameterEntry.Source.
                if (showReset && DrawResetButton())
                {
                    Reset();
                }
            }
        }

        /// <summary>Draws a slider over the 0..1 range, for the many settings that are ratios.</summary>
        internal void DrawNormalizedSlider(string label, bool showReset = true, params GUILayoutOption[] options)
        {
            DrawNormalizedSlider(new GUIContent(label), showReset, options);
        }

        /// <inheritdoc cref="DrawNormalizedSlider(string, bool, GUILayoutOption[])"/>
        internal void DrawNormalizedSlider(GUIContent label, bool showReset = true, params GUILayoutOption[] options)
        {
            DrawSlider(label, 0f, 1f, showReset, options);
        }

        internal override void Reset()
        {
            Value = (float)defaultValue;
        }

        public static implicit operator int(FloatSetting setting)
        {
            return (int)setting._value;
        }

        public static implicit operator float(FloatSetting setting)
        {
            return setting._value;
        }
    }

    /// <summary>
    /// A persisted enum setting, stored as the underlying <see cref="FloatSetting"/> so that the
    /// enum type itself never has to be serialized.
    /// </summary>
    /// <remarks>
    /// Nothing ties an instance to one enum type: the type is supplied per call at the drawing and
    /// reading sites. That is what allows the same stored value to be read as a plain enum or as a
    /// flags mask, and it is also why a mismatched <typeparamref name="T"/> is not caught.
    /// </remarks>
    [Serializable]
    internal class EnumSetting : FloatSetting
    {
        /// <remarks>
        /// The decompilation shows <c>[SerializeField]</c> on this property, which cannot be what
        /// was written — the attribute does not apply to properties, and Unity would ignore it in
        /// any case. The persisted state is the inherited float field.
        /// </remarks>
        internal int IntValue
        {
            get => (int)Value;
            set => Value = value;
        }

        internal EnumSetting(int defaultValue, Action onChange = null)
            : base(defaultValue, onChange)
        {
        }

        internal T GetEnumValue<T>() where T : Enum
        {
            return (T)(object)IntValue;
        }

        internal void DrawIntField(GUIContent label, GUIStyle style = null, params GUILayoutOption[] options)
        {
            if (style == null)
            {
                style = EditorStyles.numberField;
            }

            IntValue = EditorGUILayout.IntField(label, IntValue, style, options);
        }

        /// <inheritdoc cref="DrawIntField(GUIContent, GUIStyle, GUILayoutOption[])"/>
        internal void DrawIntField(string label, GUIStyle style = null, params GUILayoutOption[] options)
        {
            DrawIntField(new GUIContent(label), style, options);
        }

        /// <param name="flags">
        /// Draws a multi-select mask rather than a single-choice popup, for enums whose members are
        /// bit flags.
        /// </param>
        internal void DrawEnumPopup<T>(GUIContent label, bool flags = false, GUIStyle style = null, params GUILayoutOption[] options) where T : Enum
        {
            if (style == null)
            {
                style = EditorStyles.popup;
            }

            IntValue = flags
                ? (int)(object)EditorGUILayout.EnumFlagsField(label, (T)(object)IntValue, style, options)
                : (int)(object)EditorGUILayout.EnumPopup(label, (T)(object)IntValue, style, options);
        }

        /// <inheritdoc cref="DrawEnumPopup{T}(GUIContent, bool, GUIStyle, GUILayoutOption[])"/>
        internal void DrawEnumPopup<T>(string label, bool flags = false, GUIStyle style = null, params GUILayoutOption[] options) where T : Enum
        {
            DrawEnumPopup<T>(new GUIContent(label), flags, style, options);
        }

        /// <summary>Creates a setting defaulting to an enum member, without the cast at the call site.</summary>
        internal static EnumSetting FromEnum<T>(T defaultValue, Action onChange = null) where T : Enum
        {
            return new EnumSetting((int)(object)defaultValue, onChange);
        }

        public static implicit operator int(EnumSetting setting)
        {
            return setting.IntValue;
        }

        public static implicit operator float(EnumSetting setting)
        {
            return setting.IntValue;
        }
    }

    /// <summary>A persisted <see cref="string"/> setting.</summary>
    [Serializable]
    internal class StringSetting : SettingBase
    {
        [SerializeField]
        private string _value;

        internal string Value
        {
            get => _value;
            set
            {
                // The ControllerEditor decompilation renders this guard's body as an infinite loop
                // that only assigns the field; ADOverhaul's copy has the three statements below,
                // which is plainly what both were.
                if (_value != value)
                {
                    _value = value;
                    CommitChange();
                }
            }
        }

        internal StringSetting(string defaultValue = "", Action onChange = null)
            : base(defaultValue, onChange)
        {
            _value = defaultValue;
        }

        /// <param name="delayed">
        /// Commits only when the user presses Return or leaves the field, rather than on every
        /// keystroke. On by default because the alternative saves — and fires onChange — once per
        /// character typed.
        /// </param>
        internal void Draw(string label, bool showReset = true, bool delayed = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            Draw(new GUIContent(label), showReset, delayed, style, options);
        }

        /// <inheritdoc cref="Draw(string, bool, bool, GUIStyle, GUILayoutOption[])"/>
        internal void Draw(GUIContent label, bool showReset = true, bool delayed = true, GUIStyle style = null, params GUILayoutOption[] options)
        {
            using (new GUILayout.HorizontalScope())
            {
                if (style == null)
                {
                    style = EditorStyles.textField;
                }

                Value = delayed
                    ? EditorGUILayout.DelayedTextField(label, Value, style, options)
                    : EditorGUILayout.TextField(label, Value, style, options);

                if (showReset && DrawResetButton())
                {
                    Reset();
                }
            }
        }

        internal override void Reset()
        {
            Value = (string)defaultValue;
        }

        public override string ToString()
        {
            return Value;
        }

        public static implicit operator string(StringSetting setting)
        {
            return setting._value;
        }
    }
}
