using UnityEngine;
using DungeonSurvivor.Enemies;

namespace DungeonSurvivor.Waves
{
    [System.Serializable]
    public class WaveDefinition
    {
        public int goblinCount = 2;
        public int archerCount = 0;
        public int assassinCount = 0;

        public Enemy boss;
    }

    [CreateAssetMenu(fileName = "WaveManagerConfig", menuName = "Dungeon Survivor/Wave Manager Config")]
    public class WaveManagerConfig : ScriptableObject
    {
        [Header("Shop Phase")]
        public float shopTimerDuration = 30f;
        public float skipZoneSecondsLeft = 5f;

        public float roomStartDelay = 8f;

        [Header("Essence")]
        public int waveClearBonus = 20;
        public float bossPrepBonusMultiplier = 2f;

        [Header("Room scaling")]
        public float healthPerRoom = 0.2f;
        public float damagePerRoom = 0.1f;

        [Header("Spawning")]
        public float spawnRadius = 4f;

        public float minSpawnDistance = 15f;
        public float maxSpawnDistance = 50f;

        public float bossSpawnDistance = 22f;
    }
}
