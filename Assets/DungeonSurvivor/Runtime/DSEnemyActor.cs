using System.Collections.Generic;
using UnityEngine;

public class DSEnemyActor : MonoBehaviour
{
    public string character;
    public Animator anim;
    public EnemyAnimEvents events;
    public Vector3 home;
    public Quaternion homeRot;
    public string currentClip = "";
    public float bodyHeight = 1.7f;
    public bool meshHidden;

    public readonly Dictionary<string, GameObject> live = new Dictionary<string, GameObject>();
    readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
    Renderer[] renderers;

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (!bones.ContainsKey(t.name)) bones.Add(t.name, t);
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    public void Init(Animator a, EnemyAnimEvents e)
    {
        anim = a;
        events = e;
        if (events != null) events.AnimEvent += OnAnimEvent;
    }

    void OnDestroy()
    {
        if (events != null) events.AnimEvent -= OnAnimEvent;
    }

    void OnAnimEvent(string evt)
    {
        DSEnemyFx.Handle(this, currentClip, evt);
    }

    public void SetLive(string key, GameObject fx)
    {
        GameObject old;
        if (live.TryGetValue(key, out old) && old != null && old != fx) DSFx.Stop(old);
        if (fx == null) live.Remove(key); else live[key] = fx;
    }

    public void StopAllLive()
    {
        foreach (KeyValuePair<string, GameObject> kv in live) DSFx.Stop(kv.Value);
        live.Clear();
    }

    public Transform Bone(string boneName)
    {
        Transform t;
        if (bones.TryGetValue(boneName, out t)) return t;
        return transform;
    }

    public bool HasBone(string boneName) { return bones.ContainsKey(boneName); }

    public float ClipLength(string clipName)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return 1f;
        foreach (AnimationClip c in anim.runtimeAnimatorController.animationClips)
            if (c.name == clipName) return c.length;
        return 1f;
    }

    public float Play(string suffix, float fade = 0.12f, float speed = 1f)
    {
        currentClip = character + "_" + suffix;
        anim.speed = speed;
        anim.CrossFadeInFixedTime(currentClip, fade);
        return ClipLength(currentClip);
    }

    public bool HasClip(string suffix)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return false;
        string full = character + "_" + suffix;
        foreach (AnimationClip c in anim.runtimeAnimatorController.animationClips)
            if (c.name == full) return true;
        return false;
    }

    public void SetMeshVisible(bool visible)
    {
        meshHidden = !visible;
        foreach (Renderer r in renderers) if (r != null) r.enabled = visible;
    }

    public Vector3 FlatDirectionTo(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
    }
}
