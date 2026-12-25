# Development Roadmap

Last reviewed: 2026-12-19

This roadmap records the interaction-focused demo scope and sequencing. It does not assert that planned items are implemented or verified.

## Milestones and priorities

Current confirmed flow: Application Launch → MR Initialisation → Floor Detection → Installation Placement → Start Scenario → Handwheel Operation → Chain Locking → Wedge Placement (two wedges) → Load Stabilisation Completed → Restart Scenario. Proposed delivery milestones are: (1) requirements and compatibility gate; (2) MR initialisation and floor-based installation placement; (3) shared coordinator/UI foundation; (4) handwheel operation; (5) chain locking through non-invasive validation; (6) two-wedge placement; (7) integrated validation and evidence. Details and unresolved decisions are recorded in the approved scope update below.

Deferred from initial implementation: Meta hand-gesture teleportation and automatic locomotion decisions; chain physics optimization, including grab-force and displacement limiting.

## Planning constraints

- No detailed acceptance criteria for the three interactions were available in the reviewed evidence; obtain approved requirements before defining operational behavior.
- Do not change packages, build settings, project-wide XR configuration, scenes, or prefabs without the approvals required by root `AGENTS.md`.
- Update `IMPLEMENTATION_STATUS.md` and `TESTING_STATUS.md` as work and evidence change.

## 2026-12-19 milestone draft (superseded by the approved scope update below)

All items below are **planned**, not implemented. Work requires explicit implementation approval. New Unity assets belong under `Assets/LoadStable/`. Keep the temporary chain prototype frozen. Procedures and task acceptance criteria must come from approved RDSO documentation.

### Confirmed demo order and dependencies

The confirmed interaction sequence is **Handwheel Operation → Chain Locking → Wedge Placement → Completion**. Each operation is a separate module with independent mechanics and reports its own completion to `DemoFlowCoordinator`. The coordinator enables operations in this order and presents final completion only after all three completion reports. The selected order is confirmed; task mechanics and completion criteria remain unimplemented and must come from approved RDSO requirements.

| Phase | Required assets and reusable components | New components proposed | Dependencies | Expected result | Validation |
|---|---|---|---|---|---|
| 0. Requirements and compatibility gate | Existing `SampleScene`, `LoadStable`, five audited UI prefabs, `MR Interaction Setup`, current AR/XRI configuration. | No runtime component; prepare requirements and compatibility checklist. | Approved operation steps/success criteria, approved installation model/footprint, desired anchor persistence, XRI sample compatibility decision. | Agreed boundaries and list of template UI pieces to retain. | Inspect requirements and serialized references; record Editor evidence only. |
| 1. App flow and presentation shell | `HandMenuSetupVariant_MRTemplate.prefab` menu pattern; `CoachingUI.prefab` layout; shared XR input/UI foundation. Create app-owned variants under `Assets/LoadStable/`. | `DemoFlowCoordinator` (session plus sequence); `DemoUIController` (views and user intents). | Existing XROrigin, modality manager, XR UI input module; approved operation state definitions. | Initialisation, menu/help/exit intents and state-driven instruction view without task mechanics. | Editor state transitions and reference checks; Android build and Quest 3 tests for actual hand/controller input. |
| 2. Floor detection and installation placement | Existing `ARPlaneManager`, horizontal `ARPlane.prefab`, `ARAnchorManager`; `TapVisualization.prefab` only if tap/contact preview is retained; approved installation asset. | `InstallationPlacementController`, preview and confirm/reposition view as needed. | AR Foundation, XR interaction input, approved footprint/scale/orientation, anchor provider support. | User selects a detected floor candidate, adjusts preview, confirms, and installation keeps its world pose for the session. | Editor pose/state simulation; Android build; Quest 3 seated and standing trials including tracking loss/recovery. |
| 3. Adapt the three UI layers | Hand menu variant; coaching-card layout; `TooltipWorldspace.prefab`; XRI poke/ray affordances; optional `TutorialPlayer.prefab` only with approved video. Select existing sprites/audio/animation as suitable. | App-owned variants and state-to-view bindings in `DemoUIController`; optional video content adapter. | XRI sample assets are 3.5.1 beside XRI 3.6.1; tracked hands/controllers, `XRUIInputModule`, `TrackedDeviceGraphicRaycaster`; menu gesture verification. | Quick menu, world-space guidance/next prompt, contextual feedback and completion view. | Editor references/button states; Android rendering; Quest 3 hand follow, open/close, poke/ray, readability and feedback. |
| 4. Introduction and transitions | App-owned coaching variant and menu. | Flow bindings for introduction, help/pause, next-operation prompts and placement return. | DemoFlowCoordinator, UI presenter and approved instruction text. | Predictable introduction → chain → wedge → wheel transitions; UI does not own success. | Editor transition and invalid-transition checks; Android/Quest UI input validation. |
| 5. Handwheel Operation completion | Approved handwheel/assembly asset and task requirements; existing interaction affordances where appropriate. | Handwheel Operation module and completion adapter. | Approved operation and success criteria; flow interface. This is the first operation after introduction. | Handwheel module reports completion to coordinator, which then enables Chain Locking. | Editor success/failure cases, Android build and Quest 3 against approved criteria. |
| 6. Chain locking completion | Existing frozen chain may be inspected as an integration target; do not change geometry, joints, colliders, physics, scripts or generator. | Separate Chain Locking module and proposed non-invasive `ChainLockCompletionAdapter`, only if approved criteria are observable without changing the prototype. | Handwheel completion received; approved chain criteria and established chain state/event surface. | Chain module reports completion to coordinator, which then enables Wedge Placement. | Source/config review, Editor false-positive/complete cases, Android build and Quest 3. If no safe observable state exists, pause for scope decision. |
| 7. Wedge placement completion | Approved wedge asset and placement reference; existing interaction affordances where appropriate. | Separate Wedge Placement module and completion adapter. | Chain completion received; approved wedge procedure/success criteria and flow interface. | Wedge module reports completion; coordinator presents Completion. | Editor success/failure cases, Android build, Quest 3 interaction against approved criteria. |
| 8. Integrated acceptance | App-owned assets and all prior components. | Only approved in-scope fixes. | Approved end-to-end checklist and target device access. | Full initialisation → placement → introduction → Handwheel Operation → Chain Locking → Wedge Placement → Completion. | Record Editor Verified, Build Verified and Device Verified separately, with evidence. |

