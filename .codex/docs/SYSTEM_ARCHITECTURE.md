# System Architecture and Reuse Audit

Last reviewed: 2026-12-19. Read-only inspection of `Assets/Scenes/SampleScene.unity` and `Assets/LoadStable/Scenes/LoadStable.unity` in Unity Editor `6000.6.8f1`; both reported clean. The Editor was restored to its original state with only SampleScene open and active. No scene or asset was saved or modified.

## Evidence labels

- **Verified configuration** means observed in the serialized scene/prefab or live Editor hierarchy. It does not imply runtime success.
- **Reusable** means an existing, referenced asset/component with a plausible isolated use in this app. It has not been copied or tested in LoadStable.
- **Planned** describes a proposed app design only.
- **Unknown** identifies behavior not established by this audit.

## SampleScene architecture

`Assets/Scenes/SampleScene.unity` has five roots: `Environment`, `Lighting`, `MR Interaction Setup`, `UI`, and `Permissions Manager` (611 GameObjects in the inspected hierarchy).

### XR and AR foundation

`MR Interaction Setup` contains Input Action Manager, XR Interaction Manager, EventSystem with `XRUIInputModule`, `XR Origin (XR Rig)`, AR Session, Goal Manager, and Object Spawner. The XROrigin has a tracked Main Camera with `ARCameraManager`, `ARCameraBackground`, `AROcclusionManager`, plus `ARPlaneManager`, `ARBoundingBoxManager`, `ARFaceManager`, `ARAnchorManager`, `HandSubsystemManager`, `ARFeatureController`, `OcclusionManager`, and `XRInputModalityManager`.

Plane manager uses `Assets/MRTemplateAssets/Prefabs/AR/ARPlane.prefab` with Horizontal detection. Bounding boxes and anchors reference `ARBoundingBox.prefab` and `ARAnchor.prefab`. `ARFeatureController` connects to the camera/feature managers and exposes plane and bounding-box visualization settings. AR Session includes `ARSession` and `ARInputManager`.

The XR Origin includes left and right controller and hand interaction groups. Controller and hand branches contain poke and near/far interactors, haptics/feedback, affordance state providers, and near/far curve visuals. Teleport ray interactors and gaze interactors are present but inactive in the inspected hierarchy. `XRInputModalityManager` references both hands and controllers. Hand branches use `MetaSystemGestureDetector`, `PokeGestureDetector`, `XRHandTrackingEvents`, skeleton/mesh controllers, pinch-point stabilization, and left/right Quest and AndroidXR hand visual variants. A `HandVisualizer` is present at `/MR Interaction Setup/XR Origin (XR Rig)/Camera Offset/Hand Visualizer`.

The input actions referenced by the system gesture detector include `Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/XRI Default Input Actions.inputactions`. The copied sample folder is version 3.5.1 while `Packages/manifest.json` declares XR Interaction Toolkit 3.6.1. The current Unity Editor resolves the observed component types and reports no compile failure, compile activity, errors, or warnings. This is configuration/editor evidence only; it does not establish runtime, Android build, or Quest compatibility. Unity's XRI sample installation guidance warns that upgrading Starter Assets samples in place can disconnect script references, so preserve the existing sample copy and validate before any future upgrade.

### UI roots and behavior represented in SampleScene

`UI` contains `Coaching UI`, `Spatial Panel Manipulator`, `Tap Tooltip`, and `Hand Menu Setup MR Template Variant`.

| UI role | Exact asset / scene path | Verified components and relationships | Reuse guidance |
|---|---|---|---|
| Hand-following settings menu | Prefab `Assets/MRTemplateAssets/Prefabs/UI/HandMenuSetupVariant_MRTemplate.prefab`; instance `/UI/Hand Menu Setup MR Template Variant` | `HandMenu` points to child `Follow GameObject`, left/right tracked-pose anchors, and hand/controller follow preset datums. Handedness is Either. Serialized settings include gaze-divergence hide, animated reveal/hide (0.1 s), and hide-on-select. The hand preset is `Assets/MRTemplateAssets/Datums/HandMenuFollowPreset.asset`; controller preset is `Assets/MRTemplateAssets/Datums/ControllerMenuFollowPreset.asset`. Menu Canvas is World Space with `TrackedDeviceGraphicRaycaster`. | Reuse the positioning/follow pattern and world-space canvas as a starting point. Replace its MR-template settings tabs with a small app task menu; do not carry debug/settings controls wholesale. The `HandMenu` script source path and its precise gesture/open condition were not resolved from project Assets; validate package implementation/version before integrating. |
| Coaching cards / onboarding | Prefab `Assets/MRTemplateAssets/Prefabs/UI/CoachingUI.prefab`; instance `/UI/Coaching UI/CoachingCardRoot` | World-space Canvas. `GoalManager` has four steps (Continue, Continue, Continue, Done), skip and learn-more/modal UI, and links to tooltip, tutorial video, feature controller, and object spawner. Buttons include `Button`, `EventTrigger`, `XRPokeFollowAffordanceFill`, and `AudioSource`. | Reuse layout and poke feedback as a presentation pattern. Replace sample environment/setup prose with approved task-specific instructions and expose completion events to task logic. The four cards are sample coaching, not the requested chain/wedge/wheel flow. |
| Movable tutorial/video panel | Prefab `Assets/MRTemplateAssets/Prefabs/TutorialPlayer/TutorialPlayer.prefab`; instance under `/UI/Spatial Panel Manipulator/Tutorial Player` | World-space Canvas, `TrackedDeviceGraphicRaycaster`, video player, scrub slider, play/pause controls, tooltip. Host `/UI/Spatial Panel Manipulator` has `XRGrabInteractable`, `LazyFollow`, `PositionAtStart`, snap volume and interaction affordances. Video clip is `Assets/MRTemplateAssets/Videos/OnboardingVideoMRT.webm`; output uses `Assets/MRTemplateAssets/Materials/UI/VideoTexture.mat`. | Reuse only if the training demo needs a movable video/instruction panel. Keep it separate from task state and disable video controls if not needed. |
| Contextual gaze tooltip | Prefab `Assets/MRTemplateAssets/Prefabs/UI/TooltipWorldspace.prefab`; instance `/UI/Tap Tooltip/Tooltip Worldspace` | `GazeTooltips` on `/UI/Tap Tooltip` references XROrigin and this tooltip; `ZoneScale` appears in the tooltip hierarchy. | Reuse for short contextual hints only after testing visibility/placement in passthrough and with hand tracking. Do not use as the sole task instruction channel. |
| Spawn/tap indicator | Prefab `Assets/MRTemplateAssets/Prefabs/UI/TapVisualization.prefab` | Referenced as ObjectSpawner's spawn visualization prefab. | Reuse only if the app retains tap/contact object spawning; not a task-completion indicator. |

