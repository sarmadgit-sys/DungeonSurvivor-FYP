using UnityEngine;

namespace DungeonSurvivor.Combat
{
    [CreateAssetMenu(fileName = "GunConfig", menuName = "Dungeon Survivor/Gun Config")]
    public class GunConfig : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Revolver";

        [Header("Shot")]
        public float damage = 25f;
        public float maxRange = 100f;
        public float fireInterval = 0.6f;

        public int meterSlots = 6;

        public int hitsPerSlot = 0;

        [Header("Pellets (shotgun)")]
        public int pelletsPerShot = 1;
        public float pelletSpread = 0f;

        [Header("Recoil spread (rifle)")]
        public float baseSpread = 0f;
        public float spreadPerShot = 0f;
        public float maxSpread = 0f;
        public float spreadRecovery = 10f;

        [Header("Damage falloff (shotgun)")]
        public float falloffStart = 0f;
        public float falloffEnd = 0f;
        [Range(0f, 1f)] public float falloffMinMultiplier = 1f;

        [Header("First-person look")]
        public string armsIdleState = "Revolver_Idle";
        public string armsShootState = "Revolver_Shoot";
        public float viewKickScale = 1f;
        public GameObject muzzleFlash;

        [Header("Sound")]
        [Tooltip("This gun's shot sound. Empty = the SoundLibrary's default gun shot.")]
        public DungeonSurvivor.Audio.SoundCue fireSound;

        public float FalloffMultiplier(float distance)
        {
            if (falloffStart <= 0f || distance <= falloffStart)
            {
                return 1f;
            }

            float t = Mathf.InverseLerp(falloffStart, Mathf.Max(falloffStart + 0.01f, falloffEnd), distance);
            return Mathf.Lerp(1f, falloffMinMultiplier, t);
        }
    }
}
