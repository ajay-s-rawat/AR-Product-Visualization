
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

using LoadStable.MRFoundation;
using LoadStable.Operations.Handwheel;
using LoadStable.Operations.Chain;
using LoadStable.Operations.Wedge;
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
        [SerializeField] private WedgeDeploymentController wedgeDeploymentController;
        [SerializeField] private WedgeOperationController wedgeOperationController;
        [SerializeField] private ToolSpawnerDropdown toolSpawnerDropdown;
        [SerializeField] private TeleportationProvider teleportationProvider;
        [SerializeField] private GameObject coachingUI;

        [Header("Debug / Testing")]
        [Tooltip("Temporary testing bypass: skips chain routing and lets Next Instruction continue straight to wedge placement.")]
        [SerializeField] private bool bypassChainOperation;

        private bool waitingForChainTeleport;
        private bool waitingForLeftWedgeTeleport;
        private bool waitingForRightWedgeTeleport;
        private bool waitingForRestartTeleport;

        private bool atChainPosition;
        private bool chainOperationCompleted;
        private bool leftWedgeTeleportCompleted;
        private bool leftWedgeCompleted;
        private bool rightWedgeTeleportCompleted;
        private bool scenarioCompleted;

        private void Start()
        {
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);
        }

        private void SetAllowedTool(ToolSpawnerDropdown.AllowedTool tool)
        {
            if (toolSpawnerDropdown != null)
                toolSpawnerDropdown.SetAllowedTool(tool);
        }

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

            if (wedgeDeploymentController != null)
                wedgeDeploymentController.WedgeDeployed += OnWedgeDeployed;

            if (wedgeOperationController != null)
            {
                wedgeOperationController.LeftWedgeCompleted += OnLeftWedgeCompleted;
                wedgeOperationController.RightWedgeCompleted += OnRightWedgeCompleted;
            }

            if (foundationController != null)
                foundationController.RestartScenarioRequested += OnRestartScenarioRequested;
        }

        private void OnDisable()
        {
            if (foundationController != null)
            {
                foundationController.NextInstructionRequested -= OnNextInstruction;
                foundationController.RestartScenarioRequested -= OnRestartScenarioRequested;
            }

            if (teleportationProvider != null)
                teleportationProvider.locomotionEnded -= OnLocomotionEnded;

            if (chainDeploymentController != null)
                chainDeploymentController.ChainDeployed -= OnChainDeployed;

            if (chainOperationController != null)
                chainOperationController.OperationCompleted -= OnChainOperationCompleted;

            if (wedgeDeploymentController != null)
                wedgeDeploymentController.WedgeDeployed -= OnWedgeDeployed;

            if (wedgeOperationController != null)
            {
                wedgeOperationController.LeftWedgeCompleted -= OnLeftWedgeCompleted;
                wedgeOperationController.RightWedgeCompleted -= OnRightWedgeCompleted;
            }
        }

        private void OnNextInstruction()
        {
            if (waitingForChainTeleport || waitingForLeftWedgeTeleport ||
                waitingForRightWedgeTeleport || waitingForRestartTeleport ||
                scenarioCompleted)
                return;

            if (foundationController == null ||
                teleportationProvider == null)
            {
                Debug.LogError(
                    "ScenarioFlowController references are incomplete.", this);
                return;
            }

            // Stage 3: Left wedge placed. Proceed to right wedge position.
            if (leftWedgeCompleted)
            {
                if (rightWedgeTeleportCompleted)
                    return;

                waitingForRightWedgeTeleport = true;

                if (coachingUI != null)
                    coachingUI.SetActive(false);

                bool rightQueued = foundationController.NavigateTo(
                    MRFoundationPlacementController.OperationDestination.RightWedge);

                if (!rightQueued)
                {
                    waitingForRightWedgeTeleport = false;

                    if (coachingUI != null)
                        coachingUI.SetActive(true);

                    foundationController.ShowOperationInstructions(
                        "Unable to navigate to Right Wedge Position. Check the teleport configuration and try again.",
                        true);
                }

                return;
            }

            // Stage 2 (temporary bypass): mark chain complete and proceed to left wedge.
            if (bypassChainOperation && atChainPosition && !chainOperationCompleted)
            {
                chainOperationCompleted = true;
                Debug.Log("ScenarioFlowController: Chain operation bypassed for testing.", this);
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
                atChainPosition = true;

                if (bypassChainOperation)
                {
                    SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);
                    foundationController.ShowOperationInstructions(
                        "Bypass Chain Operation enabled. Select Next Instruction to mark the chain operation complete and continue to Left Wedge Position.",
                        true);
                }
                else
                {
                    SetAllowedTool(ToolSpawnerDropdown.AllowedTool.Chain);
                    foundationController.ShowOperationInstructions(
                        "You have reached Chain Position. Select Chain from the Tool Spawner to deploy the chain.",
                        false);
                }

                return;
            }

            if (waitingForLeftWedgeTeleport)
            {
                waitingForLeftWedgeTeleport = false;
                leftWedgeTeleportCompleted = true;

                SetAllowedTool(ToolSpawnerDropdown.AllowedTool.Wedge);
                foundationController.ShowOperationInstructions(
                    "You have reached Left Wedge Position. Select Wedge from the Tool Spawner to begin wedge placement.",
                    false);

                return;
            }

            if (waitingForRightWedgeTeleport)
            {
                waitingForRightWedgeTeleport = false;
                rightWedgeTeleportCompleted = true;

                SetAllowedTool(ToolSpawnerDropdown.AllowedTool.Wedge);
                foundationController.ShowOperationInstructions(
                    "You have reached Right Wedge Position. Select Wedge from the Tool Spawner to place the second wedge.",
                    false);

                return;
            }

            if (waitingForRestartTeleport)
            {
                waitingForRestartTeleport = false;
                foundationController.ResetToScenarioReady();
            }
        }

        private void OnChainDeployed()
        {
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);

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
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);

            Debug.Log("ScenarioFlowController: Chain operation completed.", this);

            if (foundationController == null)
                return;

            foundationController.ShowOperationInstructions(
                "Chain locking completed successfully. Select Next Instruction to proceed to wedge placement.",
                true);
        }

        private void OnWedgeDeployed(bool isLeftWedge)
        {
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);

            if (foundationController == null)
                return;

            string message = isLeftWedge
                ? "Left wedge deployed. Grab the wedge and place it into the highlighted left wedge zone."
                : "Right wedge deployed. Grab the wedge and place it into the highlighted right wedge zone.";

            foundationController.ShowOperationInstructions(message, false);
        }

        private void OnLeftWedgeCompleted()
        {
            if (leftWedgeCompleted)
                return;

            leftWedgeCompleted = true;
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);

            Debug.Log("ScenarioFlowController: Left wedge placed.", this);

            if (foundationController == null)
                return;

            foundationController.ShowOperationInstructions(
                "Left wedge placed successfully. Select Next Instruction to proceed to the right wedge position.",
                true);
        }

        private void OnRightWedgeCompleted()
        {
            if (scenarioCompleted)
                return;

            scenarioCompleted = true;
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);

            Debug.Log("ScenarioFlowController: Right wedge placed. Scenario completed.", this);

            if (foundationController == null)
                return;

            foundationController.ShowScenarioCompleted();
        }

        private void OnRestartScenarioRequested()
        {
            SetAllowedTool(ToolSpawnerDropdown.AllowedTool.None);
            waitingForChainTeleport = false;
            waitingForLeftWedgeTeleport = false;
            waitingForRightWedgeTeleport = false;
            waitingForRestartTeleport = false;

            atChainPosition = false;
            chainOperationCompleted = false;
            leftWedgeTeleportCompleted = false;
            leftWedgeCompleted = false;
            rightWedgeTeleportCompleted = false;
            scenarioCompleted = false;

            if (handwheelController != null)
                handwheelController.ResetOperation();

            if (chainOperationController != null)
                chainOperationController.ResetOperation();

            if (chainDeploymentController != null)
                chainDeploymentController.ResetDeployment();

            if (wedgeOperationController != null)
                wedgeOperationController.ResetOperation();

            if (wedgeDeploymentController != null)
                wedgeDeploymentController.ResetDeployment();

            if (foundationController == null)
                return;

            waitingForRestartTeleport = true;
            if (coachingUI != null)
                coachingUI.SetActive(false);

            bool queued = foundationController.NavigateTo(
                MRFoundationPlacementController.OperationDestination.Handwheel);

            if (!queued)
            {
                waitingForRestartTeleport = false;
                foundationController.ShowOperationInstructions(
                    "Scenario reset. Move to Handwheel Position to begin.",
                    false);
            }
        }
    }
}