The coaching sequence's final button label is `Done`; `GoalManager` then hides its coaching panel, enables the tutorial video and AR features, and turns passthrough on when its references are wired. This is a sample onboarding end state, not an RDSO task-completion notification. No separate toast/notification component tied to the chain, wedge, or wheel task was identified.

#### Hand input and opening/closing evidence

Hands and controllers coexist under XROrigin and are switched through `XRInputModalityManager`. `XRPokeInteractor` and near/far interactors are present for both modalities; hand poke and near/far behavior is supported by `PokeGestureDetector`, `MetaSystemGestureDetector`, `ReleaseThresholdButtonReader`, `PinchPointFollow`, and gesture input actions. Pinch-point visuals are stabilized and hand skeleton poke displacers are attached to visual variants. UI ray/poke events use `XRUIInputModule`, `TrackedDeviceGraphicRaycaster`, and per-button EventTrigger/poke-affordance components. `PokeGestureDetector` toggles far casting on the near/far interactor at gesture start/end. The hand menu’s component is configured for hand/controller following, gaze-based hiding, and hide-on-select; the exact initiating gesture is not verified from source code. A system-menu gesture event also plays an AudioSource on each hand, but that is not evidence that it opens this app menu.

#### Coaching, tutorial, visual and audio assets

Script assets directly traced through SampleScene and its referenced/nested prefabs include:

- MR Template: `Assets/MRTemplateAssets/Scripts/GoalManager.cs`, `GazeTooltips.cs`, `PositionAtStart.cs`, `VideoPlayerRenderTexture.cs`, `VideoTimeScrubControl.cs`, `XRPokeFollowAffordanceFill.cs`, `BooleanToggleVisualsController.cs`, `ARFeatureController.cs`, `HandSubsystemManager.cs`, `OcclusionManager.cs`, `SpawnedObjectsManager.cs`, `FadeMaterial.cs`, and `ZoneScale.cs`.
- XR Hands sample: `Assets/Samples/XR Hands/1.9.0/HandVisualizer/Scripts/HandVisualizer.cs`.
- XRI samples: `Assets/Samples/XR Interaction Toolkit/3.5.1/Hands Interaction Demo/Scripts/{HandsOneEuroFilterPostProcessor,HideObjectWhenInteractorBlocked,LocalPositionOffsetAffordanceReceiver,MetaSystemGestureDetector,PinchPointFollow,PokeGestureDetector,ReleaseThresholdButtonReader}.cs`; `Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Scripts/{ObjectSpawner,ControllerAnimator,ControllerInputActionManager,DynamicMoveProvider,GazeInputManager,PermissionsManager,ClimbTeleportDestinationIndicator}.cs`; and `Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Scripts/ARContactSpawnTrigger.cs`.
- Package-provided components include `HandMenu`, `LazyFollow`, XR Interaction Toolkit interactors/affordance receivers and AR Foundation managers. Their runtime types are visible in the hierarchy, but source paths for the package components were not resolved by this project-Assets reference scan.

Referenced UI textures/atlases include `Assets/MRTemplateAssets/Sprites/CoachingCards/CoachingStep1.png`, `SpriteSheet.png`, `SpriteSheet_Tap.png`; `Assets/MRTemplateAssets/Sprites/Icons/{Atlas_Icons_ARF_Features,Chevron,Info,Play,UI_Icon_Atlas}.png`; and `Assets/MRTemplateAssets/Sprites/UI/{Circle_60x60_Horizontal,Circle_60x60_Vertical,Round_Radius_10,Round_Radius_10_Bottom,Round_Radius_10_Outline,Round_Radius_10_Top,TooltipCarret_4x}.png`. These are texture/atlas assets used by serialized UI image references; no standalone Sprite asset was returned by the type query.

Referenced materials: `Assets/MRTemplateAssets/Materials/UI/VideoTexture.mat`, `Materials/Skybox/Skybox01.mat`, `Materials/Skybox/UnlitVertexColor.mat`, plus XRI hand/controller materials under `Assets/Samples/XR Interaction Toolkit/3.5.1/{Hands Interaction Demo/Materials,Starter Assets/Materials}`. Coaching animation assets are `Assets/MRTemplateAssets/Sprites/CoachingCards/RoomSetupAnimation.anim` with `SpriteSheet_0.controller`, and `TapAnim.anim` with `SpriteSheet_Tap_0.controller`. UI audio references include `Assets/MRTemplateAssets/Audio/ButtonClick.wav`, `ButtonHover.wav`, and XRI `Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/DemoAssets/Audio/Button Pop.wav`. The tutorial video is `OnboardingVideoMRT.webm`. This is a traced dependency inventory, not a claim that every asset is appropriate for LoadStable.

