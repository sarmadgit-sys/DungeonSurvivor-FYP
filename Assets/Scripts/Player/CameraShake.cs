using UnityEngine;

namespace DungeonSurvivor.Player
{
    public class CameraShake : MonoBehaviour
    {
        private const float FullStrengthDistance = 8f;
        private const float FadeOutDistance = 25f;
        private const float MaxAngle = 2.5f;
        private const float Frequency = 22f;

        private float strength;
        private float duration;
        private float timeLeft;
        private Quaternion lastOffset = Quaternion.identity;
        private Quaternion lastResult;
        private float seed;

        public static void Shake(float strength, float duration, Vector3 source)
        {
            Camera cam = Camera.main;
            if (cam == null || strength <= 0f || duration <= 0f)
            {
                return;
            }

            float distance = Vector3.Distance(cam.transform.position, source);
            float falloff = 1f - Mathf.InverseLerp(FullStrengthDistance, FadeOutDistance, distance);
            float finalStrength = strength * falloff;
            if (finalStrength <= 0.01f)
            {
                return;
            }

            CameraShake shaker = cam.GetComponent<CameraShake>();
            if (shaker == null)
            {
                shaker = cam.gameObject.AddComponent<CameraShake>();
            }

            float remaining = shaker.timeLeft > 0f ? shaker.strength * (shaker.timeLeft / shaker.duration) : 0f;
            if (finalStrength >= remaining)
            {
                shaker.strength = finalStrength;
                shaker.duration = duration;
                shaker.timeLeft = duration;
                shaker.seed = Random.value * 100f;
            }
        }

        private void LateUpdate()
        {
            if (transform.localRotation == lastResult)
            {
                transform.localRotation *= Quaternion.Inverse(lastOffset);
            }

            lastOffset = Quaternion.identity;
            if (timeLeft > 0f && Time.timeScale > 0f)
            {
                timeLeft -= Time.deltaTime;
                float fade = Mathf.Clamp01(timeLeft / duration);
                float amount = strength * fade * fade * MaxAngle;
                float t = Time.time * Frequency;
                float pitch = (Mathf.PerlinNoise(seed, t) * 2f - 1f) * amount;
                float yaw = (Mathf.PerlinNoise(seed + 10f, t) * 2f - 1f) * amount;
                float roll = (Mathf.PerlinNoise(seed + 20f, t) * 2f - 1f) * amount * 0.5f;
                lastOffset = Quaternion.Euler(pitch, yaw, roll);
            }

            transform.localRotation *= lastOffset;
            lastResult = transform.localRotation;
        }
    }
}
