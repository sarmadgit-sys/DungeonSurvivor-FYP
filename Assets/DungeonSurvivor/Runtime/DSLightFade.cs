using System.Collections.Generic;
using UnityEngine;

public class DSLightFade : MonoBehaviour
{
    public float duration = 0.25f;
    public float startIntensity = 3f;
    Light lamp;
    float t;
    void Awake() { lamp = GetComponent<Light>(); }
    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
        if (lamp != null) lamp.intensity = startIntensity * (1f - k) * (1f - k);
    }
}
