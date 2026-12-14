using System.Collections;
using UnityEngine;

// A newly made cloud drifts up a little and then floats.
public class LunaFloatUp : MonoBehaviour
{
    public float rise = 0.35f;
    public float riseTime = 1.2f;

    void OnEnable() { StartCoroutine(Rise()); }

    IEnumerator Rise()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;
        Vector3 a = transform.position, b = a + Vector3.up * rise;
        for (float t = 0; t < 1f; t += Time.deltaTime / riseTime)
        {
            if (GrabbableWord.CurrentlyHeld && GrabbableWord.CurrentlyHeld.gameObject == gameObject) yield break;
            transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.position = b;
        if (rb) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; }
    }
}
