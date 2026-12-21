using UnityEngine;

public class DSHud : MonoBehaviour
{
    public DSPlayer player;
    public static string EnemyState = "";
    GUIStyle big, small;

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            big.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            small.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
        }
        GUI.depth = 0;
        Shadowed(new Rect(16, 10, 900, 32), "Enemy: " + EnemyState, big);
        Shadowed(new Rect(16, 42, 900, 24), "Left click: sword swing    Right click: fire    Mouse wheel: switch gun    N: next enemy    B: slow motion    Esc: free mouse", small);
        if (player != null)
            Shadowed(new Rect(16, 66, 900, 24), "Gun: " + player.CurrentGunLabel, small);
        Shadowed(new Rect(16, 92, 1600, 24), string.IsNullOrEmpty(DSPlayer.TuneText) ? "T: weapon tuning" : DSPlayer.TuneText, small);
        DrawCrosshair();
    }

    static Texture2D px;
    static void Box(float x, float y, float w, float h, Color c)
    {
        if (px == null) { px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply(); }
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), px);
        GUI.color = old;
    }

    static void DrawCrosshair()
    {
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
        float gap = 5f, len = 11f, t = 2f, o = 1.5f;
        Color edge = new Color(0f, 0f, 0f, 0.85f), fill = new Color(1f, 1f, 1f, 0.95f);
        Box(cx - t * 0.5f - o, cy - t * 0.5f - o, t + o * 2f, t + o * 2f, edge);
        Box(cx - gap - len - o, cy - t * 0.5f - o, len + o * 2f, t + o * 2f, edge);
        Box(cx + gap - o, cy - t * 0.5f - o, len + o * 2f, t + o * 2f, edge);
        Box(cx - t * 0.5f - o, cy - gap - len - o, t + o * 2f, len + o * 2f, edge);
        Box(cx - t * 0.5f - o, cy + gap - o, t + o * 2f, len + o * 2f, edge);
        Box(cx - t * 0.5f, cy - t * 0.5f, t, t, fill);
        Box(cx - gap - len, cy - t * 0.5f, len, t, fill);
        Box(cx + gap, cy - t * 0.5f, len, t, fill);
        Box(cx - t * 0.5f, cy - gap - len, t, len, fill);
        Box(cx - t * 0.5f, cy + gap, t, len, fill);
    }

    static void Shadowed(Rect r, string text, GUIStyle style)
    {
        Color c = style.normal.textColor;
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
        style.normal.textColor = c;
        GUI.Label(r, text, style);
    }
}
