using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PlaceTarget : MonoBehaviour
{
    [Header("Target Configuration")]
    [Tooltip("Target identifier (e.g., 'basket', 'soil', 'sky')")]
    public string targetId = "basket";

    [Tooltip("Point where the item snaps to")]
    [SerializeField] private Transform snapPoint;

    [Header("Feedback")]
    [SerializeField] private ParticleSystem sparkleEffect;
    [SerializeField] private AudioSource snapAudio;

    [Header("Audio Clips (KO / FI / EN)")]
    [SerializeField] private AudioClip clipKo;
    [SerializeField] private AudioClip clipFi;
    [SerializeField] private AudioClip clipEn;

    private void Awake()
    {
        // Ensure collider is a trigger
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        if (snapPoint == null) snapPoint = transform;
    }

    private void OnTriggerEnter(Collider other)
    {
        GrabbableWord word = other.GetComponent<GrabbableWord>();
        if (word == null) return;

        // Check if correct target
        if (word.placeTargetTag.Equals(targetId, System.StringComparison.OrdinalIgnoreCase))
        {
            SnapObject(word);
        }
    }

    private void SnapObject(GrabbableWord word)
    {
        Debug.Log($"[PlaceTarget] Correct placement! Snapped '{word.wordId}' to '{targetId}'");

        Rigidbody rb = word.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Snap position
        word.transform.position = snapPoint.position;
        word.transform.rotation = snapPoint.rotation;

        // Visual / Audio feedback
        if (sparkleEffect != null) sparkleEffect.Play();
        if (snapAudio != null) snapAudio.Play();

        // Speak word in Korean -> Finnish -> English
        if (WordSpeaker.Instance != null)
        {
            WordSpeaker.Instance.SpeakWord(word.wordId, clipKo, clipFi, clipEn);
        }
    }
}
