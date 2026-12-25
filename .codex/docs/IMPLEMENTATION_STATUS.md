# Implementation Status

Last reviewed: 2026-12-19 (read-only scene/prefab audit).

Status labels describe implementation evidence, not testing: **Implemented** means configured/present; **Partially implemented** means some relevant components exist but the requested behavior is incomplete; **Planned** means intended scope not found in the scene/scripts; **Verified** requires separate evidence in `TESTING_STATUS.md`.

| Area | Status | Evidence / notes |
|---|---|---|
| Unity and Quest target | Configured | Unity `6000.6.8f1` verified in `ProjectSettings/ProjectVersion.txt`; Quest 3 target is stated in root `AGENTS.md`. |
| XRI / AR foundation in LoadStable | Implemented as scene configuration; runtime unverified | LoadStable reuses `Assets/MRTemplateAssets/Prefabs/MR Interaction Setup.prefab`; XROrigin, active tracked camera, hands/controllers, XRUIInputModule, AR Session, horizontal ARPlaneManager and AR plane prefab are present. See `SYSTEM_ARCHITECTURE.md`. |
| SampleScene reusable UI | Reused in LoadStable scene | The controller binds to existing `UI/Coaching UI` scene text and its Continue/Skip pressable buttons, retaining their poke, audio and event-trigger components. No runtime Canvas/buttons are created. Original template and SampleScene assets remain unchanged. |
| LoadStable coaching and guided UI | Partially implemented | The existing Coaching UI first card is the MR Foundation presentation surface for permission, floor/setup, placement, Start Scenario and later instruction/completion messages. Its two existing controls are repurposed by current workflow state; no operation or scenario flow logic is implemented. |
| LoadStable object selection/spawn UI | Incomplete/unwired; contact path unverified | ObjectSpawner has four template prefab choices and spawn visualization. SpawnedObjectsManager dropdown/delete/label refs are null. Source code defines spawn index `-1` as random prefab selection, not “no selection”; however, the `ARContactSpawnTrigger` prefab has an empty serialized event list and no runtime call chain to `TrySpawnObject` was confirmed. |
| Chain prototype | Implemented as temporary prototype; frozen | LoadStable has 20 chain links in the inspected hierarchy; links have mesh generator, Rigidbody, XRGrabInteractable, colliders and joints. Generator points to `Assets/LoadStable/Prefabs/Interaction/ChainLink.prefab`. Do not alter its geometry, joints, colliders, physics, scripts, or generator absent explicit authorization. |
| Chain locking task | Partially implemented at most; completion logic not found | Grabbable linked chain exists. No task-specific locking state, instruction UI, or completion logic was identified in the audited LoadStable hierarchy and five `Assets/LoadStable/Scripts/*.cs` files. |
| Confirmed demo sequence | Planned; sequence confirmed, implementation unverified | The selected order is Handwheel Operation → Chain Locking → Wedge Placement → Completion. This records product/demo sequencing only; no task operation or coordinator implementation is verified. |
| Handwheel Operation | Planned / not found | No handwheel operation interaction or completion component was identified in the prior LoadStable audit. The operation belongs first in the confirmed sequence. |
| Wedge placement | Planned / not found | No wedge task object or interaction/completion script identified in LoadStable scene hierarchy or project scripts audited. |
| Wheel knob rotation | Planned / not found | No wheel-knob interaction or completion script identified in LoadStable hierarchy or project scripts audited. Existing bogie model mesh is not proof of an interactive wheel control. |
| MR permission and saved floor detection | Implemented; Android/Quest runtime unverified | `MRFoundationPlacementController` reuses the scene's `ARSession` and `ARPlaneManager`, checks `com.oculus.permission.USE_SCENE`, enables horizontal plane queries, and accepts only tracked `ARPlane.classifications` containing `PlaneClassifications.Floor`. If floor data is missing, the UI can call Meta `MetaOpenXRSessionSubsystem.TryRequestSceneCapture()` and retry after return. |
| Railway installation floor placement | Implemented; Quest placement not re-verified | `Enironment` is the configured root for both bogie and track. It receives an Inspector-configured offset/yaw relative to the saved Floor plane, shows a fixed preview and requires confirmation. User translation/rotation controls are removed; no room/plane boundary fit is applied and XR Origin is not moved during installation placement. |
| Player operation destinations | Implemented; XRI teleport Editor verified | Four independently adjustable Transform children are under `Enironment/Operation Destinations`; local positions are resolved dynamically. `NavigateTo` queues XRI TeleportationProvider requests, and Start Scenario targets `HandwheelPosition`. A future flow manager can request Chain, LeftWedge and RightWedge. No operation sequencing is included. |
| Manual Microgesture Locomotion | Not installed; package approval required | Meta docs identify Microgestures in the OVR Interaction SDK 210.0 path; the project's packages have no Meta Interaction SDK. The Essentials Unity XR path does not include Microgestures. Package IDs, dependencies and compatibility questions are recorded in `DECISION_LOG.md`; no package was added. |
| Sample object contact spawning | Disconnected in LoadStable | All four `ARContactSpawnTrigger` components are disabled and their serialized `ObjectSpawner.SpawnObject` event arrays are cleared. LoadStable GoalManager was removed from the scene instance and stale Coaching UI tutorial button calls were cleared. SampleScene and ObjectSpawner source assets are unchanged; LoadStable ObjectSpawner remains inactive and unreferenced by active callbacks. |
| Standalone passthrough visibility | Incomplete; unresolved; investigation deferred | Existing project context. This audit did not test the runtime issue. |

