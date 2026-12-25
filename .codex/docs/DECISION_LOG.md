# Decision Log

Last reviewed: 2026-12-19

Record confirmed decisions and constraints here. Items below derive from the supplied project instructions or verified project configuration; they are not claims of new implementation.

## MR foundation correction decisions (2026-12-22)

### D-009 â€” Reuse the existing Coaching UI pressable controls in LoadStable

- **Status:** Implemented by runtime reference; Quest input remains unverified.
- **Evidence:** SampleScene buttons use UGUI `Button`, `AudioSource`, `EventTrigger` and `XRPokeFollowAffordanceFill`; their Canvas uses `TrackedDeviceGraphicRaycaster`, and the EventSystem uses `XRUIInputModule`. `Assets/MRTemplateAssets/Prefabs/UI/ListItemButton.prefab` contains the same pressable/feedback components.
- **Implementation (supersedes prior runtime-prefab wiring):** LoadStable controller binds to the existing `UI/Coaching UI` card and its `Text Poke Button Continue` and `Text Poke Button Skip`. It changes their text/visibility and adds controller callbacks at runtime while preserving scene Button, EventTrigger, AudioSource and poke affordance components. No runtime Canvas or button objects are created. Original SampleScene and MR Template assets remain unchanged.

### D-010 â€” Keep the installation fixed and navigate to local player destinations

- **Status:** Implemented; destination defaults need operation-area review.
- **Evidence:** `Enironment` is the common parent of `Boggie` and `TrainTracks`. Four Transform children are under `Enironment/Operation Destinations` and their world poses are resolved at navigation time.
- **Implementation:** Floor placement applies Inspector-configured local offset/yaw to the installation root; there are no user environment translation/rotation controls after spawn. XRI `TeleportationProvider` queues `TeleportRequest` objects using `MatchOrientation.TargetUpAndForward`. Start Scenario targets HandwheelPosition; later requests can target ChainPosition, LeftWedgePosition and RightWedgePosition.
- **Initial local defaults:** Handwheel `(3.65, 0, 1.40)`, Chain `(3.65, 0, 3.50)`, Left Wedge `(3.65, 0, 2.54)`, Right Wedge `(3.65, 0, 0.28)`, each facing local Y `-90` degrees. These are adjustable navigation defaults, not RDSO procedure or acceptance criteria.
- **Rationale:** XRI's provider moves the XR Origin through the existing LocomotionMediator/BodyTransformer while preserving the tracked camera's local transform. The controller does not move the tracked camera.

### D-011 â€” Disable LoadStable table-contact sample spawning

- **Status:** Implemented in LoadStable only.
- **Evidence:** Four `ARContactSpawnTrigger` instances on both controller contact objects and both palms referenced `ObjectSpawner.SpawnObject` in their serialized UnityEvents. All four components are disabled in the LoadStable scene instance.
- **Final consolidation:** All four LoadStable trigger callback arrays were cleared as well as keeping each trigger disabled. The ObjectSpawner GameObject remains inactive. The LoadStable GoalManager component and the stale Coaching UI tutorial button calls were removed/cleared. SampleScene and MR Template source assets are unchanged.
- **Rationale:** Disconnects the touch-triggered sample path and tutorial callbacks while retaining the original pressable UI mechanics and avoiding changes to shared source assets.

### D-012 â€” Microgesture requires a Meta SDK package decision

- **Status:** Not implemented; package decision required.
- **Evidence:** The project manifest/cache contains Meta OpenXR 2.6.1, XRI 3.6.1 and XR Hands 1.9.0, but no Meta XR Interaction SDK package. Searches of the project and installed package sources found no Microgesture Locomotion API or sample.
- **Decision:** Do not invent or port Microgesture APIs from another SDK version. Use the existing XRI TeleportationProvider for predefined destinations. A Meta Microgesture integration requires approval to add/install its SDK package.

### D-013 â€” Keep Microgesture investigation separate from the existing XRI locomotion

