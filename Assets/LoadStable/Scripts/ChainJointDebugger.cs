using UnityEngine;

[RequireComponent(typeof(ConfigurableJoint))]
public class ChainJointDebugger : MonoBehaviour
{
    [SerializeField, Min(0.001f)] private float gizmoRadius = 0.012f;

    private ConfigurableJoint joint;

    private void Awake()
    {
        joint = GetComponent<ConfigurableJoint>();
    }

    private void OnDrawGizmos()
    {
        if (joint == null)
            joint = GetComponent<ConfigurableJoint>();
        if (joint == null)
            return;

        Vector3 currentAnchor = transform.TransformPoint(joint.anchor);
        Vector3 connectedAnchor = joint.connectedBody != null
            ? joint.connectedBody.transform.TransformPoint(joint.connectedAnchor)
            : joint.connectedAnchor;

        float error = Vector3.Distance(currentAnchor, connectedAnchor);
        bool aligned = error < 0.001f;

        Gizmos.color = aligned ? Color.green : Color.red;
        Gizmos.DrawSphere(currentAnchor, gizmoRadius);

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(connectedAnchor, gizmoRadius);

        Gizmos.color = aligned ? Color.green : Color.red;
        Gizmos.DrawLine(currentAnchor, connectedAnchor);
    }
}
