using UnityEngine;

namespace DungeonSurvivor.Combat
{
    [CreateAssetMenu(fileName = "ChargeMeterConfig", menuName = "Dungeon Survivor/Charge Meter Config")]
    public class ChargeMeterConfig : ScriptableObject
    {
        [Header("Charge Meter")]

        public int maxSlots = 6;

        public int hitsPerSlot = 3;
    }
}
