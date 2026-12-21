using UnityEngine;
using UnityEngine.UIElements;
using DungeonSurvivor.Core;
using DungeonSurvivor.Player;

namespace DungeonSurvivor.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private VisualElement root;
        private PlayerHealth playerHealth;

        private MenuNavigator navigator;
        private UIDocument document;
        private bool isShowing;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            BindUi();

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

            navigator.AddRow(root.Q("RetryRow"), RunFlow.StartRun);
            navigator.AddRow(root.Q("GameOverMainMenuRow"), () => RunFlow.QuitToMainMenu(mainMenuSceneName));

            root.style.display = isShowing ? DisplayStyle.Flex : DisplayStyle.None;
            if (isShowing)
            {
                navigator.Activate();
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDied -= HandlePlayerDied;
            }
        }

        private void Update()
        {
            if (document.rootVisualElement != null && document.rootVisualElement != root)
            {
                BindUi();
            }

            if (isShowing)
            {
                navigator.HandleKeyboard();
            }
        }

        private void HandlePlayerDied()
        {
            Time.timeScale = 0f;
            GameplayInputLock.Lock();
            UiCursor.RequestVisible();

            root.style.display = DisplayStyle.Flex;
            isShowing = true;
            navigator.Activate();
        }
    }
}
