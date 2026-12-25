
using TMPro;
using UnityEngine;

namespace LoadStable.Tools
{
    public sealed class ToolSpawnerDropdown : MonoBehaviour
    {
        [Header("Existing Hand Menu Dropdown")]
        [SerializeField] private TMP_Dropdown toolDropdown;

        [Header("Tool Controllers")]
        [SerializeField] private ChainDeploymentController chainController;
        [SerializeField] private WedgeDeploymentController wedgeController;

        private bool isHandlingSelection;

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

        private void ConfigureDropdown()
        {
            toolDropdown.ClearOptions();

            toolDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "Select Tool",
                "Chain",
                "Wedge"
            });

            toolDropdown.SetValueWithoutNotify(0);
            toolDropdown.RefreshShownValue();
        }

        private void OnToolSelected(int index)
        {
            if (isHandlingSelection)
                return;

            isHandlingSelection = true;

            switch (index)
            {
                case 1:
                    if (chainController != null)
                        chainController.DeployChain();
                    break;

                case 2:
                    if (wedgeController != null)
                        wedgeController.SpawnNextWedge();
                    break;
            }

            // Reset to placeholder so the same tool can be selected again.
            toolDropdown.SetValueWithoutNotify(0);
            toolDropdown.RefreshShownValue();

            isHandlingSelection = false;
        }
    }
}
