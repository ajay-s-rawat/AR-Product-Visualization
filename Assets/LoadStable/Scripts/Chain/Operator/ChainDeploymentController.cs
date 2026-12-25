
using System;
using UnityEngine;

namespace LoadStable.Tools
{
    public sealed class ChainDeploymentController : MonoBehaviour
    {
        [Header("Existing Chain")]
        [SerializeField] private Transform generatedChain;
        [SerializeField] private Transform chainDefaultPosition;

        private bool hasDeployed;

        public bool HasDeployed => hasDeployed;

        public event Action ChainDeployed;

        private void Awake()
        {
            if (generatedChain == null)
            {
                Debug.LogError("GeneratedChain is not assigned.", this);
                return;
            }

            // Preserve the existing generated chain.
            generatedChain.gameObject.SetActive(false);
        }

        public bool DeployChain()
        {
            if (generatedChain == null)
                return false;

            // Prevent deployment if the chain is already active.
            if (generatedChain.gameObject.activeSelf || hasDeployed)
            {
                Debug.Log("Chain is already deployed. Ignoring selection.", this);
                return false;
            }

            if (chainDefaultPosition != null)
            {
                generatedChain.SetPositionAndRotation(
                    chainDefaultPosition.position,
                    chainDefaultPosition.rotation);
            }

            generatedChain.gameObject.SetActive(true);
            hasDeployed = true;

            Debug.Log("Chain deployed successfully.", this);

            ChainDeployed?.Invoke();

            return true;
        }

        public void ResetDeployment()
        {
            if (generatedChain == null)
                return;

            generatedChain.gameObject.SetActive(false);
            hasDeployed = false;
        }
    }
}
