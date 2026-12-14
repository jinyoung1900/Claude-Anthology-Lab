using UnityEngine;

// The sink tap: look at it and TILT your head to turn the water on / off.
public class LunaTap : Interactive
{
    public GameObject stream;
    public ParticleSystem splash;
    public AudioSource sound;
    bool on;
    Vector3 streamScale;

    public bool IsOn => on;

    void Reset() { interactModeOverride = InteractMode.Twist; }

    void Start()
    {
        if (stream) streamScale = stream.transform.localScale;
        SetOn(false);
    }

    public new void Interact()
    {
        SetOn(!on);
        LunaWord w = GetComponent<LunaWord>();
        if (w) LunaVoice.Play(w.Voice);
    }

    void SetOn(bool v)
    {
        on = v;
        if (stream) stream.SetActive(v);
        if (splash) { if (v) splash.Play(); else splash.Stop(); }
        if (sound) { if (v) sound.Play(); else sound.Stop(); }
    }

    void Update()
    {
        if (!on || !stream) return;
        float wob = 1f + 0.12f * Mathf.Sin(Time.time * 23f) + 0.06f * Mathf.Sin(Time.time * 41f);
        stream.transform.localScale = new Vector3(streamScale.x * wob, streamScale.y, streamScale.z * wob);
    }
}
