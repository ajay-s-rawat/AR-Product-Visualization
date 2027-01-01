using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LoadStable.Tools
{
    public sealed class ToolSpawnerDropdown : MonoBehaviour
    {
        public enum AllowedTool
        {
            None,
            Chain,
            Wedge
        }

        [Header("Existing Hand Menu Dropdown")]
        [SerializeField] private TMP_Dropdown toolDropdown;

        [Header("Tool Controllers")]
        [SerializeField] private ChainDeploymentController chainController;
        [SerializeField] private WedgeDeploymentController wedgeController;

        private AllowedTool allowedTool = AllowedTool.None;
        private bool isHandlingSelection;

        public AllowedTool CurrentAllowedTool => allowedTool;

        private void Awake()
        {
            if (toolDropdown == null)
            {
                Debug.LogError("Tool dropdown is not assigned.", this);
                return;
            }

            ConfigureDropdown();
            toolDropdown.onValueChanged.AddListener(OnToolSelected);
        }

        private void OnDestroy()
        {
            if (toolDropdown != null)
                toolDropdown.onValueChanged.RemoveListener(OnToolSelected);
        }

        public void SetAllowedTool(AllowedTool tool)
        {
            allowedTool = tool;

            if (toolDropdown != null)
                ConfigureDropdown();
        }

        private void ConfigureDropdown()
        {
            toolDropdown.ClearOptions();

            switch (allowedTool)
            {
                case AllowedTool.Chain:
                    toolDropdown.AddOptions(new List<string> { "Select Tool", "Chain" });
                    toolDropdown.interactable = true;
                    break;

                case AllowedTool.Wedge:
                    toolDropdown.AddOptions(new List<string> { "Select Tool", "Wedge" });
                    toolDropdown.interactable = true;
                    break;

                default:
                    toolDropdown.AddOptions(new List<string> { "No Tool Required" });
                    toolDropdown.interactable = false;
                    break;
            }

            toolDropdown.SetValueWithoutNotify(0);
            toolDropdown.RefreshShownValue();
        }

        private void OnToolSelected(int index)
        {
            if (isHandlingSelection || index <= 0)
                return;

            isHandlingSelection = true;

            switch (allowedTool)
            {
                case AllowedTool.Chain:
                    if (chainController != null)
                        chainController.DeployChain();
                    break;

                case AllowedTool.Wedge:
                    if (wedgeController != null)
                        wedgeController.SpawnNextWedge();
                    break;
            }

            // Reset to placeholder so the dropdown stays clean.
            toolDropdown.SetValueWithoutNotify(0);
            toolDropdown.RefreshShownValue();

            isHandlingSelection = false;
        }
    }
}
