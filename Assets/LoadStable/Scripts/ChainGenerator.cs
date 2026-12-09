
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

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

#if UNITY_EDITOR

    /// <summary>
    /// Generates the complete chain in Edit Mode.
    /// Never called automatically during Play Mode.
    /// </summary>

    public void GenerateChainInEditor()
    {
        if (Application.isPlaying)
        {
            Debug.LogError(
                "ChainGenerator: Generate the chain in Edit Mode.",
                this);
            return;
        }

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

        int interactionLayer =
            LayerMask.NameToLayer("InteractionOnly");

        if (interactionLayer == -1)
        {
            Debug.LogError(
                "ChainGenerator: Create the InteractionOnly layer before generating the chain.",
                this);
            return;
        }

        RemoveGeneratedLinks();

        string meshFolder = GetMeshFolderPath();
        EnsureAssetFolder(meshFolder);

        // One shared mesh asset for the entire chain.
        string sharedMeshPath =
            $"{meshFolder}/ChainLink_Mesh.asset";

        if (AssetDatabase.LoadAssetAtPath<Mesh>(sharedMeshPath) != null)
        {
            AssetDatabase.DeleteAsset(sharedMeshPath);
        }

        Mesh sharedMesh = null;

        for (int i = 0; i < linkCount; i++)
        {
            Vector3 localOffset =
                secondLinkLocalOffset * i;

            Vector3 position =
                spawnOrigin.TransformPoint(localOffset);

            float angle =
                alternateLinkPlanes && i % 2 == 1
                    ? alternateRotationDegrees
                    : 0f;

            Quaternion rotation =
                spawnOrigin.rotation *
                Quaternion.AngleAxis(angle, Vector3.up);

            GameObject link = CreateLinkInstance();

            if (link == null)
            {
                Debug.LogError(
                    $"ChainGenerator: Failed to instantiate link {i}.",
                    this);
                continue;
            }

            Undo.RegisterCreatedObjectUndo(
                link,
                "Generate Chain Link");

            link.name = $"{GeneratedLinkPrefix}{i:00}";

            link.transform.SetPositionAndRotation(
                position,
                rotation);

            // Remove joints from the source prefab.
            Joint[] joints =
                link.GetComponentsInChildren<Joint>(true);

            foreach (Joint joint in joints)
            {
                Undo.DestroyObjectImmediate(joint);
            }

            // Configure Rigidbody.
            Rigidbody rb =
                link.GetComponent<Rigidbody>();

            if (rb == null)
                rb = Undo.AddComponent<Rigidbody>(link);

            ConfigureRigidbody(rb);

            // Locate mesh generator.
            ChainLinkMeshGenerator meshGenerator =
                link.GetComponent<ChainLinkMeshGenerator>();

            if (meshGenerator == null)
            {
                meshGenerator =
                    link.GetComponentInChildren<ChainLinkMeshGenerator>(true);
            }

            if (meshGenerator == null)
            {
                Debug.LogError(
                    $"{link.name}: ChainLinkMeshGenerator not found.",
                    link);
                continue;
            }

            MeshFilter meshFilter =
                meshGenerator.GetComponent<MeshFilter>();

            if (meshFilter == null)
            {
                Debug.LogError(
                    $"{link.name}: MeshFilter missing.",
                    link);
                continue;
            }

            // Generate mesh only for the first link.
            if (sharedMesh == null)
            {
                Mesh generatedMesh =
                    meshGenerator.GenerateMesh();

                if (generatedMesh == null)
                {
                    Debug.LogError(
                        "ChainGenerator: Shared mesh generation failed.",
                        this);
                    break;
                }

                AssetDatabase.CreateAsset(
                    generatedMesh,
                    sharedMeshPath);

                sharedMesh =
                    AssetDatabase.LoadAssetAtPath<Mesh>(
                        sharedMeshPath);

                if (sharedMesh == null)
                {
                    Debug.LogError(
                        "ChainGenerator: Failed to save shared mesh asset.",
                        this);
                    break;
                }
            }
            else
            {
                // Reuse the same mesh asset for every subsequent link.
                meshFilter.sharedMesh = sharedMesh;
            }

            EditorUtility.SetDirty(meshFilter);

            // Generate independent colliders for this link.
            ConfigureColliders(
                link,
                meshGenerator,
                interactionLayer);

            EditorUtility.SetDirty(link);
        }

        Physics.SyncTransforms();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorSceneManager.MarkSceneDirty(gameObject.scene);

        Debug.Log(
            $"Complete chain generated: {linkCount} links, 1 shared mesh asset.",
            this);
    }


    private GameObject CreateLinkInstance()
    {
        GameObject link;

        if (PrefabUtility.IsPartOfPrefabAsset(linkPrefab))
        {
            link = PrefabUtility.InstantiatePrefab(
                linkPrefab,
                transform) as GameObject;
        }
        else
        {
            link = Instantiate(linkPrefab, transform);
        }

        return link;
    }

    private void ConfigureColliders(
        GameObject link,
        ChainLinkMeshGenerator meshGenerator,
        int interactionLayer)
    {
        Transform interactionRoot =
            link.transform.Find("InteractionCollider");

        SphereCollider interactionCollider = null;

        if (interactionRoot != null)
        {
            interactionCollider =
                interactionRoot.GetComponent<SphereCollider>();

            if (interactionCollider != null)
            {
                interactionCollider.enabled = true;

                SetLayerRecursively(
                    interactionRoot.gameObject,
                    interactionLayer);
            }
        }

        // Disable existing colliders except the interaction collider.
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

        if (generateCompoundColliders)
        {
            meshGenerator.CreateCompoundColliders(
                colliderArcSegments);

            Transform colliderGroup =
                meshGenerator.transform.Find(
                    "GeneratedCompoundColliders");

            if (colliderGroup == null)
            {
                Debug.LogError(
                    $"{link.name}: Failed to generate compound colliders.",
                    link);
                return;
            }

            SetLayerRecursively(
                colliderGroup.gameObject,
                link.layer);

            Collider[] generatedColliders =
                colliderGroup.GetComponentsInChildren<Collider>(true);

            foreach (Collider collider in generatedColliders)
            {
                collider.enabled = true;
            }
        }
        else
        {
            meshGenerator.RemoveCompoundColliders();
        }

        // Configure XR grabbing using ONLY the interaction collider.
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
            grabInteractable.colliders.Add(
                interactionCollider);
        }
        else
        {
            Debug.LogError(
                $"{link.name}: InteractionCollider SphereCollider missing.",
                link);
        }

        EditorUtility.SetDirty(grabInteractable);
    }

    private void ConfigureRigidbody(Rigidbody rb)
    {
        rb.mass = linkMass;
        rb.useGravity = true;
        rb.isKinematic = false;

        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.solverIterations = solverIterations;
        rb.solverVelocityIterations = solverVelocityIterations;

        EditorUtility.SetDirty(rb);
    }

    private void SetLayerRecursively(
        GameObject target,
        int layer)
    {
        target.layer = layer;

        foreach (Transform child in target.transform)
        {
            SetLayerRecursively(
                child.gameObject,
                layer);
        }
    }

    private void RemoveGeneratedLinks()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (!child.name.StartsWith(GeneratedLinkPrefix))
                continue;

            Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private string GetMeshFolderPath()
    {
        string safeName =
            gameObject.name.Replace("/", "_").Replace("\\", "_");

        return $"Assets/GeneratedChainAssets/{safeName}_Meshes";
    }

    private void EnsureAssetFolder(string folderPath)
    {
        string[] folders = folderPath.Split('/');
        string currentPath = folders[0];

        for (int i = 1; i < folders.Length; i++)
        {
            string nextPath =
                $"{currentPath}/{folders[i]}";

            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(
                    currentPath,
                    folders[i]);
            }

            currentPath = nextPath;
        }
    }

    public void DeleteGeneratedChain()
    {
        if (Application.isPlaying)
            return;

        // Delete generated chain links.
        RemoveGeneratedLinks();

        // Delete this generator's dedicated mesh folder and all its contents.
        string meshFolderPath = GetMeshFolderPath();

        if (AssetDatabase.IsValidFolder(meshFolderPath))
        {
            AssetDatabase.DeleteAsset(meshFolderPath);
            AssetDatabase.Refresh();
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(gameObject.scene);

        Debug.Log(
            $"ChainGenerator: Generated links and mesh folder deleted: {meshFolderPath}",
            this);
    }

#endif
}
