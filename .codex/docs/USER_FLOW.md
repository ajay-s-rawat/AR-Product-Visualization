# RDSO Load Stable MR Demo — User Flow Specification

Last updated: 2026-12-22

## Status and interpretation

This document captures the user-confirmed functional scope for the MR demo. It does not claim that the behavior is implemented or verified. Specific technical component names and integration mechanisms identified as proposals below are not confirmed implementation decisions. No railway procedure, engineering tolerance, operational threshold, or acceptance criterion is invented here; obtain such information from approved RDSO documentation.

The frozen chain prototype constraint remains active. This specification describes desired chain behavior, but does not authorize modifying the prototype's geometry, joints, colliders, physics, scripts, or generator. During implementation planning, verify whether the desired behavior can be integrated non-invasively; if not, raise the conflict for explicit scope authorization before changing the prototype.

## End-to-end flow

1. Application Launch
2. MR Initialisation
3. Floor Detection
4. Installation Placement
5. Start Scenario
6. Handwheel Operation
7. Chain Locking
8. Wedge Placement (two wedges)
9. Load Stabilisation Completed
10. Restart Scenario

The operation sequence is Handwheel Operation → Chain Locking → Wedge Placement → final completion. The flow includes floor setup and installation placement before scenario start.

## 1. Application Launch and MR Initialisation

### Confirmed user experience

- The user launches the application on Meta Quest 3.
- The application initialises its MR environment.
- Reuse Meta Quest Scene Understanding and room-data functionality from the existing SampleScene wherever appropriate.
- The application identifies available floor information. Floor detection is the primary spatial requirement. Physical walls, furniture, and obstacle boundaries must not restrict the virtual railway installation because it is approximately 1:1 scale and can extend outside the physical room.
- Do not arbitrarily move the XR Origin or camera rig to position the railway installation. Use a suitable floor-relative placement approach while preserving the existing XR tracking architecture.

### Floor unavailable state

If usable floor information is unavailable, show a screen that:
- instructs the user to complete the required Space Setup or floor detection process; and
- provides a Start button to initiate the required detection process.

The application remains in this state until usable floor information becomes available or the user can retry. The exact retry, timeout, permission, and failure presentation are not specified.

### Floor available state

When floor information is available:
- establish a floor reference;
- place the railway at its Inspector-configured floor-relative installation Transform; and
- let the user confirm that configured placement before proceeding; and
- show the Start Scenario option after installation placement is ready.

Do not expose user-controlled translation or rotation of the railway environment after it is placed. The train track and bogie remain fixed relative to each other under the installation root. No room-boundary fit check should reject an otherwise valid installation position. The floor-relative placement method must not require arbitrary XR Origin movement.

### Open decisions

Confirm which installed Scene Understanding API and room-data lifecycle will be used, what constitutes usable floor information, how unavailable data is retried, how the installation preview is positioned and confirmed, and whether floor/installation anchoring persists across a scenario restart. No floor scan or placement tolerance is specified in this document.

## 2. Start Scenario and handwheel presentation

When the user selects Start Scenario:
- begin the first operation, Handwheel Mechanism;
- move the XR user rig to `HandwheelPosition` through the project's supported XRI locomotion/teleportation architecture; and
- preserve the existing XR Origin, camera offset, tracking origin and headset tracking.

Operation destination Transforms are Inspector-configurable children of the railway installation root. Their local position and rotation are resolved to world space when navigation is requested, so they follow the floor-relative installation pose. Users do not reposition the railway to move between operations.

The supported destination sequence is `HandwheelPosition` â†’ `ChainPosition` â†’ `LeftWedgePosition` â†’ `RightWedgePosition`. A later flow manager may request these transitions; this does not define or implement operation mechanics or sequence management. Optional manual Microgesture Locomotion is separate from these destination transitions.

## 3. Operation One — Handwheel Mechanism

### User interaction

- The user operates the handwheel using both hands.
- The user rotates clockwise or anticlockwise according to the configured operation direction.
- Rotation is constrained by a configurable target angle.
- Progress is calculated from accumulated angular rotation so multiple complete revolutions can be distinguished.

### Inspector configuration

The handwheel controller must expose:
- Rotation Direction: Clockwise or Anticlockwise.
- Target Rotation Angle: any configurable angle; it must not be hardcoded.
- Rotation Speed Limit.
- Interaction Enabled.
- Lock After Completion.

Examples: 360° is one complete rotation; 720° is two; 1080° is three. These are examples, not the only supported targets.

### Completion behavior

When the configured target is achieved, in this order:
1. Mark Handwheel Mechanism complete.
2. Stop accepting further handwheel input.
3. Lock the handwheel interaction when Lock After Completion is enabled.
4. Show an operation-completed UI panel.
5. Optionally play a completion sound such as a ding.
6. Provide a Next Instruction button.

### Open decisions

Define the angular tracking reference frame, how clockwise is interpreted from the user's viewpoint, how two hands jointly contribute to rotation, treatment of hand tracking loss or reversals, and how the Rotation Speed Limit is measured/applied. These mechanics must not be hardcoded to one target angle or direction.

