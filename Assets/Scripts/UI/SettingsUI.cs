using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class SettingsUI : MonoBehaviour
    {
        private const int SliderKeyboardSteps = 20;

        private VisualElement root;
        private Label fullscreenValue;
        private Label resolutionValue;
        private Label qualityValue;
        private Slider masterVolumeSlider;
        private Label masterVolumeValue;
        private Slider musicVolumeSlider;
        private Slider sfxVolumeSlider;
        private Slider ambientVolumeSlider;
        private Slider mouseSensitivitySlider;
        private Label mouseSensitivityValue;

        private MenuNavigator navigator = new MenuNavigator();
        private UIDocument document;
        private VisualElement art;
        private string currentArtClass;

        private readonly List<Vector2Int> resolutionOptions = new List<Vector2Int>();
        private int resolutionIndex;
        private bool isFullscreen;

        private Action onBack;
        private bool isOpen;
        private int openedFrame = -1;
        private int closedFrame = -1;

        public bool IsOpen => isOpen;

        public bool OwnsEscapeThisFrame => isOpen || closedFrame == Time.frameCount;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();
            Close();
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            navigator = new MenuNavigator();

            fullscreenValue = root.Q<Label>("FullscreenValue");
            resolutionValue = root.Q<Label>("ResolutionValue");
            qualityValue = root.Q<Label>("QualityValue");
            masterVolumeSlider = root.Q<Slider>("MasterVolumeSlider");
            masterVolumeValue = root.Q<Label>("MasterVolumeValue");
            musicVolumeSlider = root.Q<Slider>("MusicVolumeSlider");
            sfxVolumeSlider = root.Q<Slider>("SfxVolumeSlider");
            ambientVolumeSlider = root.Q<Slider>("AmbientVolumeSlider");
            mouseSensitivitySlider = root.Q<Slider>("MouseSensitivitySlider");
            mouseSensitivityValue = root.Q<Label>("MouseSensitivityValue");

            art = root.Q("SettingsArt");

            PopulateResolutions();
            RegisterCallbacks();
            BuildNavigation();
            navigator.AttachScrollView(root.Q<ScrollView>("SettingsScroll"));
        }

        private void HandleTreeRebuilt()
        {
            BindUi();

            if (isOpen)
            {
                Open(onBack, currentArtClass ?? "ds-art-left");
            }
            else
            {
                root.style.display = DisplayStyle.None;
            }
        }

        private void PopulateResolutions()
        {
            resolutionOptions.Clear();

            foreach (Resolution res in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(res.width, res.height);
                if (!resolutionOptions.Contains(size))
                {
                    resolutionOptions.Add(size);
                }
            }
        }

        private void RegisterCallbacks()
        {
            foreach (Slider slider in root.Query<Slider>().ToList())
            {
                slider.fill = true;
                slider.focusable = false;
            }

            masterVolumeSlider.RegisterValueChangedCallback(evt =>
            {
                GameSettings.MasterVolume = evt.newValue;
                masterVolumeValue.text = Mathf.RoundToInt(evt.newValue * 100f) + "%";
            });

            WireVolumeSlider(musicVolumeSlider, "MusicVolumeValue", v => GameSettings.MusicVolume = v);
            WireVolumeSlider(sfxVolumeSlider, "SfxVolumeValue", v => GameSettings.SfxVolume = v);
            WireVolumeSlider(ambientVolumeSlider, "AmbientVolumeValue", v => GameSettings.AmbientVolume = v);

            mouseSensitivitySlider.RegisterValueChangedCallback(evt =>
            {
                GameSettings.MouseSensitivityMultiplier = evt.newValue;
                mouseSensitivityValue.text = evt.newValue.ToString("F2") + "x";
            });

            WireSelectorButtons("Fullscreen", direction => ToggleFullscreen());
            WireSelectorButtons("Resolution", StepResolution);
            WireSelectorButtons("Quality", StepQuality);
        }

        private void WireVolumeSlider(Slider slider, string valueLabelName, Action<float> store)
        {
            Label valueLabel = root.Q<Label>(valueLabelName);
            slider.RegisterValueChangedCallback(evt =>
            {
                store(evt.newValue);
                valueLabel.text = Mathf.RoundToInt(evt.newValue * 100f) + "%";
            });
        }

        private static void ShowVolume(Slider slider, float value)
        {
            slider.SetValueWithoutNotify(value);
            Label valueLabel = slider.parent.Q<Label>(className: "ds-value");
            if (valueLabel != null)
            {
                valueLabel.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void WireSelectorButtons(string key, Action<int> step)
        {
            Button prev = root.Q<Button>(key + "Prev");
            Button next = root.Q<Button>(key + "Next");
            prev.focusable = false;
            next.focusable = false;
            prev.clicked += () => step(-1);
            next.clicked += () => step(1);
        }

        private void BuildNavigation()
        {
            navigator.AddRow(root.Q("FullscreenRow"), null, direction => ToggleFullscreen());
            navigator.AddRow(root.Q("ResolutionRow"), null, StepResolution);
            navigator.AddRow(root.Q("QualityRow"), null, StepQuality);
            navigator.AddRow(root.Q("MasterVolumeRow"), null, direction => StepSlider(masterVolumeSlider, direction));

            navigator.AddRow(root.Q("AmbientVolumeRow"), null, direction => StepSlider(ambientVolumeSlider, direction));

            VisualElement voiceRow = root.Q("VoiceVolumeRow");
            voiceRow.SetEnabled(false);
            voiceRow.Q<Slider>().SetValueWithoutNotify(1f);
            navigator.AddRow(voiceRow, null);

            navigator.AddRow(root.Q("MusicVolumeRow"), null, direction => StepSlider(musicVolumeSlider, direction));
            navigator.AddRow(root.Q("SfxVolumeRow"), null, direction => StepSlider(sfxVolumeSlider, direction));

            navigator.AddRow(root.Q("MouseSensitivityRow"), null, direction => StepSlider(mouseSensitivitySlider, direction));
            navigator.AddRow(root.Q("BackRow"), HandleBack);
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                HandleTreeRebuilt();
            }

            if (!isOpen)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Time.frameCount > openedFrame)
            {
                HandleBack();
                return;
            }

            navigator.HandleKeyboard();
        }

        private void ToggleFullscreen()
        {
            isFullscreen = !isFullscreen;
            GameSettings.Fullscreen = isFullscreen;
            GameSettings.Save();
            fullscreenValue.text = isFullscreen ? "On" : "Off";
        }

        private void StepResolution(int direction)
        {
            if (resolutionOptions.Count == 0)
            {
                return;
            }

            int newIndex = Mathf.Clamp(resolutionIndex + direction, 0, resolutionOptions.Count - 1);
            if (newIndex == resolutionIndex)
            {
                return;
            }

            resolutionIndex = newIndex;
            Vector2Int size = resolutionOptions[resolutionIndex];
            Screen.SetResolution(size.x, size.y, Screen.fullScreen);
            resolutionValue.text = size.x + " x " + size.y;
        }

        private void StepQuality(int direction)
        {
            int count = QualitySettings.names.Length;
            int newIndex = Mathf.Clamp(QualitySettings.GetQualityLevel() + direction, 0, count - 1);

            GameSettings.QualityLevel = newIndex;
            GameSettings.Save();
            qualityValue.text = QualitySettings.names[newIndex];
        }

        private void StepSlider(Slider slider, int direction)
        {
            float step = (slider.highValue - slider.lowValue) / SliderKeyboardSteps;

            slider.value = Mathf.Clamp(slider.value + direction * step, slider.lowValue, slider.highValue);
        }

        private void HandleBack()
        {
            GameSettings.Save();

            Close();

            Action callback = onBack;
            onBack = null;
            callback?.Invoke();
        }

        private int FindCurrentResolutionIndex()
        {
            int index = resolutionOptions.IndexOf(new Vector2Int(Screen.width, Screen.height));
            if (index >= 0)
            {
                return index;
            }

            index = resolutionOptions.IndexOf(
                new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));
            if (index >= 0)
            {
                return index;
            }

            int bestIndex = 0;
            long bestDifference = long.MaxValue;
            long currentPixels = (long)Screen.width * Screen.height;

            for (int i = 0; i < resolutionOptions.Count; i++)
            {
                long pixels = (long)resolutionOptions[i].x * resolutionOptions[i].y;
                long difference = Math.Abs(pixels - currentPixels);
                if (difference < bestDifference)
                {
                    bestDifference = difference;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        public void Open(Action onBackCallback, string artClass = "ds-art-left")
        {
            onBack = onBackCallback;

            if (currentArtClass != null)
            {
                art.RemoveFromClassList(currentArtClass);
            }

            art.RemoveFromClassList("ds-art-left");
            currentArtClass = artClass;
            art.AddToClassList(artClass);
            openedFrame = Time.frameCount;

            isFullscreen = Screen.fullScreen;
            fullscreenValue.text = isFullscreen ? "On" : "Off";

            resolutionIndex = FindCurrentResolutionIndex();
            if (resolutionOptions.Count > 0)
            {
                Vector2Int size = resolutionOptions[resolutionIndex];
                resolutionValue.text = size.x + " x " + size.y;
            }

            qualityValue.text = QualitySettings.names[QualitySettings.GetQualityLevel()];

            masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            masterVolumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";

            ShowVolume(musicVolumeSlider, GameSettings.MusicVolume);
            ShowVolume(sfxVolumeSlider, GameSettings.SfxVolume);
            ShowVolume(ambientVolumeSlider, GameSettings.AmbientVolume);

            mouseSensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivityMultiplier);
            mouseSensitivityValue.text = GameSettings.MouseSensitivityMultiplier.ToString("F2") + "x";

            root.style.display = DisplayStyle.Flex;
            navigator.Activate();

            if (!isOpen)
            {
                isOpen = true;
                UiCursor.RequestVisible();
            }
        }

        public void Close()
        {
            root.style.display = DisplayStyle.None;

            if (isOpen)
            {
                isOpen = false;
                closedFrame = Time.frameCount;
                UiCursor.ReleaseVisible();
            }
        }
    }
}
