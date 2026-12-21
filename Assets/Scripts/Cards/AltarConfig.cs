using UnityEngine;

namespace DungeonSurvivor.Cards
{
    [CreateAssetMenu(fileName = "AltarConfig", menuName = "Dungeon Survivor/Altar Config")]
    public class AltarConfig : ScriptableObject
    {
        public CardDefinition[] cardPool;

        public CardEconomyConfig economy;

        public int drawCount = 3;
    }
}
