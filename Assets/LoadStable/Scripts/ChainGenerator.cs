
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ChainGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform spawnOrigin;
    [SerializeField] private GameObject linkPrefab;

    [Header("Chain Settings")]
    [SerializeField, Min(2)] private int linkCount = 2;
    [SerializeField, Min(0.001f)] private float linkMass = 0.15f;

    [Header("Initial Link Placement")]
    [Tooltip("Local offset of each successive link relative to Spawn Origin.")]
    [SerializeField]
    private Vector3 secondLinkLocalOffset =
        new Vector3(0f, 0.06f, 0f);

    [Header("Link Orientation")]
    [SerializeField] private bool alternateLinkPlanes = true;
    [SerializeField] private float alternateRotationDegrees = 90f;

    [Header("Link Collisions")]
    [SerializeField] private bool generateCompoundColliders = true;
    [SerializeField, Range(2, 12)] private int colliderArcSegments = 8;

    [Header("Physics")]
    [SerializeField, Min(1)] private int solverIterations = 20;
    [SerializeField, Min(1)] private int solverVelocityIterations = 12;

    private const string GeneratedLinkPrefix = "Chain_Link_";

    private void Start()
    {
        GenerateChain();
    }

    [ContextMenu("Generate Chain")]
    public void GenerateChain()
    {
        if (spawnOrigin == null || linkPrefab == null)
        {
            Debug.LogError(
                "ChainGenerator: Assign Spawn Origin and Link Prefab.",
                this);
            return;
        }

        if (linkCount < 2 || linkMass <= 0f)
        {
            Debug.LogError(
                "ChainGenerator: Link Count must be at least 2 and mass must be positive.",
                this);
            return;
        }

        RemoveGeneratedLinks();

        for (int i = 0; i < linkCount; i++)
        {
            Vector3 localOffset = secondLinkLocalOffset * i;
            Vector3 position = spawnOrigin.TransformPoint(localOffset);

            float angle = alternateLinkPlanes && i % 2 == 1
                ? alternateRotationDegrees
                : 0f;

            Quaternion rotation =
                spawnOrigin.rotation *
                Quaternion.AngleAxis(angle, Vector3.up);

            GameObject link = Instantiate(
                linkPrefab,
                position,
                rotation,
                transform);

            link.name = $"{GeneratedLinkPrefix}{i:00}";

            // The final collision-only system must not contain joints.
            Joint[] joints =
                link.GetComponentsInChildren<Joint>(true);

            foreach (Joint joint in joints)
            {
                Debug.LogWarning(
                    $"{link.name}: Removing joint component {joint.GetType().Name}.",
                    link);

                Destroy(joint);
            }

            Rigidbody rb = link.GetComponent<Rigidbody>();

            if (rb == null)
                rb = link.AddComponent<Rigidbody>();

            ConfigureRigidbody(rb);
            ConfigureColliders(link);
        }

        Physics.SyncTransforms();

        Debug.Log(
            $"Collision-only chain generated: {linkCount} links.",
            this);
    }

    private void ConfigureRigidbody(Rigidbody rb)
    {
        rb.mass = linkMass;
        rb.useGravity = true;
        rb.isKinematic = false;

        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;

        rb.interpolation = RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.solverIterations = solverIterations;
        rb.solverVelocityIterations = solverVelocityIterations;
    }

    private void ConfigureColliders(GameObject link)
    {
        // Find the dedicated interaction collider.
        Transform interactionRoot =
            link.transform.Find("InteractionCollider");

        SphereCollider interactionCollider = null;

        if (interactionRoot != null)
        {
            interactionCollider =
                interactionRoot.GetComponent<SphereCollider>();

            if (interactionCollider != null)
            {
                // Preserve the dedicated interaction collider.
                interactionCollider.enabled = true;
                interactionRoot.gameObject.layer =
                    LayerMask.NameToLayer("InteractionOnly");
            }
        }

        // Disable all existing colliders first, except the interaction collider.
        foreach (Collider collider in
                 link.GetComponentsInChildren<Collider>(true))
        {
            if (interactionRoot != null &&
                collider.transform.IsChildOf(interactionRoot))
            {
                continue;
            }

            collider.enabled = false;
        }

        // Find any previously generated physical collider group.
        Transform existingGroup =
            link.transform.Find("GeneratedCompoundColliders");

        // Generate physical colliders only when explicitly enabled.
        if (generateCompoundColliders)
        {
            ChainLinkMeshGenerator meshGenerator =
                link.GetComponent<ChainLinkMeshGenerator>();

            if (meshGenerator == null)
            {
                meshGenerator =
                    link.GetComponentInChildren<ChainLinkMeshGenerator>();
            }

            if (meshGenerator == null)
            {
                Debug.LogError(
                    $"{link.name}: ChainLinkMeshGenerator not found.",
                    link);
                return;
            }

            // CreateCompoundColliders removes the previous generated group.
            meshGenerator.CreateCompoundColliders(colliderArcSegments);

            // Find the generated collider group.
            Transform colliderGroup =
                link.transform.Find("GeneratedCompoundColliders");

            if (colliderGroup == null)
            {
                Debug.LogError(
                    $"{link.name}: Failed to create compound colliders.",
                    link);
                return;
            }

            Collider[] generatedColliders =
                colliderGroup.GetComponentsInChildren<Collider>(true);

            foreach (Collider collider in generatedColliders)
            {
                collider.enabled = true;
            }

            Debug.Log(
                $"{link.name}: Compound colliders generated and enabled.",
                link);
        }
        else
        {
            // Remove previously generated physical colliders.
            if (existingGroup != null)
            {
                if (Application.isPlaying)
                    Destroy(existingGroup.gameObject);
                else
                    DestroyImmediate(existingGroup.gameObject);
            }

            Debug.Log(
                $"{link.name}: Compound collider generation disabled.",
                link);
        }

        // Register ONLY the dedicated interaction collider.
        XRGrabInteractable grabInteractable =
            link.GetComponent<XRGrabInteractable>();

        if (grabInteractable == null)
        {
            Debug.LogError(
                $"{link.name}: XRGrabInteractable missing from root.",
                link);
            return;
        }

        grabInteractable.colliders.Clear();

        if (interactionCollider != null)
        {
            grabInteractable.colliders.Add(interactionCollider);
        }
        else
        {
            Debug.LogError(
                $"{link.name}: InteractionCollider SphereCollider missing.",
                link);
        }

        Debug.Log(
            $"{link.name}: Registered interaction collider with XRGrabInteractable.",
            link);
    }

    private void RemoveGeneratedLinks()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (!child.name.StartsWith(GeneratedLinkPrefix))
                continue;

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}
