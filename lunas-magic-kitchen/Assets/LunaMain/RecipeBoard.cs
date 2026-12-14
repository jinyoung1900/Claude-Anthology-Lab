using UnityEngine;

public class RecipeBoard : Interactive
{
    [Header("Recipe Entry")]
    public string resultWordName = "tree";
    public AudioClip clipKo;
    public AudioClip clipFi;
    public AudioClip clipEn;

    public new void Interact()
    {
        Debug.Log($"[RecipeBoard] Interacted with recipe for '{resultWordName}'");
        if (WordSpeaker.Instance != null)
        {
            WordSpeaker.Instance.SpeakWord(resultWordName, clipKo, clipFi, clipEn);
        }
    }
}
