using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using LoadStable.MRFoundation;

namespace LoadStable.Operations.Handwheel
{
    /// <summary>
    /// Drives a single-axis handwheel from one active XRI grab. The grab interaction selects the
    /// wheel, while this component owns its pose so translation and off-axis rotation stay fixed.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class HandwheelRotationController : MonoBehaviour
    {
        public enum WheelDirection
        {
            Clockwise,
            Anticlockwise
        }

        [Header("Rotation")]
        [SerializeField] private Vector3 rotationAxis = Vector3.forward;
        [SerializeField] private WheelDirection rotationDirection = WheelDirection.Clockwise;
        [SerializeField, Min(0.01f)] private float targetRotationAngle = 360f;
        [SerializeField, Min(0f)] private float rotationSpeedLimit = 180f;

        [Header("Interaction")]
        [SerializeField] private bool interactionEnabled = true;
        [SerializeField] private bool lockAfterCompletion = true;
        [SerializeField, Min(0.001f)] private float minimumGrabRadius = 0.025f;

        [Header("Completion Feedback")]
        [SerializeField] private MRFoundationPlacementController coachingUi;
        [SerializeField] private AudioSource completionAudio;

        private XRGrabInteractable grabInteractable;
        private UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor activeInteractor;
        private Quaternion initialRotation;
        private Vector3 previousProjectedDirection;
        private float accumulatedRotation;
        private bool hasPreviousDirection;
        private bool isComplete;
        private bool isLocked;

        /// <summary>Raised when progress changes. Arguments are current and target degrees.</summary>
        public event Action<float, float> ProgressChanged;

        /// <summary>Raised once when the configured target is reached in the configured direction.</summary>
        public event Action<HandwheelRotationController> OperationCompleted;

        public float ProgressDegrees => accumulatedRotation;
        public float TargetRotationAngle => Mathf.Max(0.01f, targetRotationAngle);
        public float ProgressNormalized => Mathf.Clamp01(accumulatedRotation / TargetRotationAngle);
        public bool IsComplete => isComplete;
        public bool IsLocked => isLocked;
        public bool InteractionEnabled => interactionEnabled && !isLocked;

        private void Awake()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
            if (rotationAxis.sqrMagnitude < 0.0001f)
            {
                rotationAxis = Vector3.forward;
                Debug.LogWarning("Handwheel Rotation Axis was zero; defaulting to local +Z.", this);
            }
            initialRotation = transform.rotation;

            // This controller owns the wheel pose. XRI still handles direct/ray selection using
            // the project's existing interactors, but its generic grab pose cannot translate or
            // rotate the wheel around unconstrained axes.
            grabInteractable.trackPosition = false;
            grabInteractable.trackRotation = false;
            grabInteractable.throwOnDetach = false;
            grabInteractable.selectMode = InteractableSelectMode.Single;
            grabInteractable.selectEntered.AddListener(OnSelectEntered);
            grabInteractable.selectExited.AddListener(OnSelectExited);

            ApplyInteractionState();
        }

        private void OnEnable()
        {
            if (grabInteractable == null)
                return;

            if (!isComplete && accumulatedRotation <= 0f)
                initialRotation = transform.rotation;
            ApplyInteractionState();
        }

        private void OnDisable()
        {
            activeInteractor = null;
            hasPreviousDirection = false;
        }

        private void OnDestroy()
        {
            if (grabInteractable == null)
                return;

            grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            grabInteractable.selectExited.RemoveListener(OnSelectExited);
        }

        private void OnValidate()
        {
            if (rotationAxis.sqrMagnitude < 0.0001f)
                rotationAxis = Vector3.forward;

            targetRotationAngle = Mathf.Max(0.01f, targetRotationAngle);
            rotationSpeedLimit = Mathf.Max(0f, rotationSpeedLimit);
            minimumGrabRadius = Mathf.Max(0.001f, minimumGrabRadius);

            if (Application.isPlaying && grabInteractable != null)
                ApplyInteractionState();
        }

