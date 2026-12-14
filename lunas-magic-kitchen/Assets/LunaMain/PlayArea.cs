using UnityEngine;

public class PlayArea : MonoBehaviour
{
    public static PlayArea Instance { get; private set; }

    [Header("Play Area Bounds (meters)")]
    [SerializeField] private Vector3 center = new Vector3(0, 1f, 1.5f);
    [SerializeField] private Vector3 size = new Vector3(3.5f, 3f, 3.5f);
    [SerializeField] private float fallThresholdY = -1.5f;

    private Bounds bounds;

    private void Awake()
    {
        Instance = this;
        bounds = new Bounds(center, size);
    }

    public bool IsInside(Vector3 position)
    {
        return bounds.Contains(position);
    }

    public Vector3 ClampPosition(Vector3 position)
    {
        return bounds.ClosestPoint(position);
    }

    public bool HasFallen(Vector3 position)
    {
        return position.y < fallThresholdY;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.35f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(center, size);
    }
}