## Audit notes and pending work

- `SampleScene` had five roots and 611 GameObjects; `LoadStable` had eight roots and 535 GameObjects in the Editor hierarchy. Both were clean at inspection; no test or build was run.
- LoadStable's root Main Camera, Enironment, Cube, and Boggie roots are inactive in the inspected scene. The active tracked camera is nested under XR Origin.
- `ChainPhysicsTest` is attached to GeneratedChain and reads `Keyboard.current` in `Update`, applying an impulse on F. This appears to be a prototype diagnostic, not an Android/Quest interaction. Do not modify as part of this audit; assess/remove only with explicit authorization due frozen prototype constraints.
- Sample content is from XRI sample folder `3.5.1`, while manifest declares XRI `3.6.1`; compatibility/runtime status is unknown.
- No new feature is marked tested or verified. Editor hierarchy inspection confirms serialized scene configuration only; see `TESTING_STATUS.md` for verification evidence status.
- The SampleScene GoalManager source scripts a welcome → find surfaces → tap surface → end onboarding progression. It enables plane visualization/plane tracking and waits for an ObjectSpawner spawn event for the tap goal. This is verified code configuration; functional runtime execution was not tested, and the contact trigger's serialized event list is empty.
- The interaction order is confirmed as Handwheel Operation → Chain Locking → Wedge Placement → Completion. Obtain approved RDSO procedure/acceptance sources before defining operation mechanics or completion criteria. Keep each operation modular and UI state separate from operation logic.

## Confirmed scope update (2026-12-21)

The confirmed flow and behavior requirements are documented in PROJECT_OVERVIEW.md and DECISION_LOG.md. This update records scope only. Planned/not implemented: Meta room-data floor detection and 1:1 placement; Start/restart flow; two-hand configurable handwheel and accumulated-angle lockout/feedback; chain kinematic/no-gravity start, physics-on-grab, independent route checks and gated endpoint logical snap; two under-wheel wedge targets with completion gated on both; shared UI and coordinator progression.

Exact technical choices remain open in SYSTEM_ARCHITECTURE.md. The chain prototype remains frozen; no implementation may alter its geometry, joints, colliders, physics, scripts or generator without explicit authorization. Deferred: Meta gesture teleportation/automatic locomotion decisions and chain physics optimization (grab-force/displacement limiting). No feature is marked implemented or tested by this documentation update.

## Functional specification reference

USER_FLOW.md defines the requested behavior. Requirements listed there remain planned until implementation evidence is recorded here and validation evidence is recorded in TESTING_STATUS.md.

## Milestone 1 implementation update (2026-12-22)

Created `Assets/LoadStable/Scripts/MRFoundation/MRFoundationPlacementController.cs` and attached it to the existing `MR Interaction Setup` prefab instance in `Assets/LoadStable/Scenes/LoadStable.unity`. Inspector references are assigned to the existing AR Session, XR Origin AR Plane Manager, tracked Main Camera and `Enironment` installation root. No SampleScene or MR Template source asset was modified.

