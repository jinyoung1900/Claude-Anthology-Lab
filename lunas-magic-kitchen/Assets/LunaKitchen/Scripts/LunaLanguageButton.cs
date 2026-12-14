using System.Collections;
using TMPro;
using UnityEngine;

// Wall panel with three buttons: English | Suomi | 한국어. Look at one and press to switch language.
public class LunaLanguageButton : MonoBehaviour
{
    public LunaLanguageOption[] options;
    public Color activeColor = new Color(1f, 0.85f, 0.3f);
    public Color inactiveColor = new Color(0.75f, 0.72f, 0.9f);

    void OnEnable() { LunaVoice.LanguageChanged += Refresh; }
    void OnDisable() { LunaVoice.LanguageChanged -= Refresh; }
    void Start() { Refresh(); }

    public void Select(LunaLanguageOption option)
    {
        LunaVoice.SetLanguage(option.lang);
        if (LunaSpeech.Instance) LunaSpeech.Instance.SayLanguage();
        StartCoroutine(Press(option.transform));
    }

    void Refresh()
    {
        if (options == null) return;
        foreach (var o in options)
        {
            if (!o || !o.label) continue;
            bool on = o.lang == LunaVoice.Current;
            o.label.color = on ? activeColor : inactiveColor;
            o.label.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    IEnumerator Press(Transform t)
    {
        Vector3 basePos = t.localPosition, inPos = basePos + Vector3.forward * 0.015f;
        for (float k = 0; k < 1f; k += Time.deltaTime / 0.08f) { t.localPosition = Vector3.Lerp(basePos, inPos, k); yield return null; }
        for (float k = 0; k < 1f; k += Time.deltaTime / 0.12f) { t.localPosition = Vector3.Lerp(inPos, basePos, k); yield return null; }
        t.localPosition = basePos;
    }
}
