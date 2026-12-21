using UnityEngine;

namespace DungeonSurvivor.Waves
{
    public class CountdownSkipZone : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;

        [Header("The circle")]
        [SerializeField] private float radius = 2.4f;
        [SerializeField] private Renderer circleRenderer;
        [SerializeField] private Light circleLight;

        [Header("Pulse while it can be used")]
        [SerializeField] private float pulsesPerSecond = 1.2f;
        [SerializeField] private float maxBrightness = 2.2f;

        public static int ActiveCount { get; private set; }

        private Transform player;
        private Color baseColor;
        private float baseLightIntensity;

        private MaterialPropertyBlock block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            player = playerGo != null ? playerGo.transform : null;

            block = new MaterialPropertyBlock();
            if (circleRenderer != null)
            {
                baseColor = circleRenderer.sharedMaterial.GetColor(BaseColorId);
            }
            if (circleLight != null)
            {
                baseLightIntensity = circleLight.intensity;
            }
        }

        private void OnEnable()
        {
            ActiveCount++;
        }

        private void OnDisable()
        {
            ActiveCount--;
            SetBrightness(1f);
        }

        private void Update()
        {
            bool usable = waveManager != null && waveManager.CanSkipShopTimer;

            if (!usable)
            {
                SetBrightness(1f);
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulsesPerSecond * Mathf.PI * 2f);
            SetBrightness(Mathf.Lerp(1.3f, maxBrightness, wave));

            if (player != null && IsPlayerInside())
            {
                waveManager.SkipShopTimer();
            }
        }

        private bool IsPlayerInside()
        {
            Vector3 offset = player.position - transform.position;
            bool closeInHeight = Mathf.Abs(offset.y) < 2f;
            offset.y = 0f;
            return closeInHeight && offset.magnitude <= radius;
        }

        private void SetBrightness(float brightness)
        {
            if (circleRenderer != null)
            {
                circleRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, baseColor * brightness);
                circleRenderer.SetPropertyBlock(block);
            }
            if (circleLight != null)
            {
                circleLight.intensity = baseLightIntensity * brightness;
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.1f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