Meta OpenXR package documentation and installed source confirm that its AR Foundation plane provider queries the saved Meta Space Setup Scene Model, maps semantic FLOOR planes to AR Foundation `PlaneClassifications.Floor`, and exposes scene capture through `MetaOpenXRSessionSubsystem.TryRequestSceneCapture()`. This is stronger than assuming that a generic ARPlaneManager dynamically discovers floor surfaces. Provider behavior and permission flow still require Quest 3 verification.

In Editor, compilation succeeded and the startup panel rendered in Play Mode. The Editor has no Quest Scene Model, so permission grant, saved-floor discovery, scene capture, floor-relative adjustment and confirmation were not exercised. One unrelated existing Play Mode exception was observed in `Assets/MRTemplateAssets/Scripts/OcclusionManager.cs`: `m_QuestSettings` is unassigned. It was not changed in this milestone.

## MR Foundation final corrections (2026-12-22)

- Removed runtime Canvas and button construction from `MRFoundationPlacementController`.
- Bound that controller to the existing `UI/Coaching UI` scene object. It drives the coaching card text and existing Continue/Skip pressable buttons; button components, poke affordance, audio and event-trigger components are retained. Their null-target legacy persistent calls are superseded by controller listeners when the scene runs.
- Enabled the `UI` parent, Coaching UI and Hand Menu Setup MR Template Variant. All other direct children of UI remain disabled (including Spatial Panel Manipulator and Tap Tooltip).
- Kept `/Enironment` as fixed installation root and retained its four local destination transforms and existing XRI teleport implementation. No scenario manager or operation mechanics were added.
- All LoadStable ARContactSpawnTrigger components remain disabled. SampleScene, MR Template assets, packages and frozen chain prototype were not modified.
- Microgesture implementation is not included. Official Meta docs identify it in the OVR Interaction SDK path; package installation and OpenXR rig compatibility require user approval/review.

## SampleScene foundation consolidation (2026-12-22)

- Selected and implemented selective migration (Option A), keeping LoadStable's railway scene, controller, floor pipeline and destinations.
- Aligned LoadStable XR Origin local position to `(0,0,0)` and Camera Offset local position to `(0,1.36144,0)`, matching SampleScene and the existing serialized XROrigin camera offset. HandMenu component, palm anchors, follow preset, action references, rig interactors and root transforms otherwise match SampleScene.
- Removed only the GoalManager component from the LoadStable scene instance. Original SampleScene tutorial remains untouched.
- Cleared all four serialized LoadStable surface-contact spawn event arrays while keeping all four trigger components disabled. Cleared the LoadStable Coaching UI persistent `ForceCompleteGoal`/`ForceEndAllGoals` calls; runtime controller listeners supply RDSO actions. ObjectSpawner GameObject remains inactive.
- Systematic serialized callback scan found no other spawn/tutor Goal method entries in LoadStable.

## Milestone 2 — Handwheel Operation (2026-12-23)

Status: implemented in the LoadStable scene; XR input and in-headset behavior are not yet verified.

- Added `Assets/LoadStable/Scripts/Handwheel/HandwheelRotationController.cs` and attached it to the app-owned `/Environment/HandwheelRotationPivot`.
- The imported handwheel is one mesh at `/Environment/handwheelBrake` with local XY wheel face and local Z axle. The new pivot preserves the mesh's prior world pose and adds a sphere collider matching its current radial extent.
- The pivot uses the existing XRI `XRGrabInteractable` and LoadStable interactors. Built-in grab pose tracking and default grab transformers are disabled; the controller applies only rotation about its configured local axis. Selection is single-hand pending proof of reliable two-hand behavior.
- Inspector fields expose axis, direction, target degrees, speed limit, interaction enabled, lock-after-completion, optional completion audio and the existing MR Foundation controller reference. Defaults are +Z, Clockwise from +Z, 360 degrees and 180 degrees/second; values can be changed per installation/scenario.
- Progress uses incremental signed projected-hand angles, caps each step by speed × delta time, permits reverse movement to reduce progress to zero, and clamps at target. Completion notifies C# events, calls the existing Coaching UI presentation hook when assigned, and disables the interactable when lock-after-completion is enabled.
- `HandwheelPosition`, `/Environment`, track/bogie hierarchy and MR Foundation references remain unchanged. No operation sequence or chain/wedge mechanics were added.