### Architecture guardrails

- Keep three central responsibilities: `DemoFlowCoordinator` (application/session and sequence), `InstallationPlacementController` (plane candidate and placement), and `DemoUIController` (presentation). Avoid a global completion manager initially; use operation-local adapters.
- Operation mechanics report events and do not depend on UI prefab types. UI presents state and never decides success.
- Horizontal plane detection alone does not identify the physical floor. `Ground` MeshCollider is not floor detection. Ask the user to confirm the floor candidate and validate seated and standing use.
- Preserve original template assets. Prefer app-owned Prefab Variants/references under `Assets/LoadStable/`; never overwrite sample assets. The 3.5.1 sample/3.6.1 package pairing remains runtime/build unverified.
- This roadmap defines no railway procedure, dimension, tolerance or task success condition.

### Deferred

Standalone passthrough visibility remains unresolved and investigation is deferred. No cause or remedy is claimed.

## Confirmed scope and proposed milestone order (2026-12-21)

This section supersedes conflicting 2026-12-19 draft sequencing earlier in this file, especially the introduction → chain → wedge → wheel transition and table. Confirmed flow: Application Launch → MR Initialisation → Floor Detection → Installation Placement → Start Scenario → Handwheel Operation → Chain Locking → Wedge Placement (two wedges) → Load Stabilisation Completed → Restart Scenario. Requirements are confirmed; implementation remains planned.

1. Requirements/compatibility gate: resolve open questions in SYSTEM_ARCHITECTURE.md, inspect Scene Understanding APIs and build-profile support, confirm SampleScene compatibility, and obtain approved RDSO operational criteria.
2. MR initialisation and installation placement: identify floor from Meta room data, place the 1:1 installation without obstacle-boundary constraints or arbitrary XR Origin movement.
3. Shared coordinator/UI foundation: adapt SampleScene UI and hand-menu templates into app-owned assets under Assets/LoadStable/. Keep UI presentation independent from mechanics.
4. Handwheel: two hands, configurable direction and target angle, accumulated rotation, success lockout, UI and optional audio feedback.
5. Chain locking: preserve frozen prototype; independently validate cylinder wrap and under-track routing, then endpoint proximity/orientation and logical snap. If validation requires modifying the frozen chain, stop for a scope decision.
6. Two wedges: existing hand-menu spawn, two under-wheel targets, grab/alignment/snap, completion only after both.
7. Integrated validation: full flow and restart; report Editor, Build and Quest 3 Device verification separately and only with evidence.

