
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class ChainGenerator : MonoBehaviour
{
    public enum JointType
    {
        Configurable,
        Fixed
    }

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

    [Header("Joint Settings")]
    [Tooltip("When disabled, generated links have no joints.")]
    [SerializeField] private bool enableJointRetention = false;

    [SerializeField] private JointType jointType = JointType.Configurable;

    [Tooltip("Allow connected links to collide with each other.")]
    [SerializeField] private bool jointEnableCollision = false;

    [Tooltip("Force required to break a joint. Infinity prevents force-based breaking.")]
    [SerializeField, Min(0f)] private float jointBreakForce = Mathf.Infinity;

    [Tooltip("Torque required to break a joint. Infinity prevents torque-based breaking.")]
    [SerializeField, Min(0f)] private float jointBreakTorque = Mathf.Infinity;

    [Header("Configurable Joint - Linear Motion")]
    [SerializeField] private ConfigurableJointMotion linearXMotion = ConfigurableJointMotion.Locked;
    [SerializeField] private ConfigurableJointMotion linearYMotion = ConfigurableJointMotion.Locked;
    [SerializeField] private ConfigurableJointMotion linearZMotion = ConfigurableJointMotion.Locked;

    [Header("Configurable Joint - Angular Motion")]
    [SerializeField] private ConfigurableJointMotion angularXMotion = ConfigurableJointMotion.Limited;
    [SerializeField] private ConfigurableJointMotion angularYMotion = ConfigurableJointMotion.Limited;
    [SerializeField] private ConfigurableJointMotion angularZMotion = ConfigurableJointMotion.Limited;

    [SerializeField, Range(-180f, 0f)] private float angularXLowLimit = -25f;
    [SerializeField, Range(0f, 180f)] private float angularXHighLimit = 25f;
    [SerializeField, Range(0f, 180f)] private float angularYLimit = 25f;
    [SerializeField, Range(0f, 180f)] private float angularZLimit = 25f;

    [Header("Configurable Joint - Angular Limit Spring")]
    [SerializeField, Min(0f)] private float angularLimitSpring = 0f;
    [SerializeField, Min(0f)] private float angularLimitDamper = 0f;

    [Header("Configurable Joint - Axes")]
    [SerializeField] private Vector3 jointAxis = Vector3.right;
    [SerializeField] private Vector3 jointSecondaryAxis = Vector3.up;

    [Header("Configurable Joint - Solver")]
    [SerializeField] private JointProjectionMode projectionMode = JointProjectionMode.None;
    [SerializeField, Min(0f)] private float projectionDistance = 0.01f;
    [SerializeField, Range(0f, 180f)] private float projectionAngle = 5f;
    [SerializeField] private bool enablePreprocessing = true;

    [Header("Diagnostics")]
    [SerializeField] private bool logJointAnchors = false;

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

        // Store successfully configured rigidbodies.
        List<Rigidbody> generatedBodies =
            new List<Rigidbody>(linkCount);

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

            generatedBodies.Add(rb);

            EditorUtility.SetDirty(link);
        }

        // Synchronize all generated Rigidbody transforms before
        // calculating world-space centres of mass and joint anchors.
        Physics.SyncTransforms();

        // Connect links only after all links have been generated.
        if (enableJointRetention)
        {
            GenerateLinkJoints(generatedBodies);
        }


        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorSceneManager.MarkSceneDirty(gameObject.scene);

        Physics.SyncTransforms();

        Debug.Log(
            $"Complete chain generated: {generatedBodies.Count} links, " +
            $"1 shared mesh asset, " +
            $"{(enableJointRetention ? Mathf.Max(0, generatedBodies.Count - 1) : 0)} joints.",
            this);

    }


    private void GenerateLinkJoints(List<Rigidbody> bodies)
    {
        if (bodies == null || bodies.Count < 2)
            return;

        for (int i = 0; i < bodies.Count - 1; i++)
        {
            Rigidbody bodyA = bodies[i];
            Rigidbody bodyB = bodies[i + 1];

            if (bodyA == null || bodyB == null)
                continue;

            Vector3 worldAnchor =
                (bodyA.worldCenterOfMass + bodyB.worldCenterOfMass) * 0.5f;

            if (jointType == JointType.Fixed)
            {
                FixedJoint joint = Undo.AddComponent<FixedJoint>(bodyA.gameObject);
                joint.connectedBody = bodyB;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = bodyA.transform.InverseTransformPoint(worldAnchor);
                joint.connectedAnchor = bodyB.transform.InverseTransformPoint(worldAnchor);
                joint.enableCollision = jointEnableCollision;
                joint.breakForce = jointBreakForce;
                joint.breakTorque = jointBreakTorque;
                EditorUtility.SetDirty(joint);
                EditorUtility.SetDirty(bodyA);

                if (logJointAnchors)
                    LogJointAnchors(joint);
            }
            else
            {
                ConfigurableJoint joint = Undo.AddComponent<ConfigurableJoint>(bodyA.gameObject);
                joint.connectedBody = bodyB;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = bodyA.transform.InverseTransformPoint(worldAnchor);
                joint.connectedAnchor = bodyB.transform.InverseTransformPoint(worldAnchor);

                joint.xMotion = linearXMotion;
                joint.yMotion = linearYMotion;
                joint.zMotion = linearZMotion;
                joint.angularXMotion = angularXMotion;
                joint.angularYMotion = angularYMotion;
                joint.angularZMotion = angularZMotion;

                SoftJointLimit lowX = joint.lowAngularXLimit;
                lowX.limit = angularXLowLimit;
                joint.lowAngularXLimit = lowX;

                SoftJointLimit highX = joint.highAngularXLimit;
                highX.limit = angularXHighLimit;
                joint.highAngularXLimit = highX;

                SoftJointLimit yLimit = joint.angularYLimit;
                yLimit.limit = angularYLimit;
                joint.angularYLimit = yLimit;

                SoftJointLimit zLimit = joint.angularZLimit;
                zLimit.limit = angularZLimit;
                joint.angularZLimit = zLimit;

                SoftJointLimitSpring xSpring = joint.angularXLimitSpring;
                xSpring.spring = angularLimitSpring;
                xSpring.damper = angularLimitDamper;
                joint.angularXLimitSpring = xSpring;

                SoftJointLimitSpring yzSpring = joint.angularYZLimitSpring;
                yzSpring.spring = angularLimitSpring;
                yzSpring.damper = angularLimitDamper;
                joint.angularYZLimitSpring = yzSpring;

                Vector3 axis = jointAxis.sqrMagnitude > 0.0001f ? jointAxis.normalized : Vector3.right;
                Vector3 secondary = jointSecondaryAxis;
                secondary = Vector3.ProjectOnPlane(secondary, axis);
                if (secondary.sqrMagnitude < 0.0001f)
                    secondary = Vector3.ProjectOnPlane(Vector3.up, axis);
                if (secondary.sqrMagnitude < 0.0001f)
                    secondary = Vector3.ProjectOnPlane(Vector3.forward, axis);

                joint.axis = axis;
                joint.secondaryAxis = secondary.normalized;
                joint.projectionMode = projectionMode;
                joint.projectionDistance = projectionDistance;
                joint.projectionAngle = projectionAngle;
                joint.enablePreprocessing = enablePreprocessing;
                joint.enableCollision = jointEnableCollision;
                joint.breakForce = jointBreakForce;
                joint.breakTorque = jointBreakTorque;

                if (logJointAnchors)
                    LogJointAnchors(joint);

                EditorUtility.SetDirty(joint);
                EditorUtility.SetDirty(bodyA);
            }
        }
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

            collider.enabled = true;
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

       //rb.linearDamping = 0f;
        //rb.angularDamping = 0.05f;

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

        // Delete generated chain links and their joints.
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

    private void LogJointAnchors(Joint joint)
    {
        Rigidbody bodyA = joint.GetComponent<Rigidbody>();
        Rigidbody bodyB = joint.connectedBody;

        if (bodyA == null || bodyB == null)
            return;

        Vector3 worldAnchorA =
            bodyA.transform.TransformPoint(joint.anchor);

        Vector3 worldAnchorB =
            bodyB.transform.TransformPoint(joint.connectedAnchor);

        float anchorDistance =
            Vector3.Distance(worldAnchorA, worldAnchorB);

        float distanceFromCenterA =
            Vector3.Distance(worldAnchorA, bodyA.worldCenterOfMass);

        float distanceFromCenterB =
            Vector3.Distance(worldAnchorB, bodyB.worldCenterOfMass);

        Debug.Log(
            $"========== JOINT DIAGNOSTICS ==========\n" +

            $"Joint: {bodyA.name} -> {bodyB.name}\n\n" +

            $"BODY A\n" +
            $"Transform Position: {bodyA.transform.position}\n" +
            $"World COM: {bodyA.worldCenterOfMass}\n" +
            $"Local COM: {bodyA.centerOfMass}\n" +
            $"Local Anchor: {joint.anchor}\n" +
            $"World Anchor: {worldAnchorA}\n" +
            $"Anchor-to-COM Distance: {distanceFromCenterA:F4}\n\n" +

            $"BODY B\n" +
            $"Transform Position: {bodyB.transform.position}\n" +
            $"World COM: {bodyB.worldCenterOfMass}\n" +
            $"Local COM: {bodyB.centerOfMass}\n" +
            $"Local Anchor: {joint.connectedAnchor}\n" +
            $"World Anchor: {worldAnchorB}\n" +
            $"Anchor-to-COM Distance: {distanceFromCenterB:F4}\n\n" +

            $"ANCHOR ALIGNMENT\n" +
            $"Anchor Distance: {anchorDistance:F6}\n" +
            $"=======================================",
            joint);
    }

#endif


}
