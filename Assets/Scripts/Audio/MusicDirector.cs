using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonSurvivor.Enemies;
using DungeonSurvivor.Player;
using DungeonSurvivor.UI;
using DungeonSurvivor.Waves;

namespace DungeonSurvivor.Audio
{
    public class MusicDirector : MonoBehaviour
    {
        private const float BossDeathFade = 4f;
        private const float StingFade = 1.5f;

        private static MusicDirector instance;

        private WaveManager waveManager;
        private PlayerHealth playerHealth;
        private Enemy currentBoss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null)
            {
                return;
            }

            GameObject go = new GameObject("MusicDirector");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicDirector>();
            instance.HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Unhook();
        }

        private static SoundLibrary Lib => AudioManager.Library;

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Unhook();
            if (Lib == null)
            {
                return;
            }

            waveManager = FindAnyObjectByType<WaveManager>();
            if (waveManager != null)
            {
                AudioManager.PlayMusic(Lib.musicWaves);
                AudioManager.PlayAmbience(Lib.ambienceArena);
                waveManager.OnWaveStarted += HandleWaveStarted;
                waveManager.OnBossSpawned += HandleBossSpawned;
                waveManager.OnAllWavesCleared += HandleAllCleared;

                playerHealth = FindAnyObjectByType<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.OnDied += HandlePlayerDied;
                }
                return;
            }

            if (FindAnyObjectByType<MainMenuUI>() != null)
            {
                AudioManager.PlayMusic(Lib.musicMainMenu);
                AudioManager.PlayAmbience(null);
                return;
            }

            AudioManager.PlayMusic(Lib.musicHub);
            AudioManager.PlayAmbience(Lib.ambienceHub);
        }

        private void Unhook()
        {
            if (waveManager != null)
            {
                waveManager.OnWaveStarted -= HandleWaveStarted;
                waveManager.OnBossSpawned -= HandleBossSpawned;
                waveManager.OnAllWavesCleared -= HandleAllCleared;
                waveManager = null;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied -= HandlePlayerDied;
                playerHealth = null;
            }

            if (currentBoss != null)
            {
                currentBoss.OnDeath -= HandleBossDied;
                currentBoss = null;
            }
        }

        private void HandleWaveStarted(int wave)
        {
            if (currentBoss == null)
            {
                AudioManager.PlayMusic(Lib.musicWaves);
            }
        }

        private void HandleBossSpawned(Enemy boss)
        {
            currentBoss = boss;
            boss.OnDeath += HandleBossDied;

            SoundCue track = boss.Sounds != null && boss.Sounds.bossMusic != null ? boss.Sounds.bossMusic : Lib.musicBoss;
            AudioManager.PlayMusic(track, 1f);
        }

        private void HandleBossDied(Enemy boss)
        {
            boss.OnDeath -= HandleBossDied;
            currentBoss = null;
            AudioManager.StopMusic(BossDeathFade);
        }

        private void HandleAllCleared()
        {
            AudioManager.StopMusic(StingFade);
            AudioManager.Play(Lib.stingVictory);
        }

        private void HandlePlayerDied()
        {
            AudioManager.StopMusic(StingFade);
            AudioManager.Play(Lib.stingGameOver);
        }
    }
}