- **Status:** Capability and package requirements investigated; integration not approved or implemented.
- **Evidence:** Meta's official Microgesture guide says the feature is hand-tracking-specific and currently available through OVRPlugin. It uses `MicroGestureUnityEventWrapper` and locomotion event broadcasters. Official Interaction SDK release 210.0 requires Unity 6000.0.66f2 or later. The OVR integration package `com.meta.xr.sdk.interaction.ovr` requires Core `com.meta.xr.sdk.core` and Essentials `com.meta.xr.sdk.interaction`; the Essentials Unity XR integration does not include Microgestures. The project is on Unity 6000.6.8f1, Meta OpenXR 2.6.1, XRI 3.6.1 and XR Hands 1.9.0, without those Meta Interaction packages.
- **Decision:** Do not install packages or change input/OpenXR configuration without user approval. Compatibility of the OVR Microgesture path with the current OpenXR/XRI rig must be established before integration. Existing destination-based XRI TeleportationProvider remains independent.
- **Sources:** [Microgestures Locomotion](https://developers.meta.com/vr/documentation/unity/unity-isdk-locomotion-microgestures/), [Interaction SDK packages and requirements](https://developers.meta.com/vr/documentation/unity/unity-isdk-packages-and-requirements/), [Meta Interaction SDK package 210.0](https://developers.meta.com/vr/downloads/package/meta-xr-interaction-sdk-ovr-integration/).

### D-014 â€” Consolidate the MR foundation selectively in LoadStable

- **Status:** Implemented in the LoadStable scene instance; final Play Mode and device behavior remain unverified.
- **Decision:** Keep the existing LoadStable scene and selectively align its shared MR prefab configuration with SampleScene. Do not derive a new scene from SampleScene.
- **Evidence:** Both scenes already use the same `MR Interaction Setup` prefab hierarchy, identical tracked-hand anchors and TrackedPoseDriver action references, and identical HandMenu follow configuration and preset. The actual camera/rig offset differed: SampleScene XROrigin local Y `0`, Camera Offset Y `1.36144`; LoadStable had XROrigin Y `0.5`, Camera Offset Y `0`, while both XROrigin components serialized camera offset `1.36144`.
- **Changes:** Set LoadStable XROrigin local position to `(0,0,0)` and Camera Offset local position to `(0,1.36144,0)`. Kept the existing Coaching UI and Hand Menu objects. Removed the LoadStable GoalManager component; cleared its two legacy Coaching button calls; disabled and cleared all four ARContactSpawnTrigger UnityEvents. No SampleScene or original prefab/source asset was changed.
- **Rationale:** Reuses the already-present reference foundation and changes only the transform and scene-level callback deltas involved in the reported issues. A second MR scene would duplicate the same rig and require migrating/reattaching LoadStable's floor controller, installation and destination references.
- **Verification limit:** The Unity Editor became non-responsive during OpenXR subsystem loading after the scene was saved; corrected behavior is supported by serialized inspection, not a completed final Play Mode test. See `TESTING_STATUS.md`.

## D-001 — Quest 3 is the target device

- **Status:** Recorded project constraint.
- **Decision:** Treat Meta Quest 3 as the target hardware.
- **Rationale:** Stated in the root project instructions.
- **Implication:** Device verification must be performed on actual Quest 3 hardware; Editor or build success alone is insufficient.

## D-002 — Preserve and freeze the temporary chain prototype

- **Status:** Active constraint.
- **Decision:** The current chain prototype is temporary and frozen. Do not change its geometry, joints, colliders, physics, scripts, or generator unless explicitly requested.
- **Rationale:** Explicit project instruction; no further rationale is established in the reviewed files.

## D-003 — Keep railway procedures evidence-based

- **Status:** Active constraint.
- **Decision:** Source railway procedures, acceptance criteria, and tolerances only from approved RDSO documentation.
- **Rationale:** Project safety and scope instruction.

## D-004 — Defer passthrough visibility investigation

- **Status:** Deferred; issue unresolved.
- **Decision:** Record standalone passthrough visibility as unresolved and defer investigation.
- **Rationale:** Verified conversation context supplied for this documentation task; a technical cause or rejected fix was not established.

## D-005 — Maintain separated verification claims

- **Status:** Active validation policy.
- **Decision:** Distinguish Editor Verified, Build Verified, and Device Verified, and require evidence before claiming a feature is verified.
- **Rationale:** Root project instructions; prevents conflating editor/build observations with actual Quest 3 behavior.

## Rejected approaches

No technical implementation approaches were confirmed as rejected in the inspected evidence. Do not invent rejected approaches; add them only when a decision and rationale are known.

## D-006 — Confirmed MR demo interaction sequence

- **Status:** Confirmed product/demo sequence; implementation remains planned.
- **Decision:** The MR demo interaction sequence is **Handwheel Operation → Chain Locking → Wedge Placement → Completion**.
- **Rationale:** Explicitly selected by the user for the MR demo.
- **Implementation implication:** Keep each operation as a modular unit with independent mechanics and its own completion report to the shared flow coordinator. The coordinator advances in the confirmed order and presents completion after all three operations report completion.
- **Constraints:** This does not define operation mechanics, railway procedures, acceptance criteria, or tolerances; those require approved RDSO sources. The chain prototype remains frozen and must not be modified.

## Audit recommendations (not yet adopted)

### R-001 — Reuse SampleScene interaction primitives, keep task presentation separate from operation logic

- **Status:** Proposal only; no implementation or approval recorded.
- **Recommendation:** Reuse the existing hand/controller interaction foundation and selectively adapt the world-space menu, coaching-card, tooltip, and affordance patterns. Place RDSO task navigation/instructions/completion in app-owned presentation components and have those communicate with separate chain/wedge/wheel operation state.
- **Rationale:** SampleScene has configured serialized patterns for tracked hands/controllers, world-space UI, poke/ray input and affordance feedback. LoadStable already shares its MR Interaction Setup prefab but has no UI root; its GoalManager is disabled with UI references null. Rebuilding all XR input/UI affordance plumbing would duplicate available systems, while copying the sample settings UI wholesale would include unrelated plane, anchor, occlusion and sample-spawner controls.
- **Scope limit:** This is a design recommendation, not a finding that sample runtime behavior is verified or that the proposal has been accepted. Validate on target hardware before relying on it.

### R-002 — Treat the LoadStable spawner configuration as incomplete until product placement requirements are confirmed

- **Status:** Audit finding and recommendation; no changes made.
- **Finding:** The scene has horizontal plane detection, four template object-spawner prefabs and a tap visualization, but the object selector/delete/anchor-label UI references are null and selection index is `-1`. No approved railway installation placement flow was identified.
- **Recommendation:** Define a dedicated placement presentation/operation boundary using an approved RDSO model and requirements before deciding whether to retain or replace generic sample spawning. Do not infer railway placement criteria.

### R-003 — Review the XRI sample/package version pairing before reuse

- **Status:** Open compatibility question.
- **Finding:** Copied sample assets are under `Assets/Samples/XR Interaction Toolkit/3.5.1/`; `Packages/manifest.json` declares `com.unity.xr.interaction.toolkit` `3.6.1`.
- **Recommendation:** Verify compatibility with project source/package documentation and a controlled Editor/build/device workflow before adopting or upgrading anything. No package changes were made.

### R-004 — Preserve XRI 3.5.1 sample assets and adapt through app-owned variants

- **Status:** Recommendation only; not adopted or implemented.
- **Finding:** The five requested UI prefabs resolve in SampleScene; the Editor reports no compile failure, is not compiling, and reports zero errors and warnings. The copied XRI sample directory is version 3.5.1 and the installed XRI package is 3.6.1. Play Mode, Android build and Quest 3 behavior were not verified.
- **Recommendation:** Keep the original template assets unchanged. Prefer references or application-owned Prefab Variants under `Assets/LoadStable/`, and validate dependencies and interactions before adoption. Do not upgrade the sample folder in place; Unity's XRI installation guidance warns that in-place sample upgrades can disconnect script references.
- **Rationale:** Preserves sample configuration while making app-specific content reviewable and limiting risk from the package/sample version difference. Editor reference resolution is not proof of runtime compatibility.

### R-005 — Consolidate application flow, placement and presentation responsibilities

- **Status:** Architecture proposal; not approved or implemented.
- **Recommendation:** Use three central responsibilities: `DemoFlowCoordinator` for session and guided operation sequence, `InstallationPlacementController` for AR plane candidate/preview/confirmation/anchor lifecycle, and `DemoUIController` for the quick menu, world-space guidance, contextual and completion feedback. Let operation-local adapters report completion to the flow coordinator; do not introduce a separate global completion manager initially.
- **Rationale:** LoadStable already has AR Foundation plane/anchor components and shared XRI interaction setup, while its sample coaching references are disabled/null. Separating operation mechanics from UI avoids task success being coupled to template UI.
- **Constraints:** Horizontal plane detection does not identify the physical floor; the Ground MeshCollider is not physical floor detection. Require user confirmation and validation for seated and standing use. Anchor persistence and approved installation footprint remain unknown. The frozen chain cannot be changed under this proposal.

## D-007 — Confirmed full MR flow and operation requirements (2026-12-21)

- Status: Confirmed user requirements; not implemented.
- Flow: Application Launch → MR Initialisation → Floor Detection → Installation Placement → Start Scenario → Handwheel Operation → Chain Locking → Wedge Placement (two wedges) → Load Stabilisation Completed → Restart Scenario.
- Requirements: floor identification from existing Meta room data, no obstacle-boundary constraint or arbitrary XR Origin movement; two-hand configurable handwheel with accumulated angle and lockout; independent bogie-wrap/under-track chain validation before endpoint checks and logical snap; two correctly placed wedges; shared UI separate from mechanics; coordinator-controlled progression, completion and restart. Full details are in PROJECT_OVERVIEW.md.
- Constraints: no invented railway procedures/tolerances/acceptance criteria; use approved RDSO sources. Frozen chain constraints remain active.

## R-006 — Candidate decomposition and delivery sequence
- Status: Proposal only; not a confirmed technical decision.
- Proposal: resolve API/criteria questions; implement floor and installation placement; establish shared UI/coordinator contract; implement handwheel, chain validation, then two-wedge placement; validate the full flow and restart.
- Candidate components: placement controller, coordinator, handwheel controller, chain validation adapters, wedge controller and UI presenter. Names/boundaries are illustrative.
- Guardrail: chain integration must preserve the frozen prototype unless explicitly authorized; stop if required validation cannot be done non-invasively.

## Open questions and deferred work
See SYSTEM_ARCHITECTURE.md for Scene Understanding support/lifecycle, placement and anchor behavior, handwheel reference/arbitration, chain evidence/thresholds, wedge targets/tolerances, and UI/restart semantics. Deferred from initial implementation: Meta gesture teleportation/automatic locomotion decisions; chain physics optimization including grab-force and displacement limiting. These are separate future milestones.

## Functional specification reference

USER_FLOW.md captures the confirmed user experience and explicitly labels proposals, open decisions, and deferred work. This reference does not convert proposed APIs or component designs into decisions.

## D-008 — Use Meta saved Scene Model floor planes for MR foundation (2026-12-22)

- **Status:** Implemented in Milestone 1; Quest runtime behavior remains unverified.
- **Evidence:** The installed `com.unity.xr.meta-openxr` package documentation and source describe `Xr Fb Scene` planes as Scene Model components from Meta Space Setup, semantic FLOOR mapping to `PlaneClassifications.Floor`, and `MetaOpenXRSessionSubsystem.TryRequestSceneCapture()` for prompting Space Setup. The Android OpenXR profile enables Meta AR Plane and Meta AR Session features, including `XR_FB_scene_capture`.
- **Implementation:** The app-owned `MRFoundationPlacementController` uses the existing AR Session and AR Plane Manager, requests horizontal planes after the Scene permission, accepts only tracked semantic Floor planes, and can request Scene Capture when no floor is available. Placement uses the floor reference but deliberately ignores plane extents and physical room boundaries.
- **Rationale:** This avoids treating generic horizontal detection as proof of a saved Space Setup floor, and leaves the existing XR Origin/camera tracking architecture intact.
- **Limits:** Permission grant/denial, Scene Capture suspension/resume and floor availability must be verified on Quest 3. The installation root pivot/normal offset requires asset-specific review. Placement is not persisted with an AR anchor in this milestone. Start Scenario only emits a handoff event; operation sequence integration is deferred.

## D-015 — Use a single-axis XRI handwheel controller (2026-12-23)

- **Status:** Implemented in LoadStable; live interaction remains unverified.
- **Evidence:** `/Environment/handwheelBrake` is a single imported mesh with no child pivot, collider, Rigidbody or XRI interaction component. Its mesh is circular in local X-Y, and local Z is the axle direction. The model origin is centered in the wheel face. Its original scene-local pose is preserved.
- **Implementation:** Add app-owned `/Environment/HandwheelRotationPivot`, parent the unchanged scene mesh beneath it, and place the XRGrabInteractable plus HandwheelRotationController on the pivot. XRI handles one-hand selection; built-in pose tracking is disabled, so the controller changes rotation only about the configured local axis. A collider uses the model's existing wheel radius. No Rigidbody or additional input framework is added.
- **Rotation semantics:** Clockwise is negative signed rotation when viewed from the positive end of the configured axis. The default axis is local +Z; direction, arbitrary target angle, speed limit, interaction enable and completion lock are Inspector settings. Incremental projected-hand-angle deltas avoid Euler wrap loss across turns; reversals reduce progress, and target/speed limits clamp applied movement.
- **Completion:** Publish C# progress/completion events, optionally play an assigned AudioSource, and show the completion/Next Instruction state through the existing MR Foundation Coaching UI reference. The handwheel does not own scenario progression.
- **Rationale:** Uses existing XRI selection and leaves the imported model and fixed railway root in place. Single-hand operation was selected because multi-interactor arbitration has not been proven reliable with the project’s current rig.
- **Open checks:** Confirm the positive-axis viewing side from the actual user station, collider reach/grab feel and continuous rotation on Editor XR and Quest 3. Do not represent Editor arithmetic checks as device validation.
