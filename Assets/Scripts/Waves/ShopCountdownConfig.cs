using UnityEngine;

namespace DungeonSurvivor.Waves
{
    [CreateAssetMenu(fileName = "ShopCountdownConfig", menuName = "Dungeon Survivor/Shop Countdown Config")]
    public class ShopCountdownConfig : ScriptableObject
    {
        [Header("When it thumps")]
        public int thumpEverySeconds = 5;
        public int everySecondFrom = 5;

        [Header("Sound")]
        public AudioClip thumpSound;
        [Range(0f, 1f)] public float volume = 0.8f;
        public float urgentPitch = 1.25f;
    }
}
