# Testing Status

## MR foundation correction validation (2026-12-22)

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Partially verified | Unity recompile completed with no compilation errors. LoadStable Play Mode showed the SampleScene-derived pressable UI. Runtime inspection confirmed the Button, AudioSource, EventTrigger and XRPokeFollowAffordanceFill components, with TrackedDeviceGraphicRaycaster as the poke-state provider. Simulated UGUI button activation exercised confirm, Start Scenario, Next Instruction and Restart callbacks. XRI TeleportationProvider moved the XR Origin to HandwheelPosition; the tracked camera local position was unchanged. All four destinations were installation-root children, and all four contact-spawn triggers were disabled. Physical poke/ray input and live floor placement were not exercised in Editor. |
| Android Build Verified | Unverified | No Android build was run. |
| Quest 3 Device Verified | Correction build unverified | User reports the previous MR Foundation build retrieved Scene/Space data and spawned the environment on Quest 3. The current button, fixed-placement, teleport and contact-spawn corrections have not been deployed or re-tested on Quest 3. |

Microgesture Locomotion was not tested because the installed project has no Meta XR Interaction SDK package or Microgesture API. Editor verification does not cover hand input, physical table touch, headset tracking, Scene Capture behavior or Quest runtime locomotion. The current Editor console has an unrelated `OcclusionManager.m_QuestSettings` unassigned-reference exception; no current script compilation error is reported.

Last reviewed: 2026-12-19

This document reports only evidence available at review time. On 2026-12-19, Unity Editor hierarchy and serialized scene/prefab configuration were inspected read-only for SampleScene and LoadStable. No feature interaction was executed, and no Android build or Quest 3 device run was inspected. Configuration inspection does not count as Editor feature verification.

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Unverified | No editor test evidence reviewed. |
| Android Build Verified | Unverified | No build output or successful build record reviewed. |
| Quest 3 Device Verified | Unverified | No test on actual Quest 3 hardware reviewed. |

## Feature-level validation

- **Confirmed demo order:** Handwheel Operation → Chain Locking → Wedge Placement → Completion. This is a selected sequence, not a test result; none of these operations has verification evidence recorded here.
- **Handwheel Operation:** Unverified; no interaction test evidence reviewed.
- **Chain locking:** Unverified; no interaction test evidence reviewed.
- **Wedge placement:** Unverified; no interaction test evidence reviewed.
- **Demo completion transition:** Unverified; no completion notification or end-to-end sequence test evidence reviewed.
- **Standalone passthrough visibility:** Unresolved; investigation deferred. No verification evidence reviewed.

## Evidence policy

For each future validation record, include the date, Unity/editor or build context, device where applicable, tested feature, observed result, and a durable evidence reference (for example, a build artifact, test report, or captured device result). A successful Editor run or Android build must not be described as Quest 3 device verification.

## Confirmed scope validation status (2026-12-21)

The confirmed scope is documented in PROJECT_OVERVIEW.md. No runtime verification evidence was produced by this documentation update; all new requirements remain Unverified at Editor, Android Build and Quest 3 Device levels.

Future validation should cover Scene Understanding floor identification and placement with room obstacles present and without arbitrary XR Origin movement; two-hand handwheel direction and accumulated rotation at 360°, 720°, 1080° and other configured angles, including lockout; independent chain route checks and gated endpoint proximity/orientation/logical snap; both wedge targets and completion only after both; UI/mechanics separation; full flow, final completion and restart. Use approved RDSO criteria for operational acceptance. No tests were run; keep Editor Verified, Build Verified and Device Verified distinct.

## Functional specification reference

Use USER_FLOW.md to derive future test coverage. Its requirements are not evidence of implementation or verification; keep Editor, Android Build, and Quest 3 Device results separate.

## Milestone 1 validation update (2026-12-22)

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Partially verified | Unity 6000.6.8f1 recompiled `MRFoundationPlacementController.cs` with no compilation errors. In Play Mode, the startup permission/Space Setup instruction panel rendered from the LoadStable scene; the installation root was hidden while floor setup was pending. This verifies startup UI and scene wiring only. No Meta saved-floor trackable exists in the Editor, so floor discovery, placement controls and confirmation were not exercised. |
| Android Build Verified | Unverified | No Android build was run. |
| Quest 3 Device Verified | Unverified | No Quest 3 hardware test was run. |

Meta OpenXR package documentation/source was inspected for the actual provider behavior: Meta plane detection reads the saved Space Setup Scene Model; semantic FLOOR is exposed through `ARPlane.classifications`; `MetaOpenXRSessionSubsystem.TryRequestSceneCapture()` requests in-app Space Setup. This is API/source inspection, not device verification.