### SampleScene prefab/reference trace

Direct scene prefab/model sources include `MR Interaction Setup.prefab`, `Permissions Manager Variant.prefab`, the four UI prefabs above (CoachingUI, HandMenuSetupVariant, TutorialPlayer, TooltipWorldspace), and `Assets/MRTemplateAssets/Models/Environment.fbx`. Nested references include XRI `XR Origin Hands (XR Rig)`, `HandMenuRig`, hand visual, pinch stabilizer, controller, interactor and affordance prefabs; MR Template Toggle/ListItem/Dropdown/Tooltip prefabs; and `ContactSpawnTrigger.prefab`. ObjectSpawner's serialized choices are `Assets/MRTemplateAssets/Prefabs/{Boggie,TCMS,DM_Cab,Boggie 3}.prefab`. These paths come from scene/prefab serialized references, not filename-only guesses.

The following is the full set of prefab assets discovered by following the direct SampleScene prefab roots and nested `m_SourcePrefab` references. Model assets are listed separately above.

- MR Template: `Assets/MRTemplateAssets/Prefabs/{MR Interaction Setup,Permissions Manager Variant,ContactSpawnTrigger}.prefab`; `Assets/MRTemplateAssets/Prefabs/UI/{HandMenuSetupVariant_MRTemplate,CoachingUI,TooltipWorldspace,Tooltip,Toggle_MRTemplate,ListItemButton,ListItemBooleanToggle,ListItemDropdown,Dropdown,TapVisualization}.prefab`; `Assets/MRTemplateAssets/Prefabs/TutorialPlayer/TutorialPlayer.prefab`.
- XRI Starter Assets: `Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/{XR Origin (XR Rig),Permissions Manager}.prefab`; `.../Starter Assets/Prefabs/Controllers/{XR Controller Left,XR Controller Right}.prefab`; `.../Starter Assets/Prefabs/Interactors/{Left_NearFarInteractor,Right_NearFarInteractor,Teleport Interactor,Poke Interactor,Gaze Interactor}.prefab`; `.../Starter Assets/Prefabs/Affordances/PokePointerAffordance.prefab`.
- XRI Hands Interaction Demo: `Assets/Samples/XR Interaction Toolkit/3.5.1/Hands Interaction Demo/Prefabs/{XR Origin Hands (XR Rig),HandMenuRig,LeftHandQuestVisual,RightHandQuestVisual,LeftHandAndroidXRVisual,RightHandAndroidXRVisual,PinchPointStabilized,HandPokeInteractorAffordances,HandInteractorAffordances}.prefab`.

These are dependency-trace results; some are nested under broader prefabs and should not be copied independently without their serialized references and package-version compatibility review.

## LoadStable scene audit and comparison

`Assets/LoadStable/Scenes/LoadStable.unity` has roots `Main Camera`, `Directional Light`, `ChainSystem`, `Ground`, `MR Interaction Setup`, `Enironment`, `Cube`, and `Boggie` (535 GameObjects in the inspected hierarchy). Its XRI setup is the same `Assets/MRTemplateAssets/Prefabs/MR Interaction Setup.prefab` and shares SampleScene's XR Origin, hand/controller interactor patterns, AR Session and object-spawner configuration.

| Area | Verified LoadStable state | Difference / implication |
|---|---|---|
| Camera and tracking | Root `Main Camera` is inactive; active camera is XROrigin/Camera Offset/Main Camera with AR camera/background/occlusion components. | Use the XR Origin camera as the tracked view; root camera should not be assumed active. |
| Hands/controllers | Both are present under XROrigin with the same XRI/hand sample branches; modality manager is present. | Reusable interaction foundation exists. Device tracking/gesture behavior remains unverified. |
| AR/floor | AR Session and XROrigin `ARPlaneManager` exist; plane prefab is `Assets/MRTemplateAssets/Prefabs/AR/ARPlane.prefab`, detection mode Horizontal. `Ground` is a static MeshCollider. | Plane detection configuration exists; no railway installation placement workflow was found. The Ground collider is not evidence of detected-floor anchoring. |
| Coaching/UI | There is no `UI` root in LoadStable. Its `GoalManager` prefab component is overridden disabled; step objects and coaching/video/tooltip/button references are null. | Sample coaching/tutorial UI is not currently wired into LoadStable. |
| Object spawning | ObjectSpawner has four template rail asset options and TapVisualization. SpawnedObjectsManager dropdown/delete/anchor-label references are null; ObjectSpawner selection index is `-1`. | UI-driven model selection and spawn affordance cannot be assumed to work. Contact-trigger behavior and startup/runtime outcome need target validation. |
| Railway assets | `Boggie` root and `Enironment` root are inactive. The Boggie subtree includes a `Sitting Cylinder` XRGrabInteractable and bogie model mesh hierarchy. Environment contains props including TCMS. | Models are present as template/sample content but are inactive in inspected scene state; no wedge or wheel-knob task object/logic was identified. |
| Chain | `/ChainSystem/GeneratedChain` has ChainGenerator and ChainPhysicsTest; hierarchy shows 20 `Chain_Link_00`…`Chain_Link_19` links with mesh generator, Rigidbody, XRGrabInteractable, colliders, and joints where present. Generator link prefab is `Assets/LoadStable/Prefabs/Interaction/ChainLink.prefab`. `ChainPhysicsTest` applies an impulse on keyboard F. | Grabbable linked chain prototype exists. No explicit chain-lock completion/operation logic was identified. The chain is temporary and frozen under root instructions; do not alter it. |

