using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Testing
{
    public class RunLayoutToggle : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const string HubSceneName = "Sanctuary Hub";

        private GUIStyle labelStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            GameObject go = new GameObject("RunLayoutToggle (testing)");
            go.AddComponent<RunLayoutToggle>();
            DontDestroyOnLoad(go);
        }

        private static bool InHub => SceneManager.GetActiveScene().name == HubSceneName;

        private void Update()
        {
            if (InHub && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                RunLayoutSelection.DemoMode = !RunLayoutSelection.DemoMode;
                Debug.Log("[RunLayoutToggle] Next run: " + (RunLayoutSelection.DemoMode ? "DEMO" : "FULL") + " (F1)", this);
            }
        }

        private void OnGUI()
        {
            if (!InHub)
            {
                return;
            }

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                labelStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);
            }

            string text = RunLayoutSelection.DemoMode
                ? "[F1] Run: DEMO (1 room, 3 bosses)"
                : "[F1] Run: FULL (4 rooms)";
            GUI.Label(new Rect(16f, 12f, 500f, 30f), text, labelStyle);
        }
#endif
    }
}
