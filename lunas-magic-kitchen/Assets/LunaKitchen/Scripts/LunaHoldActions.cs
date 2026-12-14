using System.Collections;
using UnityEngine;

// What the button does while you hold something:
//   looking at a recipe partner (e.g. the fire) -> the item flies over, snaps above it and mixes (from any distance)
//   looking at the floor                       -> teleport there, keep holding
//   anything else                              -> drop it where it is
public class LunaHoldActions : MonoBehaviour
{
    public static GrabbableWord SnapTarget { get; private set; }

    public float snapHeight = 0.12f;
    public float snapTime = 0.35f;
    public float maxDistance = 15f;

    Transform cam;
    bool snapping;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void OnEnable() { GrabbableWord.DropOverride = HandleDrop; }
    void OnDisable() { GrabbableWord.DropOverride = null; SnapTarget = null; }

    void Update()
    {
        if (!cam && Camera.main) cam = Camera.main.transform;
        SnapTarget = null;
        GrabbableWord held = GrabbableWord.CurrentlyHeld;
        if (!held || !cam || snapping) return;
        GrabbableWord w = PartnerUnderGaze(held);
        if (w) SnapTarget = w;
    }

    bool HandleDrop(GrabbableWord item)
    {
        if (snapping) return true;
        if (!cam && Camera.main) cam = Camera.main.transform;
        if (!cam) return false;

        GrabbableWord partner = PartnerUnderGaze(item);
        if (partner) { StartCoroutine(SnapAndMix(item, partner)); return true; }

        Collider c = GazeHit(item);
        if (c && LunaTeleportFloor.Instance && c.gameObject == LunaTeleportFloor.Instance.gameObject)
        {
            LunaTeleportFloor.Instance.TryTeleport();
            return true;
        }
        return false; // normal drop
    }

    GrabbableWord PartnerUnderGaze(GrabbableWord held)
    {
        Collider c = GazeHit(held);
        if (!c) return null;
        GrabbableWord w = c.GetComponentInParent<GrabbableWord>();
        if (w && w != held && w.gameObject.activeInHierarchy && Combiner.Instance && Combiner.Instance.HasRecipe(held.wordId, w.wordId))
            return w;
        return null;
    }

    Collider GazeHit(GrabbableWord held)
    {
        int n = Physics.RaycastNonAlloc(cam.position, cam.forward, hits, maxDistance, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Collider result = null;
        for (int i = 0; i < n; i++)
        {
            if (held && hits[i].collider.GetComponentInParent<GrabbableWord>() == held) continue;
            if (hits[i].distance < best) { best = hits[i].distance; result = hits[i].collider; }
        }
        return result;
    }

    IEnumerator SnapAndMix(GrabbableWord item, GrabbableWord target)
    {
        snapping = true;
        item.Drop();
        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        Vector3 a = item.transform.position;
        Vector3 b = TopOf(target) + Vector3.up * snapHeight;
        Quaternion ra = item.transform.rotation;
        for (float t = 0; t < 1f; t += Time.deltaTime / snapTime)
        {
            if (!item.gameObject.activeInHierarchy || item.IsReturning || item.IsGrabbed) { snapping = false; yield break; }
            item.transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
            item.transform.rotation = Quaternion.Slerp(ra, Quaternion.identity, t);
            yield return null;
        }
        if (!item.gameObject.activeInHierarchy || item.IsReturning) { snapping = false; yield break; }
        item.transform.position = b;
        item.transform.rotation = Quaternion.identity;
        if (rb) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        snapping = false;
        if (Combiner.Instance) Combiner.Instance.TryCombine(item, target);
    }

    static Vector3 TopOf(GrabbableWord g)
    {
        Vector3 p = g.transform.position;
        float y = float.MinValue;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            if (r.enabled) y = Mathf.Max(y, r.bounds.max.y);
        if (y > float.MinValue) p.y = y;
        return p;
    }
}
