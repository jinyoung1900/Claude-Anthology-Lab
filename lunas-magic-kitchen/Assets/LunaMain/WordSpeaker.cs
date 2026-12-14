using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class WordSpeaker : MonoBehaviour
{
    public static WordSpeaker Instance { get; private set; }

    [SerializeField] private AudioSource audioSource;
    [SerializeField] private float delayBetweenLanguages = 0.35f;

    private Coroutine currentSequence;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void SpeakWord(string wordName, AudioClip clipKo = null, AudioClip clipFi = null, AudioClip clipEn = null)
    {
        if (currentSequence != null)
        {
            StopCoroutine(currentSequence);
        }
        currentSequence = StartCoroutine(PlayWordSequence(wordName, clipKo, clipFi, clipEn));
    }

    private IEnumerator PlayWordSequence(string wordName, AudioClip ko, AudioClip fi, AudioClip en)
    {
        Debug.Log($"[WordSpeaker] Speaking: '{wordName}' in Korean -> Finnish -> English");

        AudioClip[] clips = new AudioClip[] { ko, fi, en };
        string[] langNames = new string[] { "Korean", "Finnish", "English" };

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null)
            {
                audioSource.clip = clips[i];
                audioSource.Play();
                yield return new WaitForSeconds(clips[i].length + delayBetweenLanguages);
            }
            else
            {
                Debug.Log($"[WordSpeaker] ({langNames[i]}) for '{wordName}'");
                yield return new WaitForSeconds(0.4f);
            }
        }

        currentSequence = null;
    }
}
