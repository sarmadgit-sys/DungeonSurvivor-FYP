using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using DungeonSurvivor.Core;
using DungeonSurvivor.Cards;
using DungeonSurvivor.Combat;
using DungeonSurvivor.Player;
using DungeonSurvivor.Waves;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private SettingsUI settingsUI;
        [SerializeField] private WaveManager waveManager;

        private VisualElement root;
        private VisualElement mainPanel;
        private VisualElement progressPanel;
        private VisualElement guidePanel;

        private Label progressWave;
        private Label progressEnemies;
        private Label progressHealth;
        private Label progressEssence;
        private Label progressCharge;
        private Label progressMelee;
        private Label progressDash;

        private PlayerHealth playerHealth;
        private ChargeMeter chargeMeter;
        private EssenceWallet essenceWallet;
        private PlayerStatModifiers statModifiers;

        private bool isPaused;

        private MenuNavigator mainNavigator;
        private MenuNavigator progressNavigator;
        private MenuNavigator guideNavigator;
        private UIDocument document;
        private MenuNavigator activeNavigator;

        private VisualElement art;
        private string currentArtClass;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerHealth = playerGo.GetComponent<PlayerHealth>();
                chargeMeter = playerGo.GetComponent<ChargeMeter>();
                essenceWallet = playerGo.GetComponent<EssenceWallet>();
                statModifiers = playerGo.GetComponent<PlayerStatModifiers>();
            }

            root.style.display = DisplayStyle.None;
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            mainNavigator = new MenuNavigator();
            progressNavigator = new MenuNavigator();
            guideNavigator = new MenuNavigator();
            currentArtClass = null;

            mainPanel = root.Q<VisualElement>("PauseMainPanel");
            progressPanel = root.Q<VisualElement>("ProgressPanel");
            guidePanel = root.Q<VisualElement>("GuidePanel");

            progressWave = root.Q<Label>("ProgressWave");
            progressEnemies = root.Q<Label>("ProgressEnemies");
            progressHealth = root.Q<Label>("ProgressHealth");
            progressEssence = root.Q<Label>("ProgressEssence");
            progressCharge = root.Q<Label>("ProgressCharge");
            progressMelee = root.Q<Label>("ProgressMelee");
            progressDash = root.Q<Label>("ProgressDash");

            mainNavigator.AddRow(root.Q("ResumeRow"), Resume);
            mainNavigator.AddRow(root.Q("ProgressRow"), ShowProgress);
            mainNavigator.AddRow(root.Q("GuideRow"), ShowGuide);
            mainNavigator.AddRow(root.Q("SettingsRow"), ShowSettings);
            mainNavigator.AddRow(root.Q("QuitRow"), QuitToMainMenu);
            progressNavigator.AddRow(root.Q("ProgressBackRow"), ShowMainPanel);
            guideNavigator.AddRow(root.Q("GuideBackRow"), ShowMainPanel);
            guideNavigator.AttachScrollView(root.Q<ScrollView>("GuideScroll"));

            art = root.Q("PauseArt");
        }

        private void HandleTreeRebuilt()
        {
            BindUi();

            bool settingsOnTop = settingsUI != null && settingsUI.IsOpen;
            if (isPaused && !settingsOnTop)
            {
                root.style.display = DisplayStyle.Flex;
                ShowMainPanel();
            }
            else
            {
                root.style.display = DisplayStyle.None;
            }
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                HandleTreeRebuilt();
            }

            if (Keyboard.current == null)
            {
                return;
            }

            if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                bool settingsOnTop = settingsUI != null && settingsUI.IsOpen;
                if (isPaused && !settingsOnTop && activeNavigator != null)
                {
                    activeNavigator.HandleKeyboard();
                }

                return;
            }

            if ((playerHealth != null && playerHealth.IsDead) || VictoryUI.IsShowing || DialogueUI.BlocksEscape)
            {
                return;
            }

            HandleEscapePressed();
        }

        private void HandleEscapePressed()
        {
            if (!isPaused)
            {
                Pause();
                return;
            }

            if (settingsUI != null && settingsUI.OwnsEscapeThisFrame)
            {
                return;
            }

            if (progressPanel.style.display == DisplayStyle.Flex || guidePanel.style.display == DisplayStyle.Flex)
            {
                ShowMainPanel();
                return;
            }

            Resume();
        }

        private void Pause()
        {
            isPaused = true;

            Time.timeScale = 0f;
            GameplayInputLock.Lock();
            UiCursor.RequestVisible();

            root.style.display = DisplayStyle.Flex;
            ShowMainPanel();
        }

        private void Resume()
        {
            if (!isPaused)
            {
                return;
            }

            isPaused = false;

            Time.timeScale = 1f;
            GameplayInputLock.Unlock();
            UiCursor.ReleaseVisible();

            root.style.display = DisplayStyle.None;
        }

        private void ShowMainPanel()
        {
            mainPanel.style.display = DisplayStyle.Flex;
            progressPanel.style.display = DisplayStyle.None;
            guidePanel.style.display = DisplayStyle.None;
            SetArt("ds-art-front");
            SetActiveNavigator(mainNavigator);
        }

        private void ShowProgress()
        {
            RefreshProgress();
            mainPanel.style.display = DisplayStyle.None;
            progressPanel.style.display = DisplayStyle.Flex;
            guidePanel.style.display = DisplayStyle.None;
            SetArt("ds-art-right");
            SetActiveNavigator(progressNavigator);
        }

        private void ShowGuide()
        {
            mainPanel.style.display = DisplayStyle.None;
            progressPanel.style.display = DisplayStyle.None;
            guidePanel.style.display = DisplayStyle.Flex;
            SetArt("ds-art-shoulder");
            SetActiveNavigator(guideNavigator);
        }

        private void SetArt(string artClass)
        {
            if (currentArtClass != null)
            {
                art.RemoveFromClassList(currentArtClass);
            }

            currentArtClass = artClass;
            art.AddToClassList(artClass);
        }

        private void SetActiveNavigator(MenuNavigator navigator)
        {
            activeNavigator = navigator;
            activeNavigator.Activate();
        }

        private void ShowSettings()
        {
            if (settingsUI == null)
            {
                return;
            }

            root.style.display = DisplayStyle.None;
            settingsUI.Open(ReturnFromSettings);
        }

        private void ReturnFromSettings()
        {
            root.style.display = DisplayStyle.Flex;
            ShowMainPanel();
        }

        private void RefreshProgress()
        {
            if (waveManager != null)
            {
                string room = waveManager.TotalRooms > 1 ? "Room " + waveManager.CurrentRoomNumber + " / " + waveManager.TotalRooms + ", " : "";
                progressWave.text = room + "Wave: " + waveManager.CurrentWaveNumber + " / " + waveManager.TotalWaves;
                progressEnemies.text = "Enemies remaining: " + waveManager.EnemiesRemaining;
            }
            else
            {
                progressWave.text = "Wave: not started";
                progressEnemies.text = "Enemies remaining: 0";
            }

            if (playerHealth != null)
            {
                progressHealth.text = "Health: " + Mathf.CeilToInt(playerHealth.CurrentHealth)
                    + " / " + Mathf.CeilToInt(playerHealth.MaxHealth);
            }

            if (essenceWallet != null)
            {
                progressEssence.text = "Essence: " + essenceWallet.CurrentEssence;
            }

            if (chargeMeter != null)
            {
                progressCharge.text = "Charge Meter: " + chargeMeter.FilledSlots + " / " + chargeMeter.MaxSlots + " slots";
            }

            if (statModifiers != null)
            {
                string cards = "";
                foreach (var pair in statModifiers.OwnedCards)
                {
                    cards += (cards == "" ? "" : ", ") + pair.Key.displayName + " x" + pair.Value;
                }
                progressMelee.text = "Cards: " + (cards == "" ? "none yet" : cards);
                progressDash.text = "Life-steal: " + statModifiers.LifeStealPercent.ToString("0.#") + "% of sword damage";
            }
        }

        private void QuitToMainMenu()
        {
            RunFlow.QuitToMainMenu(mainMenuSceneName);
        }
    }
}
