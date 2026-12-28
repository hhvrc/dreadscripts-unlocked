// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOEditorUtility.cs
//
//   delayedActions  -> delayedCalls, line 1546
//   DelayCall       -> DelayCall, line 1806
//   RunDelayedCalls -> RunDelayedCalls, line 1817
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// 2019 vs 2022
// The queue and both methods agree (2019 lines 1774, 2041 and 2052).
//
// NOTES
// DelayCall returns early when the queue already holds work. The export wraps the same two
// subscription statements in the opposite test.
// The Remove before Combine is kept as shipped. An action that queues more work on an empty queue
// subscribes RunDelayedCalls again while it is still draining. The same loop runs that work, and the
// Remove at the end drops the extra subscription. An earlier note here said Unity clears delayCall
// after it fires. UnityEditor.CoreModule clears it before invoking the callbacks.
//
// Audit status: VERIFIED -- the queue and both methods were compared statement by statement with both
// builds. Queue order, the empty-queue test, exception logging and both delegate updates match.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal static partial class ADOEditorUtility
    {
        /// <summary>Work handed to <see cref="DelayCall"/> and not yet run, oldest first.</summary>
        private static readonly Queue<Action> delayedCalls = new Queue<Action>();

        /// <summary>
        /// Runs <paramref name="action"/> after the current editor tick, in the order it was queued.
        /// </summary>
        /// <remarks>
        /// For work that must not happen inside <c>OnGUI</c> -- destroying an object, reloading an
        /// asset, opening a window -- because doing it mid-layout desynchronises IMGUI's layout and
        /// repaint passes. <see cref="EditorApplication.delayCall"/> alone would do that, but it
        /// gives no ordering guarantee between subscribers and swallows nothing; the queue here adds
        /// both FIFO order and per-item exception isolation.
        /// </remarks>
        internal static void DelayCall(Action action)
        {
            // Only the first item arms the callback; anything queued while it is already armed just
            // joins the queue.
            bool wasEmpty = delayedCalls.Count == 0;
            delayedCalls.Enqueue(action);

            if (!wasEmpty)
            {
                return;
            }

            EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
            EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Combine(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
        }

        /// <summary>
        /// Drains the queue, then unsubscribes so an empty queue costs nothing per tick.
        /// </summary>
        /// <remarks>
        /// A throwing item is logged and the drain continues, so one bad callback cannot strand the
        /// rest of the queue. Items queued from inside an item are picked up by the same drain,
        /// because the loop re-reads the count.
        /// </remarks>
        private static void RunDelayedCalls()
        {
            while (delayedCalls.Count != 0)
            {
                Action action = delayedCalls.Dequeue();
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            EditorApplication.delayCall = (EditorApplication.CallbackFunction)Delegate.Remove(EditorApplication.delayCall, new EditorApplication.CallbackFunction(RunDelayedCalls));
        }
    }
}
