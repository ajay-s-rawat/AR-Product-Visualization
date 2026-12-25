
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

        [Header("Endpoint Detection")]
        [SerializeField, Min(0.001f)]
        private float endpointConnectionDistance = 0.10f;

        [Header("Completion")]
        [SerializeField] private UnityEvent onChainOperationCompleted;

        public event Action OperationCompleted;

        public bool IsComplete { get; private set; }

        private Transform firstLink;
        private Transform lastLink;

        private readonly Dictionary<Collider, Transform> colliderToLink = new();

        private readonly Collider[] overlapResults = new Collider[128];

        private void Awake()
        {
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

            CacheChainColliders();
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

        private void FixedUpdate()
        {
            if (IsComplete)
                return;

            if (!generatedChain.gameObject.activeInHierarchy)
                return;

            if (!deploymentController.HasDeployed)
                return;

            if (!AreAllZonesOccupied())
                return;

            if (!AreEndpointsConnected())
                return;

            CompleteOperation();
        }

        private bool AreAllZonesOccupied()
        {
            if (requiredZones == null || requiredZones.Length == 0)
                return false;

            foreach (Collider zone in requiredZones)
            {
                if (zone == null)
                    return false;

                if (!IsZoneOccupied(zone))
                    return false;
            }

            return true;
        }

        private bool IsZoneOccupied(Collider zone)
        {
            // Use the zone's world-space bounds.
            // This works for Box Colliders and other Collider types.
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

        private void CompleteOperation()
        {
            IsComplete = true;

            Debug.Log("Chain locking operation completed.", this);

            OperationCompleted?.Invoke();
            onChainOperationCompleted?.Invoke();
        }

        public void ResetOperation()
        {
            IsComplete = false;
        }

        //private void OnDrawGizmosSelected()
        //{
        //    if (requiredZones == null)
        //        return;

        //    Gizmos.color = Color.green;

        //    foreach (Collider zone in requiredZones)
        //    {
        //        if (zone == null)
        //            continue;

        //        Bounds bounds = zone.bounds;

        //        Gizmos.DrawWireCube(bounds.center, bounds.size);
        //    }
        //}
    }
}
