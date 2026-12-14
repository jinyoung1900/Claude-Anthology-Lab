using TMPro;

// One language button on the wall panel (press to choose it).
public class LunaLanguageOption : Interactive
{
    public LunaVoice.Lang lang;
    public TextMeshPro label;
    public LunaLanguageButton panel;

    void Reset() { interactModeOverride = InteractMode.Press; }

    public new void Interact()
    {
        if (panel) panel.Select(this);
        else LunaVoice.SetLanguage(lang);
    }
}
