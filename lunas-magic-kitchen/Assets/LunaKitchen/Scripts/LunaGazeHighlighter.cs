using TMPro;
using UnityEngine;

// LOOK: the object you look at glows, pulses and gets a floating name tag (EN / KO / FI).
public class LunaGazeHighlighter : MonoBehaviour
{
    public Transform labelRoot;
    public TextMeshPro labelText;
    public Transform labelPanel;
    public Light glowLight;
    public float labelGap = 0.08f;
    public float pulseAmount = 0.08f;
    public float pulseSpeed = 6f;
    public float sayAfterSeconds = 0.35f; // look this long before Luna says the word

    float lookStart;
    bool said;

    void OnEnable() { LunaVoice.LanguageChanged += OnLanguage; GrabbableWord.Pressed += OnPressed; }
    void OnDisable() { LunaVoice.LanguageChanged -= OnLanguage; GrabbableWord.Pressed -= OnPressed; }

    // pressing an object always says its word
    void OnPressed(GrabbableWord g)
    {
        LunaWord w = g ? g.GetComponent<LunaWord>() : null;
        if (!w) return;
        LunaVoice.Play(w.Voice);
        if (w == current) said = true;
    }

    void OnLanguage()
    {
        if (current) { SetLabel(current.FullLabel); said = false; lookStart = Time.time; }
    }

    Transform cam;
    LunaWord current;
    Transform currentModel;
    Vector3 modelBaseScale;

    void Start()
    {
        if (labelRoot) labelRoot.gameObject.SetActive(false);
        if (glowLight) glowLight.enabled = false;
    }

    void Update()
    {
        if (!cam && Camera.main) cam = Camera.main.transform;

        LunaWord target = null;
        if (LunaHoldActions.SnapTarget) target = LunaHoldActions.SnapTarget.GetComponent<LunaWord>();
        else if (CameraInteract.selected) target = CameraInteract.selected.GetComponent<LunaWord>();

        if (target != current)
        {
            RestoreModel();
            current = target;
            if (current)
            {
                currentModel = current.transform.Find("Model");
                if (currentModel) modelBaseScale = currentModel.localScale;
                if (labelRoot) labelRoot.gameObject.SetActive(true);
                SetLabel(current.FullLabel);
                lookStart = Time.time;
                said = false;
            }
        }

        bool show = current && current.gameObject.activeInHierarchy;
        // (no voice on look: the word is spoken only when you press on the object)
        if (labelRoot) labelRoot.gameObject.SetActive(show);
        if (glowLight) glowLight.enabled = show;
        if (!show) return;

        Vector3 top = current.transform.position;
        top.y = TopY(current.gameObject) + labelGap;
        labelRoot.position = top;
        if (cam) labelRoot.rotation = Quaternion.LookRotation(labelRoot.position - cam.position, Vector3.up);
        if (glowLight) glowLight.transform.position = current.transform.position + Vector3.up * 0.1f;

        if (currentModel)
        {
            float s = 1f + pulseAmount * 0.5f * (1f + Mathf.Sin(Time.time * pulseSpeed));
            currentModel.localScale = modelBaseScale * s;
        }
    }

    void SetLabel(string text)
    {
        if (!labelText) return;
        labelText.text = text;
        labelText.ForceMeshUpdate();
        // keep the tag's bottom edge just above the anchor point
        Bounds b = labelText.textBounds;
        float ty = 0.04f - b.min.y;
        labelText.transform.localPosition = new Vector3(-b.center.x, ty, 0f);
        if (labelPanel)
        {
            labelPanel.localPosition = new Vector3(0f, ty + b.center.y, 0.002f);
            labelPanel.localScale = new Vector3(b.size.x + 0.06f, b.size.y + 0.04f, 1f);
        }
    }

    void RestoreModel()
    {
        if (currentModel) currentModel.localScale = modelBaseScale;
        currentModel = null;
    }

    static float TopY(GameObject g)
    {
        float y = float.MinValue;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            if (r.enabled) y = Mathf.Max(y, r.bounds.max.y);
        return y == float.MinValue ? g.transform.position.y : y;
    }
}