Scene data also shows GoalManager `m_Enabled: 0` and serialized null UI references in the MR Interaction Setup prefab instance. The object selector index `-1` means the XRI `ObjectSpawner` source chooses a random entry for each spawn; the selector/delete/anchor-label UI references are still null. `ARContactSpawnTrigger` requires a horizontal-up plane in its prefab source, but its serialized UnityEvent has no persistent calls and no runtime caller chain to `TrySpawnObject` was verified. Thus a working contact-to-spawn path is unknown. These are configuration/source findings, not runtime results; the reason for the prefab overrides is unknown.

## Proposed RDSO integration architecture (planned, not implemented)

1. **Application UI:** retain the existing XROrigin, modality manager, UI event module, and hand/controller interactor foundation. Use a small task UI presenter layer with app-owned task state; keep presentation callbacks separate from chain, wedge, and wheel operation logic.
2. **Quick menu:** adapt `HandMenuSetupVariant_MRTemplate.prefab` and its hand/controller follow presets. Replace settings tabs with task navigation, pause/help, and accessibility controls. Confirm exact open/close gesture and hand tracking behavior in package source and on Quest before relying on it.
3. **Guided instruction:** adapt the coaching-card visual pattern and `TutorialPlayer.prefab` where a video is actually required. Model chain locking → wedge placement → wheel rotation as explicit app task states; provide next-step changes from operation logic through events, without embedding railway procedure/tolerance assumptions.
4. **Context feedback/completion:** use XRI affordance-state/`ColorMaterialPropertyAffordanceReceiver`, `XRPokeFollowAffordanceFill`, and `AudioAffordanceReceiver` patterns for hover/select/poke feedback. Add app-owned presenter for task-specific prompts and a distinct completion notification. Existing coaching cards do not prove completion logic for these tasks.
5. **Floor/installation placement:** retain horizontal ARPlaneManager and ARPlane prefab only after target validation. Add an app-owned placement controller that selects a detected horizontal plane, previews the approved railway installation model, confirms placement, and stores an anchor if persistence is required. Replace the generic sample spawner's no-selection/null-UI configuration with app-specific controls and an approved installation asset. This is a proposal; no such controller exists in the audited scene.

No operational steps or acceptance thresholds are proposed. Those must come from approved RDSO source documents.

## Milestone 1 UI reuse and application foundation plan

This section is planning based on serialized scene/prefab references. The assets below are **Editor/configuration compatible in the current project** insofar as their references resolve and no Editor compile errors are reported. None has been run as an RDSO UI flow in Play Mode, an Android build, or on Quest 3. Direct reuse means retaining a reference to the existing template asset; app-specific changes should be made in app-owned Prefab Variants or copies under `Assets/LoadStable/`, not in the original template assets.

| Asset | Current compatibility finding | Recommended use and required app configuration |
|---|---|---|
| `Assets/MRTemplateAssets/Prefabs/UI/HandMenuSetupVariant_MRTemplate.prefab` (`HandMenuSetupVariant_MRTemplate`) | Resolved in SampleScene; its `HandMenu` references follow object, hand/controller anchors, and follow preset datums. World Space Canvas has `TrackedDeviceGraphicRaycaster`. XRI sample folder mismatch remains a runtime/build unknown. | Prefer an app-owned variant that retains menu following and interaction plumbing but replaces template settings tabs with Home/Menu, Instructions, placement/recenter (if needed), and Exit. Verify exact open/close gesture, tracked anchors and hand/controller modality behavior. Dependencies include `MR Interaction Setup`, `HandMenuFollowPreset.asset`, `ControllerMenuFollowPreset.asset`, XR UI input module, tracked-device raycaster and active hand/controller tracking. No missing serialized dependency was observed. |
| `Assets/MRTemplateAssets/Prefabs/UI/CoachingUI.prefab` (`CoachingUI`) | Resolved in SampleScene. Four-card `GoalManager` flow and button/poke/audio references are sample onboarding behavior, not LoadStable task progression. | Use as a visual/layout and button feedback reference; create an app-owned variant with approved chain/wedge/wheel instructions. Replace sample copy and wire buttons through the UI presenter to the flow coordinator. Preserve its referenced card sprites/animations and poke affordance only where appropriate. |
| `Assets/MRTemplateAssets/Prefabs/TutorialPlayer/TutorialPlayer.prefab` (`TutorialPlayer`) | Resolved in SampleScene with world-space canvas, video player, scrub/play controls and `VideoTexture.mat`. | Optional only if an approved RDSO training clip is required. Use an app-owned variant and app-owned content; current `Assets/MRTemplateAssets/Videos/OnboardingVideoMRT.webm` is template content. Depends on video/render texture setup, UI input and the host spatial-panel interaction pattern. |
| `Assets/MRTemplateAssets/Prefabs/UI/TooltipWorldspace.prefab` (`TooltipWorldspace`) | Resolved through `GazeTooltips` and `ZoneScale`; exact behavior in LoadStable is not exercised. | Reuse as a short contextual hint, driven by app state; do not rely on it as the only instruction channel. Validate visibility, placement, gaze/hand interaction and passthrough readability on Quest. |
| `Assets/MRTemplateAssets/Prefabs/UI/TapVisualization.prefab` (`TapVisualization`) | Resolved as ObjectSpawner spawn visualization. It indicates sample spawn/contact interaction, not task completion. | Retain only if the approved placement interaction uses tap/contact preview. Do not use as chain, wedge or wheel completion feedback. |

