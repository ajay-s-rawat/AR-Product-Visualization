# RDSO Load Stable Project Overview

Last reviewed: 2026-12-19 (Unity scene and asset-reference audit).

## Purpose and demo scope

This Unity project is for an RDSO Load Stable mixed-reality demonstration targeting Meta Quest 3. The confirmed MR demo interaction sequence is **Handwheel Operation → Chain Locking → Wedge Placement → Completion**. The sequence establishes demo order only; it does not define railway procedures, acceptance criteria, or tolerances. Those must come from approved RDSO documentation.

The chain prototype is temporary and currently frozen. Its geometry, joints, colliders, physics, scripts, and generator are not to be changed without explicit authorization.

## Verified project configuration

- Target hardware: Meta Quest 3 (project instructions).
- Unity Editor version: `6000.6.8f1` (verified in `ProjectSettings/ProjectVersion.txt`).
- Render pipeline package: Universal Render Pipeline `17.6.0` (verified in `Packages/manifest.json`).
- XR-related packages declared in the manifest: XR Management `4.7.0`, OpenXR `1.18.0`, Meta OpenXR `2.6.1`, AndroidXR OpenXR `1.4.0`, AR Foundation `6.6.2`, XR Interaction Toolkit `3.6.1`, XR Hands `1.9.0`, Composition Layers `2.6.0`, and XR Core Utils `2.6.0`.
- Input System package: `1.20.1`.

Package presence alone does not establish which features are enabled in the active build profile or scene.

## Audited scenes

- `Assets/Scenes/SampleScene.unity` is the primary MR template reference: five scene roots (`Environment`, `Lighting`, `MR Interaction Setup`, `UI`, `Permissions Manager`) with configured hand/controller interaction, plane detection, coaching UI, a hand-following settings menu, and a movable tutorial/video panel.
- `Assets/LoadStable/Scenes/LoadStable.unity` is the RDSO scene reviewed in this audit. It reuses the MR template interaction setup and horizontal AR plane manager, and contains a frozen chain prototype plus railway model instances. It has no UI root; the template GoalManager is disabled with its UI references null. Several model roots are inactive.
- Sample UI prefabs and their reference dependencies are catalogued in `SYSTEM_ARCHITECTURE.md`; their presence in SampleScene does not mean they are wired into LoadStable.
- The XRI samples under `Assets/Samples/XR Interaction Toolkit/3.5.1/` are present although the package manifest declares XR Interaction Toolkit `3.6.1`. Compatibility has not been runtime-validated.

## Current implementation picture

The LoadStable hierarchy has a grabbable linked-chain prototype, but the audited scene/scripts show no task-specific chain-lock completion logic, wedge placement workflow, or wheel-knob rotation workflow. Horizontal AR plane detection is configured, but railway installation placement/preview/confirmation logic was not identified. These are implementation findings, not runtime test results. See `IMPLEMENTATION_STATUS.md`.

Standalone passthrough visibility remains unresolved and investigation is deferred. No cause or fix was verified in this audit.

## Demo objectives

1. Demonstrate the handwheel operation.
2. Demonstrate the chain locking task.
3. Demonstrate wedge placement.
4. Present demo completion after the three operations report completion in order.
5. Investigate the reported standalone passthrough visibility issue; this investigation is deferred and the issue remains unresolved.

Each operation is planned as a modular unit, independent of UI presentation, and reports completion to a shared flow coordinator. Exact task mechanics, completion behavior and any operational or safety criteria are not established by the evidence reviewed for this document and must not be inferred.

## Evidence and unknowns

Unity version and package declarations are verified from project files; scene hierarchy and serialized component/prefab references were inspected in the Unity Editor and project assets. Runtime behavior, Android build, Quest 3 device behavior, and the cause of passthrough visibility remain unverified. The project target and scope are from root `AGENTS.md` and supplied project context. See `SYSTEM_ARCHITECTURE.md` for audit evidence and `TESTING_STATUS.md` for verification status.

## Approved implementation scope (2026-12-21)

Confirmed user flow: Application Launch → MR Initialisation → Floor Detection → Installation Placement → Start Scenario → Handwheel Operation → Chain Locking → Wedge Placement (two wedges) → Load Stabilisation Completed → Restart Scenario. This extends the prior operation-only sequence. The behavior is confirmed; implementation has not started.

Confirmed requirements:
- Reuse Meta Quest Scene Understanding from SampleScene where appropriate and existing Meta room data to identify floor. Floor detection supports positioning. Walls, furniture, and obstacle bounds must not restrict the 1:1 railway installation. Placement must not depend on arbitrary XR Origin movement.
- Handwheel: two-hand interaction; Inspector-configurable Clockwise/Anticlockwise; configurable accumulated target angle including 360, 720, 1080 degrees and arbitrary values; lock on success; UI feedback and optional audio.
- Chain: reuse procedural/grabbing implementation; initially kinematic with gravity off; enable physics on grab. Independently validate wrapping the designated bogie cylinder and routing under the track. Only after both, allow logical endpoint snap with proximity and orientation validation. No physical padlock initially.
- Wedges: spawn through existing hand menu; two predefined under-wheel targets; grab, align and snap; complete only when both are placed correctly.
- Shared UI: reuse SampleScene UI/hand-menu templates for instructions, completion, optional sound and next-instruction controls. Keep presentation separate from mechanics.
- Coordinator: sequence Handwheel → Chain Locking → Wedge Placement; receive operation completion; control progression, final completion and restart.

Proposed technical solutions, unresolved questions, and deferred work are tracked separately in SYSTEM_ARCHITECTURE.md, DEVELOPMENT_ROADMAP.md and DECISION_LOG.md. Deferred: Meta hand-gesture teleportation and automatic locomotion decisions; chain physics optimization including grab-force and displacement limiting. Do not invent railway procedures, tolerances, or acceptance criteria; use approved RDSO documentation.

## Detailed functional specification

The complete user experience and state gates are specified in USER_FLOW.md. This overview is a summary; USER_FLOW.md is the detailed functional reference.
