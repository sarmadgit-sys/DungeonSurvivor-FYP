using UnityEngine;

namespace DungeonSurvivor.Audio
{
    [CreateAssetMenu(fileName = "NewSoundCue", menuName = "Dungeon Survivor/Audio/Sound Cue")]
    public class SoundCue : ScriptableObject
    {
        [Tooltip("One is picked at random each time the cue plays. Empty = the cue is silent (safe).")]
        public AudioClip[] clips;

        public SoundCategory category = SoundCategory.Sfx;

        [Range(0f, 1f)] public float volume = 1f;

        [Tooltip("Random pitch between these two each play. 1 = unchanged.")]
        public float pitchMin = 0.95f;
        public float pitchMax = 1.05f;

        [Tooltip("Off = 2D, same loudness everywhere (UI, the player's own sounds, music). " +
                 "On = 3D, comes from a point in the world and gets quieter with distance (enemies).")]
        public bool positional = false;

        [Tooltip("3D only: beyond this distance (metres) the sound can't be heard.")]
        public float maxDistance = 30f;

        [Tooltip("Music/ambience: keep repeating until told to stop.")]
        public bool loop = false;

        [Tooltip("Ignore new plays of this cue for this many seconds after one starts " +
                 "(stops 5 sword hits on the same frame from stacking into one loud blast).")]
        public float minInterval = 0.03f;

        public bool HasClips => clips != null && clips.Length > 0;

        public AudioClip PickClip()
        {
            return HasClips ? clips[Random.Range(0, clips.Length)] : null;
        }
    }
}
