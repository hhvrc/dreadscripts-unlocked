// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/AnimatorTypeCache.cs
//   ParameterDriverBinding             -> ParameterDriverBinding,   line 12
//     GetLocalOnly / SetLocalOnly      -> LocalOnly,                line 184
//     GetParameter                     -> GetParameter,             line 209
//     RemoveParameter                  -> RemoveParameter,          line 214
//     AddParameter                     -> AddParameter,             line 226
//     Apply -> NOT PORTED, line 234 -- its one ApplyModifiedProperties call is inlined at each caller
//   ParameterDriverBinding.ParameterEntry            -> ParameterEntry,   line 14
//     ChangeType                                     -> ChangeType,       line 16
//     GetDeferApply / SetDeferApply                  -> DeferApply,       line 29
//     GetName / SetName                              -> Name,             line 45
//     GetSource / SetSource                          -> Source,           line 61
//     GetValue / SetValue                            -> Value,            line 90
//     GetChance / SetChance                          -> Chance,           line 106
//     GetValueMin / SetValueMin                      -> ValueMin,         line 122
//     GetValueMax / SetValueMax                      -> ValueMax,         line 138
//     GetChangeType / SetChangeType                  -> Type,             line 154
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// Every Get*/Set* pair above is marked [SpecialName] in the shipped assembly - they are property
// accessors whose property definitions the obfuscator stripped, and they are restored as properties
// here.
// DEOBF-BUG(resolved): ParameterEntry.Source's setter deviates from reverse-engineering/export/, which renders it
// as an infinite `while (!GetDeferApply())` loop (AnimatorTypeCache.cs line 80). The correct form
// was recovered by tracing the original obfuscated IL, not guessed -- see the comment at the
// setter. reverse-engineering/export/ will keep showing the loop until de4dot's control-flow recovery is fixed, so
// do not "restore" it to match.
//
// Audit status: VERIFIED -- rechecked 2026-12-27 against the current export, lines 12-238. Compared both
// types' fields and constructors, the enum, all eight ParameterEntry properties, LocalOnly,
// GetParameter, RemoveParameter and AddParameter. Since a81abe4 only Apply was removed. Its body was
// serializedObject.ApplyModifiedProperties(), and every former call now makes that call on the same
// object under the same DeferApply condition. Type still applies unconditionally, as exported.
// Source's setter is the sole behavioral difference. The export still shows the while loop described
// above. The if relies on the original-IL trace recorded in the RE notes, which was not repeated here.
// Nothing in the export's loop can clear deferApply, and the other deferred setters use an if.
// No package code currently constructs ParameterDriverBinding. StateSection's replacement editor
// was not reviewed as part of this file.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class AnimatorTypeCache
    {
        /// <summary>
        /// Read/write access to a VRChat parameter-driver state behaviour without referencing its
        /// type.
        /// </summary>
        /// <remarks>
        /// The behaviour is held as a plain <see cref="StateMachineBehaviour"/> and every field is
        /// reached through its <see cref="SerializedObject"/>, so this compiles and runs in projects
        /// that do not have the SDK — see <see cref="AnimatorTypeCache"/>. Going through the
        /// serialized object also gets undo and dirtying for free, which direct field assignment on
        /// the behaviour would not.
        /// </remarks>
        internal class ParameterDriverBinding
        {
            internal StateMachineBehaviour behaviour;

            internal SerializedObject serializedObject;

            internal List<ParameterEntry> parameters = new List<ParameterEntry>();

            internal SerializedProperty parametersProperty;

            private readonly SerializedProperty localOnlyProperty;

            /// <summary>
            /// One entry in the driver's parameter list.
            /// </summary>
            /// <remarks>
            /// Each setter applies the serialized object immediately, so a value edited in the
            /// inspector survives even if nothing else forces a write. <see cref="DeferApply"/>
            /// suspends that for the duration of a multi-field edit.
            /// </remarks>
            internal class ParameterEntry
            {
                /// <summary>How the driver changes the parameter it names.</summary>
                internal enum ChangeType
                {
                    Set,
                    Add,
                    Random
                }

                internal ParameterDriverBinding driver;

                internal SerializedProperty property;

                private bool deferApply;

                internal ParameterEntry(ParameterDriverBinding driver, SerializedProperty property)
                {
                    this.driver = driver;
                    this.property = property;
                }

                /// <summary>
                /// While true, setters change the serialized property without applying. Clearing it
                /// applies once, so a group of edits costs a single apply.
                /// </summary>
                internal bool DeferApply
                {
                    get
                    {
                        return deferApply;
                    }
                    set
                    {
                        if (deferApply && !value)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }

                        deferApply = value;
                    }
                }

                /// <summary>The parameter this entry drives.</summary>
                internal string Name
                {
                    get
                    {
                        return property.FindPropertyRelative("name").stringValue;
                    }
                    set
                    {
                        property.FindPropertyRelative("name").stringValue = value;
                        if (!DeferApply)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }
                    }
                }

                /// <summary>
                /// The parameter copied from, for the driver's copy mode.
                /// </summary>
                /// <remarks>
                /// Guarded because "source" only exists on SDK versions that support copying; on
                /// older ones <see cref="SerializedProperty.FindPropertyRelative"/> returns null and
                /// the field access throws, which is reported as an empty name rather than an error.
                /// </remarks>
                internal string Source
                {
                    get
                    {
                        try
                        {
                            return property.FindPropertyRelative("source").stringValue;
                        }
                        catch
                        {
                            return string.Empty;
                        }
                    }
                    set
                    {
                        try
                        {
                            property.FindPropertyRelative("source").stringValue = value;

                            // DEOBF-BUG(resolved): reverse-engineering/export/ renders this as `while (!DeferApply)`, never
                            // terminates -- Apply() cannot clear the flag. That loop is not in the
                            // shipped product. The original method is a Reactor XOR-switch state
                            // machine (ControllerEditor.dll, AttrProperty::TestPage, RVA 0x75f78);
                            // tracing its dispatch gives GetDeferApply() false -> Apply() once ->
                            // ret, and true -> ret immediately. That is the plain `if` below, and it
                            // matches all seven sibling setters, which Reactor never flattened and
                            // whose IL de4dot therefore leaves as a correct forward branch.
                            if (!DeferApply)
                            {
                                driver.serializedObject.ApplyModifiedProperties();
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                /// <summary>The value written, added, or used as the fixed operand.</summary>
                internal float Value
                {
                    get
                    {
                        return property.FindPropertyRelative("value").floatValue;
                    }
                    set
                    {
                        property.FindPropertyRelative("value").floatValue = value;
                        if (!DeferApply)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }
                    }
                }

                /// <summary>Probability the random change picks the upper of its two outcomes.</summary>
                internal float Chance
                {
                    get
                    {
                        return property.FindPropertyRelative("chance").floatValue;
                    }
                    set
                    {
                        property.FindPropertyRelative("chance").floatValue = value;
                        if (!DeferApply)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }
                    }
                }

                /// <summary>Lower bound of the random range.</summary>
                internal float ValueMin
                {
                    get
                    {
                        return property.FindPropertyRelative("valueMin").floatValue;
                    }
                    set
                    {
                        property.FindPropertyRelative("valueMin").floatValue = value;
                        if (!DeferApply)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }
                    }
                }

                /// <summary>Upper bound of the random range.</summary>
                internal float ValueMax
                {
                    get
                    {
                        return property.FindPropertyRelative("valueMax").floatValue;
                    }
                    set
                    {
                        property.FindPropertyRelative("valueMax").floatValue = value;
                        if (!DeferApply)
                        {
                            driver.serializedObject.ApplyModifiedProperties();
                        }
                    }
                }

                /// <summary>
                /// Which operation the entry performs. Backed by the SDK's "type" enum field, read as
                /// an index so the SDK's own enum never has to be named.
                /// </summary>
                /// <remarks>
                /// Unlike the other setters this one applies unconditionally, ignoring
                /// <see cref="DeferApply"/> — changing the operation changes which of the other
                /// fields the inspector draws, so the applied state has to be current before the next
                /// repaint.
                /// </remarks>
                internal ChangeType Type
                {
                    get
                    {
                        return (ChangeType)property.FindPropertyRelative("type").enumValueIndex;
                    }
                    set
                    {
                        property.FindPropertyRelative("type").enumValueIndex = (int)value;
                        driver.serializedObject.ApplyModifiedProperties();
                    }
                }
            }

            /// <summary>Whether the driver runs only on the local player.</summary>
            internal bool LocalOnly
            {
                get
                {
                    return localOnlyProperty.boolValue;
                }
                set
                {
                    localOnlyProperty.boolValue = value;
                    serializedObject.ApplyModifiedProperties();
                }
            }

            internal ParameterDriverBinding(StateMachineBehaviour behaviour)
            {
                this.behaviour = behaviour;
                serializedObject = new SerializedObject(behaviour);
                parametersProperty = serializedObject.FindProperty("parameters");
                localOnlyProperty = serializedObject.FindProperty("localOnly");

                for (int i = 0; i < parametersProperty.arraySize; i++)
                {
                    parameters.Add(new ParameterEntry(this, parametersProperty.GetArrayElementAtIndex(i)));
                }
            }

            /// <summary>
            /// A fresh entry for the element at <paramref name="index"/>, which is not the instance
            /// held in <see cref="parameters"/> at that index.
            /// </summary>
            internal ParameterEntry GetParameter(int index)
            {
                return new ParameterEntry(this, parametersProperty.GetArrayElementAtIndex(index));
            }

            /// <summary>
            /// Removes an entry. Returns true when the driver has no parameters left, which is the
            /// caller's cue that the behaviour itself is now pointless.
            /// </summary>
            internal bool RemoveParameter(int index)
            {
                parameters.RemoveAt(index);
                parametersProperty.DeleteArrayElementAtIndex(index);
                serializedObject.ApplyModifiedProperties();
                return parametersProperty.arraySize == 0;
            }

            internal ParameterEntry AddParameter()
            {
                parametersProperty.InsertArrayElementAtIndex(parametersProperty.arraySize);
                parameters.Add(new ParameterEntry(this, parametersProperty.GetArrayElementAtIndex(parametersProperty.arraySize - 1)));
                serializedObject.ApplyModifiedProperties();
                return GetParameter(parametersProperty.arraySize - 1);
            }
        }
    }
}
