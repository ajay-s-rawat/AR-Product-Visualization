using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using LoadStable.Tools;

namespace LoadStable.Operations.Wedge
{
    /// <summary>
    /// Detects placement of the spawned Left and Right wedges inside their target zones,
    /// drives blue (waiting) / green (in-zone) visual feedback, snaps and locks each wedge
    /// when released inside its zone, hides the completed zone, and notifies ScenarioFlowController.
    /// </summary>
    public sealed class WedgeOperationController : MonoBehaviour
    {
        [Header("Wedge References")]
        [SerializeField] private WedgeDeploymentController deploymentController;

        [Header("Placement Zones")]
        [SerializeField] private Collider leftWedgeZone;
        [SerializeField] private Collider rightWedgeZone;

        [Header("Detection")]
        [SerializeField] private LayerMask wedgeDetectionLayers = ~0;
        [SerializeField, Min(0.02f)] private float detectionInterval = 0.05f;

        [Header("Zone Visual Feedback")]
        [SerializeField] private Color triggeredColor = Color.green;
        [SerializeField] private Color notTriggeredColor = Color.blue;

        [Header("Completion")]
        [SerializeField] private UnityEvent onLeftWedgeCompleted;
        [SerializeField] private UnityEvent onRightWedgeCompleted;
        [SerializeField] private UnityEvent onAllWedgesCompleted;

        public event Action LeftWedgeCompleted;
        public event Action RightWedgeCompleted;
        public event Action OperationCompleted;

        public bool IsLeftWedgeComplete { get; private set; }
        public bool IsRightWedgeComplete { get; private set; }
        public bool IsComplete => IsLeftWedgeComplete && IsRightWedgeComplete;

        private float nextDetectionTime;
        private readonly Collider[] overlapResults = new Collider[32];
        private readonly Dictionary<Renderer, MaterialPropertyBlock> originalPropertyBlocks = new();
        private readonly Dictionary<Renderer, float> originalAlphas = new();
        private MaterialPropertyBlock feedbackBlock;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            feedbackBlock = new MaterialPropertyBlock();

            if (deploymentController == null)
            {
                Debug.LogError("WedgeDeploymentController is not assigned.", this);
                enabled = false;
                return;
            }

            CacheZoneVisuals(leftWedgeZone);
            CacheZoneVisuals(rightWedgeZone);
            SetZoneColor(leftWedgeZone, false);
            SetZoneColor(rightWedgeZone, false);
        }

        private void FixedUpdate()
        {
            if (IsComplete || deploymentController == null)
                return;

            if (Time.fixedTime < nextDetectionTime)
                return;

            nextDetectionTime = Time.fixedTime + Mathf.Max(0.02f, detectionInterval);

            EvaluateZone(
                leftWedgeZone,
                deploymentController.LeftWedge,
                IsLeftWedgeComplete,
                CompleteLeftWedge);

            EvaluateZone(
                rightWedgeZone,
                deploymentController.RightWedge,
                IsRightWedgeComplete,
                CompleteRightWedge);
        }

        private void EvaluateZone(
            Collider zone,
            GameObject wedge,
            bool alreadyComplete,
            Action onComplete)
        {
            if (zone == null || alreadyComplete)
                return;

            if (wedge == null || !wedge.activeInHierarchy)
            {
                SetZoneColor(zone, false);
                return;
            }

            bool inZone = IsWedgeInZone(zone, wedge);
            SetZoneColor(zone, inZone);

            if (!inZone)
                return;

            // Wait until the user releases the wedge before snapping, locking, and completing.
            XRGrabInteractable grab = wedge.GetComponent<XRGrabInteractable>();
            bool isHeld = grab != null && grab.isSelected;
            if (isHeld)
                return;

            SnapAndLockWedge(zone, wedge, grab);
            DisableZone(zone);
            onComplete?.Invoke();
        }

        private bool IsWedgeInZone(Collider zone, GameObject wedge)
        {
            Bounds bounds = zone.bounds;

            int hitCount = Physics.OverlapBoxNonAlloc(
                bounds.center,
                bounds.extents,
                overlapResults,
                Quaternion.identity,
                wedgeDetectionLayers,
                QueryTriggerInteraction.Collide);

            Transform wedgeRoot = wedge.transform;
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = overlapResults[i];
                if (hit == null || hit == zone)
                    continue;

                if (hit.transform == wedgeRoot || hit.transform.IsChildOf(wedgeRoot))
                    return true;
            }

