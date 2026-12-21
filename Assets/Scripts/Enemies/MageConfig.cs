using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    [CreateAssetMenu(fileName = "MageConfig", menuName = "Dungeon Survivor/Mage Config")]
    public class MageConfig : BossConfig
    {
        [Header("Keeping her distance (between attacks)")]
        public float keepAwayMin = 7f;
        public float keepAwayMax = 13f;

        [Header("Aiming her rays")]
        [Tooltip("Her rays aim at a point that follows the player at this speed (m/s). The player walks at 5, so moving dodges, standing still gets hit.")]
        public float lightRayTrackSpeed = 3f;
        public float barrageTrackSpeed = 4f;
        public float aimHeight = 1f;
        public GameObject beamPrefab;
        public float rayLength = 30f;

        [Header("Staff light ray (hit action LightRay: lasts the hit's lastsFor)")]
        public string staffBone = "VFX_StaffOrb";
        public float lightRayDamagePerSecond = 30f;
        public float lightRayWidth = 0.6f;
        public float lightRayHitRadius = 0.6f;

        [Header("Halo barrage (hit action BarrageRay: fires from the bone of the hit's first effect)")]
        public float barrageRayDamage = 8f;
        public float barrageRayWidth = 0.5f;
        public float barrageRayHitRadius = 0.7f;
        public float barrageRayLife = 0.4f;

        [Header("Halo rain (MarkRain picks the spots, RainFall drops the pillars)")]
        public int rainPillars = 5;
        public int rainPillarsHalfHealth = 8;
        public float rainSpread = 5f;
        public float rainRadius = 1.6f;
        public float rainDamage = 20f;
        public GameObject rainWarningPrefab;
        public float rainWarningScale = 1.5f;
        public GameObject rainImpactPrefab;
        public float rainImpactScale = 1.3f;
        public float rainBeamWidth = 1.5f;
        public string haloBone = "VFX_Halo";

        [Header("Teleport (stay close to her too long and she vanishes)")]
        public float teleportTriggerRange = 4f;
        public float teleportDelay = 1.5f;
        public float teleportCooldown = 6f;
        public float teleportMinDistance = 10f;
        public float teleportMaxDistance = 16f;
        public BossAttack teleportOut = new BossAttack();
        public BossAttack teleportIn = new BossAttack();

        [Header("Half health: she roars, then casts faster")]
        [Range(0f, 1f)] public float halfHealthFraction = 0.5f;
        public BossAttack halfHealthRoar = new BossAttack();
        [Range(0.1f, 1f)] public float halfHealthCooldownMultiplier = 0.5f;
    }
}
