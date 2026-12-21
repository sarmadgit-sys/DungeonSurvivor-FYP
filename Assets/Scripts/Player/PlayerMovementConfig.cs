using UnityEngine;

namespace DungeonSurvivor.Player
{
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Dungeon Survivor/Player Movement Config")]

    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Walk")]

        public float walkSpeed = 5f;

        public float mouseSensitivity = 0.1f;

        public float lookPitchLimit = 85f;

        [Header("Jump")]
        public float jumpHeight = 1.2f;
        public float gravity = -20f;

        [Header("Dash")]
        public float dashDistance = 5f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 2f;

        [Header("Dash look (visual only, see DashEffects)")]
        public float dashFovKick = 8f;
        public float dashFovRecover = 0.3f;
        public bool dashStreaks = true;
        public Material dashStreakMaterial;
        [Range(0f, 1f)] public float dashStreakAlpha = 0.35f;
    }
}
