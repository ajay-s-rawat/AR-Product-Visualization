
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using LoadStable.Tools;

namespace LoadStable.Operations.Chain
{
    public sealed class ChainOperationController : MonoBehaviour
    {
        [Header("Chain References")]
        [SerializeField] private Transform generatedChain;
        [SerializeField] private ChainDeploymentController deploymentController;

        [Header("Routing Zones")]
        [Tooltip("Every zone must detect at least one chain link.")]
        [SerializeField] private Collider[] requiredZones;

        [Header("Detection")]
        [SerializeField] private LayerMask chainDetectionLayers = ~0;

        [Tooltip("Interval between physics detection passes, in seconds.")]
        [SerializeField, Min(0.02f)]
        private float detectionInterval = 0.1f;

        [Header("Zone Visual Feedback")]
        [SerializeField] private Color triggeredColor = Color.green;
        [SerializeField] private Color notTriggeredColor = Color.red;

        [Header("Endpoint Detection")]
        [SerializeField, Min(0.001f)]
        private float endpointConnectionDistance = 0.10f;

        [Header("Completion")]
        [SerializeField] private UnityEvent onChainOperationCompleted;

        public event Action OperationCompleted;

        public bool IsComplete { get; private set; }

        private Transform firstLink;
        private Transform lastLink;

        private float nextDetectionTime;

        private readonly Dictionary<Collider, Transform> colliderToLink = new();

        private readonly Collider[] overlapResults = new Collider[128];

        private readonly Dictionary<Renderer, MaterialPropertyBlock>
            originalPropertyBlocks = new();

        private MaterialPropertyBlock feedbackBlock;

        private bool[] zoneOccupied;

        private static readonly int BaseColorId =
            Shader.PropertyToID("_BaseColor");

        private static readonly int ColorId =
            Shader.PropertyToID("_Color");

        private void Awake()
        {
            feedbackBlock = new MaterialPropertyBlock();

            if (generatedChain == null)
            {
                Debug.LogError("GeneratedChain is not assigned.", this);
                enabled = false;
                return;
            }

            if (deploymentController == null)
            {
                Debug.LogError("ChainDeploymentController is not assigned.", this);
                enabled = false;
                return;
            }

            if (generatedChain.childCount < 2)
            {
                Debug.LogError("GeneratedChain must contain at least two links.", this);
                enabled = false;
                return;
            }

            firstLink = generatedChain.GetChild(0);
            lastLink = generatedChain.GetChild(generatedChain.childCount - 1);

            zoneOccupied = new bool[requiredZones != null
                ? requiredZones.Length
                : 0];

            CacheChainColliders();
            CacheZoneVisuals();

            SetAllZonesInactive();
        }

        private void CacheChainColliders()
        {
            colliderToLink.Clear();

            Collider[] colliders =
                generatedChain.GetComponentsInChildren<Collider>(true);

            foreach (Collider chainCollider in colliders)
            {
                if (chainCollider == null)
                    continue;

                Transform link = chainCollider.transform;

                while (link != null && link.parent != generatedChain)
                    link = link.parent;

                if (link != null && link.parent == generatedChain)
                    colliderToLink[chainCollider] = link;
            }
        }

        private void CacheZoneVisuals()
        {
            if (requiredZones == null)
                return;

            foreach (Collider zone in requiredZones)
            {
                if (zone == null)
                    continue;

                Renderer[] renderers =
                    zone.GetComponentsInChildren<Renderer>(true);

                foreach (Renderer zoneRenderer in renderers)
                {
                    if (zoneRenderer == null ||
                        originalPropertyBlocks.ContainsKey(zoneRenderer))
                        continue;

                    MaterialPropertyBlock original =
                        new MaterialPropertyBlock();

                    zoneRenderer.GetPropertyBlock(original);

                    originalPropertyBlocks.Add(zoneRenderer, original);
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsComplete)
                return;

            // Detection is inactive until deployment.
            if (!deploymentController.HasDeployed ||
                !generatedChain.gameObject.activeInHierarchy)
            {
                SetAllZonesInactive();
                return;
            }

            // Limit physics queries to the configured interval.
            if (Time.fixedTime < nextDetectionTime)
                return;

            nextDetectionTime = Time.fixedTime +
                                Mathf.Max(0.02f, detectionInterval);

            EvaluateOperation();
        }

        private void EvaluateOperation()
        {
            if (requiredZones == null || requiredZones.Length == 0)
                return;

            bool allZonesOccupied = true;

            for (int i = 0; i < requiredZones.Length; i++)
            {
                Collider zone = requiredZones[i];

                bool occupied = zone != null && IsZoneOccupied(zone);

                zoneOccupied[i] = occupied;

                UpdateZoneVisual(zone, occupied);

                if (!occupied)
                    allZonesOccupied = false;
            }

            // Both conditions are evaluated during the same detection pass.
            if (allZonesOccupied && AreEndpointsConnected())
                CompleteOperation();
        }

        private bool IsZoneOccupied(Collider zone)
        {
            Bounds bounds = zone.bounds;

            int hitCount = Physics.OverlapBoxNonAlloc(
                bounds.center,
                bounds.extents,
                overlapResults,
                Quaternion.identity,
                chainDetectionLayers,
                QueryTriggerInteraction.Collide
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider detectedCollider = overlapResults[i];

                if (detectedCollider == null || detectedCollider == zone)
                    continue;

                if (colliderToLink.ContainsKey(detectedCollider))
                    return true;
            }

            return false;
        }

        private bool AreEndpointsConnected()
        {
            if (firstLink == null || lastLink == null)
                return false;

            float distance = Vector3.Distance(
                firstLink.position,
                lastLink.position
            );

            return distance <= endpointConnectionDistance;
        }

        private void UpdateZoneVisual(Collider zone, bool occupied)
        {
            if (zone == null || feedbackBlock == null)
                return;

            Renderer[] renderers =
                zone.GetComponentsInChildren<Renderer>(true);

            Color color = occupied
                ? triggeredColor
                : notTriggeredColor;

            foreach (Renderer zoneRenderer in renderers)
            {
                if (zoneRenderer == null)
                    continue;

                feedbackBlock.Clear();
                feedbackBlock.SetColor(BaseColorId, color);
                feedbackBlock.SetColor(ColorId, color);

                zoneRenderer.SetPropertyBlock(feedbackBlock);
            }
        }

        private void SetAllZonesInactive()
        {
            foreach (var entry in originalPropertyBlocks)
            {
                if (entry.Key != null)
                    entry.Key.SetPropertyBlock(entry.Value);
            }

            if (zoneOccupied != null)
                Array.Clear(zoneOccupied, 0, zoneOccupied.Length);
        }

        private void CompleteOperation()
        {
            if (IsComplete)
                return;

            IsComplete = true;

            SetAllZonesInactive();

            Debug.Log("Chain locking operation completed.", this);

            OperationCompleted?.Invoke();
            onChainOperationCompleted?.Invoke();
        }

        public void ResetOperation()
        {
            IsComplete = false;
            nextDetectionTime = 0f;

            SetAllZonesInactive();
        }

        private void OnDisable()
        {
            SetAllZonesInactive();
        }
    }
}
