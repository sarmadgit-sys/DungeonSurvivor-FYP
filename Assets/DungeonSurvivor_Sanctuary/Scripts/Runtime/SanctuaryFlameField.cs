using UnityEngine;

namespace DungeonSurvivor.Sanctuary
{
    [RequireComponent(typeof(ParticleSystem))]
    public class SanctuaryFlameField : MonoBehaviour
    {
        public Vector3[] points = new Vector3[0];
        public float[] heights = new float[0];
        [Tooltip("Flame sprites emitted per point per second.")] public float rate = 16f;
        public Color tint = new Color(1f, 0.72f, 0.42f, 1f);
        ParticleSystem ps;
        float[] acc;

        void OnEnable()
        {
            ps = GetComponent<ParticleSystem>();
            acc = new float[points.Length];
            for (int i = 0; i < acc.Length; i++) acc[i] = Random.value;
        }

        void Update()
        {
            if (ps == null || points == null) return;
            if (acc == null || acc.Length != points.Length) OnEnable();
            float dt = Time.deltaTime;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < points.Length; i++)
            {
                acc[i] += rate * dt;
                while (acc[i] >= 1f)
                {
                    acc[i] -= 1f;
                    float h = (i < heights.Length ? heights[i] : 0.06f) * Random.Range(0.8f, 1.15f);
                    ep.position = points[i] + new Vector3(Random.Range(-0.08f, 0.08f) * h, h * 0.35f, Random.Range(-0.08f, 0.08f) * h);
                    ep.startSize3D = new Vector3(h * 0.5f, h, 1f);
                    ep.startLifetime = Random.Range(0.22f, 0.38f);
                    ep.startColor = tint;
                    ep.velocity = new Vector3(0f, h * Random.Range(0.6f, 1.2f), 0f);
                    ps.Emit(ep, 1);
                }
            }
        }
    }
}
