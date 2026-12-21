using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(BoxCollider))]
public class PortalSceneTrigger : MonoBehaviour
{
    [Tooltip("Scene to load (must be in Build Settings).")]
    public string targetScene = "Main Room";
    [Tooltip("Action shown next to the G key cap while the player is in range (shared InteractPrompt).")]
    public string promptText = "Enter the portal";
    [Tooltip("Seconds of fade to black before the scene loads.")]
    public float fadeTime = 0.6f;
#if !ENABLE_INPUT_SYSTEM
    public KeyCode legacyKey = KeyCode.G;
#endif

    BoxCollider zone;
    Transform player;
    Image fade;
    bool loading;

    public bool PlayerInRange { get; private set; }

    void Awake()
    {
        zone = GetComponent<BoxCollider>();
        zone.isTrigger = true;
        BuildUI();
    }

    void Update()
    {
        if (loading) return;
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            if (player == null) return;
        }
        PlayerInRange = zone.bounds.Contains(player.position + Vector3.up * 0.9f)
            && !DungeonSurvivor.Core.GameplayInputLock.IsLocked;
        if (PlayerInRange) DungeonSurvivor.UI.InteractPrompt.Show(this, "G", promptText);
        else DungeonSurvivor.UI.InteractPrompt.Hide(this);
        if (PlayerInRange && KeyPressed()) StartCoroutine(Enter());
    }

    bool KeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(legacyKey);
#endif
    }

    System.Collections.IEnumerator Enter()
    {
        loading = true;
        Debug.Log($"PortalSceneTrigger: G pressed at the portal, loading '{targetScene}'");
        DungeonSurvivor.UI.InteractPrompt.Hide(this);
        var lib = DungeonSurvivor.Audio.AudioManager.Library;
        if (lib != null) DungeonSurvivor.Audio.AudioManager.Play(lib.portalEnter);
        DungeonSurvivor.Audio.AudioManager.StopMusic(fadeTime);
        fade.gameObject.SetActive(true);
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0f, 0f, 0f, t / fadeTime);
            yield return null;
        }
        fade.color = Color.black;
        SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("PortalPromptCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var fadeGo = new GameObject("Fade", typeof(RectTransform));
        fadeGo.transform.SetParent(canvasGo.transform, false);
        var frt = (RectTransform)fadeGo.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
        fade = fadeGo.AddComponent<Image>();
        fade.color = new Color(0f, 0f, 0f, 0f);
        fade.raycastTarget = false;
        fadeGo.SetActive(false);
    }

    void OnDrawGizmos()
    {
        var b = GetComponent<BoxCollider>();
        if (b == null) return;
        Gizmos.color = new Color(0.7f, 0.4f, 1f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(b.center, b.size);
    }
}
