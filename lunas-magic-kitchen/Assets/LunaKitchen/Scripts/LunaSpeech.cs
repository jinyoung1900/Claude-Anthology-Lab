using System.Collections.Generic;
using TMPro;
using UnityEngine;

// SPEAK: Luna's speech bubble + voice, in the selected language (English / Finnish).
// The bubble lazily follows your view, off to the side (no head-locked text, per Meta comfort guidelines),
// and never sinks into walls.
public class LunaSpeech : MonoBehaviour
{
    public static LunaSpeech Instance { get; private set; }

    public Transform bubble;
    public TextMeshPro text;
    public Transform panel;
    public Transform miniLuna;
    public float distance = 1.5f;
    public float heightOffset = -0.12f;
    public float sideOffset = 0.5f; // to the right, so the middle of the view stays free for the task
    public float followAngle = 28f;
    public float followSpeed = 3f;

    public LunaLine[] introLines;
    public LunaLine[] mixLines;      // key = recipe result word (e.g. "cloud")
    public LunaLine[] hints;         // said when you press on Luna
    public LunaLine languageLine;    // said after switching language
    public float introLineSeconds = 4.5f;

    Transform cam;
    readonly Queue<KeyValuePair<LunaLine, float>> queue = new Queue<KeyValuePair<LunaLine, float>>();
    LunaLine current;
    float hideAt;
    bool recentering;
    int hintIndex;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake() { Instance = this; }

    void OnEnable()
    {
        Combiner.OnRecipeDiscovered += OnMix;
        LunaVoice.LanguageChanged += OnLanguage;
    }

    void OnDisable()
    {
        Combiner.OnRecipeDiscovered -= OnMix;
        LunaVoice.LanguageChanged -= OnLanguage;
    }

    void Start()
    {
        if (bubble) bubble.gameObject.SetActive(false);
        if (introLines != null) foreach (var l in introLines) Say(l, introLineSeconds);
    }

    public void Say(LunaLine line, float seconds = 5f) { if (line != null) queue.Enqueue(new KeyValuePair<LunaLine, float>(line, seconds)); }

    public void SayNow(LunaLine line, float seconds = 6f)
    {
        if (line == null) return;
        queue.Clear();
        Show(line, seconds);
    }

    public void SayHint()
    {
        if (hints == null || hints.Length == 0) return;
        SayNow(hints[hintIndex % hints.Length], 5f);
        hintIndex++;
    }

    public void SayLanguage() { SayNow(languageLine, 3f); }

    void OnMix(RecipeItem r)
    {
        LunaLine line = null;
        if (mixLines != null)
            foreach (var l in mixLines)
                if (string.Equals(l.key, r.resultWordName, System.StringComparison.OrdinalIgnoreCase)) line = l;
        if (line == null)
        {
            LunaWord w = r.resultObject ? r.resultObject.GetComponent<LunaWord>() : null;
            string en = w ? w.english : r.resultWordName, fi = w ? w.finnish : r.resultWordName;
            string ko = w ? w.korean : r.resultWordName;
            line = new LunaLine { en = $"Magic mix! {en}!", fi = $"Taikasekoitus! {fi}!", ko = $"마법 섞기! {ko}!" };
        }
        SayNow(line, 6f);
    }

    void OnLanguage()
    {
        // show the current bubble in the new language (no replay of audio)
        if (current != null && bubble && bubble.gameObject.activeSelf) SetText(current.Text);
    }

    void Show(LunaLine line, float seconds)
    {
        if (!bubble || !text) return;
        current = line;
        AudioClip clip = line.Clip;
        hideAt = Time.time + Mathf.Max(seconds, clip ? clip.length + 1.2f : 0f);
        bool wasHidden = !bubble.gameObject.activeSelf;
        bubble.gameObject.SetActive(true);
        SetText(line.Text);
        LunaVoice.Play(clip);
        if (wasHidden) SnapToView();
    }

    void SetText(string msg)
    {
        text.text = msg;
        text.ForceMeshUpdate();
        Bounds b = text.textBounds;
        if (panel)
        {
            panel.localPosition = new Vector3(b.center.x, b.center.y, 0.003f);
            panel.localScale = new Vector3(b.size.x + 0.12f, b.size.y + 0.08f, 1f);
        }
        if (miniLuna) miniLuna.localPosition = new Vector3(b.min.x - 0.06f, b.max.y + 0.02f, -0.01f);
    }

    void Update()
    {
        if (!bubble) return;
        if (!cam) { if (Camera.main) cam = Camera.main.transform; else return; }

        if (bubble.gameObject.activeSelf && Time.time > hideAt)
        {
            if (queue.Count > 0) { var n = queue.Dequeue(); Show(n.Key, n.Value); }
            else { bubble.gameObject.SetActive(false); current = null; }
        }
        else if (!bubble.gameObject.activeSelf && queue.Count > 0)
        {
            var n = queue.Dequeue(); Show(n.Key, n.Value);
        }
        if (!bubble.gameObject.activeSelf) return;

        Vector3 target = TargetPos();
        Vector3 toBubble = Vector3.ProjectOnPlane(bubble.position - cam.position, Vector3.up);
        if (Vector3.Angle(toBubble, Vector3.ProjectOnPlane(target - cam.position, Vector3.up)) > followAngle || Vector3.Distance(bubble.position, target) > 0.9f) recentering = true;
        if (recentering)
        {
            bubble.position = Vector3.Lerp(bubble.position, target, Time.deltaTime * followSpeed);
            if (Vector3.Distance(bubble.position, target) < 0.05f) recentering = false;
        }
        bubble.rotation = Quaternion.LookRotation(bubble.position - cam.position, Vector3.up);
    }

    Vector3 TargetPos()
    {
        Vector3 flatFwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.ProjectOnPlane(cam.up, Vector3.up);
        flatFwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, flatFwd);
        Vector3 wanted = cam.position + flatFwd * distance + right * sideOffset + Vector3.up * heightOffset;
        // never sink into a wall or counter: come closer if something is in the way
        Vector3 dir = wanted - cam.position;
        float d = dir.magnitude;
        float free = d;
        int n = Physics.RaycastNonAlloc(cam.position, dir / d, hits, d + 0.15f, ~(1 << 2), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (GrabbableWord.CurrentlyHeld && hits[i].collider.GetComponentInParent<GrabbableWord>() == GrabbableWord.CurrentlyHeld) continue;
            free = Mathf.Min(free, hits[i].distance - 0.15f);
        }
        return cam.position + dir / d * Mathf.Max(0.6f, free);
    }

    void SnapToView()
    {
        if (!cam && Camera.main) cam = Camera.main.transform;
        if (!cam) return;
        bubble.position = TargetPos();
        bubble.rotation = Quaternion.LookRotation(bubble.position - cam.position, Vector3.up);
        recentering = false;
    }
}
