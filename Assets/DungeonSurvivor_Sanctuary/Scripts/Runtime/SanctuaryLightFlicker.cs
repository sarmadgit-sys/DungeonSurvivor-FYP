using UnityEngine;

namespace DungeonSurvivor.Sanctuary
{
    [RequireComponent(typeof(Light))]
    public class SanctuaryLightFlicker : MonoBehaviour
    {
        [Tooltip("Relative intensity variation (0.08 = +/-8 %).")] public float amount = 0.08f;
        public float speed = 7f;
        float baseIntensity;
        float seed;
        Light lt;

        void OnEnable()
        {
            lt = GetComponent<Light>();
            baseIntensity = lt.intensity;
            seed = Random.value * 100f;
        }

        void OnDisable()
        {
            if (lt != null) lt.intensity = baseIntensity;
        }

        void Update()
        {
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.7f + Mathf.PerlinNoise(t * 2.7f, seed + 5f) * 0.3f;
            lt.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * amount);
        }
    }
}
