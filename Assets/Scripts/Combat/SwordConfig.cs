using System;
using UnityEngine;

namespace DungeonSurvivor.Combat
{
    [CreateAssetMenu(fileName = "SwordConfig", menuName = "Dungeon Survivor/Sword Config")]
    public class SwordConfig : ScriptableObject
    {
        [Header("Light Attack")]
        public float lightAttackDamage = 10f;
        public float attackRange = 2f;
        public float attackAngle = 90f;

        [Header("Combo (the partner's 'string' of slashes)")]
        public SwordSwing[] comboSwings =
        {
            new SwordSwing { animationState = "Sword_Slash_LeftToRight", clipLength = 1.167f, hitPoint = 0.30f },
            new SwordSwing { animationState = "Sword_Slash_RightToLeft", clipLength = 1.100f, hitPoint = 0.33f },
            new SwordSwing { animationState = "Sword_Slash_Overhead",    clipLength = 1.200f, hitPoint = 0.30f },
            new SwordSwing { animationState = "Sword_Thrust",            clipLength = 1.033f, hitPoint = 0.30f },
        };

        public float animationSpeed = 0.8f;

        [Range(0f, 1f)] public float chainPoint = 0.55f;
    }

    [Serializable]
    public class SwordSwing
    {
        public string animationState;
        public float clipLength = 1f;
        [Range(0f, 1f)] public float hitPoint = 0.3f;
    }
}
