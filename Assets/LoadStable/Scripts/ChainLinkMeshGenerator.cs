using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ChainLinkMeshGenerator : MonoBehaviour
{
    [Header("Link Dimensions")]
    [SerializeField] private float outerLength = 0.12f;
    [SerializeField] private float outerWidth = 0.07f;
    [SerializeField] private float wireRadius = 0.006f;

    [Header("Mesh Quality")]
    [SerializeField, Range(8, 32)] private int pathSegments = 20;
    [SerializeField, Range(6, 16)] private int radialSegments = 8;

    private Mesh generatedMesh;

    private void Awake()
    {
        Generate();
    }

    [ContextMenu("Regenerate Mesh")]
    public void Generate()
    {
        float radius = outerWidth * 0.5f - wireRadius;
        float straightHalf = (outerLength - outerWidth) * 0.5f;
        if (radius <= 0f || straightHalf < 0f || wireRadius <= 0f)
        {
            Debug.LogError("ChainLinkMeshGenerator: Invalid link dimensions.", this);
            return;
        }

        Vector3[] path = BuildPath(pathSegments);
        int pathCount = path.Length;
        Mesh mesh = new Mesh { name = "OvalChainLink" };
        if ((long)pathCount * radialSegments > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        Vector3[] vertices = new Vector3[pathCount * radialSegments];
        Vector2[] uvs = new Vector2[pathCount * radialSegments];
        int[] triangles = new int[pathCount * radialSegments * 6];

        for (int i = 0; i < pathCount; i++)
        {
            Vector3 tangent = (
                path[(i + 1) % pathCount] -
                path[(i - 1 + pathCount) % pathCount]).normalized;
            Vector3 side = new Vector3(-tangent.y, tangent.x, 0f).normalized;

            for (int j = 0; j < radialSegments; j++)
            {
                float angle = j * Mathf.PI * 2f / radialSegments;
                Vector3 normal = side * Mathf.Cos(angle) +
                                 Vector3.forward * Mathf.Sin(angle);
                int vertexIndex = i * radialSegments + j;

                vertices[vertexIndex] = path[i] + normal * wireRadius;

                // U: around the circumference of the steel wire.
                // V: along the oval chain-link path.
                uvs[vertexIndex] = new Vector2(
                    j / (float)radialSegments,
                    i / (float)pathCount
                );
            }
        }


        int triangleIndex = 0;

        for (int i = 0; i < pathCount; i++)
        {
            int nextI = (i + 1) % pathCount;

            for (int j = 0; j < radialSegments; j++)
            {
                int nextJ = (j + 1) % radialSegments;

                int a = i * radialSegments + j;
                int b = nextI * radialSegments + j;
                int c = nextI * radialSegments + nextJ;
                int d = i * radialSegments + nextJ;

                // Reverse winding to face the tube surface outward.
                triangles[triangleIndex++] = a;
                triangles[triangleIndex++] = c;
                triangles[triangleIndex++] = b;

                triangles[triangleIndex++] = a;
                triangles[triangleIndex++] = d;
                triangles[triangleIndex++] = c;
            }
        }


        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
        if (generatedMesh != null)
            DestroyGeneratedMesh(generatedMesh);
        generatedMesh = mesh;
    }

    public void CreateCompoundColliders(int segmentsPerSection)
    {
        float radius = outerWidth * 0.5f - wireRadius;
        float straightHalf = (outerLength - outerWidth) * 0.5f;
        if (radius <= 0f || straightHalf < 0f || wireRadius <= 0f)
        {
            Debug.LogError("Cannot create compound colliders: invalid dimensions.", this);
            return;
        }

        Transform oldGroup = transform.Find("GeneratedCompoundColliders");
        if (oldGroup != null)
        {
            if (Application.isPlaying)
                Destroy(oldGroup.gameObject);
            else
                DestroyImmediate(oldGroup.gameObject);
        }

        GameObject groupObject = new GameObject("GeneratedCompoundColliders");
        groupObject.transform.SetParent(transform, false);
        Transform group = groupObject.transform;
        Vector3[] path = BuildPath(Mathf.Clamp(segmentsPerSection, 1, 12));

        for (int i = 0; i < path.Length; i++)
        {
            Vector3 p0 = path[i];
            Vector3 p1 = path[(i + 1) % path.Length];
            Vector3 chord = p1 - p0;
            if (chord.sqrMagnitude < 0.000001f)
                continue;

            GameObject part = new GameObject($"Capsule_{i:00}");
            part.transform.SetParent(group, false);
            part.transform.localPosition = (p0 + p1) * 0.5f;
            part.transform.localRotation =
                Quaternion.FromToRotation(Vector3.up, chord.normalized);

            CapsuleCollider capsule = part.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = wireRadius;
            capsule.height = chord.magnitude + 2f * wireRadius;
        }
    }

    private Vector3[] BuildPath(int segmentsPerSection)
    {
        float radius = outerWidth * 0.5f - wireRadius;
        float straightHalf = (outerLength - outerWidth) * 0.5f;
        int count = segmentsPerSection * 4;
        Vector3[] path = new Vector3[count];
        int index = 0;

        for (int i = 0; i < segmentsPerSection; i++)
        {
            float angle = Mathf.PI * i / segmentsPerSection;
            path[index++] = new Vector3(
                radius * Mathf.Cos(angle),
                straightHalf + radius * Mathf.Sin(angle), 0f);
        }

        for (int i = 0; i < segmentsPerSection; i++)
        {
            float t = i / (float)segmentsPerSection;
            path[index++] = new Vector3(
                -radius, Mathf.Lerp(straightHalf, -straightHalf, t), 0f);
        }

        for (int i = 0; i < segmentsPerSection; i++)
        {
            float angle = Mathf.PI + Mathf.PI * i / segmentsPerSection;
            path[index++] = new Vector3(
                radius * Mathf.Cos(angle),
                -straightHalf + radius * Mathf.Sin(angle), 0f);
        }

        for (int i = 0; i < segmentsPerSection; i++)
        {
            float t = i / (float)segmentsPerSection;
            path[index++] = new Vector3(
                radius, Mathf.Lerp(-straightHalf, straightHalf, t), 0f);
        }

        return path;
    }

    private void OnDestroy()
    {
        if (generatedMesh != null)
            DestroyGeneratedMesh(generatedMesh);
    }

    private static void DestroyGeneratedMesh(Mesh mesh)
    {
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
    }
}