The project package list observed in the Editor includes XRI 3.6.1, XR Core Utils 2.6.0, AR Foundation 6.6.2, XR Hands 1.9.0, Meta OpenXR 2.6.1, Input System 1.20.1, and XR Management 4.7.0. No missing package/component reference was observed in the inspected scene configuration. Semantic compatibility of 3.5.1 sample scripts/components with XRI 3.6.1, and all runtime behavior, remain unverified. Unity reference: [XRI sample installation guidance](https://docs.unity.cn/Packages/com.unity.xr.interaction.toolkit%403.6/manual/installation.html).

### Proposed application responsibilities

Keep the foundation small and separate presentation from operation mechanics:

1. **DemoFlowCoordinator** combines application/session lifecycle and guided operation sequencing. It owns the states Initialising, Placement, Introduction, Handwheel Operation, Chain Locking, Wedge Placement, and Completion; routes placement and operation completion events; and exposes state changes. The confirmed order is Handwheel Operation → Chain Locking → Wedge Placement → Completion. The coordinator advances only when the current operation module reports completion. It does not implement task mechanics or directly construct UI.
2. **InstallationPlacementController** owns detected-plane candidates, preview pose, adjustment, confirmation, anchor association and tracking-loss handling. It uses the existing `ARPlaneManager`/horizontal plane prefab and `ARAnchorManager` only after the placement requirements are confirmed.
3. **DemoUIController** presents the three layers: hand-following quick menu; world-space instructions/next-operation/completion; contextual prompt and interaction feedback. It subscribes to the coordinator and emits user intent (start, help, confirm, reposition, exit) without determining whether a railway operation succeeded.

Avoid a separate global InteractionCompletionManager initially. Keep Handwheel Operation, Chain Locking, and Wedge Placement as separate modules with independent mechanics and operation-specific completion adapters. Each module reports completion to DemoFlowCoordinator; each adapter owns its task evidence and acceptance logic, sourced from approved RDSO requirements. Completion follows successful reports from all three modules in order. The frozen chain prototype must not be changed as part of this plan; whether its existing state can support a non-invasive completion adapter is unknown and requires review before implementation.

### Floor detection and placement proposal

The configured `ARPlaneManager` detects horizontal surfaces; it does not identify which horizontal plane is the physical floor. The `Ground` object is a static MeshCollider and must not be treated as physical floor detection. Proposed workflow: (1) request a detected horizontal plane, (2) let the user select/confirm the physical floor candidate, (3) check that the approved installation footprint fits without inventing dimensions, (4) show a placement preview and allow position/yaw adjustment, (5) confirm and attach an AR anchor if supported/required, and (6) keep the confirmed installation at its world pose and offer explicit repositioning if tracking is lost. Candidate selection should be usable while standing or seated and should not require a head-height assumption. Anchor persistence across app sessions is not established; provider support and desired persistence are open questions.

### Guided demo event flow

`Initialisation → Floor Detection and Placement → Introduction → Chain Locking → Wedge Placement → Wheel Rotation → Demo Complete`.
Placement and operation components emit events to DemoFlowCoordinator; DemoUIController observes state and renders matching guidance, contextual hints, progress/next prompts and completion notification. Operation mechanics remain independent of UI. Procedure details, task success criteria and tolerances must come from approved RDSO material.

## Open technical questions

### Confirmed MR demo sequence

The selected demo order is **Handwheel Operation → Chain Locking → Wedge Placement → Completion**. This is the confirmed presentation/flow order, not evidence that any operation is implemented. Each operation is a separate module with its own mechanics and completion adapter; each reports completion to the shared DemoFlowCoordinator before the next module is enabled. The coordinator owns ordering and final completion state, while DemoUIController presents the current operation and completion. The chain module remains subject to the frozen-prototype constraint, and its safe integration path is unresolved.

- What approved RDSO source defines each task's sequence, successful-completion condition, and any acceptance threshold?
- Which installation model/prefab is approved for placement, and should placement be persistent across sessions?
- What is the exact `HandMenu` implementation/source package and supported open/close gesture in the current package versions?
- Is the XRI sample content copied at 3.5.1 intentionally used with XRI 3.6.1, and has its compatibility been validated?
- Are the inactive Boggie/Environment objects intentionally hidden, and is `Main Camera` root intentionally disabled?
- Should the generic object-spawner be removed/replaced in the future app architecture, or is contact-based placement still required?
- Standalone passthrough visibility remains unresolved; investigation is deferred.

## Approved scope update (2026-12-21)

Current confirmed flow: Application Launch → MR Initialisation → Floor Detection → Installation Placement → Start Scenario → Handwheel Operation → Chain Locking → Wedge Placement (two wedges) → Load Stabilisation Completed → Restart Scenario. Earlier architecture proposals that conflict with this flow are superseded for future planning; the audit evidence above remains an audit of existing configuration.

Confirmed responsibilities/behavior: use Meta room data to identify floor without constraining the 1:1 installation to walls, furniture or obstacles; do not move XR Origin arbitrarily for placement. Support two-hand handwheel operation, configurable direction and accumulated target angle, then lock and notify on success. Chain routing checks are independent (bogie-cylinder wrap and under-track); endpoint proximity/orientation and logical snap are gated on both. Reuse the frozen chain and grabbing implementation. Require two correctly snapped under-wheel wedges. Keep shared SampleScene-derived UI separate from mechanics; operations report completion to a shared coordinator that sequences, completes and restarts.

### Proposed solutions (not adopted)
Candidate components: floor/installation placement controller, scenario coordinator, handwheel operation controller, independent chain route validation adapters, two-target wedge placement controller, UI presenter. These are design suggestions only. Reuse SampleScene APIs/assets only after compatibility checks. Any chain adapter must be non-invasive unless the frozen-chain constraint is explicitly changed.

### Unresolved technical decisions
- Installed Scene Understanding API/build-profile support, room-data lifecycle, floor selection and fallback when room data is unavailable.
- Installation origin/orientation/scale, preview/confirmation/reposition, and anchor persistence across restart; how to ignore room boundaries while keeping placement floor based.
- Handwheel reference frame, user-view definition of clockwise, two-hand arbitration, tracking-loss/reversal handling.
- Approved route evidence and thresholds, endpoint proximity/orientation, and whether the frozen prototype exposes enough state for external validators.
- Wedge asset/target transforms, snap tolerances/orientation and retry/removal behavior.
- Start/next/completion/restart UI semantics and optional audio.
Resolve with project evidence, user decisions, or approved RDSO sources. No operational values are inferred.

### Deferred from initial implementation
Meta hand-gesture teleportation and automatic locomotion decisions; chain physics optimization including grab-force and displacement limiting.

## Functional specification reference

USER_FLOW.md is the detailed user-facing functional specification. It distinguishes confirmed behavior requirements from proposed integration design, unresolved decisions, and deferred work. Architecture proposals in this file must remain consistent with that specification.

## MR foundation corrections: pressable UI, fixed installation and destinations (2026-12-22)

This section supersedes the Milestone 1 placement-adjustment and generic-button details below.

### Pressable UI reuse

LoadStable references the existing `Assets/MRTemplateAssets/Prefabs/UI/ListItemButton.prefab` at runtime and instantiates app-specific buttons for Space Setup/retry, placement confirmation, Start Scenario, Next Instruction and Restart Scenario. The original prefab and SampleScene remain unchanged. The prefab retains its UGUI `Button`, `AudioSource`, `EventTrigger`, and `XRPokeFollowAffordanceFill` visual response. The generated world-space Canvas uses both `GraphicRaycaster` and `TrackedDeviceGraphicRaycaster`; the existing `XRUIInputModule`, XR poke interactors and near/far interactors remain in use. The template button's `XRPokeFollowAffordanceFill` finds the raycaster's poke state provider in the Canvas ancestry. Button `onClick` listeners are assigned by the app controller.

The controller exposes presentation events for operation instructions/Next Instruction and final completion/Restart Scenario. These presentation hooks do not implement operation mechanics, scenario ordering or restart logic.

### Fixed installation root and local navigation points

`Enironment` is the installation root because it parents both `Boggie` and `TrainTracks`. The placement controller uses this configured Transform, applies the detected floor Transform plus Inspector-configured local offset/yaw, and exposes no user translation/rotation controls. `Boggie` and `TrainTracks` stay children of the same root and their relative local transforms are not changed.

`Enironment/Operation Destinations` contains four independent child Transforms:

| Destination | Initial local position (metres) | Local facing |
|---|---:|---:|
| `HandwheelPosition` | (3.65, 0, 1.40) | Y = -90 degrees |
| `ChainPosition` | (3.65, 0, 3.50) | Y = -90 degrees |
| `LeftWedgePosition` | (3.65, 0, 2.54) | Y = -90 degrees |
| `RightWedgePosition` | (3.65, 0, 0.28) | Y = -90 degrees |

These are initial navigation defaults relative to the installation root and are independently adjustable in the Inspector. The two wedge destinations were seeded near the two wheel assembly locations found in the bogie model; they are player standing locations, not wedge placement targets or railway acceptance criteria. Validate/refine destination comfort and exact operation-side positions on the installation and Quest 3.

`NavigateTo(OperationDestination)` resolves the chosen child Transform's current world position and rotation, then queues an XRI `TeleportRequest` through the existing `TeleportationProvider` using `MatchOrientation.TargetUpAndForward`. The provider is under the configured XROrigin and uses the existing LocomotionMediator. The controller never writes to the tracked Camera Transform. A later Scenario Flow Manager may request Handwheel â†’ Chain â†’ Left Wedge â†’ Right Wedge; no operation controller or flow manager is included here.

### Microgesture and table contact

The installed manifest/cache contains Unity XRI 3.6.1, Meta OpenXR 2.6.1 and XR Hands 1.9.0, but no Meta XR Interaction SDK package. A source search found no Microgesture Locomotion API or implementation in the project, Meta OpenXR package or XRI package. Microgesture therefore cannot be integrated against the current installed SDK. Adding the required Meta package is a project-level package change and requires user approval before proceeding. The XRI TeleportationProvider remains the supported destination locomotion path.

All four LoadStable `ARContactSpawnTrigger` components on the left controller, right controller and both palms were disabled. Each was serialized to call `ObjectSpawner.SpawnObject`; disabling these components removes table-touch spawning in LoadStable while preserving the ObjectSpawner and unrelated MR interaction setup. SampleScene was not saved or modified.

## Milestone 1 implementation: MR foundation and placement (2026-12-22)

`Assets/LoadStable/Scripts/MRFoundation/MRFoundationPlacementController.cs` is attached to the existing `/MR Interaction Setup` scene object. Its serialized references point to the existing `ARSession`, XR Origin `ARPlaneManager`, tracked Main Camera and `/Enironment` installation root. XR Origin, camera tracking, Meta MR Template components and package configuration are preserved.

### Floor data path

The controller waits for `com.oculus.permission.USE_SCENE`, then requests horizontal AR planes from the existing AR Plane Manager. In the installed Meta OpenXR package, the Meta AR Foundation plane provider queries the saved Space Setup Scene Model rather than dynamically discovering planes. Meta’s provider maps semantic FLOOR entities to `ARPlane.classifications` (`PlaneClassifications.Floor`). The controller therefore accepts a tracked plane with the Floor classification, not just any horizontal plane. If none is available, the user can request Scene Capture through `MetaOpenXRSessionSubsystem.TryRequestSceneCapture()` and return to automatic plane polling. Outside Android/Quest, the UI explains that the saved Meta floor cannot be read in the Editor.

### Placement and scenario handoff

After floor availability, the controller establishes a floor normal and positions the installation root at the detected floor pose with Inspector-configurable offset/yaw. The current flow offers a fixed preview and confirmation; no user-controlled position/rotation adjustment is exposed. No plane extents, room bounds, walls, furniture or obstacle boundaries are used as placement constraints. The controller does not move the XR Origin. It exposes `IsPlacementConfirmed`, `ConfirmedInstallationPose`, `InstallationPlacementConfirmed`, and `StartScenarioRequested` for later Scenario Flow Manager integration. Start Scenario queues the initial XRI teleport to HandwheelPosition and raises a handoff event; no operation sequencing is included.

The initial implementation created a camera-relative world-space Canvas. This approach was removed in the final UI correction below; this sentence is historical context only.

## SampleScene foundation comparison and selective consolidation (2026-12-22)

### Comparative findings

| Area | SampleScene | LoadStable before consolidation | Result |
|---|---|---|---|
| MR rig/prefab | Same `MR Interaction Setup` prefab hierarchy; same XR Origin children, hand/controller objects, input managers, Near/Far and Poke interaction component structure | Same hierarchy and interaction setup | Reused in place; no rig replacement |
| XR Origin camera height | XR Origin local position `(0,0,0)`; Camera Offset local position `(0,1.36144,0)`; serialized `m_CameraYOffset=1.36144` | XR Origin local position `(0,0.5,0)`; Camera Offset local position `(0,0,0)`; serialized `m_CameraYOffset=1.36144` | This left the rig's camera/hand tracking origin 0.86144 m lower in LoadStable than SampleScene's configured offset. LoadStable was aligned to the SampleScene local offsets. This is the identified serialized cause for the hand menu appearing displaced relative to the hand; device behavior still needs confirmation. |
| Hand Menu | Same `HandMenu` source, Both/Either handedness setting, palm anchors, hand follow preset, gaze/hide options, and tracked-pose action references | Same component configuration, root/anchor transforms and action references | No arbitrary menu offset was applied. Follow behavior configuration is reused. Some nested menu layout transforms differ; they do not control the menu-to-hand follow pose. |
| UI root | UI enabled; Coaching UI and Hand Menu Setup active | UI root enabled with Coaching UI and Hand Menu Setup active | Kept; Spatial Panel Manipulator and Tap Tooltip remain disabled, along with any other non-foundation direct UI children |
| Coaching UI buttons | Button, audio, event trigger and poke affordance; Continue/Skip persistently target the working SampleScene GoalManager | Same pressable components; their serialized GoalManager targets were null, with references in GoalManager's UI fields mostly unassigned | Cleared LoadStable's stale persistent tutorial calls. App-owned controller listeners drive the existing buttons. SampleScene calls remain unchanged. |
| GoalManager | Enabled and fully wired to four onboarding cards, tooltip, video, feature controller and ObjectSpawner; implements Welcome → Find Surfaces → Tap Surface → End | Disabled; coaching step/UI fields null, but ObjectSpawner and ARFeatureController references were serialized | Removed only the GoalManager component from the LoadStable scene instance. The SampleScene component and original prefab source remain unchanged. |
| Object spawning | ObjectSpawner GameObject active. Four enabled ARContactSpawnTrigger components have UnityEvents to `ObjectSpawner.SpawnObject`. GoalManager subscribes to ObjectSpawner's C# `objectSpawned` event during the tap-surface tutorial step. | ObjectSpawner GameObject inactive. Four ARContactSpawnTrigger components were disabled but still had serialized SpawnObject calls. GoalManager component was disabled. | Cleared all four LoadStable trigger UnityEvents and kept the components disabled. No other serialized Spawn/Goal calls remain in the LoadStable scene. ObjectSpawner stays inactive. |
| Permission and planes | Permission Manager processes on Awake; enables Meta USE_SCENE and Android scene-understanding permission groups. AR Session/Plane Manager and associated MR features present. | Same serialized Permission Manager settings and MR component structure | Kept these components/configuration and saved-floor path; no room-boundary logic added. |

### Migration decision

Use **A: selectively consolidate the existing SampleScene foundation in LoadStable**. LoadStable already references the same MR Interaction Setup prefab and Hand Menu Setup variant with the same interactors, hand anchors, input references and follow preset. The actual hand-menu root-cause delta was a two-transform XR Origin/Camera Offset arrangement, corrected in the LoadStable instance to match SampleScene. The UI correction needed scene-local button callback/visibility changes and removal of the tutorial-only GoalManager instance. A new scene derived from SampleScene would duplicate the same interaction rig and require migrating/enumerating the railway root, MR Foundation controller references, destination transforms and frozen chain. No evidence justifies that broader migration.

### Spawn path audit

`ARContactSpawnTrigger.OnTriggerEnter` accepts only an ARPlane collider (and optionally horizontal-up alignment), computes the contact point, then invokes its serialized `objectSpawnTriggered` UnityEvent. In SampleScene, all four controller/hand triggers call `ObjectSpawner.SpawnObject`. `ObjectSpawner.SpawnObject` calls `TrySpawnObject`, instantiates one of four template prefabs and raises its C# `objectSpawned` event. SampleScene GoalManager subscribes to that event only to advance/complete its tap tutorial; it is not itself the original spawn call. The LoadStable instance had the same four trigger callbacks, now disabled and cleared. LoadStable's tutorial buttons previously carried `ForceCompleteGoal`/`ForceEndAllGoals` method names with null targets; those persistent calls are cleared, and the LoadStable GoalManager component was removed. No other persistent spawn or GoalManager call was found in the LoadStable scene audit. The inactive ObjectSpawner GameObject remains as prefab content but is not referenced by active LoadStable callbacks.

## MR Foundation final UI correction (2026-12-22)

The controller binds to LoadStable `UI/Coaching UI`: `CoachingCardRoot/Card 1/Modal Text`, `Text Poke Button Continue`, and `Text Poke Button Skip`. Existing scene objects provide the pressable Button, AudioSource, EventTrigger and poke affordance. State changes update card text, button labels and active state. No Canvas, text or buttons are instantiated at runtime. Next Instruction and Restart remain handoff events; operation mechanics and Scenario Flow Manager remain out of scope.

The scene `UI` parent is active. Only Coaching UI and Hand Menu Setup MR Template Variant are active direct children; Spatial Panel Manipulator and Tap Tooltip are disabled. Shared hand/controller interaction setup is outside that parent and remains active.

The existing `Permissions Manager` was inspected in both scenes and left unchanged. Both use `m_ProcessPermissionsOnAwake=true` with the Meta `com.oculus.permission.USE_SCENE` and Android scene-understanding permission groups. The MR foundation controller continues observing/requesting the needed Scene permission and uses its separate Scene Capture retry path; there is no replacement of the template manager.

Meta's official Microgesture guide specifies the OVRPlugin route and `MicroGestureUnityEventWrapper` feeding locomotion event broadcasters. Meta XR Interaction SDK 210.0 supports Unity 6000.0.66f2+, including this project's Unity 6000.6.8f1. The package set is `com.meta.xr.sdk.core`, `com.meta.xr.sdk.interaction` (Essentials), and `com.meta.xr.sdk.interaction.ovr` (full/OVR Interaction SDK); the OVR package requires Core and Essentials. Essentials' Unity XR path does not include Microgestures. Compatibility of the OVR input path with this project's OpenXR/Meta OpenXR, XRI 3.6.1 and XR Hands 1.9.0 rig is not established. No package or input/profile changes were made. See [Microgestures Locomotion](https://developers.meta.com/vr/documentation/unity/unity-isdk-locomotion-microgestures/) and [Interaction SDK package requirements](https://developers.meta.com/vr/documentation/unity/unity-isdk-packages-and-requirements/).

### Remaining integration limits

Quest permission result, saved Scene Model floor classification, Scene Capture return behavior, physical placement accuracy, and tracked hand/controller UI interaction remain unverified on hardware. Installation-root pivot/normal offset may need Inspector adjustment for the asset’s actual base geometry. The controller does not create or persist an AR anchor; confirmed placement lasts for the current scene session. Future operation sequencing should subscribe to the placement/start events rather than add operation logic here.

## Handwheel Operation implementation (2026-12-23)

### Model and pivot

The LoadStable instance at `/Environment/handwheelBrake` resolves to `Assets/LoadStable/3D/handwheelBrake.fbx`. The instance has one `MeshFilter`/`MeshRenderer`, no mesh children and no collider, Rigidbody or XRI component. Its imported mesh bounds are centered on local X/Y origin, with size about `(1.50, 1.50, 0.45)` before the instance's `0.25` scale. The circular wheel face is local X-Y, so the actual axle/rotation axis is local Z. `HandwheelRotationPivot` was added as an app-owned scene object at the model instance's original local pose. The model became an identity-transform child; its world position, rotation and scale remain unchanged. The pivot has a sphere collider of local radius `0.75` (about `0.1875 m` world radius at current scale), matching the wheel's radial extent.

### Interaction and angle integration

`HandwheelRotationController` is attached to that pivot and requires the installed XRI `XRGrabInteractable`. The interactable is configured for single selection, with its built-in position and rotation tracking off and its default grab transformers disabled. Existing direct/ray interactors continue to provide selection; the controller changes only pivot rotation about the configured local axis. Two-hand selection is intentionally not enabled. The installation root and `HandwheelPosition` destination are unchanged.

Each selected interactor attach position is projected onto the plane perpendicular to the wheel axis. Consecutive projected vectors produce a signed incremental angle with `Vector3.SignedAngle`, avoiding Euler snapshots and preserving multiple revolutions. Clockwise means negative rotation when looking from the positive end of the configured axis; anticlockwise means positive. The serialized default axis is local +Z and the starter Inspector values are Clockwise, 360 degrees, and 180 degrees/second. These are implementation defaults and are configurable, not RDSO acceptance values. A per-frame delta is capped by speed × delta time; reverse motion can reduce progress to zero; progress is clamped to the target. Completion emits C# progress/completion events, optionally plays a referenced AudioSource, and uses `MRFoundationPlacementController.ShowOperationInstructions` for completion UI. `Lock After Completion` disables the grab interactable.

### Boundaries and risks

The controller uses a single tracked interactor because reliable two-hand angular arbitration has not been demonstrated with the installed interaction setup. The model's front/positive-Z side should be confirmed as the intended observer side before selecting the final Clockwise/Anticlockwise setting. The current collider is a spherical approximation; in-scene hand accessibility and grab feel require Editor XR simulation/headset checks. The wheel has no Rigidbody, and the controller writes only the pivot's rotation; runtime interaction stability still requires verification. The UI completion hook is optional and safely emits operation events if its reference is missing. This operation does not invoke Scenario Flow Manager or implement a Next Instruction transition.
