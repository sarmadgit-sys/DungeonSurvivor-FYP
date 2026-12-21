using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VfxPreviewPanel : MonoBehaviour
{
    readonly List<EnemyAnimEvents> enemies = new List<EnemyAnimEvents>();
    readonly List<string> log = new List<string>();
    EnemyAnimEvents selected, nextEnemy;
    Animator anim;
    AnimationClip[] clips = new AnimationClip[0];
    AnimationClip current, nextClip;
    Vector3 home;
    Bounds view;
    Vector2 scroll;
    bool loop = true, travel;
    float speed = 1f, scrub, orbit, zoom = 1f, held;

    void Start()
    {
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            enemies.AddRange(go.GetComponentsInChildren<EnemyAnimEvents>());
        if (enemies.Count > 0) Select(enemies[0]);
    }

    void Select(EnemyAnimEvents enemy)
    {
        if (selected != null) { selected.AnimEvent -= OnEvent; if (current != null) selected.transform.position = home; }
        selected = enemy;
        selected.AnimEvent += OnEvent;
        anim = selected.GetComponent<Animator>();
        home = selected.transform.position;
        clips = anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.animationClips : new AnimationClip[0];
        current = null;
        view = new Bounds(home + Vector3.up, Vector3.one);
        bool first = true;
        foreach (Renderer r in selected.GetComponentsInChildren<Renderer>())
        {
            if (first) { view = r.bounds; first = false; }
            else view.Encapsulate(r.bounds);
        }
        foreach (AnimationClip c in clips)
            if (c.name.EndsWith("_Idle")) Play(c);
    }

    void Play(AnimationClip clip)
    {
        current = clip;
        held = 0f;
        selected.transform.position = home;
        anim.speed = speed;
        anim.Play(clip.name, 0, 0f);
        log.Clear();
    }

    void OnEvent(string evt)
    {
        if (current == null) return;
        float t = Mathf.Repeat(anim.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f) * current.length;
        log.Add(evt + "   " + t.ToString("0.00") + " s");
        if (log.Count > 12) log.RemoveAt(0);
    }

    void Update()
    {
        if (nextEnemy != null) { Select(nextEnemy); nextEnemy = null; nextClip = null; }
        if (nextClip != null) { Play(nextClip); nextClip = null; }
        if (current == null) return;
        var motion = selected.GetComponent<EnemyClipMotion>();
        if (motion != null) motion.enabled = travel;
        anim.speed = speed;
        if (speed <= 0f) { anim.Play(current.name, 0, scrub); return; }
        AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
        scrub = Mathf.Repeat(info.normalizedTime, 1f);
        if (loop && !current.isLooping && info.IsName(current.name) && info.normalizedTime >= 1f)
        {
            held += Time.deltaTime;
            if (held > 0.5f) Play(current);
        }
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || selected == null) return;
        Vector3 dir = Quaternion.Euler(0f, orbit, 0f) * selected.transform.forward;
        float distance = Mathf.Max(4f, view.size.magnitude * 1.7f) * zoom;
        cam.transform.position = view.center + dir * distance + Vector3.up * distance * 0.18f;
        cam.transform.LookAt(view.center);
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 260, Screen.height - 20), GUI.skin.box);
        foreach (EnemyAnimEvents e in enemies)
            if (GUILayout.Toggle(e == selected, e.name, GUI.skin.button) && e != selected) nextEnemy = e;
        GUILayout.Space(6);
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (AnimationClip c in clips)
            if (GUILayout.Button((c == current ? "> " : "") + c.name)) nextClip = c;
        GUILayout.EndScrollView();
        loop = GUILayout.Toggle(loop, "Repeat attacks");
        travel = GUILayout.Toggle(travel, "Move during leaps / charges");
        GUILayout.Label("Speed " + speed.ToString("0.00") + (speed <= 0f ? " (paused: scrub below)" : ""));
        speed = GUILayout.HorizontalSlider(speed, 0f, 1.5f);
        if (current != null) GUILayout.Label("Time " + (scrub * current.length).ToString("0.00") + " / " + current.length.ToString("0.00") + " s");
        float s = GUILayout.HorizontalSlider(scrub, 0f, 0.999f);
        if (speed <= 0f) scrub = s;
        GUILayout.Label("Orbit");
        orbit = GUILayout.HorizontalSlider(orbit, -180f, 180f);
        GUILayout.Label("Zoom");
        zoom = GUILayout.HorizontalSlider(zoom, 0.4f, 2f);
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - 230, 10, 220, 300), GUI.skin.box);
        GUILayout.Label("Animation events");
        foreach (string line in log) GUILayout.Label(line);
        GUILayout.EndArea();
    }
}