This ordering is proposed delivery planning, not a further user requirement. APIs, assets, thresholds and restart semantics remain open. Deferred future milestones: Meta gesture teleportation/automatic locomotion decisions and chain physics optimization (grab-force/displacement limiting). Do not invent railway criteria or modify scenes/prefabs/project-wide settings without required approval.

## Functional specification reference

Use USER_FLOW.md as the detailed behavior and acceptance-scope reference when planning milestones. This roadmap's milestone order is proposed delivery sequencing, not added functional scope.

## Initial MR foundation correction status (superseded 2026-12-22)

Milestone 1 is implemented with the corrections below; earlier planned UI and placement descriptions above are historical and superseded where they conflict.

- Earlier interim implementation reused the SampleScene-derived `ListItemButton` prefab at runtime. The final consolidation below replaces this with the existing scene Coaching UI.
- Use the configured `Enironment` root with Inspector-configured floor-local offset/yaw and no user reposition controls after spawn.
- Add four local player destination children and use XRI TeleportationProvider for destination requests. First transition targets HandwheelPosition; later calls can target ChainPosition, LeftWedgePosition and RightWedgePosition. Scenario sequencing remains a later flow-manager responsibility.
- Disable LoadStable `ARContactSpawnTrigger` components wired to the sample ObjectSpawner.
- Meta Microgesture Locomotion is not present in installed package sources. Its implementation remains blocked pending approval for any required package addition. XRI destination teleportation does not depend on Microgesture.

**Next milestone:** Handwheel Operation remains the next feature milestone after the foundation's final Editor and Quest checks.

## MR Foundation final corrections (2026-12-22)

- Completed: controller now uses the scene's existing Coaching UI and pressable Continue/Skip controls; runtime Canvas/button generation is removed.
- Completed: `UI` parent is active with Coaching UI and Hand Menu Setup MR Template Variant active. Other direct UI children remain disabled. Existing tracked UI input foundation remains enabled.
- Preserved: saved Scene/Space permission, floor lookup and setup retry code; fixed `/Enironment` root; four child navigation destinations; XRI TeleportationProvider; disabled LoadStable touch-spawn triggers.
- Editor validation: UI state/button callbacks and destination teleport request were inspected in Play Mode. Live Meta floor data and physical poke/hand-menu behavior are not available for verification in Editor.
- Not built or deployed. Quest 3 verification remains outstanding.
- Microgesture: Meta SDK 210.0 docs support it through the OVR Integration package, not the Essentials Unity XR-only package. Package IDs and dependencies are recorded in DECISION_LOG.md. Wait for explicit package approval before making package or input changes.

**Next step:** User approval/decision on whether to add the Meta XR Core SDK, Interaction SDK Essentials and OVR Interaction SDK (210.0) for Microgesture investigation. This is independent of the existing XRI teleportation destinations and does not block the Handwheel milestone if Microgesture remains deferred.

## SampleScene foundation consolidation (2026-12-22)

- Recommended and implemented Option A: keep LoadStable and selectively consolidate the shared foundation; do not create a duplicate SampleScene-derived RDSO scene.
- Corrected the LoadStable XR Origin/Camera Offset hierarchy to the working SampleScene values. Follow configuration and tracked hand input references were already identical.
- Removed LoadStable's GoalManager component and its remaining tutorial button callbacks. Disabled and cleared the four surface-contact ObjectSpawner callbacks.
- Saved scene successfully. Final Play Mode verification is pending because the Editor became non-responsive while initializing UnityOpenXR after entering Play Mode.
- No build/APK or Quest deployment was attempted. Handwheel Operation follows foundation Editor/device checks.

## Milestone 2 — Handwheel Operation (2026-12-23)

- Implemented a single-hand, local-axis handwheel interaction using the current LoadStable XRI grab architecture and existing Coaching UI completion surface.
- Implemented and Editor-evaluated accumulated signed angle, speed cap, reverse-progress handling, target clamping and completion lock.
- Keep the milestone open for live XRI interaction checks, confirmation of the intended Clockwise viewing side, and Quest 3 validation. Do not add two-hand arbitration until it is shown reliable. Do not begin chain/wedge operation mechanics in this milestone.
- **Next milestone:** Chain Locking, after user review of handwheel interaction and a Quest 3 check; the frozen chain prototype constraints still apply.