## 4. Operation Two — Chain Locking

### Transition and guidance

When the user selects Next Instruction after handwheel completion:
- provide guidance towards the chain-locking operational area;
- use `ChainPosition` when the operation flow requests movement to that area;
- orient the user towards the bogie and railway track; and
- reuse the project's existing hand-menu and quick-menu UI templates where appropriate.

Guidance may use instruction UI. Automatic locomotion decisions and Meta hand-gesture teleportation are deferred and must not be inferred from this requirement.

### Tool selection

The hand menu provides a Tools option with Chain and Wedge available. For this operation, the user opens Tools and selects Chain.

### Chain spawning and grab transition

When Chain is selected:
- spawn the chain slightly to the user's right and approximately at user level;
- initially set Rigidbody.isKinematic to true and disable gravity so the chain is suspended; and
- when grabbed, set kinematic mode off, enable gravity, and allow manipulation through the existing hand interaction.

Reuse the existing procedural chain prototype and grabbing implementation. Spawn offset and user-level reference are not numerically specified. The requested physics transition must be reconciled with the frozen prototype constraint before implementation; this document does not authorize edits to that prototype.

### Chain routing interaction

The user routes the chain around the railway components. Two independent conditions must be detected. Neither one alone is sufficient.

**Condition A — Bogie cylindrical section**
- The chain wraps around the designated cylindrical section of the bogie.
- Dedicated colliders or detection zones validate this route.

**Condition B — Under-rail routing**
- The chain passes underneath the designated railway track section.
- Separate detection zones validate this route.

The two checks remain independent; satisfying one must not imply the other.

### Endpoint snapping

Only after both routing conditions are satisfied:
- enable endpoint snapping;
- let the user bring both chain ends together;
- validate endpoint distance and relative orientation; and
- snap both ends together when both endpoint conditions are satisfied.

Initial completion uses logical endpoint snapping. Physical padlock mechanics are outside this scope and will be discussed separately.

Chain Locking is complete only when bogie wrapping is detected, under-rail routing is detected, and both chain ends are successfully connected.

### Chain completion feedback

On chain completion:
- mark Chain Locking complete;
- show operation-completed UI;
- optionally play a sound notification; and
- provide Next Instruction.

### Deferred chain physics work

The existing prototype currently stretches and jitters when grabbed and pulled. Physics optimization is a separate deferred task. Future investigation may consider grab-displacement limiting, applied grab-force limiting, target velocity/acceleration limiting, and preservation of joint constraints and interlocking geometry. None of these optimization items is part of this initial implementation specification, and the frozen prototype must not be modified as part of this documentation task.

### Open decisions

The designated bogie cylinder and track section, detection-zone geometry/ownership, observable route evidence, endpoint distance/orientation criteria, and behavior when a route becomes invalid after initially passing remain unresolved. Do not invent values. Confirm an implementation that does not alter the frozen chain or seek explicit authorization if that is impossible.

## 5. Operation Three — Wedge Placement

### Transition and tool selection

When the user selects Next Instruction after Chain Locking:
- provide guidance towards the wedge-placement operational area;
- use `LeftWedgePosition` and `RightWedgePosition` for the respective future operation transitions;
- keep the hand menu available; and
- let the user open Tools and select Wedge.

This guidance does not specify automatic locomotion.

### Wedge spawn and interaction

Spawn the wedge selected from the Tools menu. The user grabs it and can manipulate/move it freely before placement. The exact spawn offset, number of simultaneously spawned wedges, and whether a single wedge is reused or two are spawned independently remain implementation details to resolve while preserving the requirement to place two wedges.

### Placement targets and per-wedge interaction

There are two predefined target positions underneath the designated wheels. The user places two wedges independently. For each wedge:
1. The user grabs the wedge.
2. Moves it towards its designated placement position.
3. The application checks proximity and alignment.
4. The wedge snaps into its predefined position when those checks pass.
5. That placement is marked complete.

Repeat for the second wedge. Expose placement targets, snap distance, and alignment tolerance as configurable properties. The two targets are distinct and each wedge must satisfy its own target condition.

### Completion behavior

Complete Wedge Placement only after both wedge placements are satisfied. Then mark the operation complete, show completion feedback, and optionally play a completion sound. No further operation-specific instruction is required before final completion once all three operations have completed.

### Open decisions

Identify the approved wedge asset, designated wheels and target transforms, mapping of each wedge to a target, allowed snap distance/alignment tolerance, and retry/removal behavior. Numeric tolerances must come from approved requirements or be explicitly decided; none are supplied here.

## 6. Final completion and restart

After all of the following are complete:
- Handwheel Operation;
- Chain Locking, including both route conditions and connected endpoints; and
- both wedge placements;

show a final completion panel with the exact text:

“Load Stabilization Completed”

Provide a Restart/Reload Scenario option. Restart should return the user to a repeatable scenario state. Whether the restart retains the floor reference and installation placement or repeats MR initialisation/placement is unresolved and must be decided before implementation.

## 7. Shared UI and interaction requirements

