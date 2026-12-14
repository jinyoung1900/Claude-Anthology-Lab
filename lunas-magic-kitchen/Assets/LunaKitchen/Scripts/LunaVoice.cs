using UnityEngine;

// Current language (English / Finnish / Korean) + Luna's voice player + background music ducking.
public class LunaVoice : MonoBehaviour
{
    public enum Lang { English, Finnish, Korean }

    public static LunaVoice Instance { get; private set; }
    public static Lang Current { get; private set; }
    public static bool Finnish => Current == Lang.Finnish;
    public static bool Korean => Current == Lang.Korean;
    public static event System.Action LanguageChanged;

    public AudioSource source;
    public AudioSource music;            // background music, quieter while Luna speaks
    public float musicVolume = 0.5f;
    public float duckedVolume = 0.2f;

    void Awake()
    {
        Instance = this;
        Current = Lang.English; // every session starts in English
        if (!source) source = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!music) return;
        float target = source && source.isPlaying ? duckedVolume : musicVolume;
        music.volume = Mathf.MoveTowards(music.volume, target, Time.deltaTime * 0.6f);
    }

    public static void SetLanguage(Lang lang)
    {
        if (Current == lang) return;
        Current = lang;
        LanguageChanged?.Invoke();
    }

    public static void Play(AudioClip clip)
    {
        if (!clip || !Instance || !Instance.source) return;
        Instance.source.Stop();
        Instance.source.clip = clip;
        Instance.source.Play();
    }

    // pick the text for the current language (falls back to English)
    public static string PickText(string en, string fi, string ko)
    {
        string v = Current == Lang.Finnish ? fi : Current == Lang.Korean ? ko : en;
        return string.IsNullOrEmpty(v) ? en : v;
    }
}

// One thing Luna says, in all three languages.
[System.Serializable]
public class LunaLine
{
    public string key;
    [TextArea] public string en;
    [TextArea] public string fi;
    [TextArea] public string ko;
    public AudioClip clipEn;
    public AudioClip clipFi;
    public AudioClip clipKo;

    public string Text => LunaVoice.PickText(en, fi, ko);
    public AudioClip Clip => LunaVoice.Current == LunaVoice.Lang.Finnish ? clipFi : LunaVoice.Current == LunaVoice.Lang.Korean ? clipKo : clipEn;
}