        private void LateUpdate()
        {
            if (!InteractionEnabled || isComplete || activeInteractor == null)
                return;

            var attachTransform = activeInteractor.GetAttachTransform(grabInteractable);
            if (attachTransform == null || !TryGetProjectedDirection(attachTransform.position, out var currentDirection))
            {
                hasPreviousDirection = false;
                return;
            }

            if (!hasPreviousDirection)
            {
                previousProjectedDirection = currentDirection;
                hasPreviousDirection = true;
                return;
            }

            var axisWorld = (initialRotation * rotationAxis.normalized).normalized;
            var rawDelta = Vector3.SignedAngle(previousProjectedDirection, currentDirection, axisWorld);
            previousProjectedDirection = currentDirection;

            var directionSign = rotationDirection == WheelDirection.Anticlockwise ? 1f : -1f;
            accumulatedRotation = IntegrateProgress(
                accumulatedRotation,
                rawDelta,
                directionSign,
                rotationSpeedLimit,
                Time.deltaTime,
                TargetRotationAngle);
            transform.rotation = initialRotation * Quaternion.AngleAxis(directionSign * accumulatedRotation, rotationAxis.normalized);
            ProgressChanged?.Invoke(accumulatedRotation, TargetRotationAngle);

            if (!isComplete && accumulatedRotation >= TargetRotationAngle - 0.001f)
                CompleteOperation();
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (!InteractionEnabled || isComplete)
                return;

            // Single-select mode is intentional: two-hand arbitration is not enabled until it
            // can be validated against the installed hand interaction setup.
            activeInteractor = args.interactorObject;
            var attachTransform = activeInteractor != null ? activeInteractor.GetAttachTransform(grabInteractable) : null;
            hasPreviousDirection = attachTransform != null &&
                                   TryGetProjectedDirection(attachTransform.position, out previousProjectedDirection);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            if (args.interactorObject != activeInteractor)
                return;

            activeInteractor = null;
            hasPreviousDirection = false;
        }

        private bool TryGetProjectedDirection(Vector3 handPosition, out Vector3 projectedDirection)
        {
            var axisWorld = (initialRotation * rotationAxis.normalized).normalized;
            var fromPivot = handPosition - transform.position;
            projectedDirection = Vector3.ProjectOnPlane(fromPivot, axisWorld);
            if (projectedDirection.sqrMagnitude < minimumGrabRadius * minimumGrabRadius)
                return false;

            projectedDirection.Normalize();
            return true;
        }

        internal static float IntegrateProgress(
            float currentProgress,
            float rawAngularDelta,
            float directionSign,
            float maximumDegreesPerSecond,
            float deltaTime,
            float targetAngle)
        {
            var maximumStep = Mathf.Max(0f, maximumDegreesPerSecond) * Mathf.Max(0f, deltaTime);
            var limitedStep = Mathf.Clamp(rawAngularDelta, -maximumStep, maximumStep);
            // Correct-direction motion advances. Reverse motion removes progress; neither can
            // move progress outside [0, targetAngle]. Incremental signed deltas preserve turns.
            return Mathf.Clamp(currentProgress + limitedStep * Mathf.Sign(directionSign), 0f, Mathf.Max(0.01f, targetAngle));
        }

        private void CompleteOperation()
        {
            if (isComplete)
                return;

            accumulatedRotation = TargetRotationAngle;
            transform.rotation = initialRotation * Quaternion.AngleAxis(
                (rotationDirection == WheelDirection.Anticlockwise ? 1f : -1f) * accumulatedRotation,
                rotationAxis.normalized);
            isComplete = true;

            if (completionAudio != null)
                completionAudio.Play();

            if (coachingUi != null)
                coachingUi.ShowOperationInstructions("Handwheel operation completed. Select Next Instruction to continue.", true);
            else
                Debug.LogWarning("Handwheel completed without a Coaching UI reference; operation events still fire.", this);

            if (lockAfterCompletion)
            {
                isLocked = true;
                activeInteractor = null;
                hasPreviousDirection = false;
                if (grabInteractable != null)
                    grabInteractable.enabled = false;
            }

            ProgressChanged?.Invoke(accumulatedRotation, TargetRotationAngle);
            OperationCompleted?.Invoke(this);
        }

        /// <summary>Sets whether XRI can select the handwheel before it has completed.</summary>
        public void SetInteractionEnabled(bool enabled)
        {
            interactionEnabled = enabled;
            ApplyInteractionState();
        }

        /// <summary>Resets progress and unlocks the wheel for a later scenario restart.</summary>
        public void ResetOperation()
        {
            accumulatedRotation = 0f;
            isComplete = false;
            isLocked = false;
            activeInteractor = null;
            hasPreviousDirection = false;
            transform.rotation = initialRotation;
            ApplyInteractionState();
            ProgressChanged?.Invoke(accumulatedRotation, TargetRotationAngle);
        }

        private void ApplyInteractionState()
        {
            if (grabInteractable != null)
                grabInteractable.enabled = interactionEnabled && !isLocked;
        }
    }
}
