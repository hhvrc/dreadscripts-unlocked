// Reconstructed from: reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/EditorUtils.cs
//
//   static ForEachClip      -> ForEachClip(BlendTree),      line 3490
//   static AnyClip          -> AnyClip(BlendTree),          line 3499
//   static ForEachBlendTree -> ForEachBlendTree,            line 3524
//   static AnyBlendTree     -> AnyBlendTree,                line 3533
//   static ForEachMotion    -> ForEachMotion,               line 3542
//   static ForEachMotion    -> ForEachMotion(onTree, onClip), line 3555
//   static AnyMotion        -> AnyMotion,                   line 3568
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the type and
// member names are the durable reference.
//
// DELIBERATE DEVIATION
// The two-callback ForEachMotion accepts null callbacks. The shipped wrapper calls them unguarded, yet
// its avatar mask caller (line 4430) passes null for the tree callback and would throw on the first
// blend tree. EditorUtils.AvatarMasks makes the same call here and skips the trees.
// CollectUsedParametersInStateMachine passes null for the clip callback and throws on the first clip.
//
// NOTES
// Each walker comes as a pair: an Any* form that stops when its visitor returns true, and a ForEach*
// form built on it with a visitor that always returns false.
// AnyClip's includeNested controls whether nested trees are entered. AnyBlendTree also has includeSelf
// for the tree it was called on. Direct children are visited whatever the flags say.
// The shipped AnyBlendTree tests a child and then recurses with includeSelf false. The port recurses
// with includeSelf true instead. Both test each child once, before its descendants.
//
// Audit status: VERIFIED -- all seven methods and their closures diffed in full against the current
// export, including defaults, null and type tests, visit order and early exit. The changes since a81abe4
// are the equivalent AnyBlendTree recursion and the null callbacks described above.

using System;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;

namespace DreadScripts.ControllerEditor
{
    internal static partial class EditorUtils
    {
        /// <summary>Runs <paramref name="action"/> against every clip under the blend tree.</summary>
        internal static void ForEachClip(this BlendTree tree, Action<AnimationClip> action, bool includeNested = true)
        {
            tree.AnyClip(c =>
            {
                action(c);
                return false;
            }, includeNested);
        }

        /// <summary>
        /// Whether any clip under the blend tree satisfies <paramref name="predicate"/>, stopping
        /// at the first that does.
        /// </summary>
        internal static bool AnyClip(this BlendTree tree, Func<AnimationClip, bool> predicate,
            bool includeNested = true)
        {
            foreach (ChildMotion child in tree.children)
            {
                if (child.motion == null)
                {
                    continue;
                }

                if (child.motion is AnimationClip clip)
                {
                    if (predicate(clip))
                    {
                        return true;
                    }
                }
                else if (includeNested && child.motion is BlendTree nested && nested.AnyClip(predicate))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Runs <paramref name="action"/> against the tree and every tree under it.</summary>
        internal static void ForEachBlendTree(this BlendTree tree, Action<BlendTree> action,
            bool includeNested = true, bool includeSelf = true)
        {
            tree.AnyBlendTree(t =>
            {
                action(t);
                return false;
            }, includeNested, includeSelf);
        }

        /// <summary>
        /// Whether the tree or any tree under it satisfies <paramref name="predicate"/>, stopping
        /// at the first that does.
        /// </summary>
        internal static bool AnyBlendTree(this BlendTree tree, Func<BlendTree, bool> predicate,
            bool includeNested = true, bool includeSelf = true)
        {
            if (includeSelf && predicate(tree))
            {
                return true;
            }

            return tree.children.Any(c =>
            {
                if (!(c.motion is BlendTree child) || !child)
                {
                    return false;
                }

                return includeNested ? child.AnyBlendTree(predicate) : predicate(child);
            });
        }

        /// <summary>
        /// Runs <paramref name="action"/> against every motion in the tree rooted at
        /// <paramref name="motion"/> -- both the blend trees and the clips.
        /// </summary>
        internal static void ForEachMotion(this Motion motion, Action<Motion> action)
        {
            motion.AnyMotion(t =>
            {
                action(t);
                return false;
            }, c =>
            {
                action(c);
                return false;
            });
        }

        /// <summary>
        /// <see cref="ForEachMotion(Motion, Action{Motion})"/> with the blend trees and the clips
        /// handled by separate callbacks.
        /// </summary>
        internal static void ForEachMotion(this Motion motion, Action<BlendTree> onTree, Action<AnimationClip> onClip)
        {
            motion.AnyMotion(t =>
            {
                onTree?.Invoke(t);
                return false;
            }, c =>
            {
                onClip?.Invoke(c);
                return false;
            });
        }

        /// <summary>
        /// Whether any motion in the tree rooted at <paramref name="motion"/> satisfies the
        /// predicate for its kind, stopping at the first that does. Either predicate may be null
        /// to ignore that kind; a null motion is not a match.
        /// </summary>
        /// <remarks>
        /// A blend tree is offered to <paramref name="onTree"/> before its children are walked, so
        /// a predicate that matches the root never sees the children at all.
        /// </remarks>
        internal static bool AnyMotion(this Motion motion, Func<BlendTree, bool> onTree,
            Func<AnimationClip, bool> onClip)
        {
            if (motion == null)
            {
                return false;
            }

            if (motion is BlendTree tree)
            {
                if (onTree != null && onTree(tree))
                {
                    return true;
                }

                foreach (ChildMotion child in tree.children)
                {
                    if (child.motion.AnyMotion(onTree, onClip))
                    {
                        return true;
                    }
                }

                return false;
            }

            return onClip != null && motion is AnimationClip clip && onClip(clip);
        }
    }
}
