using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonSurvivor.Core
{
    public static class RunFlow
    {
        private const string HubSceneName = "Sanctuary Hub";

        public static void StartRun()
        {
            ResetGlobalState();

            SceneManager.LoadScene(HubSceneName);
        }

        public static void QuitToMainMenu(string mainMenuSceneName)
        {
            ResetGlobalState();
            GameSettings.Save();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private static void ResetGlobalState()
        {
            Time.timeScale = 1f;
            GameplayInputLock.ResetAll();
            UiCursor.ResetAll();
        }
    }
}
