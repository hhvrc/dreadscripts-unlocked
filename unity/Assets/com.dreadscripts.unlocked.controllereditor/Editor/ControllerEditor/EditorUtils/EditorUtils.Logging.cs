// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
//   static Colorize        -> Colorize(string, Color),   line 2358
//   static Colorize        -> Colorize(string, LogType), line 2363
//   static Log             -> Log,                       line 2378
//   static LogColored      -> LogColored,                line 2399
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// NOTES
// This is the whole rich-text logging family. The severity parameter is Unity's LogType, not the
// tools' own CustomLogType: the switches distinguish Assert and Exception, which that type lacks.
// The three tints come from Common.EditorPalette. The shipped errorColor, warningColor and validColor
// (lines 2031-2035) hold the same RGB values and nothing in the export assigns them after
// initialization, so the read-only palette gives the same tags.
//
// Audit status: VERIFIED -- all four methods diffed in full against the current export, including both
// default arguments, the shared Error, Assert and Exception tint and the silent Assert case in Log. The
// only code change since a81abe4 is the move to EditorPalette, whose three colors match the export.

using System;
using UnityEngine;

using DreadScripts.Common;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>
        /// Wraps <paramref name="message"/> in a rich-text colour tag, for display in the console.
        /// </summary>
        internal static string Colorize(this string message, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + message + "</color>";
        }

        /// <summary>
        /// Tints <paramref name="message"/> according to its severity, so a log line reads as its
        /// own severity even where Unity draws them all alike.
        /// </summary>
        /// <remarks>
        /// Assert and Exception share the error tint: all three mean the operation failed, and the
        /// distinction between them only matters to the console entry itself.
        /// </remarks>
        internal static string Colorize(this string message, LogType logType)
        {
            switch (logType)
            {
                case LogType.Error:
                case LogType.Assert:
                case LogType.Exception:
                    return message.Colorize(EditorPalette.Error);
                case LogType.Warning:
                    return message.Colorize(EditorPalette.Warning);
                default:
                    return message.Colorize(EditorPalette.Valid);
            }
        }

        /// <summary>
        /// Sends <paramref name="message"/> to the console at the given severity.
        /// </summary>
        /// <remarks>
        /// <see cref="LogType.Exception"/> is raised through a freshly constructed
        /// <see cref="Exception"/> because Unity has no way to log an exception from a plain
        /// string; the resulting entry carries no useful stack trace of its own.
        /// <see cref="LogType.Assert"/> is deliberately silent -- the original swallows it rather
        /// than forwarding to <c>Debug.LogAssertion</c>, so an assert-severity message is dropped.
        /// </remarks>
        internal static void Log(this string message, LogType logType = LogType.Log)
        {
            switch (logType)
            {
                case LogType.Exception:
                    Debug.LogException(new Exception(message));
                    break;
                case LogType.Assert:
                    break;
                case LogType.Warning:
                    Debug.LogWarning(message);
                    break;
                case LogType.Error:
                    Debug.LogError(message);
                    break;
                default:
                    Debug.Log(message);
                    break;
            }
        }

        /// <summary>
        /// Tints <paramref name="message"/> for its severity and logs it, which is how nearly every
        /// call site wants both steps.
        /// </summary>
        internal static void LogColored(this string message, LogType logType = LogType.Log)
        {
            message.Colorize(logType).Log(logType);
        }
    }
}
