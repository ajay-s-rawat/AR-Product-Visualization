using System;
using TMPro;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace LoadStable.MRFoundation
{
    /// <summary>
    /// Coordinates Meta Scene permission, saved Space Setup floor discovery, and floor-relative
    /// placement of the railway installation. It does not move or reconfigure the XR Origin.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MRFoundationPlacementController : MonoBehaviour
    {
        public enum WorkflowState
        {
            Initializing,
            PermissionRequired,
            WaitingForFloor,
            FloorAvailable,
            PlacingInstallation,
            PlacementConfirmed,
            TeleportingToHandwheel,
            TeleportFailed,
            ScenarioReady,
            OperationInstructions,
            ScenarioCompleted,
            Error
        }

        public enum OperationDestination
        {
            Handwheel,
            Chain,
            LeftWedge,
            RightWedge
        }

        private const string ScenePermission = "com.oculus.permission.USE_SCENE";

        [Header("Scene References")]
        [SerializeField] private ARSession arSession;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private Camera xrCamera;
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private TeleportationProvider teleportationProvider;
        [SerializeField] private Transform installationRoot;

        [Header("Floor-Relative Installation Pose")]
        [SerializeField] private Vector3 installationOffsetInFloorSpace;
        [SerializeField] private float installationYawDegrees;
        [SerializeField] private float floorNormalOffset;

        [Header("Floor Reference Mode")]
        [Tooltip("When enabled, uses Meta Quest Space Setup floor data. When disabled, uses Fixed Floor Reference without scanning (works in both Editor and builds).")]
        [SerializeField] private bool useRealSpace = true;
        [SerializeField] private Transform fixedFloorReference;

        [Header("Teleport Completion")]
        [SerializeField, Min(1f)] private float teleportCompletionTimeoutSeconds = 15f;

        [Header("Player Operation Destinations (local to Installation Root)")]
        [SerializeField] private Transform handwheelPosition;
        [SerializeField] private Transform chainPosition;
        [SerializeField] private Transform leftWedgePosition;
        [SerializeField] private Transform rightWedgePosition;

        [Header("Existing SampleScene Coaching UI")]
        [SerializeField] private GameObject coachingUi;
        [SerializeField] private string coachingCardTextPath = "CoachingCardRoot/Card 1/Modal Text";
        [SerializeField] private string continueButtonPath = "CoachingCardRoot/Text Poke Button Continue";
        [SerializeField] private string retryButtonPath = "CoachingCardRoot/Text Poke Button Skip";
        private TMP_Text messageText;
        private Button detectFloorButton;
        private Button retryButton;
        private bool operationNextAllowed;
        private ARPlane floorPlane;
        private WorkflowState state = WorkflowState.Initializing;
        private string statusMessage;
        private bool waitingForStartTeleport;
        private float startTeleportDeadline;

        /// <summary>Raised after the user confirms the installation pose.</summary>
        public event Action<Pose> InstallationPlacementConfirmed;

        /// <summary>Raised when the user selects Start Scenario. Operation sequencing is out of scope here.</summary>
        public event Action StartScenarioRequested;
        public event Action NextInstructionRequested;
        public event Action RestartScenarioRequested;

        public WorkflowState CurrentState => state;
        public bool IsPlacementConfirmed => state == WorkflowState.PlacementConfirmed ||
                                    state == WorkflowState.TeleportingToHandwheel ||
                                    state == WorkflowState.TeleportFailed ||
                                    state == WorkflowState.ScenarioReady ||
                                    state == WorkflowState.OperationInstructions ||
                                    state == WorkflowState.ScenarioCompleted;
        public Pose ConfirmedInstallationPose { get; private set; }
        public Transform InstallationRoot => installationRoot;

        private void Awake()
        {
            ResolveReferences();
            if (installationRoot != null)
                installationRoot.gameObject.SetActive(false);
            BindCoachingUi();
        }

        private void OnEnable()
        {
            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded += OnTeleportationEnded;
        }

        private void OnDisable()
        {
            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded -= OnTeleportationEnded;
        }

        private void Start()
        {
            if (installationRoot == null)
            {
                SetState(WorkflowState.Error, "Installation placement is unavailable because the railway installation reference is missing.");
                return;
            }

            ValidateOperationDestinations();

            if (!useRealSpace)
            {
                floorPlane = null;
                if (fixedFloorReference == null)
                {
                    SetState(WorkflowState.Error,
                        "Use Real Space is disabled, but Fixed Floor Reference is not assigned. Assign a floor Transform in the Inspector.");
                    return;
                }

                SetState(WorkflowState.FloorAvailable,
                    "Fixed floor reference is available. Continue to position the railway installation.");
                return;
            }

            if (planeManager == null)
            {
                SetState(WorkflowState.Error, "Floor detection is unavailable because the AR Plane Manager reference is missing.");
                return;
            }

            if (Application.platform == RuntimePlatform.Android)
            {
                if (Permission.HasUserAuthorizedPermission(ScenePermission))
                    BeginFloorLookup();
                else
                    SetState(WorkflowState.PermissionRequired, "Allow Scene Understanding access to read the floor saved by Meta Quest Space Setup.");
            }
            else
            {
                SetState(WorkflowState.PermissionRequired,
                    "Floor detection uses Meta Quest Space Setup data. Run this workflow on the Android Quest build to access the saved floor.");
            }
        }

        private void Update()
        {
            if (waitingForStartTeleport && Time.unscaledTime >= startTeleportDeadline)
            {
                FailStartTeleport("Teleportation did not finish before the timeout. Check the XRI TeleportationProvider and LocomotionMediator, then retry.");
                return;
            }

            // LoadStable's existing PermissionsManager requests USE_SCENE on Awake. Observe its
            // result so a grant advances automatically without requiring a second button press.
            if (state == WorkflowState.PermissionRequired &&
                Application.platform == RuntimePlatform.Android &&
                Permission.HasUserAuthorizedPermission(ScenePermission))
            {
                BeginFloorLookup();
                return;
            }

            if (state != WorkflowState.WaitingForFloor || planeManager == null || !planeManager.enabled)
                return;

            foreach (var plane in planeManager.trackables)
            {
                if (plane == null || plane.trackingState != TrackingState.Tracking)
                    continue;

                if ((plane.classifications & PlaneClassifications.Floor) == 0)
                    continue;

                floorPlane = plane;
                SetState(WorkflowState.FloorAvailable, "Saved floor data is available. Continue to position the railway installation.");
                return;
            }
        }

        private void ResolveReferences()
        {
            if (coachingUi == null)
                coachingUi = GameObject.Find("UI/Coaching UI");
            if (arSession == null)
                arSession = FindAnyObjectByType<ARSession>();
            if (planeManager == null)
                planeManager = FindAnyObjectByType<ARPlaneManager>();
            if (xrCamera == null)
                xrCamera = Camera.main;
            if (xrOrigin == null)
                xrOrigin = FindAnyObjectByType<XROrigin>();
            if (teleportationProvider == null)
                teleportationProvider = FindAnyObjectByType<TeleportationProvider>(FindObjectsInactive.Include);
            if (installationRoot == null)
            {
                var installation = GameObject.Find("Enironment") ?? GameObject.Find("Environment");
                if (installation != null)
                    installationRoot = installation.transform;
            }
        }

        private void BindCoachingUi()
        {
            if (coachingUi == null)
            {
                Debug.LogError("Assign the existing UI/Coaching UI object. Runtime UI creation is not supported.", this);
                return;
            }

            var textTransform = coachingUi.transform.Find(coachingCardTextPath);
            var continueTransform = coachingUi.transform.Find(continueButtonPath);
            var retryTransform = coachingUi.transform.Find(retryButtonPath);
            messageText = textTransform != null ? textTransform.GetComponent<TMP_Text>() : null;
            detectFloorButton = continueTransform != null ? continueTransform.GetComponent<Button>() : null;
            retryButton = retryTransform != null ? retryTransform.GetComponent<Button>() : null;

            if (messageText == null || detectFloorButton == null || retryButton == null)
            {
                Debug.LogError("Coaching UI is missing the configured text or SampleScene pressable buttons.", this);
                return;
            }

            // Existing Button, EventTrigger, audio and poke affordance components are retained.
            detectFloorButton.onClick.AddListener(HandlePrimaryCoachingAction);
            retryButton.onClick.AddListener(RequestSpaceSetup);
            RefreshUi();
        }

        private void HandlePrimaryCoachingAction()
        {
            switch (state)
            {
                case WorkflowState.PermissionRequired: RequestScenePermission(); break;
                case WorkflowState.WaitingForFloor: RequestSpaceSetup(); break;
                case WorkflowState.FloorAvailable: BeginPlacement(); break;
                case WorkflowState.PlacingInstallation: ConfirmPlacement(); break;
                case WorkflowState.PlacementConfirmed: StartScenario(); break;
                case WorkflowState.TeleportFailed: StartScenario(); break;
                case WorkflowState.OperationInstructions:
                    if (operationNextAllowed) RequestNextInstruction();
                    break;
                case WorkflowState.ScenarioCompleted: RequestScenarioRestart(); break;
            }
        }

        private void ValidateOperationDestinations()
        {
            ValidateDestination(handwheelPosition, nameof(handwheelPosition));
            ValidateDestination(chainPosition, nameof(chainPosition));
            ValidateDestination(leftWedgePosition, nameof(leftWedgePosition));
            ValidateDestination(rightWedgePosition, nameof(rightWedgePosition));

            if (teleportationProvider != null && xrOrigin != null &&
                teleportationProvider.GetComponentInParent<XROrigin>() != xrOrigin)
            {
                Debug.LogError("The XRI TeleportationProvider must belong to the configured XR Origin.", teleportationProvider);
            }
        }

        private void ValidateDestination(Transform destination, string destinationName)
        {
            if (destination == null)
            {
                Debug.LogError($"Player destination '{destinationName}' is not assigned.", this);
                return;
            }

            if (installationRoot != null && !destination.IsChildOf(installationRoot))
                Debug.LogError($"Player destination '{destinationName}' must be a child of the installation root.", destination);

            var localPosition = destination.localPosition;
            if (!IsFinite(localPosition.x) || !IsFinite(localPosition.y) || !IsFinite(localPosition.z))
                Debug.LogError($"Player destination '{destinationName}' has a non-finite local position.", destination);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void BeginFloorLookup()
        {
            if (planeManager == null)
            {
                SetState(WorkflowState.Error, "Floor detection is unavailable because the AR Plane Manager reference is missing.");
                return;
            }

            // Meta's provider reads saved Scene Model data. Horizontal filtering avoids relying on
            // walls or room boundaries; only a semantic Floor classification is accepted below.
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            planeManager.enabled = true;
            SetState(WorkflowState.WaitingForFloor,
                "Looking for a floor saved in Meta Quest Space Setup. If none appears, start Space Setup below.");
        }

        private void RequestScenePermission()
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                SetState(WorkflowState.PermissionRequired,
                    "The Scene Understanding permission can only be requested in the Android Quest app. Use Meta Quest Space Setup before retrying.");
                return;
            }

            if (Permission.HasUserAuthorizedPermission(ScenePermission))
            {
                BeginFloorLookup();
                return;
            }

            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => BeginFloorLookup();
            callbacks.PermissionDenied += _ => SetState(WorkflowState.PermissionRequired,
                "Scene Understanding permission was not granted. Grant it to continue, then retry.");
            callbacks.PermissionDeniedAndDontAskAgain += _ => SetState(WorkflowState.PermissionRequired,
                "Scene Understanding permission is blocked. Enable it in the app permissions in Quest Settings, then retry.");
            Permission.RequestUserPermission(ScenePermission, callbacks);
            SetState(WorkflowState.PermissionRequired, "Waiting for Scene Understanding permission.");
        }

        private void RequestSpaceSetup()
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                SetState(WorkflowState.WaitingForFloor,
                    "On Quest, this button opens Meta Space Setup. Complete the floor scan there, return to the app, and retry.");
                return;
            }

            if (!Permission.HasUserAuthorizedPermission(ScenePermission))
            {
                RequestScenePermission();
                return;
            }

            if (arSession == null)
            {
                SetState(WorkflowState.Error, "Space Setup cannot be opened because the AR Session reference is missing.");
                return;
            }

            var metaSession = arSession.subsystem as MetaOpenXRSessionSubsystem;
            if (metaSession == null || !metaSession.TryRequestSceneCapture())
            {
                SetState(WorkflowState.WaitingForFloor,
                    "Space Setup could not be opened from this runtime. Open Space Setup from Quest Settings, complete the floor scan, then retry.");
                return;
            }

            SetState(WorkflowState.WaitingForFloor,
                "Meta Space Setup is open. Complete the floor scan and return to this app; floor detection will retry automatically.");
        }

        private void BeginPlacement()
        {
            if (installationRoot == null || !TryGetFloorPose(out var floorPose))
                return;

            var floorLocalOffset = installationOffsetInFloorSpace + Vector3.up * floorNormalOffset;
            installationRoot.position = floorPose.position + floorPose.rotation * floorLocalOffset;
            installationRoot.rotation = floorPose.rotation * Quaternion.Euler(0f, installationYawDegrees, 0f);
            installationRoot.gameObject.SetActive(true);
            SetState(WorkflowState.PlacingInstallation,
                "The railway installation is at its configured floor-relative Transform. Confirm placement to continue. The environment cannot be repositioned from this screen.");
        }

        private bool TryGetFloorPose(out Pose pose)
        {
            if (!useRealSpace)
            {
                if (fixedFloorReference != null)
                {
                    pose = new Pose(fixedFloorReference.position, fixedFloorReference.rotation);
                    return true;
                }

                pose = default;
                return false;
            }

            if (floorPlane != null)
            {
                pose = new Pose(floorPlane.transform.position, floorPlane.transform.rotation);
                return true;
            }

            pose = default;
            return false;
        }

        private void ConfirmPlacement()
        {
            if (state != WorkflowState.PlacingInstallation || installationRoot == null)
                return;

            ConfirmedInstallationPose = new Pose(installationRoot.position, installationRoot.rotation);
            SetState(WorkflowState.PlacementConfirmed, "Installation position confirmed. Start Scenario is ready.");
            InstallationPlacementConfirmed?.Invoke(ConfirmedInstallationPose);
        }

        private void StartScenario()
        {
            if (!IsPlacementConfirmed || waitingForStartTeleport)
                return;

            waitingForStartTeleport = true;
            startTeleportDeadline = Time.unscaledTime + Mathf.Max(1f, teleportCompletionTimeoutSeconds);
            SetState(WorkflowState.TeleportingToHandwheel,
                "Moving to HandwheelPosition. Please wait for the teleport to finish.");

            if (!NavigateTo(OperationDestination.Handwheel))
            {
                FailStartTeleport("Teleportation could not be queued. Check HandwheelPosition, the XR Origin and the XRI TeleportationProvider, then retry.");
                return;
            }
        }

        private void OnTeleportationEnded(LocomotionProvider provider)
        {
            if (!waitingForStartTeleport || provider != teleportationProvider)
                return;

            waitingForStartTeleport = false;
            SetState(WorkflowState.ScenarioReady,
                "HandwheelPosition reached. The handwheel operation is ready.");

            // The existing Coaching UI follows the user and can cover the nearby wheel. Hide it
            // after locomotion; later operation feedback can reactivate the same UI object.
            if (coachingUi != null)
                coachingUi.SetActive(false);

            StartScenarioRequested?.Invoke();
        }

        private void FailStartTeleport(string message)
        {
            waitingForStartTeleport = false;
            SetState(WorkflowState.TeleportFailed, message);
        }

        /// <summary>
        /// Queues a supported XRI teleport to an installation-relative player destination.
        /// Destination world pose is resolved at call time so it follows floor placement.
        /// </summary>
        public bool NavigateTo(OperationDestination destination)
        {
            if (!IsPlacementConfirmed || installationRoot == null)
            {
                Debug.LogWarning("Player navigation requires a confirmed installation placement.", this);
                return false;
            }

            if (xrOrigin == null || teleportationProvider == null)
            {
                Debug.LogError("Player navigation requires the existing XR Origin and XRI TeleportationProvider references.", this);
                return false;
            }

            var target = GetDestination(destination);
            if (target == null)
            {
                Debug.LogError($"The {destination} destination Transform is not assigned.", this);
                return false;
            }

            if (!target.IsChildOf(installationRoot))
            {
                Debug.LogError($"The {destination} destination must be a child of the configured installation root so its local pose follows the railway.", target);
                return false;
            }

            if (teleportationProvider.mediator == null)
            {
                Debug.LogError("The XRI TeleportationProvider has no LocomotionMediator reference.", teleportationProvider);
                return false;
            }

            if (!teleportationProvider.gameObject.activeSelf)
                teleportationProvider.gameObject.SetActive(true);
            teleportationProvider.enabled = true;

            var request = new TeleportRequest
            {
                destinationPosition = target.position,
                destinationRotation = target.rotation,
                requestTime = Time.time,
                matchOrientation = MatchOrientation.TargetUpAndForward
            };

            return teleportationProvider.QueueTeleportRequest(request);
        }

        private Transform GetDestination(OperationDestination destination)
        {
            switch (destination)
            {
                case OperationDestination.Handwheel: return handwheelPosition;
                case OperationDestination.Chain: return chainPosition;
                case OperationDestination.LeftWedge: return leftWedgePosition;
                case OperationDestination.RightWedge: return rightWedgePosition;
                default: return null;
            }
        }

        /// <summary>Presentation hook for a later operation presenter; this component does not own operation flow.</summary>
        public void ShowOperationInstructions(string instructions, bool allowNextInstruction)
        {
            if (coachingUi != null)
                coachingUi.SetActive(true);
            state = WorkflowState.OperationInstructions;
            statusMessage = instructions;
            operationNextAllowed = allowNextInstruction;
            RefreshUi();
        }

        /// <summary>Shows final completion without implementing scenario mechanics or restart behavior.</summary>
        public void ShowScenarioCompleted()
        {
            SetState(WorkflowState.ScenarioCompleted, "Load Stabilization Completed");
        }

        /// <summary>Returns the workflow state to ScenarioReady after a scenario restart teleport.</summary>
        public void ResetToScenarioReady()
        {
            if (coachingUi != null)
                coachingUi.SetActive(false);
            SetState(WorkflowState.ScenarioReady, "HandwheelPosition reached. The handwheel operation is ready.");
        }

        private void RequestNextInstruction()
        {
            NextInstructionRequested?.Invoke();
        }

        private void RequestScenarioRestart()
        {
            RestartScenarioRequested?.Invoke();
        }

        private void SetState(WorkflowState newState, string message)
        {
            state = newState;
            statusMessage = message;
            RefreshUi();
        }

        private void RefreshUi()
        {
            if (messageText == null)
                return;

            messageText.text = statusMessage ?? string.Empty;
            var primaryLabel = string.Empty;
            var showPrimary = true;
            var showRetry = false;
            switch (state)
            {
                case WorkflowState.PermissionRequired: primaryLabel = "Allow Scene Access"; break;
                case WorkflowState.WaitingForFloor: primaryLabel = "Start Space Setup"; showRetry = true; break;
                case WorkflowState.FloorAvailable: primaryLabel = "Place Installation"; break;
                case WorkflowState.PlacingInstallation: primaryLabel = "Confirm Placement"; break;
                case WorkflowState.PlacementConfirmed: primaryLabel = "Start Scenario"; break;
                case WorkflowState.TeleportingToHandwheel: showPrimary = false; break;
                case WorkflowState.TeleportFailed: primaryLabel = "Retry Start Scenario"; break;
                case WorkflowState.OperationInstructions: primaryLabel = "Next Instruction"; showPrimary = operationNextAllowed; break;
                case WorkflowState.ScenarioCompleted: primaryLabel = "Restart Scenario"; break;
                case WorkflowState.Error: showPrimary = false; break;
                default: showPrimary = false; break;
            }
            SetButtonVisible(detectFloorButton, showPrimary);
            SetButtonText(detectFloorButton, primaryLabel);
            SetButtonVisible(retryButton, showRetry);
            SetButtonText(retryButton, "Retry Detection");
        }

        private static void SetButtonVisible(Button button, bool visible)
        {
            if (button != null)
                button.gameObject.SetActive(visible);
        }

        private static void SetButtonText(Button button, string value)
        {
            if (button == null)
                return;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = value;
        }
    }
}
