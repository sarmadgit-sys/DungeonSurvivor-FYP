using System.Collections.Generic;
using UnityEngine;

public class DSShake
{
    public static float amount;
    public static void Add(float amp, float seconds)
    {
        if (amp > amount) amount = amp;
        decay = amp / Mathf.Max(0.05f, seconds);
    }
    static float decay = 1f;
    public static void Tick(float dt) { amount = Mathf.Max(0f, amount - decay * dt); }
}

public static class DSFx
{
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    public static GameObject Prefab(string fxName)
    {
        GameObject p;
        if (cache.TryGetValue(fxName, out p)) return p;
        p = Resources.Load<GameObject>("DSVfx/" + fxName);
        cache[fxName] = p;
        if (p == null) Debug.LogWarning("DSFx: missing effect prefab Resources/DSVfx/" + fxName);
        return p;
    }

    public static GameObject Spawn(string fxName, Vector3 pos, Quaternion rot, float scale = 1f, Transform parent = null)
    {
        GameObject p = Prefab(fxName);
        if (p == null) return null;
        GameObject g = Object.Instantiate(p, pos, rot);
        g.transform.localScale = Vector3.one * scale;
        if (parent != null) g.transform.SetParent(parent, true);
        return g;
    }

    public static GameObject Attach(string fxName, Transform bone, float scale = 1f, bool aimAtCamera = false)
    {
        GameObject g = Spawn(fxName, bone != null ? bone.position : Vector3.zero, bone != null ? bone.rotation : Quaternion.identity, scale);
        if (g == null) return null;
        var f = g.AddComponent<DSFollow>();
        f.target = bone;
        f.aimAtCamera = aimAtCamera;
        if (!aimAtCamera && bone != null) g.transform.SetParent(bone, true);
        return g;
    }

    public static void StopAfter(GameObject g, float seconds)
    {
        if (g == null) return;
        var t = g.AddComponent<DSTimedStop>();
        t.seconds = seconds;
    }

    public static void Stop(GameObject g, float lingerSeconds = 3f)
    {
        if (g == null) return;
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        foreach (Light l in g.GetComponentsInChildren<Light>()) l.enabled = false;
        foreach (TrailRenderer tr in g.GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
        var life = g.GetComponent<DSFxLife>();
        if (life == null) life = g.AddComponent<DSFxLife>();
        life.life = 0f;
        Object.Destroy(g, lingerSeconds);
    }

    public static void CameraLight(Color c, float intensity, float range, float seconds)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        var go = new GameObject("DSCamLight");
        go.transform.position = cam.transform.position + cam.transform.forward * 0.8f;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        var fade = go.AddComponent<DSLightFade>();
        fade.duration = seconds;
        fade.startIntensity = intensity;
        Object.Destroy(go, seconds + 0.1f);
    }

    public static void Beam(string fxName, Vector3 a, Vector3 b, float width, float life)
    {
        GameObject g = Spawn(fxName, a, Quaternion.identity);
        if (g == null) return;
        var beam = g.GetComponent<DSBeam>();
        if (beam == null) return;
        beam.fromP = a; beam.toP = b; beam.width = width; beam.life = life;
    }

    public static GameObject BeamBetween(string fxName, Transform a, Transform b, float width, float life)
    {
        GameObject g = Spawn(fxName, a.position, Quaternion.identity);
        if (g == null) return null;
        var beam = g.GetComponent<DSBeam>();
        if (beam == null) return g;
        beam.fromT = a; beam.toT = b; beam.width = width; beam.life = life;
        return g;
    }
}
