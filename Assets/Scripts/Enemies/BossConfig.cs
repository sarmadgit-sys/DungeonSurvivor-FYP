using System;
using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    public enum HitShape { Arc, Circle }

    [Serializable]
    public class BossEffect
    {
        public GameObject prefab;
        public string bone = "";
        public float forward = 0f;
        public float scale = 1f;
        public bool followBone = false;

        [Tooltip("Lingering hits only: stays at the bone, but points where the hit is aimed (along the sweep, down at the player's height) instead of the way the bone points. For the fire breath: the mouth bone points up.")]
        public bool aimAlongHit = false;
    }

    [Serializable]
    public class BossHit
    {
        public string label = "Hit";
        public float time;
        public float damage;
        public HitShape shape = HitShape.Arc;
        public float range = 3.5f;
        public float angle = 140f;
        public float forward = 0f;
        public float lastsFor = 0f;

        [Tooltip("Lingering Arc only: the slice turns from sweepFrom to sweepTo degrees (relative to where he faces; negative = his left) over lastsFor. Equal = no sweep.")]
        public float sweepFrom = 0f;
        public float sweepTo = 0f;

        [Tooltip("Optional: a named special move the boss's own script handles at this moment (e.g. SpawnTornado). Empty = none.")]
        public string action = "";

        [Tooltip("Camera shake when this hit lands: 0 = none, 0.3 = a thud, 1 = a big slam. Weaker the farther the player is.")]
        public float shake = 0f;
        public float shakeDuration = 0.4f;

        [Tooltip("Lingering hits only: an effect shown right in front of the player's eyes while this hit is hurting them (e.g. Gas_Screen). Empty = none.")]
        public GameObject screenEffect;

        public BossEffect[] effects = new BossEffect[0];
    }

    [Serializable]
    public class BossAttack
    {
        public string name = "Attack";
        public string animationState = "";
        public float duration = 2f;

        [Header("When he picks it (distance to the player)")]
        public float minRange = 0f;
        public float maxRange = 4f;
        public float weight = 1f;

        [Header("Aiming")]
        public float turnUntil = 0.5f;

        [Header("Moving during the attack (animations are in place, so code moves him)")]
        public float moveStart = 0f;
        public float moveEnd = 0f;
        public float maxMoveDistance = 0f;
        public float stopShortOfPlayer = 2f;
        public GameObject landingWarning;

        public BossHit[] hits = new BossHit[0];
    }

    public abstract class BossConfig : EnemyConfig
    {
        [Header("Entrance")]
        public string introState = "";
        public float introDuration = 2.5f;
        public float introEffectTime = 0.6f;
        public BossEffect introEffect = new BossEffect();
        [Tooltip("Camera shake when the entrance roar starts (0 = none).")]
        public float introShake = 0.4f;
        public float introShakeDuration = 1.2f;

        [Header("Fighting")]
        public float attackCooldown = 0.8f;
        public float attackTurnSpeed = 120f;
        public float maxHeightDifference = 3f;
        public BossAttack[] attacks = new BossAttack[0];
    }
}
