# Implementation Status

Last reviewed: 2026-12-19 (read-only scene/prefab audit).

Status labels describe implementation evidence, not testing: **Implemented** means configured/present; **Partially implemented** means some relevant components exist but the requested behavior is incomplete; **Planned** means intended scope not found in the scene/scripts; **Verified** requires separate evidence in `TESTING_STATUS.md`.

| Area | Status | Evidence / notes |
|---|---|---|
| Unity and Quest target | Configured | Unity `6000.6.8f1` verified in `ProjectSettings/ProjectVersion.txt`; Quest 3 target is stated in root `AGENTS.md`. |
| XRI / AR foundation in LoadStable | Implemented as scene configuration; runtime unverified | LoadStable reuses `Assets/MRTemplateAssets/Prefabs/MR Interaction Setup.prefab`; XROrigin, active tracked camera, hands/controllers, XRUIInputModule, AR Session, horizontal ARPlaneManager and AR plane prefab are present. See `SYSTEM_ARCHITECTURE.md`. |
| SampleScene reusable UI | Implemented in SampleScene only | HandMenuSetupVariant, CoachingUI, TutorialPlayer, TooltipWorldspace, and TapVisualization are referenced/instantiated by SampleScene. Reuse in LoadStable is planned, not performed. |
| LoadStable coaching and guided UI | Not wired | LoadStable has no UI root; GoalManager prefab component override is disabled and its coaching step/UI references are null. |
| LoadStable object selection/spawn UI | Incomplete/unwired; contact path unverified | ObjectSpawner has four template prefab choices and spawn visualization. SpawnedObjectsManager dropdown/delete/label refs are null. Source code defines spawn index `-1` as random prefab selection, not “no selection”; however, the `ARContactSpawnTrigger` prefab has an empty serialized event list and no runtime call chain to `TrySpawnObject` was confirmed. |
| Chain prototype | Implemented as temporary prototype; frozen | LoadStable has 20 chain links in the inspected hierarchy; links have mesh generator, Rigidbody, XRGrabInteractable, colliders and joints. Generator points to `Assets/LoadStable/Prefabs/Interaction/ChainLink.prefab`. Do not alter its geometry, joints, colliders, physics, scripts, or generator absent explicit authorization. |
| Chain locking task | Partially implemented at most; completion logic not found | Grabbable linked chain exists. No task-specific locking state, instruction UI, or completion logic was identified in the audited LoadStable hierarchy and five `Assets/LoadStable/Scripts/*.cs` files. |
| Confirmed demo sequence | Planned; sequence confirmed, implementation unverified | The selected order is Handwheel Operation → Chain Locking → Wedge Placement → Completion. This records product/demo sequencing only; no task operation or coordinator implementation is verified. |
| Handwheel Operation | Planned / not found | No handwheel operation interaction or completion component was identified in the prior LoadStable audit. The operation belongs first in the confirmed sequence. |
| Wedge placement | Planned / not found | No wedge task object or interaction/completion script identified in LoadStable scene hierarchy or project scripts audited. |
| Wheel knob rotation | Planned / not found | No wheel-knob interaction or completion script identified in LoadStable hierarchy or project scripts audited. Existing bogie model mesh is not proof of an interactive wheel control. |
| Railway installation floor placement | Partially supported by AR primitives; app workflow not found | Horizontal plane detection and ARPlane prefab are configured; Ground is a static MeshCollider. No railway installation placement/preview/confirm controller was identified. |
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
