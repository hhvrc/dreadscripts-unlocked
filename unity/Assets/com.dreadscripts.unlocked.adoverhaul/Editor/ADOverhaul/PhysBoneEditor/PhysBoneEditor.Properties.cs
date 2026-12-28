// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   version -> version, line 2351
//   integrationType -> integrationType, line 2353
//   rootTransform -> rootTransform, line 2355
//   ignoreTransforms -> ignoreTransforms, line 2357
//   endpointPosition -> endpointPosition, line 2359
//   multiChildType -> multiChildType, line 2361
//   pull -> pull, line 2363
//   pullCurve -> pullCurve, line 2365
//   spring -> spring, line 2367
//   springCurve -> springCurve, line 2369
//   stiffness -> stiffness, line 2371
//   stiffnessCurve -> stiffnessCurve, line 2373
//   immobile -> immobile, line 2375
//   immobileType -> immobileType, line 2377
//   immobileCurve -> immobileCurve, line 2379
//   gravity -> gravity, line 2381
//   gravityCurve -> gravityCurve, line 2383
//   gravityFalloff -> gravityFalloff, line 2385
//   gravityFalloffCurve -> gravityFalloffCurve, line 2387
//   allowCollision -> allowCollision, line 2389
//   collisionFilter -> collisionFilter, line 2391
//   radius -> radius, line 2393
//   radiusCurve -> radiusCurve, line 2395
//   colliders -> colliders, line 2397
//   limitType -> limitType, line 2399
//   maxAngleX -> maxAngleX, line 2401
//   maxAngleXCurve -> maxAngleXCurve, line 2403
//   maxAngleZ -> maxAngleZ, line 2405
//   maxAngleZCurve -> maxAngleZCurve, line 2407
//   limitRotation -> limitRotation, line 2409
//   limitRotationX -> limitRotationX, line 2411
//   limitRotationY -> limitRotationY, line 2413
//   limitRotationZ -> limitRotationZ, line 2415
//   limitRotationXCurve -> limitRotationXCurve, line 2417
//   limitRotationYCurve -> limitRotationYCurve, line 2419
//   limitRotationZCurve -> limitRotationZCurve, line 2421
//   allowGrabbing -> allowGrabbing, line 2423
//   grabFilter -> grabFilter, line 2425
//   allowPosing -> allowPosing, line 2427
//   poseFilter -> poseFilter, line 2429
//   grabMovement -> grabMovement, line 2431
//   snapToHand -> snapToHand, line 2433
//   stretchMotion -> stretchMotion, line 2435
//   stretchMotionCurve -> stretchMotionCurve, line 2437
//   maxStretch -> maxStretch, line 2439
//   maxStretchCurve -> maxStretchCurve, line 2441
//   maxSquish -> maxSquish, line 2443
//   maxSquishCurve -> maxSquishCurve, line 2445
//   isAnimated -> isAnimated, line 2447
//   parameter -> parameter, line 2449
//   resetWhenDisabled -> resetWhenDisabled, line 2451
//   showGizmos -> showGizmos, line 2453
//   boneOpacity -> boneOpacity, line 2455
//   limitOpacity -> limitOpacity, line 2457
//   bindings -> bindings, line 2459
//   bindingLabels -> bindingLabels, line 2461
//   bindingPopupValues -> bindingPopupValues, line 2463
//   popupValueToBindingIndex -> popupValueToBindingIndex, line 2465
//   bindingIndexToPopupValue -> bindingIndexToPopupValue, line 2467
//   bindingLabelsBuilt -> bindingLabelsBuilt, line 2469
//   CacheProperties -> CacheProperties, line 3780
//
// Line numbers are relative to the decompiled snapshot at the time of the port; the member names
// are the durable reference.
//
// DELIBERATE DEVIATION
// bindings is internal here and private in the export. The enclosing class is lifted out of
// ADOverhaul, as PhysBoneEditor.cs records.
//
// 2019 vs 2022
// The property fields (2019 lines 2677-2783), the binding tables (2785-2795) and CacheProperties
// (4051-4146) have the same contents in the same order.
//
// NOTES
// The declarations are grouped differently here: grabFilter follows poseFilter, where the export has
// it before allowPosing. The order of the FindProperty calls is unchanged.
//
// Audit status: VERIFIED -- all 54 property names were checked against the export, and the 54 lookups
// and 15 binding constructor calls match both builds in order, receiver and arguments. The three
// limitRotation axes come from FindPropertyRelative. The label and index table build was compared
// statement by statement.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreadScripts.ADOverhaul
{
    internal sealed partial class PhysBoneEditor
    {
        private static SerializedProperty version;
        private static SerializedProperty integrationType;
        private static SerializedProperty rootTransform;
        private static SerializedProperty ignoreTransforms;
        private static SerializedProperty endpointPosition;
        private static SerializedProperty multiChildType;

        private static SerializedProperty pull;
        private static SerializedProperty pullCurve;
        private static SerializedProperty spring;
        private static SerializedProperty springCurve;
        private static SerializedProperty stiffness;
        private static SerializedProperty stiffnessCurve;
        private static SerializedProperty immobile;

        /// <summary>
        /// Null on SDK versions that predate the setting; the inspector tests it before drawing the
        /// field rather than assuming it exists.
        /// </summary>
        private static SerializedProperty immobileType;

        private static SerializedProperty immobileCurve;
        private static SerializedProperty gravity;
        private static SerializedProperty gravityCurve;
        private static SerializedProperty gravityFalloff;
        private static SerializedProperty gravityFalloffCurve;

        private static SerializedProperty allowCollision;

        /// <summary>
        /// Present only on SDK versions where <c>allowCollision</c> became a three-state permission
        /// with a companion filter. Its nullness is what the inspector branches on to decide between
        /// drawing a plain toggle and drawing the permission-plus-filter pair.
        /// </summary>
        private static SerializedProperty collisionFilter;

        private static SerializedProperty radius;
        private static SerializedProperty radiusCurve;
        private static SerializedProperty colliders;

        private static SerializedProperty limitType;
        private static SerializedProperty maxAngleX;
        private static SerializedProperty maxAngleXCurve;
        private static SerializedProperty maxAngleZ;
        private static SerializedProperty maxAngleZCurve;

        /// <summary>The Vector3 the three per-axis limit rotations are children of.</summary>
        private static SerializedProperty limitRotation;

        private static SerializedProperty limitRotationX;
        private static SerializedProperty limitRotationY;
        private static SerializedProperty limitRotationZ;
        private static SerializedProperty limitRotationXCurve;
        private static SerializedProperty limitRotationYCurve;
        private static SerializedProperty limitRotationZCurve;

        private static SerializedProperty allowGrabbing;
        private static SerializedProperty allowPosing;
        private static SerializedProperty poseFilter;
        private static SerializedProperty grabFilter;
        private static SerializedProperty grabMovement;
        private static SerializedProperty snapToHand;

        private static SerializedProperty stretchMotion;
        private static SerializedProperty stretchMotionCurve;
        private static SerializedProperty maxStretch;
        private static SerializedProperty maxStretchCurve;
        private static SerializedProperty maxSquish;
        private static SerializedProperty maxSquishCurve;

        private static SerializedProperty isAnimated;
        private static SerializedProperty parameter;
        private static SerializedProperty resetWhenDisabled;

        private static SerializedProperty showGizmos;
        private static SerializedProperty boneOpacity;
        private static SerializedProperty limitOpacity;

        /// <summary>
        /// Every value/curve pair the inspector can draw or edit, in the fixed order the rest of the
        /// editor indexes it by. Index 6 is <c>radius</c> and index 12 is <c>stretchMotion</c>; the
        /// literal indices in the drawing code refer to positions in this array.
        /// </summary>
        internal static PropertyBinding[] bindings;

        /// <summary>
        /// Labels for the property-edit picker, covering only the bindings whose value property
        /// actually resolved.
        /// </summary>
        private static GUIContent[] bindingLabels;

        /// <summary>
        /// Popup values running 0..n-1 alongside <see cref="bindingLabels"/>. These are dense
        /// positions in the filtered label list, not indices into <see cref="bindings"/>;
        /// <see cref="popupValueToBindingIndex"/> converts between them.
        /// </summary>
        private static int[] bindingPopupValues;

        /// <summary>Popup value to index in <see cref="bindings"/>.</summary>
        private static Dictionary<int, int> popupValueToBindingIndex;

        /// <summary>Index in <see cref="bindings"/> to popup value, the inverse of the above.</summary>
        private static Dictionary<int, int> bindingIndexToPopupValue;

        /// <summary>
        /// Set once the picker's label and index tables have been built.
        /// </summary>
        /// <remarks>
        /// The tables depend only on which properties the installed SDK has, which cannot change
        /// without a domain reload, so they survive selection changes. The bindings themselves are
        /// rebuilt every time because they hold live properties of a particular SerializedObject.
        /// </remarks>
        private static bool bindingLabelsBuilt;

        /// <summary>
        /// Resolves every property this inspector draws against the current
        /// <see cref="Editor.serializedObject"/> and rebuilds <see cref="bindings"/> from them.
        /// </summary>
        /// <remarks>
        /// Called at the top of each inspector repaint rather than once on enable, because the
        /// properties are cached in statics shared with the static scene-view handler and a
        /// selection change swaps the SerializedObject out from under them.
        /// <para>
        /// Missing properties are left null instead of being treated as an error: the same inspector
        /// is expected to run against several VRChat SDK releases, and the drawing code checks for
        /// nulls where a property is version-dependent.
        /// </para>
        /// </remarks>
        private void CacheProperties()
        {
            version = serializedObject.FindProperty("version");
            integrationType = serializedObject.FindProperty("integrationType");
            rootTransform = serializedObject.FindProperty("rootTransform");
            ignoreTransforms = serializedObject.FindProperty("ignoreTransforms");
            endpointPosition = serializedObject.FindProperty("endpointPosition");
            multiChildType = serializedObject.FindProperty("multiChildType");

            pull = serializedObject.FindProperty("pull");
            pullCurve = serializedObject.FindProperty("pullCurve");
            spring = serializedObject.FindProperty("spring");
            springCurve = serializedObject.FindProperty("springCurve");
            stiffness = serializedObject.FindProperty("stiffness");
            stiffnessCurve = serializedObject.FindProperty("stiffnessCurve");
            immobile = serializedObject.FindProperty("immobile");
            immobileType = serializedObject.FindProperty("immobileType");
            immobileCurve = serializedObject.FindProperty("immobileCurve");
            gravity = serializedObject.FindProperty("gravity");
            gravityCurve = serializedObject.FindProperty("gravityCurve");
            gravityFalloff = serializedObject.FindProperty("gravityFalloff");
            gravityFalloffCurve = serializedObject.FindProperty("gravityFalloffCurve");

            allowCollision = serializedObject.FindProperty("allowCollision");
            collisionFilter = serializedObject.FindProperty("collisionFilter");
            radius = serializedObject.FindProperty("radius");
            radiusCurve = serializedObject.FindProperty("radiusCurve");
            colliders = serializedObject.FindProperty("colliders");

            limitType = serializedObject.FindProperty("limitType");
            maxAngleX = serializedObject.FindProperty("maxAngleX");
            maxAngleXCurve = serializedObject.FindProperty("maxAngleXCurve");
            maxAngleZ = serializedObject.FindProperty("maxAngleZ");
            maxAngleZCurve = serializedObject.FindProperty("maxAngleZCurve");

            limitRotation = serializedObject.FindProperty("limitRotation");
            limitRotationX = limitRotation.FindPropertyRelative("x");
            limitRotationY = limitRotation.FindPropertyRelative("y");
            limitRotationZ = limitRotation.FindPropertyRelative("z");
            limitRotationXCurve = serializedObject.FindProperty("limitRotationXCurve");
            limitRotationYCurve = serializedObject.FindProperty("limitRotationYCurve");
            limitRotationZCurve = serializedObject.FindProperty("limitRotationZCurve");

            allowGrabbing = serializedObject.FindProperty("allowGrabbing");
            allowPosing = serializedObject.FindProperty("allowPosing");
            poseFilter = serializedObject.FindProperty("poseFilter");
            grabFilter = serializedObject.FindProperty("grabFilter");
            grabMovement = serializedObject.FindProperty("grabMovement");
            snapToHand = serializedObject.FindProperty("snapToHand");

            stretchMotion = serializedObject.FindProperty("stretchMotion");
            stretchMotionCurve = serializedObject.FindProperty("stretchMotionCurve");
            maxStretch = serializedObject.FindProperty("maxStretch");
            maxStretchCurve = serializedObject.FindProperty("maxStretchCurve");
            maxSquish = serializedObject.FindProperty("maxSquish");
            maxSquishCurve = serializedObject.FindProperty("maxSquishCurve");

            isAnimated = serializedObject.FindProperty("isAnimated");
            parameter = serializedObject.FindProperty("parameter");
            resetWhenDisabled = serializedObject.FindProperty("resetWhenDisabled");

            showGizmos = serializedObject.FindProperty("showGizmos");
            boneOpacity = serializedObject.FindProperty("boneOpacity");
            limitOpacity = serializedObject.FindProperty("limitOpacity");

            bindings = new PropertyBinding[15]
            {
                new PropertyBinding(pull, pullCurve),
                new PropertyBinding(spring, springCurve),
                new PropertyBinding(stiffness, stiffnessCurve),
                new PropertyBinding(immobile, immobileCurve),

                // Gravity is signed, so its lower bound is -1 rather than 0. That also puts its
                // scene handle into additive mode; see PropertyBinding.minValue.
                new PropertyBinding(gravity, gravityCurve, -1f),

                new PropertyBinding(gravityFalloff, gravityFalloffCurve),

                // Radius is a world-space distance with no upper bound, and gets the sphere handle.
                new PropertyBinding(radius, radiusCurve, 0f, float.PositiveInfinity, 1),

                new PropertyBinding(maxAngleX, maxAngleXCurve, 0f, 180f),
                new PropertyBinding(maxAngleZ, maxAngleZCurve, 0f, 90f),

                // The three limit rotations are the x/y/z children of a Vector3, whose display names
                // would read as bare axis letters, so they are labelled explicitly.
                new PropertyBinding("Limit Rotation X", limitRotationX, limitRotationXCurve, 0f, 360f),
                new PropertyBinding("Limit Rotation Y", limitRotationY, limitRotationYCurve, 0f, 360f),
                new PropertyBinding("Limit Rotation Z", limitRotationZ, limitRotationZCurve, 0f, 360f),

                new PropertyBinding(stretchMotion, stretchMotionCurve),
                new PropertyBinding(maxStretch, maxStretchCurve, 0f, float.PositiveInfinity),
                new PropertyBinding(maxSquish, maxSquishCurve)
            };

            if (bindingLabelsBuilt)
            {
                return;
            }

            List<GUIContent> labels = new List<GUIContent>();
            popupValueToBindingIndex = new Dictionary<int, int>();
            bindingIndexToPopupValue = new Dictionary<int, int>();

            int popupValue = 0;
            for (int i = 0; i < bindings.Length; i++)
            {
                PropertyBinding binding = bindings[i];
                if (binding.hasValue)
                {
                    labels.Add(new GUIContent(binding.label));
                    popupValueToBindingIndex.Add(popupValue, i);
                    bindingIndexToPopupValue.Add(i, popupValue++);
                }
            }

            bindingLabels = labels.ToArray();
            bindingPopupValues = popupValueToBindingIndex.Keys.ToArray();
            bindingLabelsBuilt = true;
        }
    }
}
