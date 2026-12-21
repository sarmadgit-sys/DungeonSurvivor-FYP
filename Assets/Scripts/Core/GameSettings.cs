using UnityEngine;

namespace DungeonSurvivor.Core
{
    public static class GameSettings
    {
        private const string MasterVolumeKey = "DS_MasterVolume";
        private const string MusicVolumeKey = "DS_MusicVolume";
        private const string SfxVolumeKey = "DS_SfxVolume";
        private const string AmbientVolumeKey = "DS_AmbientVolume";
        private const string MouseSensitivityKey = "DS_MouseSensitivity";
        private const string QualityLevelKey = "DS_QualityLevel";
        private const string FullscreenKey = "DS_Fullscreen";

        public const float MinMouseSensitivity = 0.25f;
        public const float MaxMouseSensitivity = 3f;

        private static bool isInitialised;

        private static float masterVolume = 1f;
        private static float mouseSensitivityMultiplier = 1f;
        private static float musicVolume = 1f;
        private static float sfxVolume = 1f;
        private static float ambientVolume = 1f;

        public static event System.Action OnVolumesChanged;

        public static float MusicVolume
        {
            get { EnsureInitialised(); return musicVolume; }
            set { EnsureInitialised(); musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume); OnVolumesChanged?.Invoke(); }
        }

        public static float SfxVolume
        {
            get { EnsureInitialised(); return sfxVolume; }
            set { EnsureInitialised(); sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume); OnVolumesChanged?.Invoke(); }
        }

        public static float AmbientVolume
        {
            get { EnsureInitialised(); return ambientVolume; }
            set { EnsureInitialised(); ambientVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(AmbientVolumeKey, ambientVolume); OnVolumesChanged?.Invoke(); }
        }

        public static float MasterVolume
        {
            get { EnsureInitialised(); return masterVolume; }
            set
            {
                EnsureInitialised();
                masterVolume = Mathf.Clamp01(value);
                AudioListener.volume = masterVolume;
                PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
            }
        }

        public static float MouseSensitivityMultiplier
        {
            get { EnsureInitialised(); return mouseSensitivityMultiplier; }
            set
            {
                EnsureInitialised();
                mouseSensitivityMultiplier = Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
                PlayerPrefs.SetFloat(MouseSensitivityKey, mouseSensitivityMultiplier);
            }
        }

        public static int QualityLevel
        {
            get { EnsureInitialised(); return QualitySettings.GetQualityLevel(); }
            set
            {
                EnsureInitialised();
                int clamped = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);

                QualitySettings.SetQualityLevel(clamped, false);
                PlayerPrefs.SetInt(QualityLevelKey, clamped);
            }
        }

        public static bool Fullscreen
        {
            get { EnsureInitialised(); return Screen.fullScreen; }
            set
            {
                EnsureInitialised();
                Screen.fullScreen = value;
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void LoadAndApply()
        {
            masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
            mouseSensitivityMultiplier = PlayerPrefs.GetFloat(MouseSensitivityKey, 1f);
            musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
            sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
            ambientVolume = PlayerPrefs.GetFloat(AmbientVolumeKey, 1f);

            AudioListener.volume = masterVolume;

            if (PlayerPrefs.HasKey(QualityLevelKey))
            {
                int level = Mathf.Clamp(PlayerPrefs.GetInt(QualityLevelKey), 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(level, false);
            }

            if (PlayerPrefs.HasKey(FullscreenKey))
            {
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
            }

            isInitialised = true;
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        private static void EnsureInitialised()
        {
            if (!isInitialised)
            {
                LoadAndApply();
            }
        }
    }
}
