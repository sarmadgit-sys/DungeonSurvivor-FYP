using System;
using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    [Serializable]
    public class GoblinAttack
    {
        public string animationState = "Goblin_MacheteSlash";
        public float duration = 2.167f;
        public float[] hitTimes = { 0.367f, 0.9f, 1.533f };
    }

    [CreateAssetMenu(fileName = "GoblinCleaverConfig", menuName = "Dungeon Survivor/Goblin Cleaver Config")]
    public class GoblinCleaverConfig : EnemyConfig
    {
        [Header("Melee Attack")]
        public float contactDamage = 8f;
        public float attackRange = 1.7f;

        public float approachBuffer = 0.5f;

        public float attackCooldown = 1f;

        public float hitRange = 2.1f;
        public float maxHeightDifference = 2f;
        public float hitAngle = 120f;

        public float attackTurnSpeed = 180f;

        public GoblinAttack[] attacks = { new GoblinAttack() };

        [Header("Jump Attack (rare)")]
        public float jumpChance = 0.02f;
        public float jumpRollInterval = 0.25f;
        public float jumpMinRange = 3.5f;
        public float jumpMaxRange = 6.5f;

        public int maxGoblinsJumpingAtOnce = 1;
        public float sharedJumpCooldown = 3f;
        public float jumpCooldown = 8f;

        public string jumpState = "Goblin_JumpAttack";
        public float jumpDuration = 1.8f;
        public float jumpTakeOff = 0.4f;
        public float jumpLand = 0.9f;
        public float jumpStopShort = 1f;
        public float jumpDamage = 12f;
        public float jumpHitRadius = 1.6f;

        public GameObject landingWarning;
        public float landingWarningScale = 0.9f;

        public float eyeHeight = 0.9f;
        public float targetHeight = 1.2f;
    }
}
