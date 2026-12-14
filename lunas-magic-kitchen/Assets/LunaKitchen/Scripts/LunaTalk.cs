// Press the button while looking at Luna: she gives a hint (in the selected language).
public class LunaTalk : Interactive
{
    void Reset() { interactModeOverride = InteractMode.Press; }

    public new void Interact()
    {
        if (LunaSpeech.Instance) LunaSpeech.Instance.SayHint();
    }
}
