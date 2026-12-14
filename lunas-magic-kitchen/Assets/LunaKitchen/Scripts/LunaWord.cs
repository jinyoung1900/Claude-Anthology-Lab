using UnityEngine;

// The words Luna shows and says for an object. The selected language is shown big, the other two small.
public class LunaWord : MonoBehaviour
{
    public string english = "water";
    public string korean = "물";
    public string finnish = "vesi";
    public AudioClip voiceEn;
    public AudioClip voiceFi;
    public AudioClip voiceKo;

    public string Main => LunaVoice.PickText(english, finnish, korean);
    public AudioClip Voice => LunaVoice.Current == LunaVoice.Lang.Finnish ? voiceFi : LunaVoice.Current == LunaVoice.Lang.Korean ? voiceKo : voiceEn;

    public string FullLabel
    {
        get
        {
            switch (LunaVoice.Current)
            {
                case LunaVoice.Lang.Finnish: return $"{finnish}\n<size=70%>{english} · {korean}</size>";
                case LunaVoice.Lang.Korean: return $"{korean}\n<size=70%>{english} · {finnish}</size>";
                default: return $"{english}\n<size=70%>{finnish} · {korean}</size>";
            }
        }
    }
}
