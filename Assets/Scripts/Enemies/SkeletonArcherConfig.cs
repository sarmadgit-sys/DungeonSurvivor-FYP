using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    [CreateAssetMenu(fileName = "SkeletonArcherConfig", menuName = "Dungeon Survivor/Skeleton Archer Config")]
    public class SkeletonArcherConfig : EnemyConfig
    {
        [Header("Keeping its distance")]
        public float shootRange = 18f;
        public float retreatDistance = 7f;
        public float retreatSpeed = 2.5f;

        [Header("Shooting")]
        public EnemyArrow arrowPrefab;
        public float arrowDamage = 10f;
        public float arrowSpeed = 24f;
        public float shootCooldown = 2f;
        public float firstShotDelay = 1f;
        public float aimTurnSpeed = 240f;

        [Range(0f, 1f)] public float aimLead = 0.5f;

        public string shootState = "SkeletonArcher_ArrowShoot";
        public float shootDuration = 2.167f;
        public float releaseTime = 1.233f;
        public Vector3 releaseOffset = new Vector3(-0.14f, 1.35f, 0.7f);
        public float targetHeight = 1.1f;

        [Header("Bow swing (player right next to it)")]
        public float meleeDamage = 6f;
        public float meleeStartRange = 2f;
        public float meleeHitRange = 2f;
        public float meleeHitAngle = 120f;
        public float maxHeightDifference = 2f;
        public string meleeState = "SkeletonArcher_BowMelee";
        public float meleeDuration = 1.5f;
        public float meleeHitTime = 0.467f;
        public float meleeCooldown = 1f;
    }
}
