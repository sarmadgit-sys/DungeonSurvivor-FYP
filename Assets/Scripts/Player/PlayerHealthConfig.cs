using UnityEngine;

namespace DungeonSurvivor.Player
{
    [CreateAssetMenu(fileName = "PlayerHealthConfig", menuName = "Dungeon Survivor/Player Health Config")]
    public class PlayerHealthConfig : ScriptableObject
    {
        public float maxHealth = 100f;
    }
}
