using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    [CreateAssetMenu(fileName = "CinderElementalConfig", menuName = "Dungeon Survivor/Cinder Elemental Config")]
    public class CinderElementalConfig : BossConfig
    {
        [Header("Fire tornado (raised by the attack hit whose action is SpawnTornado)")]
        public GameObject tornadoPrefab;
        public float tornadoScale = 1f;
        public float tornadoSpawnForward = 3f;
        public float tornadoSpeed = 2.4f;
        public float tornadoLifetime = 7f;
        public float tornadoRadius = 1.6f;
        public float tornadoDamagePerSecond = 20f;
        public int maxTornadoes = 1;

        [Header("Half health: he roars, then leaves burning floor behind him")]
        [Range(0f, 1f)] public float trailHealthFraction = 0.5f;
        public BossAttack halfHealthRoar = new BossAttack();
        public GameObject trailPrefab;
        public float trailScale = 0.4f;
        public float trailSpacing = 2f;
        public float trailPatchLifetime = 4f;
        public float trailRadius = 1f;
        public float trailDamagePerSecond = 10f;
        public int maxTrailPatches = 12;

        [Header("Death explosion")]
        public BossEffect deathWarningEffect = new BossEffect();
        public float explosionDelay = 1.5f;
        public float explosionRadius = 4.5f;
        public float explosionDamage = 25f;
        public BossEffect[] explosionEffects = new BossEffect[0];
    }
}
