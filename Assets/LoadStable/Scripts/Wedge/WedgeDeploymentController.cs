
using System;
using UnityEngine;

namespace LoadStable.Tools
{
    public sealed class WedgeDeploymentController : MonoBehaviour
    {
        [Header("Wedge Prefab")]
        [SerializeField] private GameObject wedgePrefab;

        [Header("Deployment Positions")]
        [SerializeField] private Transform leftWedgeSpawnPoint;
        [SerializeField] private Transform rightWedgeSpawnPoint;

        private GameObject leftWedge;
        private GameObject rightWedge;

        public GameObject LeftWedge => leftWedge;
        public GameObject RightWedge => rightWedge;

        /// <summary>Raised when a wedge is spawned. Argument is true for left, false for right.</summary>
        public event Action<bool> WedgeDeployed;

        public int SpawnedCount
        {
            get
            {
                int count = 0;

                if (leftWedge != null) count++;
                if (rightWedge != null) count++;

                return count;
            }
        }

        public bool SpawnNextWedge()
        {
            if (wedgePrefab == null)
            {
                Debug.LogError("Wedge prefab is not assigned.", this);
                return false;
            }

            if (leftWedge == null)
            {
                if (leftWedgeSpawnPoint == null)
                    return false;

                leftWedge = Instantiate(
                    wedgePrefab,
                    leftWedgeSpawnPoint.position,
                    leftWedgeSpawnPoint.rotation);

                leftWedge.name = "Left_Wedge";
                WedgeDeployed?.Invoke(true);
                return true;
            }

            if (rightWedge == null)
            {
                if (rightWedgeSpawnPoint == null)
                    return false;

                rightWedge = Instantiate(
                    wedgePrefab,
                    rightWedgeSpawnPoint.position,
                    rightWedgeSpawnPoint.rotation);

                rightWedge.name = "Right_Wedge";
                WedgeDeployed?.Invoke(false);
                return true;
            }

            Debug.Log("Both wedges have already been deployed.", this);
            return false;
        }

        public void ResetDeployment()
        {
            if (leftWedge != null)
                Destroy(leftWedge);

            if (rightWedge != null)
                Destroy(rightWedge);

            leftWedge = null;
            rightWedge = null;
        }
    }
}
