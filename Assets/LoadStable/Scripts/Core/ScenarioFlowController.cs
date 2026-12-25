
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using LoadStable.MRFoundation;
using LoadStable.Operations.Handwheel;
using LoadStable.Tools;

namespace LoadStable.Operations
{
    public sealed class ScenarioFlowController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MRFoundationPlacementController foundationController;
        [SerializeField] private HandwheelRotationController handwheelController;
        [SerializeField] private ChainDeploymentController chainDeploymentController;
        [SerializeField] private TeleportationProvider teleportationProvider;
        [SerializeField] private GameObject coachingUI;


        private bool waitingForChainTeleport;

        private void OnEnable()
        {            
            if (foundationController != null)
                foundationController.NextInstructionRequested += OnNextInstruction;

            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded += OnLocomotionEnded;

            if (chainDeploymentController != null)
                chainDeploymentController.ChainDeployed += OnChainDeployed;

        }

        private void OnDisable()
        {
            if (foundationController != null)
                foundationController.NextInstructionRequested -= OnNextInstruction;

            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded -= OnLocomotionEnded;

            if (chainDeploymentController != null)
                chainDeploymentController.ChainDeployed -= OnChainDeployed;
        }

        private void OnNextInstruction()
        {
            if (waitingForChainTeleport)
                return;

            if (handwheelController == null ||
                !handwheelController.IsComplete)
            {
                Debug.LogWarning(
                    "Handwheel operation must be completed before proceeding.", this);
                return;
            }

            if (foundationController == null ||
                teleportationProvider == null)
            {
                Debug.LogError(
                    "ScenarioFlowController references are incomplete.", this);
                return;
            }

            waitingForChainTeleport = true;

            if (coachingUI != null)
                coachingUI.SetActive(false);

            bool queued = foundationController.NavigateTo(
                MRFoundationPlacementController.OperationDestination.Chain);

            if (!queued)
            {
                waitingForChainTeleport = false;

                if (coachingUI != null)
                    coachingUI.SetActive(true);

                foundationController.ShowOperationInstructions(
                    "Unable to navigate to Chain Position. Check the teleport configuration and try again.",
                    true);
            }
        }

        private void OnLocomotionEnded(LocomotionProvider provider)
        {
            if (!waitingForChainTeleport ||
                provider != teleportationProvider)
                return;

            waitingForChainTeleport = false;

            foundationController.ShowOperationInstructions(
                "You have reached Chain Position. Select Chain from the Tool Spawner to deploy the chain.",
                false);
        }

        private void OnChainDeployed()
        {
            if (foundationController == null)
                return;

            foundationController.ShowOperationInstructions(
                "Chain deployed. Grab the chain and route it around the designated bogie section and underneath the rail. Bring both endpoints together to complete chain locking.",
                false
            );
        }
    }
}
