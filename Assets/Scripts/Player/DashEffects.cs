using UnityEngine;

namespace DungeonSurvivor.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class DashEffects : MonoBehaviour
    {
        private const float StreakDistance = 5f;
        private const float StreakSpeed = 32f;
        private const float StreakRingMin = 1.6f;
        private const float StreakRingMax = 3.2f;
        private const int StreaksPerSecond = 160;

        private PlayerController controller;
        private Camera cam;
        private float baseFov;
        private float kick;
        private bool dashing;
        private ParticleSystem streaks;
        private float emitBudget;

        private PlayerMovementConfig Config => controller.Config;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            controller.OnDashStarted += HandleDashStarted;
            controller.OnDashEnded += HandleDashEnded;
        }

        private void OnDisable()
        {
            controller.OnDashStarted -= HandleDashStarted;
            controller.OnDashEnded -= HandleDashEnded;
            if (cam != null)
            {
                cam.fieldOfView = baseFov;
            }
        }

        private void Start()
        {
            cam = GetComponentInChildren<Camera>();
            if (cam == null)
            {
                cam = Camera.main;
            }
            if (cam != null)
            {
                baseFov = cam.fieldOfView;
                streaks = BuildStreaks(cam.transform);
            }
        }

        private void HandleDashStarted()
        {
            dashing = true;
            kick = Config.dashFovKick;
        }

        private void HandleDashEnded()
        {
            dashing = false;
        }

        private void LateUpdate()
        {
            if (cam == null)
            {
                return;
            }

            if (!dashing && kick > 0f)
            {
                float speed = Config.dashFovKick / Mathf.Max(0.01f, Config.dashFovRecover);
                kick = Mathf.MoveTowards(kick, 0f, speed * Time.deltaTime);
            }
            cam.fieldOfView = baseFov + kick;

            if (dashing && Config.dashStreaks && streaks != null)
            {
                emitBudget += StreaksPerSecond * Time.deltaTime;
                int count = (int)emitBudget;
                emitBudget -= count;
                EmitStreaks(count);
            }
        }

        private void EmitStreaks(int count)
        {
            var emit = new ParticleSystem.EmitParams();
            Color color = new Color(0.85f, 0.9f, 1f, Config.dashStreakAlpha);
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                float radius = Random.Range(StreakRingMin, StreakRingMax);
                emit.position = new Vector3(dir.x * radius, dir.y * radius, StreakDistance);
                emit.velocity = new Vector3(dir.x * 4f, dir.y * 4f, -StreakSpeed);
                emit.startColor = color;
                emit.startSize = Random.Range(0.015f, 0.03f);
                emit.startLifetime = Random.Range(0.12f, 0.2f);
                streaks.Emit(emit, 1);
            }
        }

        private ParticleSystem BuildStreaks(Transform parent)
        {
            if (Config.dashStreakMaterial == null)
            {
                return null;
            }

            var go = new GameObject("DashStreaks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 1f;
            renderer.sharedMaterial = Config.dashStreakMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            go.layer = parent.gameObject.layer;
            ps.Play();
            return ps;
        }
    }
}
