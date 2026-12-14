using System.Collections;
using UnityEngine;

public class LunaGuide : MonoBehaviour
{
    public static LunaGuide Instance { get; private set; }

    [Header("Luna Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip praiseClip;

    [Header("Visual Bob / Glow")]
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bobHeight = 0.1f;

    private Vector3 initialPos;

    private void Awake()
    {
        Instance = this;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        initialPos = transform.position;
    }

    private void Start()
    {
        // Play intro spoken explanation
        if (introClip != null && audioSource != null)
        {
            audioSource.clip = introClip;
            audioSource.Play();
        }
        else
        {
            Debug.Log("[LunaGuide] Intro: 'Welcome! Look at an object and tilt your head to grab. Tilt again to place or combine!'");
        }
    }

    private void Update()
    {
        // Gentle bobbing animation for the floating moon character
        float newY = initialPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(initialPos.x, newY, initialPos.z);
    }

    public void Praise()
    {
        if (praiseClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(praiseClip);
        }
        else
        {
            Debug.Log("[LunaGuide] Praise: 'Well done! Great job!'");
        }
    }
}
