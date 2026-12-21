using UnityEngine;

namespace DungeonSurvivor.Enemies
{
    public abstract class EnemyConfig : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Enemy";
        public bool isBoss = false;

        [Header("Stats")]
        public float health = 30f;
        public float moveSpeed = 4f;
        public float turnSpeed = 540f;
        public int essenceReward = 5;

        [Header("Death")]
        public float corpseDuration = 3f;

        [Header("Sounds")]
        public DungeonSurvivor.Audio.EnemySoundSet sounds = new DungeonSurvivor.Audio.EnemySoundSet();
    }
}
