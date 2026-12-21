using System;
using UnityEngine;

namespace DungeonSurvivor.Waves
{
    [RequireComponent(typeof(AudioSource))]
    public class ShopCountdown : MonoBehaviour
    {
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private ShopCountdownConfig config;

        public event Action<int, bool> OnThump;

        private AudioSource audioSource;
        private int lastSecond = -1;
        private int firstSecond = -1;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        private void Update()
        {
            if (waveManager == null || !waveManager.IsShopTimerActive)
            {
                lastSecond = -1;
                firstSecond = -1;
                return;
            }

            int second = Mathf.CeilToInt(waveManager.ShopTimeRemaining);
            if (second == lastSecond)
            {
                return;
            }

            if (firstSecond < 0)
            {
                firstSecond = second;
            }
            lastSecond = second;

            if (second <= 0 || second == firstSecond)
            {
                return;
            }

            bool urgent = second <= config.everySecondFrom;
            bool onBeat = config.thumpEverySeconds > 0 && second % config.thumpEverySeconds == 0;

            if (urgent || onBeat)
            {
                Thump(second, urgent);
            }
        }

        private void Thump(int second, bool urgent)
        {
            if (config.thumpSound != null)
            {
                audioSource.pitch = urgent ? config.urgentPitch : 1f;
                audioSource.PlayOneShot(config.thumpSound, config.volume * Core.GameSettings.SfxVolume);
            }

            OnThump?.Invoke(second, urgent);
        }
    }
}
