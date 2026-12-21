using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator))]
public class EnemyClipMotion : MonoBehaviour
{
    [Serializable] class Clip { public string name; public int frames; public int moveStart; public int moveEnd; public float moveMetres; }
    [Serializable] class AnimFile { public Clip[] clips; }

    [Tooltip("The <Char>_anim.json exported next to the FBX")]
    public TextAsset animJson;

    [Tooltip("1 = authored distance. Enemy behaviour code can change this before an attack to fall short or reach further.")]
    public float distanceScale = 1f;

    readonly Dictionary<string, Clip> moves = new Dictionary<string, Clip>();
    readonly List<AnimatorClipInfo> infos = new List<AnimatorClipInfo>();
    Animator anim;
    CharacterController body;
    NavMeshAgent agent;
    int state;
    float lastTime, lastProgress;

    void Awake()
    {
        anim = GetComponent<Animator>();
        body = GetComponent<CharacterController>();
        agent = GetComponent<NavMeshAgent>();
        if (animJson == null) { Debug.LogWarning(name + ": EnemyClipMotion has no anim json", this); return; }
        foreach (Clip c in JsonUtility.FromJson<AnimFile>(animJson.text).clips)
            if (c.moveMetres > 0f) moves[c.name] = c;
    }

    void LateUpdate()
    {
        bool blending = anim.IsInTransition(0);
        AnimatorStateInfo info = blending ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
        if (blending) anim.GetNextAnimatorClipInfo(0, infos);
        else anim.GetCurrentAnimatorClipInfo(0, infos);

        Clip clip = null;
        foreach (AnimatorClipInfo i in infos)
            if (moves.TryGetValue(i.clip.name, out clip)) break;
        if (clip == null) { state = 0; return; }

        if (info.fullPathHash != state || info.normalizedTime < lastTime) { state = info.fullPathHash; lastProgress = 0f; }
        lastTime = info.normalizedTime;

        float frame = 1f + Mathf.Clamp01(info.normalizedTime) * (clip.frames - 1);
        float progress = Mathf.Clamp01((frame - clip.moveStart) / Mathf.Max(1, clip.moveEnd - clip.moveStart));
        if (progress <= lastProgress) return;

        Vector3 step = transform.forward * ((progress - lastProgress) * clip.moveMetres * distanceScale * transform.lossyScale.y);
        lastProgress = progress;

        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(step);
        else if (body != null && body.enabled) body.Move(step);
        else transform.position += step;
    }
}
