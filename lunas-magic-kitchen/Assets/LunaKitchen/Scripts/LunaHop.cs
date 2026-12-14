using UnityEngine;

// The little chick hops around now and then.
public class LunaHop : MonoBehaviour
{
    public float interval = 1.8f;
    public float hopSpeed = 1.1f;
    Rigidbody rb;
    GrabbableWord gw;
    float next;

    void OnEnable()
    {
        rb = GetComponent<Rigidbody>();
        gw = GetComponent<GrabbableWord>();
        next = Time.time + 1.2f;
    }

    void FixedUpdate()
    {
        if (!rb || rb.isKinematic) return;
        if (gw && (gw.IsGrabbed || gw.IsReturning)) return;
        if (Time.time < next || rb.linearVelocity.sqrMagnitude > 0.01f) return;
        next = Time.time + interval * Random.Range(0.7f, 1.4f);
        transform.Rotate(0f, Random.Range(-70f, 70f), 0f);
        rb.linearVelocity = Vector3.up * hopSpeed + transform.forward * 0.2f;
    }
}
