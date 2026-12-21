using System.Collections.Generic;
using UnityEngine;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Audio
{
    public class AudioManager : MonoBehaviour
    {
        private const int PoolSize = 24;
        private const float DefaultMusicFade = 1.5f;

        private static AudioManager instance;

        private SoundLibrary library;
        private readonly List<AudioSource> pool = new List<AudioSource>();
        private int nextPoolIndex;

        private readonly Dictionary<SoundCue, float> lastPlayTime = new Dictionary<SoundCue, float>();

        private AudioSource musicA;
        private AudioSource musicB;
        private AudioSource activeMusic;
        private SoundCue activeMusicCue;
        private SoundCue fadingMusicCue;
        private float musicFadeSpeed = 1f;
        private AudioSource ambienceSource;
        private SoundCue ambienceCue;
        private float ambienceLevel;
        private float activeMusicLevel;
        private float fadingMusicLevel;

        public static SoundLibrary Library => instance != null ? instance.library : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null)
            {
                return;
            }

            GameObject go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            library = Resources.Load<SoundLibrary>("SoundLibrary");
            if (library == null)
            {
                Debug.LogWarning("[AudioManager] No SoundLibrary in a Resources folder - the game will be silent.", this);
            }

            for (int i = 0; i < PoolSize; i++)
            {
                pool.Add(CreateSource("Sfx " + i));
            }

            musicA = CreateSource("Music A");
            musicB = CreateSource("Music B");
            activeMusic = musicA;
            ambienceSource = CreateSource("Ambience");

            GameSettings.OnVolumesChanged += ApplyMusicVolume;
        }

        private void OnDestroy()
        {
            GameSettings.OnVolumesChanged -= ApplyMusicVolume;
            if (instance == this)
            {
                instance = null;
            }
        }

        private AudioSource CreateSource(string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(transform);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        public static float CategoryVolume(SoundCategory category)
        {
            switch (category)
            {
                case SoundCategory.Music: return GameSettings.MusicVolume;
                case SoundCategory.Ambient: return GameSettings.AmbientVolume;
                default: return GameSettings.SfxVolume;
            }
        }

        public static void Play(SoundCue cue)
        {
            if (instance != null)
            {
                instance.PlayInternal(cue, Vector3.zero, false, 1f);
            }
        }

        public static void Play(SoundCue cue, Vector3 position, float volumeScale = 1f)
        {
            if (instance != null)
            {
                instance.PlayInternal(cue, position, true, volumeScale);
            }
        }

        private void PlayInternal(SoundCue cue, Vector3 position, bool hasPosition, float volumeScale)
        {
            if (cue == null || !cue.HasClips)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (lastPlayTime.TryGetValue(cue, out float last) && now - last < cue.minInterval)
            {
                return;
            }
            lastPlayTime[cue] = now;

            AudioSource source = TakeSource();
            bool positional = cue.positional && hasPosition;

            source.transform.position = positional ? position : Vector3.zero;
            source.spatialBlend = positional ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = cue.maxDistance;
            source.pitch = Random.Range(cue.pitchMin, cue.pitchMax);
            source.loop = false;
            source.clip = cue.PickClip();
            source.volume = cue.volume * volumeScale * CategoryVolume(cue.category);
            source.Play();
        }

        private AudioSource TakeSource()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                int index = (nextPoolIndex + i) % pool.Count;
                if (!pool[index].isPlaying)
                {
                    nextPoolIndex = (index + 1) % pool.Count;
                    return pool[index];
                }
            }

            AudioSource oldest = pool[nextPoolIndex];
            nextPoolIndex = (nextPoolIndex + 1) % pool.Count;
            oldest.Stop();
            return oldest;
        }

        public static void PlayMusic(SoundCue cue, float fadeSeconds = DefaultMusicFade)
        {
            if (instance != null)
            {
                instance.PlayMusicInternal(cue, fadeSeconds);
            }
        }

        public static void StopMusic(float fadeSeconds = DefaultMusicFade)
        {
            PlayMusic(null, fadeSeconds);
        }

        private void PlayMusicInternal(SoundCue cue, float fadeSeconds)
        {
            if (cue != null && !cue.HasClips)
            {
                cue = null;
            }

            if (cue == activeMusicCue)
            {
                return;
            }

            AudioSource outgoing = activeMusic;
            AudioSource incoming = activeMusic == musicA ? musicB : musicA;

            fadingMusicCue = activeMusicCue;
            fadingMusicLevel = activeMusicLevel;
            activeMusic = incoming;
            activeMusicCue = cue;
            activeMusicLevel = 0f;
            musicFadeSpeed = fadeSeconds > 0f ? 1f / fadeSeconds : 1000f;

            incoming.Stop();
            if (cue != null)
            {
                incoming.clip = cue.PickClip();
                incoming.loop = cue.loop;
                incoming.spatialBlend = 0f;
                incoming.pitch = 1f;
                incoming.volume = 0f;
                incoming.Play();
            }

            if (outgoing.clip == null)
            {
                fadingMusicLevel = 0f;
            }
        }

        public static void PlayAmbience(SoundCue cue)
        {
            if (instance == null) return;
            if (cue != null && !cue.HasClips) cue = null;
            if (cue == instance.ambienceCue) return;
            instance.ambienceCue = cue;
        }

        private void UpdateAmbience(float step)
        {
            bool wrongClip = ambienceSource.isPlaying && (ambienceCue == null || !System.Array.Exists(ambienceCue.clips, c => c == ambienceSource.clip));
            float target = ambienceCue != null && !wrongClip ? 1f : 0f;
            ambienceLevel = Mathf.MoveTowards(ambienceLevel, target, step);

            if (ambienceLevel <= 0f)
            {
                ambienceSource.Stop();
                if (ambienceCue != null)
                {
                    ambienceSource.clip = ambienceCue.PickClip();
                    ambienceSource.loop = true;
                    ambienceSource.spatialBlend = 0f;
                    ambienceSource.Play();
                }
            }

            ambienceSource.volume = ambienceCue == null ? 0f
                : ambienceCue.volume * CategoryVolume(ambienceCue.category) * ambienceLevel;
        }

        private void Update()
        {
            float step = musicFadeSpeed * Time.unscaledDeltaTime;
            activeMusicLevel = Mathf.MoveTowards(activeMusicLevel, activeMusicCue != null ? 1f : 0f, step);
            fadingMusicLevel = Mathf.MoveTowards(fadingMusicLevel, 0f, step);
            ApplyMusicVolume();
            UpdateAmbience(Time.unscaledDeltaTime / 2f);

            AudioSource fading = activeMusic == musicA ? musicB : musicA;
            if (fadingMusicLevel <= 0f && fading.isPlaying)
            {
                fading.Stop();
                fadingMusicCue = null;
            }
        }

        private void ApplyMusicVolume()
        {
            AudioSource fading = activeMusic == musicA ? musicB : musicA;
            activeMusic.volume = MusicLevel(activeMusicCue) * activeMusicLevel;
            fading.volume = MusicLevel(fadingMusicCue) * fadingMusicLevel;
        }

        private static float MusicLevel(SoundCue cue)
        {
            return cue == null ? 0f : cue.volume * CategoryVolume(cue.category);
        }
    }
}
