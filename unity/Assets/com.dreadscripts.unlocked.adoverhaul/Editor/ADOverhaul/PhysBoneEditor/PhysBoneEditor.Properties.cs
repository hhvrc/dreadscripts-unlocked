// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   reverse-engineering/export/ADOverhaul2019/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   _ValueIdentifier -> version, line 2673
//   _ErrorIdentifier -> integrationType, line 2675
//   producerIdentifier -> rootTransform, line 2677
//   m_TemplateIdentifier -> ignoreTransforms, line 2679
//   _WriterIdentifier -> endpointPosition, line 2681
//   classIdentifier -> multiChildType, line 2683
//   _DicIdentifier -> pull, line 2685
//   _ContainerIdentifier -> pullCurve, line 2687
//   m_SchemaIdentifier -> spring, line 2689
//   bridgeIdentifier -> springCurve, line 2691
//   publisherIdentifier -> stiffness, line 2693
//   _MerchantIdentifier -> stiffnessCurve, line 2695
//   m_ProcIdentifier -> immobile, line 2697
//   configurationAuthentication -> immobileType, line 2699
//   _IdentifierAuthentication -> immobileCurve, line 2701
//   m_AuthenticationAuthentication -> gravity, line 2703
//   contextAuthentication -> gravityCurve, line 2705
//   _SerializerAuthentication -> gravityFalloff, line 2707
//   m_MethodAuthentication -> gravityFalloffCurve, line 2709
//   consumerAuthentication -> allowCollision, line 2711
//   m_UtilsAuthentication -> collisionFilter, line 2713
//   _PageAuthentication -> radius, line 2715
//   propertyAuthentication -> radiusCurve, line 2717
//   m_SingletonAuthentication -> colliders, line 2719
//   _AccountAuthentication -> limitType, line 2721
//   m_ParamsAuthentication -> maxAngleX, line 2723
//   importerAuthentication -> maxAngleXCurve, line 2725
//   serverAuthentication -> maxAngleZ, line 2727
//   m_WatcherAuthentication -> maxAngleZCurve, line 2729
//   regAuthentication -> limitRotation, line 2731
//   processAuthentication -> limitRotationX, line 2733
//   statusAuthentication -> limitRotationY, line 2735
//   m_ValAuthentication -> limitRotationZ, line 2737
//   adapterAuthentication -> limitRotationXCurve, line 2739
//   _ProxyAuthentication -> limitRotationYCurve, line 2741
//   m_RefAuthentication -> limitRotationZCurve, line 2743
//   comparatorAuthentication -> allowGrabbing, line 2745
//   _ProductAuthentication -> grabFilter, line 2747
//   iteratorAuthentication -> allowPosing, line 2749
//   m_PredicateAuthentication -> poseFilter, line 2751
//   _CollectionAuthentication -> grabMovement, line 2753
//   interceptorAuthentication -> snapToHand, line 2755
//   m_RegistryAuthentication -> stretchMotion, line 2757
//   _ClientAuthentication -> stretchMotionCurve, line 2759
//   m_ObserverAuthentication -> maxStretch, line 2761
//   broadcasterAuthentication -> maxStretchCurve, line 2763
//   m_EventAuthentication -> maxSquish, line 2765
//   m_RecordAuthentication -> maxSquishCurve, line 2767
//   resolverAuthentication -> isAnimated, line 2769
//   tagAuthentication -> parameter, line 2771
//   _FilterAuthentication -> resetWhenDisabled, line 2773
//   m_FactoryAuthentication -> showGizmos, line 2775
//   m_AttributeAuthentication -> boneOpacity, line 2777
//   m_InstanceAuthentication -> limitOpacity, line 2779
//   taskAuthentication -> bindings, line 2781
//   m_CustomerAuthentication -> bindingLabels, line 2783
//   m_DatabaseAuthentication -> bindingPopupValues, line 2785
//   _HelperAuthentication -> popupValueToBindingIndex, line 2787
//   _CandidateAuthentication -> bindingIndexToPopupValue, line 2789
//   m_ReaderAuthentication -> bindingLabelsBuilt, line 2791
//   PrintSingleton -> CacheProperties, line 4044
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
