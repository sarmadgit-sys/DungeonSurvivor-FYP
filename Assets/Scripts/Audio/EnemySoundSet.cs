using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor.Audio
{
    [Serializable]
    public class EnemySoundSet
    {
        [Tooltip("Plays once when the enemy appears (bosses: their entrance).")]
        public SoundCue spawn;
        public SoundCue hurt;
        public SoundCue death;

        [Tooltip("Plays this long after death (Cinder Elemental's death blast). 0 = never.")]
        public SoundCue deathLate;
        public float deathLateDelay = 1.5f;

        [Tooltip("Played every 'footstepStride' metres walked.")]
        public SoundCue footstep;
        public float footstepStride = 1.8f;

        [Tooltip("Loops quietly around the enemy while it's alive (breathing, fire crackle).")]
        public SoundCue idleLoop;

        [Tooltip("Sounds tied to attacks, matched by the attack's animation state name.")]
        public List<AttackSound> attacks = new List<AttackSound>();

        [Tooltip("Bosses only: the music that plays during this fight.")]
        public SoundCue bossMusic;
    }

    [Serializable]
    public class AttackSound
    {
        [Tooltip("Exactly as in the config's attack list, e.g. FungalOgre_ClubSmashCombo.")]
        public string animationState;
        public SoundCue cue;

        [Tooltip("Seconds after the attack starts. One entry per play: a 3-hit combo can list 3 times. Empty = once, at the start.")]
        public float[] delays = new float[0];
    }
}
