using System.Collections;
using UnityEngine;

// TELEPORT: look at the floor (a ring appears) and press the Cardboard button: a short blink and you are there.
// Works while carrying an object too (the button press arrives through GlobalTriggerPress -> TeleportFromGaze).
public class LunaTeleportFloor : Interactive
{
    public static LunaTeleportFloor Instance { get; private set; }

    public Transform playerRig;
    public Transform marker;
    public Renderer fadeQuad;
    public Vector2 minXZ = new Vector2(-2.1f, -1.6f);
    public Vector2 maxXZ = new Vector2(2.1f, 2.0f);
    public float fadeTime = 0.12f;
    public float maxDistance = 12f;

    bool busy;
    bool aiming;
    Vector3 aimPoint;
    Vector3 markerBaseScale;
    Material fadeMat;
    Transform cam;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake() { Instance = this; }

    void Start()
    {
        if (marker) { markerBaseScale = marker.localScale; marker.gameObject.SetActive(false); }
        if (fadeQuad) { fadeMat = fadeQuad.material; SetFade(0f); }
    }

    void Update()
    {
        if (!cam && Camera.main) cam = Camera.main.transform;
        aiming = !busy && cam && GazeFloor(out aimPoint);
        if (!marker) return;
        marker.gameObject.SetActive(aiming);
        if (aiming)
        {
            marker.position = aimPoint + Vector3.up * 0.01f;
            marker.localScale = markerBaseScale * (1f + 0.06f * Mathf.Sin(Time.time * 5f));
        }
    }

    // First thing the gaze ray hits (ignoring the carried object and trigger zones) must be this floor.
    bool GazeFloor(out Vector3 point)
    {
        point = Vector3.zero;
        int n = Physics.RaycastNonAlloc(cam.position, cam.forward, hits, maxDistance, ~(1 << 2), QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Collider bestCol = null;
        for (int i = 0; i < n; i++)
        {
            if (GrabbableWord.CurrentlyHeld && hits[i].collider.GetComponentInParent<GrabbableWord>() == GrabbableWord.CurrentlyHeld) continue;
            if (hits[i].distance < best) { best = hits[i].distance; bestCol = hits[i].collider; point = hits[i].point; }
        }
        if (bestCol == null || bestCol.gameObject != gameObject) return false;
        point = Clamp(point);
        return true;
    }

    // Called by the Cardboard button when you are looking at the floor (Press mode).
    public new void Interact() { TryTeleport(); }

    // Called by GlobalTriggerPress (button pressed while not looking at a Press object, e.g. while carrying).
    public static void TeleportFromGaze()
    {
        if (Instance) Instance.TryTeleport();
    }

    public void TryTeleport()
    {
        if (busy || !playerRig) return;
        if (!cam && Camera.main) cam = Camera.main.transform;
        if (!cam || !GazeFloor(out Vector3 target)) return;
        StartCoroutine(Blink(target));
    }

    Vector3 Clamp(Vector3 p)
    {
        return new Vector3(Mathf.Clamp(p.x, minXZ.x, maxXZ.x), p.y, Mathf.Clamp(p.z, minXZ.y, maxXZ.y));
    }

    IEnumerator Blink(Vector3 target)
    {
        busy = true;
        for (float t = 0; t < 1f; t += Time.deltaTime / fadeTime) { SetFade(t); yield return null; }
        SetFade(1f);
        playerRig.position = new Vector3(target.x, playerRig.position.y, target.z);
        yield return null;
        for (float t = 1f; t > 0f; t -= Time.deltaTime / fadeTime) { SetFade(t); yield return null; }
        SetFade(0f);
        busy = false;
    }

    void SetFade(float a)
    {
        if (!fadeMat) return;
        fadeQuad.enabled = a > 0.001f;
        fadeMat.color = new Color(0f, 0f, 0f, a);
    }
}
