# Decision Log

Last reviewed: 2026-12-19

Record confirmed decisions and constraints here. Items below derive from the supplied project instructions or verified project configuration; they are not claims of new implementation.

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
