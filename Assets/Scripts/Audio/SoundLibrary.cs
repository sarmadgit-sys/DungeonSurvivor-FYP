using UnityEngine;

namespace DungeonSurvivor.Audio
{
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Dungeon Survivor/Audio/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Header("Player movement")]
        public SoundCue footstep;
        [Tooltip("Metres walked between two footstep sounds.")]
        public float footstepStride = 2.2f;
        public SoundCue jump;
        public SoundCue land;
        [Tooltip("Only play the landing sound after being in the air at least this long (seconds).")]
        public float landMinAirTime = 0.35f;
        public SoundCue dash;

        [Header("Player combat")]
        public SoundCue swordSwing;
        public SoundCue swordHit;
        [Tooltip("Used by any gun whose GunConfig has no fire sound of its own.")]
        public SoundCue defaultGunShot;
        public SoundCue meterSlotFilled;
        public SoundCue meterFull;

        [Header("Player health")]
        public SoundCue playerHurt;
        public SoundCue playerHurtVoice;
        public SoundCue playerDeath;

        [Header("UI")]
        public SoundCue uiMove;
        public SoundCue uiConfirm;
        public SoundCue uiAdjust;
        public SoundCue altarOpen;
        public SoundCue cardBrowse;
        public SoundCue cardReroll;
        public SoundCue cardBought;
        public SoundCue cardDenied;

        [Header("Game flow")]
        public SoundCue portalEnter;

        [Header("Ambience (loops under the music, Ambient slider)")]
        public SoundCue ambienceArena;
        public SoundCue ambienceHub;

        [Header("Music (boss tracks live in each boss config's Sounds)")]
        public SoundCue musicMainMenu;
        public SoundCue musicHub;
        public SoundCue musicWaves;
        public SoundCue musicBoss;
        public SoundCue stingVictory;
        public SoundCue stingGameOver;
    }
}
