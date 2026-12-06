using UnityEngine;

// Сынық шам: кейде жыпылықтап сөнеді.
[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    [Range(0f, 1f)] public float blinkChance = 0.12f;

    Light lamp;
    float baseIntensity;
    float next;

    void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
    }

    void Update()
    {
        if (Time.time < next) return;
        bool blink = Random.value < blinkChance;
        lamp.intensity = blink ? baseIntensity * 0.08f : baseIntensity * Random.Range(0.8f, 1.1f);
        next = Time.time + (blink ? Random.Range(0.04f, 0.15f) : Random.Range(0.1f, 0.6f));
    }
}
