
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

using LoadStable.MRFoundation;
using LoadStable.Operations.Handwheel;
using LoadStable.Operations.Chain;
using LoadStable.Tools;

namespace LoadStable.Operations
{
    public sealed class ScenarioFlowController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MRFoundationPlacementController foundationController;
        [SerializeField] private HandwheelRotationController handwheelController;
        [SerializeField] private ChainDeploymentController chainDeploymentController;
        [SerializeField] private ChainOperationController chainOperationController;
        [SerializeField] private TeleportationProvider teleportationProvider;
        [SerializeField] private GameObject coachingUI;

        private bool waitingForChainTeleport;
        private bool waitingForLeftWedgeTeleport;

        private bool chainOperationCompleted;
        private bool leftWedgeTeleportCompleted;

        private void OnEnable()
        {
            if (foundationController != null)
                foundationController.NextInstructionRequested += OnNextInstruction;

            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded += OnLocomotionEnded;

            if (chainDeploymentController != null)
                chainDeploymentController.ChainDeployed += OnChainDeployed;

            if (chainOperationController != null)
                chainOperationController.OperationCompleted += OnChainOperationCompleted;
        }

        private void OnDisable()
        {
            if (foundationController != null)
                foundationController.NextInstructionRequested -= OnNextInstruction;

            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded -= OnLocomotionEnded;

            if (chainDeploymentController != null)
                chainDeploymentController.ChainDeployed -= OnChainDeployed;

            if (chainOperationController != null)
                chainOperationController.OperationCompleted -= OnChainOperationCompleted;
        }

        private void OnNextInstruction()
        {
            if (waitingForChainTeleport || waitingForLeftWedgeTeleport)
                return;

            if (foundationController == null ||
                teleportationProvider == null)
            {
                Debug.LogError(
                    "ScenarioFlowController references are incomplete.", this);
                return;
            }

            // Stage 2: Chain completed. Proceed to left wedge position.
            if (chainOperationCompleted)
            {
                if (leftWedgeTeleportCompleted)
                    return;

                waitingForLeftWedgeTeleport = true;

                if (coachingUI != null)
                    coachingUI.SetActive(false);

                bool queued = foundationController.NavigateTo(
                    MRFoundationPlacementController.OperationDestination.LeftWedge);

                if (!queued)
                {
                    waitingForLeftWedgeTeleport = false;

                    if (coachingUI != null)
                        coachingUI.SetActive(true);

                    foundationController.ShowOperationInstructions(
                        "Unable to navigate to Left Wedge Position. Check the teleport configuration and try again.",
                        true);
                }

                return;
            }

            // Stage 1: Handwheel completed. Proceed to chain position.
            if (handwheelController == null ||
                !handwheelController.IsComplete)
            {
                Debug.LogWarning(
                    "Handwheel operation must be completed before proceeding.", this);
                return;
            }

            waitingForChainTeleport = true;

            if (coachingUI != null)
                coachingUI.SetActive(false);

            bool chainQueued = foundationController.NavigateTo(
                MRFoundationPlacementController.OperationDestination.Chain);

            if (!chainQueued)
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
            if (provider != teleportationProvider)
                return;

            if (waitingForChainTeleport)
            {
                waitingForChainTeleport = false;

                foundationController.ShowOperationInstructions(
                    "You have reached Chain Position. Select Chain from the Tool Spawner to deploy the chain.",
                    false);

                return;
            }

            if (waitingForLeftWedgeTeleport)
            {
                waitingForLeftWedgeTeleport = false;
                leftWedgeTeleportCompleted = true;

                foundationController.ShowOperationInstructions(
                    "You have reached Left Wedge Position. Select Wedge from the Tool Spawner to begin wedge placement.",
                    false);
            }
        }

        private void OnChainDeployed()
        {
            if (foundationController == null)
                return;

            foundationController.ShowOperationInstructions(
                "Chain deployed. Grab the chain and route it around the designated bogie section and underneath the rail. Bring both endpoints together to complete chain locking.",
                false);
        }

        private void OnChainOperationCompleted()
        {
            if (chainOperationCompleted)
                return;

            chainOperationCompleted = true;

            Debug.Log("ScenarioFlowController: Chain operation completed.", this);

            if (foundationController == null)
                return;

            foundationController.ShowOperationInstructions(
                "Chain locking completed successfully. Select Next Instruction to proceed to wedge placement.",
                true);
        }
    }
}