            // Fallback when the wedge prefab has no colliders attached yet.
            return bounds.Contains(wedgeRoot.position);
        }

        private static Transform GetZoneRoot(Collider zone)
        {
            if (zone == null)
                return null;

            return zone.transform.parent != null && zone.name == "Visual"
                ? zone.transform.parent
                : zone.transform;
        }

        private static void SnapAndLockWedge(Collider zone, GameObject wedge, XRGrabInteractable grab)
        {
            Transform target = GetZoneRoot(zone);
            if (target == null || wedge == null)
                return;

            Rigidbody rb = wedge.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            wedge.transform.SetPositionAndRotation(target.position, target.rotation);
            Physics.SyncTransforms();

            if (grab != null)
                grab.enabled = false;
        }

        private static void DisableZone(Collider zone)
        {
            Transform root = GetZoneRoot(zone);
            if (root != null)
                root.gameObject.SetActive(false);
        }

        private static void EnableZone(Collider zone)
        {
            Transform root = GetZoneRoot(zone);
            if (root != null)
                root.gameObject.SetActive(true);
        }

        private void CompleteLeftWedge()
        {
            if (IsLeftWedgeComplete)
                return;

            IsLeftWedgeComplete = true;

            Debug.Log("WedgeOperationController: Left wedge snapped and placed.", this);
            LeftWedgeCompleted?.Invoke();
            onLeftWedgeCompleted?.Invoke();

            CheckAllComplete();
        }

        private void CompleteRightWedge()
        {
            if (IsRightWedgeComplete)
                return;

            IsRightWedgeComplete = true;

            Debug.Log("WedgeOperationController: Right wedge snapped and placed.", this);
            RightWedgeCompleted?.Invoke();
            onRightWedgeCompleted?.Invoke();

            CheckAllComplete();
        }

        private void CheckAllComplete()
        {
            if (!IsComplete)
                return;

            Debug.Log("WedgeOperationController: Both wedges placed.", this);
            OperationCompleted?.Invoke();
            onAllWedgesCompleted?.Invoke();
        }

        private void CacheZoneVisuals(Collider zone)
        {
            Transform root = GetZoneRoot(zone);
            if (root == null)
                return;

            foreach (Renderer zoneRenderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (zoneRenderer == null || originalPropertyBlocks.ContainsKey(zoneRenderer))
                    continue;

                var original = new MaterialPropertyBlock();
                zoneRenderer.GetPropertyBlock(original);
                originalPropertyBlocks.Add(zoneRenderer, original);

                float alpha = 1f;
                var mat = zoneRenderer.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty(BaseColorId))
                        alpha = mat.GetColor(BaseColorId).a;
                    else if (mat.HasProperty(ColorId))
                        alpha = mat.GetColor(ColorId).a;
                }
                originalAlphas[zoneRenderer] = alpha;
            }
        }

        private void SetZoneColor(Collider zone, bool inZone)
        {
            Transform root = GetZoneRoot(zone);
            if (root == null || feedbackBlock == null)
                return;

            Color baseColor = inZone ? triggeredColor : notTriggeredColor;

            foreach (Renderer zoneRenderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (zoneRenderer == null)
                    continue;

                Color color = baseColor;
                if (originalAlphas.TryGetValue(zoneRenderer, out float alpha))
                    color.a = alpha;

                feedbackBlock.Clear();
                feedbackBlock.SetColor(BaseColorId, color);
                feedbackBlock.SetColor(ColorId, color);
                zoneRenderer.SetPropertyBlock(feedbackBlock);
            }
        }

        public void ResetOperation()
        {
            IsLeftWedgeComplete = false;
            IsRightWedgeComplete = false;
            nextDetectionTime = 0f;

            EnableZone(leftWedgeZone);
            EnableZone(rightWedgeZone);
            SetZoneColor(leftWedgeZone, false);
            SetZoneColor(rightWedgeZone, false);
        }

        private void OnDisable()
        {
            foreach (var entry in originalPropertyBlocks)
            {
                if (entry.Key != null)
                    entry.Key.SetPropertyBlock(entry.Value);
            }
        }
    }
}
