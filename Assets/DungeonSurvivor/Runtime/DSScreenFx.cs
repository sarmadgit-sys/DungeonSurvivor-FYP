using System.Collections.Generic;
using UnityEngine;

public class DSScreenFx : MonoBehaviour
{
    struct Tn { public Color c; public float peak, fi, hold, fo, t; }
    static DSScreenFx inst;
    readonly List<Tn> tints = new List<Tn>();
    Texture2D white;

    static DSScreenFx Get()
    {
        if (inst == null)
        {
            var go = new GameObject("DSScreenFx");
            inst = go.AddComponent<DSScreenFx>();
        }
        return inst;
    }

    public static void Tint(Color c, float peakAlpha, float fadeIn, float hold, float fadeOut)
    {
        var t = new Tn { c = c, peak = peakAlpha, fi = Mathf.Max(0.001f, fadeIn), hold = hold, fo = Mathf.Max(0.001f, fadeOut), t = 0f };
        Get().tints.Add(t);
    }

    void Awake()
    {
        white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        white.SetPixel(0, 0, Color.white);
        white.Apply();
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.depth = 10;
        Color old = GUI.color;
        for (int i = tints.Count - 1; i >= 0; i--)
        {
            Tn t = tints[i];
            t.t += Time.deltaTime;
            float total = t.fi + t.hold + t.fo;
            if (t.t >= total) { tints.RemoveAt(i); continue; }
            float a = t.t < t.fi ? t.t / t.fi : (t.t < t.fi + t.hold ? 1f : 1f - (t.t - t.fi - t.hold) / t.fo);
            tints[i] = t;
            GUI.color = new Color(t.c.r, t.c.g, t.c.b, a * t.peak);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
        }
        GUI.color = old;
    }
}
