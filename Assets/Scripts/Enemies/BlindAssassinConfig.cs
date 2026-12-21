using System;
using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    [Serializable]
    public class AssassinAttack
    {
        public string animationState = "BlindAssassin_DaggerCombo";
        public float duration = 2.067f;
        public float[] hitTimes = { 0.267f, 0.6f, 0.967f, 1.433f };
        public float moveStart = 0f;
        public float moveEnd = 0f;
        public float moveDistance = 0f;
    }

    [CreateAssetMenu(fileName = "BlindAssassinConfig", menuName = "Dungeon Survivor/Blind Assassin Config")]
    public class BlindAssassinConfig : EnemyConfig
    {
        [Header("Melee")]
        public float hitDamage = 6f;
        public float attackRange = 1.8f;
        public float hitRange = 2.2f;
        public float hitAngle = 120f;
        public float maxHeightDifference = 2f;
        public float attackCooldown = 0.8f;
        public float attackTurnSpeed = 240f;

        public AssassinAttack[] attacks =
        {
            new AssassinAttack(),
            new AssassinAttack
            {
                animationState = "BlindAssassin_StepSlash", duration = 1.6f, hitTimes = new[] { 0.6f },
                moveStart = 0.467f, moveEnd = 0.6f, moveDistance = 0.5f,
            },
        };

        [Header("Gap-closing leap (Butterfly Leap)")]
        public string leapState = "BlindAssassin_ButterflyLeap";
        public float leapDuration = 2.067f;
        public float leapTakeOff = 0.4f;
        public float leapLand = 1.067f;
        public float leapMinRange = 4f;
        public float leapMaxRange = 9f;
        public float leapStopShort = 1.2f;
        public float leapCooldown = 5f;
        public float leapDamage = 12f;
        public float leapHitRadius = 1.8f;

        public GameObject landingWarning;
        public float landingWarningScale = 1f;

        [Header("Chest height, for the line-of-sight check")]
        public float eyeHeight = 1.4f;
        public float targetHeight = 1.2f;
    }
}
