using UnityEngine;

namespace DungeonSurvivor.Waves
{
    [System.Serializable]
    public class RoomWaves
    {
        public string label = "Room";

        public WaveDefinition[] waves = new WaveDefinition[0];

        public float bossHealthMultiplier = 1f;
        public float bossDamageMultiplier = 1f;
    }

    [CreateAssetMenu(fileName = "RunLayout", menuName = "Dungeon Survivor/Run Layout")]
    public class RunLayout : ScriptableObject
    {
        public RoomWaves[] rooms = new RoomWaves[0];
    }
}
