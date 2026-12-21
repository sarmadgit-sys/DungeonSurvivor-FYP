using UnityEngine;
using UnityEngine.UIElements;
using DungeonSurvivor.Core;
using DungeonSurvivor.Player;
using DungeonSurvivor.Waves;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class VictoryUI : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [SerializeField] private float showDelay = 2.5f;

        public static bool IsShowing { get; private set; }

        private VisualElement root;
        private UIDocument document;
        private MenuNavigator navigator;
        private WaveManager waveManager;
        private PlayerHealth playerHealth;

        private float delayTimer = -1f;

        private void Awake()
        {
            IsShowing = false;
            document = GetComponent<UIDocument>();
            BindUi();

            waveManager = FindFirstObjectByType<WaveManager>();

            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerHealth = playerGo.GetComponent<PlayerHealth>();
            }
        }

        private void BindUi()
        {
            root = document.rootVisualElement;
            navigator = new MenuNavigator();

            navigator.AddRow(root.Q("PlayAgainRow"), RunFlow.StartRun);
            navigator.AddRow(root.Q("VictoryMainMenuRow"), () => RunFlow.QuitToMainMenu(mainMenuSceneName));

            root.style.display = IsShowing ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsShowing)
            {
                navigator.Activate();
            }
        }

        private void OnEnable()
        {
            if (waveManager != null)
            {
                waveManager.OnAllWavesCleared += HandleAllWavesCleared;
            }
        }

        private void OnDisable()
        {
            if (waveManager != null)
            {
                waveManager.OnAllWavesCleared -= HandleAllWavesCleared;
            }
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
            }

            if (delayTimer >= 0f)
            {
                delayTimer -= Time.deltaTime;
                if (delayTimer < 0f)
                {
                    Show();
                }
            }

            if (IsShowing)
            {
                navigator.HandleKeyboard();
            }
        }

        private void HandleAllWavesCleared()
        {
            delayTimer = showDelay;
        }

        private void Show()
        {
            if (playerHealth != null && playerHealth.IsDead)
            {
                return;
            }

            Time.timeScale = 0f;
            GameplayInputLock.Lock();
            UiCursor.RequestVisible();

            root.style.display = DisplayStyle.Flex;
            IsShowing = true;
            navigator.Activate();
        }
    }
}