Reuse existing UI and hand-menu templates from SampleScene and LoadStable wherever appropriate. Pressable controls should retain the SampleScene `Button`, `EventTrigger`, `XRPokeFollowAffordanceFill`, audio feedback, `TrackedDeviceGraphicRaycaster`, and `XRUIInputModule` interaction pattern. Required UI states/controls include:
- floor detection instructions and Start/retry entry point;
- installation placement confirmation;
- Start Scenario;
- operation instructions;
- operation-completed feedback;
- Next Instruction;
- final completion; and
- Restart/Reload Scenario.

The hand menu includes Tools → Chain/Wedge for tool selection. Optional completion audio is permitted.

Keep operation mechanics independent of UI presentation. Each operation reports its completion to a shared Scenario Flow Manager; the manager controls ordered progression and final completion. UI displays instructions and results but does not determine task success. Exact prefab variants, event interfaces, navigation details, accessibility behavior, and sound assets remain proposed or unresolved.

## 8. Confirmed sequence and state gates

The user-facing sequence is:
1. Handwheel Operation.
2. Chain Locking.
3. Wedge Placement.
4. Final Load Stabilization Completion.

The system must not enable a later operation before the prior operation reports completion. Wedge Placement must not report complete before both wedge targets are satisfied. Final completion must not display until all three operations have reported completion. Restart returns the scenario to a repeatable initial task state; retention of MR setup/installation is open.

## 9. Deferred technical work

Do not implement operation mechanics or Scenario Flow Manager as part of the MR foundation correction. A supported XRI TeleportationProvider can serve the predefined destination requests. Meta Microgesture Locomotion is not present in the installed project SDK; its optional manual navigation integration remains blocked on approval for any required package change.
- chain grab-force limiting;
- chain stretch prevention;
- chain joint-solver optimization; and
- chain physics stability improvements.

These remain separate future investigations. Deferred work does not remove the need to preserve the chain prototype constraint.

### Confirmed MR foundation corrections (2026-12-22)

- The railway environment root is `Enironment`, which parents the bogie and train tracks. It is placed from the configured floor-relative Transform and cannot be translated or rotated by the user after spawning.
- Four local destination Transforms (`HandwheelPosition`, `ChainPosition`, `LeftWedgePosition`, `RightWedgePosition`) are children of the installation root and are resolved in world space at navigation time.
- Use XRI `TeleportationProvider` for destination requests; do not move the tracked camera or arbitrarily move the XR Origin.
- Reuse the SampleScene pressable button implementation by reference without modifying SampleScene or MR Template source assets.
- Disable LoadStable table/contact spawning by disabling its `ARContactSpawnTrigger` components wired to `ObjectSpawner.SpawnObject`.
- Microgesture support is not established by the installed packages. Do not add a package without user approval.

## 10. Classification of requirements and proposals

### Confirmed functional requirements
The user flow, interactions, configuration fields, state gates, completion feedback, tool choices, routing checks, two wedge targets, and restart option in this document are confirmed product requirements.

### Proposed technical implementation
Reusing Scene Understanding and SampleScene templates where appropriate, using dedicated route detection zones, separating operation modules from UI, and using a shared flow coordinator describe intended reuse/architecture. Exact APIs, class names, prefab changes, event contracts, and collider/detection-zone arrangement are proposals until implementation review and compatibility inspection.

### Unresolved decisions
Open questions are called out in their relevant sections. Resolve with project evidence and user decisions; use approved RDSO documentation for operational procedures and acceptance criteria. Do not fill gaps with invented railway requirements.

### Deferred work
Locomotion behavior and chain physics optimization are explicitly deferred as listed above. Physical padlock mechanics are also outside the initial chain scope.

## Current scene UI implementation correction (2026-12-22)

The current LoadStable implementation uses the existing `UI/Coaching UI` scene object and its first coaching card's text plus existing Continue and Skip pressable buttons. Runtime Canvas and button creation have been removed. The `UI` root is active with Coaching UI and Hand Menu Setup MR Template Variant active; other direct UI children are disabled. This implementation note does not change the confirmed complete user flow above. The four installation-local destinations and XRI TeleportationProvider remain the supported automatic navigation mechanism.

Meta's current OVR Interaction SDK includes Microgesture locomotion, but the project does not include its package set. Meta's Interaction SDK Essentials Unity XR integration does not include Microgestures. Adding the OVR SDK/Core dependencies requires explicit package approval.

## Handwheel implementation note (2026-12-23)

The LoadStable handwheel now uses an app-owned pivot at the existing imported model pose and a single-hand XRI selection with accumulated signed rotation around local Z. Direction, target angle, speed limit, interaction enable and completion lock are Inspector-configurable. Completion can use the existing Coaching UI and optional assigned audio. The confirmed user flow above remains authoritative; this implementation note records status and does not reduce the two-hand functional requirement. Two-hand interaction has not been implemented because it has not yet been demonstrated reliable with this rig; it remains a requirement to revisit before the operation is accepted as complete. Actual hand interaction and Quest 3 verification remain outstanding.
