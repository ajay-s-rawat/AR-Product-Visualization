# Development Roadmap

Last reviewed: 2026-12-19

This roadmap records the interaction-focused demo scope and sequencing. It does not assert that planned items are implemented or verified.

## Milestones and priorities

1. **Establish an inspectable baseline — priority: high.** Confirm active scenes, XR setup, component/script relationships, and current status of each interaction in Unity and source files.
2. **Chain locking interaction — priority: high.** Progress the demo interaction using the existing temporary chain prototype. The prototype is currently frozen; any change to its geometry, joints, colliders, physics, scripts, or generator requires explicit authorization.
3. **Wedge placement interaction — priority: high.** Define and implement the demonstration interaction from approved project requirements. No railway procedure or acceptance tolerance is specified here.
4. **Wheel knob rotation interaction — priority: high.** Define and implement the demonstration interaction from approved project requirements.
5. **Validation on target — priority: high.** Record Editor results, Android build results, and Quest 3 device results separately with evidence.
6. **Standalone passthrough visibility investigation — deferred.** The issue remains unresolved. Resume investigation when prioritized; no cause or solution is claimed.

## Planning constraints

- No detailed acceptance criteria for the three interactions were available in the reviewed evidence; obtain approved requirements before defining operational behavior.
- Do not change packages, build settings, project-wide XR configuration, scenes, or prefabs without the approvals required by root `AGENTS.md`.
- Update `IMPLEMENTATION_STATUS.md` and `TESTING_STATUS.md` as work and evidence change.

## Milestone 1 — UI/UX reuse and application foundation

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