During Play Mode, Unity logged unrelated existing issues: an `UnassignedReferenceException` from `Assets/MRTemplateAssets/Scripts/OcclusionManager.cs:156` because `m_QuestSettings` is unassigned, and a PlayMode `DefaultScenario` state assertion while entering/exiting Play Mode. Neither was changed as it is outside this milestone’s scope. The Android permission prompt, denial/retry path, Space Setup lifecycle, floor tracking, full-scale placement adjustment and hand/controller button interaction still require Quest 3 verification.

## MR Foundation final correction validation (2026-12-22)

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Partially verified | Controller recompiled with `compilationFailed=false`. Play Mode confirmed existing Coaching UI button/text binding, button state labels and gating, confirm/start callback path, Next Instruction and Restart event handoffs. Destination request resolved world pose from the installation root and queued an XRI teleport; XR Origin moved while the camera local transform remained unchanged. Scene inspection confirmed UI active states, child destination hierarchy, and all four LoadStable ARContactSpawnTrigger components disabled. |
| Build Verified | Not run by request | User explicitly prohibited building or generating an APK. |
| Quest 3 Device Verified | Unverified for this correction | No updated build was deployed. Prior user-reported Scene/Space retrieval does not verify the corrected UI or interactions. |

Editor has no saved Meta floor Scene Model; live Scene/Space retrieval, permission grant/denial, Space Setup retry result, floor placement and hand/device poke interaction were not exercised. Scene-level trigger disablement was verified, but physical table contact was not simulated. Hand Menu Setup MR Template Variant remains active with its serialized hand-menu setup; physical hand-menu behavior was not device-tested. Microgesture was not implemented. The current Editor reports no compile failure and one Console error; the observed error is the unrelated existing `OcclusionManager.m_QuestSettings` UnassignedReferenceException in the original MR Template script. No original asset was edited to suppress it.

## SampleScene foundation consolidation validation (2026-12-22)

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Partially verified (serialized configuration only for final consolidation) | Compared both loaded scene instances. Verified the corrected XR Origin/Camera Offset poses and unchanged XROrigin camera-offset field; equal HandMenu follow configuration/anchors, tracked pose action references and XR interaction component layout; Coaching/Hand Menu active state; four contact triggers disabled with empty event arrays; GoalManager absent from LoadStable; UI persistent tutorial calls cleared. Attempted Play Mode after these changes, but the Unity Editor became non-responsive at OpenXR subsystem loading (`Loading plugin UnityOpenXR for subsystem OpenXR Display...`) and no final Play Mode assertions completed. |
| Build Verified | Not run by request | No build or APK was created. |
| Quest 3 Device Verified | Unverified | No new Quest deployment or testing. |

Earlier Play Mode evidence predates the final XR offset and spawn-listener changes and does not establish that the menu now follows the hand or that the current UI callbacks work. Required follow-up: reopen/recover Unity Editor, run LoadStable in Editor with available XR simulation, then have the user verify physical hand following, poke, touch/no-spawn, floor retrieval and locomotion on Quest 3. No claim of functional Scene/Space or device validation is made for this consolidation.

## Handwheel Operation validation (2026-12-23)

| Verification level | Status | Evidence |
|---|---|---|
| Editor Verified | Partially verified | Unity recompiled the new controller with no compilation failure. Scene inspection verified the model remains at its previous world pose under the new pivot, the local-Z configuration, matching sphere collider, single-select XRGrabInteractable with position/rotation tracking off, assigned MR Foundation controller, and valid `HandwheelPosition` under `/Environment`. Editor evaluation exercised angle integration: eight 90-degree clockwise increments accumulated to 720; anticlockwise input advanced in the opposite sign; a 90 deg/s limit over 0.5s capped a 180-degree input to 45 degrees; reverse input reduced 45 to 15; target clamped at 360; and completion set the lock and disabled the interactable. Actual hand-driven selection/rotation was not simulated. |
| Build Verified | Not run by request | No Android build or APK was generated. |
| Quest 3 Device Verified | Unverified | No headset deployment or interaction test was performed. |

Remaining Editor/device checks: validate the wheel's accessibility from the user's handwheel destination, continuous grab stability, correct Clockwise view from the installed face, speed feel, actual multi-turn input, Coaching UI poke/near/far behavior after completion, optional audio assignment, and lockout under live XR input. No two-hand support claim is made.
