
using UnityEngine;
using UnityEngine.InputSystem;

public class ChainPhysicsTest : MonoBehaviour
{
    [Header("Physics Test")]
    [SerializeField] private float impulseForce = 0.15f;

    [SerializeField] private int targetLinkIndex = 1;

    private Rigidbody targetBody;

    private void Start()
    {
        Invoke(nameof(FindTargetLink), 0.5f);
    }

    private void FindTargetLink()
    {
        string linkName =
            $"Chain_Link_{targetLinkIndex:00}";

        Transform target = transform.Find(linkName);

        if (target == null)
        {
            Debug.LogError(
                $"ChainPhysicsTest: Could not find {linkName}.",
                this);
            return;
        }

        targetBody = target.GetComponent<Rigidbody>();

        if (targetBody == null)
        {
            Debug.LogError(
                $"ChainPhysicsTest: Rigidbody missing on {linkName}.",
                target);
        }
    }

    private void Update()
    {
        if (targetBody == null || Keyboard.current == null)
            return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            targetBody.AddForce(
                Vector3.right * impulseForce,
                ForceMode.Impulse);

            Debug.Log("Collision-only link impulse applied.");
        }
    }
}
