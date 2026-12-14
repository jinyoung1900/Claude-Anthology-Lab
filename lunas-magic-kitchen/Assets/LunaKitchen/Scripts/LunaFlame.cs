using UnityEngine;

// Gentle flicker for the stove flame.
public class LunaFlame : MonoBehaviour
{
    public Light flameLight;
    public float baseIntensity = 1.2f;
    Vector3 baseScale;

    void Start() { baseScale = transform.localScale; }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * 3f, 0.3f);
        transform.localScale = new Vector3(baseScale.x * (0.92f + 0.16f * n), baseScale.y * (0.85f + 0.3f * n), baseScale.z * (0.92f + 0.16f * n));
        if (flameLight) flameLight.intensity = baseIntensity * (0.8f + 0.4f * n);
    }
}
