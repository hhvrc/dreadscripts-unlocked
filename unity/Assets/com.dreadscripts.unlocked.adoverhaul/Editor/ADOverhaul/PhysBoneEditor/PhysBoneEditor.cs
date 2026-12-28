// Reconstructed from: reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//
//   _MessageIdentifier -> selectedPhysBones, line 2657
//   _PolicyIdentifier -> scenePhysBones, line 2659
//   m_MapperIdentifier -> sceneColliders, line 2661
//   mappingIdentifier -> candidateTransforms, line 2663
//   m_QueueIdentifier -> membershipStates, line 2665, in PhysBoneEditor.MembershipStates.cs
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// NOTES
// The decompiled type is `private sealed class PhysBoneEditor : Editor`, nested in the static
// ADOverhaul class at export lines 2359-4300, with its compiler-generated closure types at
// 2405-2649. It is lifted to a top-level internal type in the same namespace. This file carries
// the type declaration and the four scene-wide target caches. The rest of the type is split
// across sibling partials. Where each region stands in the current 2022 snapshot:
//
// PhysBoneEditor.PropertyBinding.cs: the nested PropertyBinding class, 2361.
// PhysBoneEditor.Properties.cs: the SerializedProperty cache 2673-2779, the binding tables
// 2781-2791 and CacheProperties 4044.
// PhysBoneEditor.ToolModes.cs: editedBindingIndex 2793, toolModes 2795, toolModeNames 2797, the
// [SpecialName] mode accessors 2810-2884, SetPropertyEditTarget 3857 and ExitTool 3872.
// PhysBoneEditor.MembershipStates.cs: membershipStates 2665, RefreshColliderStates 3898 and
// RefreshIgnoreTransformStates 3936.
// PhysBoneEditor.EndpointEditing.cs: ApplyEndpointOffset 4232, OffsetEndpoint 4275 and
// EditProperty 4287.
// PhysBoneEditor.GizmoSettings.cs: ApplyGlobalGizmoSettings 4141.
// PhysBoneEditor.Installation.cs: editorOverrideEnabled 2655, physBoneType 2803,
// sdkPhysBoneEditorType 2805, ToggleEditorOverride 3879 and InstallEditorOverride 3884.
// PhysBoneEditor.InspectorGUI.cs: foldouts 2651, parameterReadoutSplitState 2653,
// parameterReadoutSplitStateBuilt 2807, OnInspectorGUI 2889, HandleShortcuts 3572,
// BuildParameterReadoutSplitState 4006, OnEnable 4020, OnDisable 4037 and the row helpers
// 4155-4229.
// PhysBoneEditor.Scene.cs: activeEditor 2667, the two overlay statics 2669-2671, the endpoint
// slider statics 2799-2801, OnSceneGUI 3210, DuringSceneGUI 3233, the two overlays 3343 and 3439,
// CheckGizmosEnabled 3422, DrawEndpointHandles 3513 and the property handles 3616-3855.
//
// That list locates the export regions by their current names. It was not used to check what
// each sibling ports; each sibling's own header and audit status speak for that.
// The type carries no CustomEditor attribute and neither does anything else in the decompiled
// assembly. ADOverhaul installs it by overwriting the inspector type Unity recorded for
// VRCPhysBone; see PhysBoneEditor.Installation.cs and ADOverhaul.InspectorInstall.cs.
//
// DELIBERATE DEVIATION
// The four fields are `internal static` where the export has `private static`. The lift out of
// ADOverhaul puts their other readers (the ADOverhaul partials) outside the type.
//
// NOT PORTED
// OnInspectorGUI's licence gate, an inline Func<bool> that HMAC-SHA256s two outer-class strings
// against a hard-coded key (export 2893-2900, cached copy _003C_003Ec.DeleteParams at 2441). It
// belongs to PhysBoneEditor.InspectorGUI.cs, which records it.
//
// 2019 vs 2022
// The same five statics with the same types in the same order (2019 lines 2661, 2663, 2665, 2667
// and 2669).
//
// Audit status: VERIFIED -- re-diffed on 2026-12-27: the class declaration (export 2359, sealed,
// derives from Editor) and the four fields declared here (export 2657-2663, 2019 2661-2667) agree
// in type and name with both builds, and the only difference is the access widening above.

using UnityEditor;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace DreadScripts.ADOverhaul
{
    /// <summary>
    /// ADOverhaul's replacement inspector for <see cref="VRCPhysBone"/>: a re-laid-out property
    /// panel plus a set of scene-view tools for editing endpoints, curve-driven properties, ignore
    /// transforms and collider assignments across a multi-selection of PhysBones at once.
    /// </summary>
    /// <remarks>
    /// The active inspector subscribes its scene overlay in <c>OnEnable</c> and removes
    /// the previous inspector's callback before taking ownership of the shared scene caches.
    /// </remarks>
    internal sealed partial class PhysBoneEditor : Editor
    {
        /// <summary>
        /// Every PhysBone currently being inspected, i.e. <see cref="Editor.targets"/> narrowed to
        /// <see cref="VRCPhysBone"/>. The scene tools branch on whether this holds one or many:
        /// with a multi-selection, Alt restricts an edit to the PhysBone under the handle and Shift
        /// assigns the same absolute value to all of them.
        /// </summary>
        /// <remarks>
        /// <c>OnEnable</c> captures the inspected targets for the scene tools.
        /// </remarks>
        internal static VRCPhysBone[] selectedPhysBones;

        /// <summary>
        /// Every PhysBone under the same avatar root as the inspected one. These are the sources the
        /// "Ignore Copy" and "Collision Copy" tools offer as scene-view pick targets.
        /// </summary>
        internal static VRCPhysBone[] scenePhysBones;

        /// <summary>
        /// Every collider under the same avatar root, in the order the collider-selection tool draws
        /// and indexes them. <see cref="membershipStates"/> is kept parallel to this array.
        /// </summary>
        internal static VRCPhysBoneCollider[] sceneColliders;

        /// <summary>
        /// Every transform reachable from the inspected PhysBones' root transforms — the candidates
        /// for the ignore-transform list, and the array
        /// <see cref="RefreshIgnoreTransformStates"/> reports membership against.
        /// </summary>
        /// <remarks>
        /// Built by concatenating each selected PhysBone's hierarchy without de-duplicating, so
        /// overlapping selections list a shared transform more than once. Ported as-is.
        /// </remarks>
        internal static Transform[] candidateTransforms;
    }
}
