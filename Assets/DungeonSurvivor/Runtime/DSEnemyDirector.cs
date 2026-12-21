using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class DSEnemyDirector : MonoBehaviour
{
    [System.Serializable]
    public class Slot
    {
        public string character;
        public GameObject prefab;
        public float height = 1.7f;
    }

    public Slot[] slots;
    public float rowDistance = 17f;
    public float spacing = 5.2f;
    public float runSpeed = 6.5f;
    public float walkSpeed = 2.6f;
    public bool loop = true;

    class Step
    {
        public string clip;
        public float dist;
        public string kind;
        public float pause = 0.5f;
        public Step(string clip, float dist, string kind = null, float pause = 0.5f) { this.clip = clip; this.dist = dist; this.kind = kind; this.pause = pause; }
    }

    readonly List<DSEnemyActor> actors = new List<DSEnemyActor>();
    bool skip;
    Vector3 PlayerFlat
    {
        get
        {
            Camera c = Camera.main;
            return c != null ? new Vector3(c.transform.position.x, 0f, c.transform.position.z) : Vector3.zero;
        }
    }

    void Start()
    {
        int n = slots.Length;
        for (int i = 0; i < n; i++)
        {
            Slot s = slots[i];
            if (s.prefab == null) continue;
            Vector3 pos = new Vector3((i - (n - 1) * 0.5f) * spacing, 0f, rowDistance);
            GameObject go = Instantiate(s.prefab, pos, Quaternion.identity);
            go.name = s.character;
            go.transform.rotation = Quaternion.LookRotation(PlayerFlat - pos);
            var motion = go.GetComponent<EnemyClipMotion>();
            if (motion != null) motion.enabled = true;
            var anim = go.GetComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var actor = go.AddComponent<DSEnemyActor>();
            actor.character = s.character;
            actor.bodyHeight = s.height;
            actor.home = pos;
            actor.homeRot = go.transform.rotation;
            actor.Init(anim, go.GetComponent<EnemyAnimEvents>());
            var col = go.AddComponent<CapsuleCollider>();
            col.height = s.height;
            col.radius = Mathf.Max(0.3f, s.height * 0.16f);
            col.center = new Vector3(0f, s.height * 0.5f, 0f);
            actors.Add(actor);
            string idle = s.character == "TheMaiden" ? "Talk" : "Idle";
            anim.Play(s.character + "_" + idle, 0, Random.value);
        }
        StartCoroutine(Run());
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame) skip = true;
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(1.5f);
        while (true)
        {
            foreach (DSEnemyActor a in actors)
            {
                if (a.character == "TheMaiden") continue;
                while (DSPlayer.TuningActive) yield return null;
                skip = false;
                DSHud.EnemyState = a.character + ": stepping up";
                yield return Perform(a);
                yield return new WaitForSeconds(0.6f);
            }
            DSHud.EnemyState = "round finished, starting again";
            yield return new WaitForSeconds(2f);
            if (!loop) break;
        }
    }

    List<Step> StepsFor(string character)
    {
        var s = new List<Step>();
        switch (character)
        {
            case "Goblin":
                s.Add(new Step("Roar", 5.4f));
                s.Add(new Step("JumpAttack", 5.4f));
                s.Add(new Step("MacheteSlash", 2.4f));
                s.Add(new Step("Punch", 2.0f));
                break;
            case "FungalOgre":
                s.Add(new Step("Roar", 8f));
                s.Add(new Step("LeapSlam", 8f));
                s.Add(new Step("ClubSmashCombo", 4.2f));
                s.Add(new Step("GasAOE", 4.2f, null, 0.8f));
                s.Add(new Step("Tackle", 7.5f));
                break;
            case "BlindAssassin":
                s.Add(new Step("Roar", 6f));
                s.Add(new Step("ButterflyLeap", 4.5f));
                s.Add(new Step("StepSlash", 2.4f));
                s.Add(new Step("DaggerCombo", 2.0f));
                s.Add(new Step("BladeKickCombo", 2.0f));
                s.Add(new Step("SpinningKicks", 2.0f));
                s.Add(new Step("PerilousSweep", 2.0f));
                s.Add(new Step("PerilousThrust", 3.3f));
                s.Add(new Step("DiveStrike", 4.2f));
                s.Add(new Step("DiveKick", 4.2f));
                s.Add(new Step("WireDiveStrike", 4.2f, "wire"));
                s.Add(new Step("WireDiveKick", 4.2f, "wire"));
                break;
            case "CinderElemental":
                s.Add(new Step("Roar", 9f));
                s.Add(new Step("FireBreath", 7f, null, 0.8f));
                s.Add(new Step("FireTornado", 8f, null, 1.2f));
                s.Add(new Step("FireSwordCombo", 3.6f));
                break;
            case "SkeletonArcher":
                s.Add(new Step("ArrowShoot", 0f, null, 0.4f));
                s.Add(new Step("ArrowShoot", 0f, null, 0.4f));
                s.Add(new Step("ArrowShoot", 0f, null, 0.4f));
                s.Add(new Step("BowMelee", 0f));
                break;
            case "Spellcaster":
                s.Add(new Step("Roar", 0f));
                s.Add(new Step("StaffLightRay", 0f));
                s.Add(new Step("HaloBarrage", 0f, null, 0.8f));
                s.Add(new Step("HaloRain", 0f, null, 1.2f));
                s.Add(new Step("Teleport", 9f, "teleportOut"));
                s.Add(new Step("StaffLightRay", 0f));
                s.Add(new Step("Teleport", 0f, "teleportBack"));
                break;
        }
        return s;
    }

    IEnumerator Perform(DSEnemyActor a)
    {
        foreach (Step st in StepsFor(a.character))
        {
            if (skip) break;
            DSHud.EnemyState = a.character + ": " + st.clip;
            if (st.kind == "teleportOut") { yield return Teleport(a, FrontPoint(st.dist)); }
            else if (st.kind == "teleportBack") { yield return Teleport(a, a.home); }
            else
            {
                if (st.dist > 0f) yield return MoveToDistance(a, st.dist);
                else yield return FacePlayer(a);
                if (st.kind == "wire")
                {
                    yield return PlayClip(a, "WireLeap", 1f);
                    float len = a.Play("WirePerch", 0.1f);
                    yield return new WaitForSeconds(1.0f);
                }
                yield return PlayClip(a, st.clip, 1f);
            }
            a.StopAllLive();
            a.Play("Idle", 0.2f);
            float p = st.pause;
            while (p > 0f && !skip) { p -= Time.deltaTime; yield return null; }
        }
        a.StopAllLive();
        if (!a.meshHidden)
        {
            DSHud.EnemyState = a.character + ": returning";
            yield return ReturnHome(a);
        }
        a.SetMeshVisible(true);
        a.Play("Idle", 0.25f);
    }

    Vector3 FrontPoint(float dist)
    {
        return PlayerFlat + Vector3.forward * dist;
    }

    IEnumerator PlayClip(DSEnemyActor a, string suffix, float speed)
    {
        yield return FacePlayer(a);
        float len = a.Play(suffix, 0.1f, speed);
        float t = 0f;
        while (t < len - 0.05f && !skip) { t += Time.deltaTime; yield return null; }
        a.anim.speed = 1f;
    }

    IEnumerator FacePlayer(DSEnemyActor a)
    {
        float t = 0f;
        while (t < 1.2f)
        {
            Quaternion want = Quaternion.LookRotation(a.FlatDirectionTo(PlayerFlat));
            a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, want, 540f * Time.deltaTime);
            if (Quaternion.Angle(a.transform.rotation, want) < 2f) break;
            t += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator MoveToDistance(DSEnemyActor a, float dist)
    {
        Vector3 pf = PlayerFlat;
        Vector3 target = FrontPoint(dist);
        Vector3 cur = a.transform.position;
        float d0 = (target - cur).magnitude;
        if (d0 < 0.3f) { yield return FacePlayer(a); yield break; }

        Vector3 toTarget = (target - cur).normalized;
        Vector3 awayFromPlayer = (cur - pf).normalized;
        bool retreat = false;
        bool run = !retreat && d0 > 3.5f;
        float speed = retreat ? walkSpeed * 1.1f : (run ? runSpeed : walkSpeed);

        a.Play(run ? "Run" : "Walk", 0.15f, retreat ? -1f : 1f);
        if (!retreat)
        {
            float tt = 0f;
            while (tt < 0.8f)
            {
                Quaternion want = Quaternion.LookRotation(a.FlatDirectionTo(target));
                a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, want, 540f * Time.deltaTime);
                if (Quaternion.Angle(a.transform.rotation, want) < 3f) break;
                tt += Time.deltaTime;
                yield return null;
            }
        }
        while (!skip)
        {
            Vector3 p = a.transform.position;
            Vector3 d = target - p;
            d.y = 0f;
            float step = speed * Time.deltaTime;
            if (d.magnitude <= step) { a.transform.position = new Vector3(target.x, 0f, target.z); break; }
            a.transform.position = p + d.normalized * step;
            Vector3 face = retreat ? a.FlatDirectionTo(pf) : d.normalized;
            a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, Quaternion.LookRotation(face), 540f * Time.deltaTime);
            yield return null;
        }
        a.anim.speed = 1f;
        a.Play("Idle", 0.15f);
        yield return FacePlayer(a);
    }

    IEnumerator ReturnHome(DSEnemyActor a)
    {
        Vector3 target = a.home;
        Vector3 d0 = target - a.transform.position;
        d0.y = 0f;
        if (d0.magnitude > 0.3f)
        {
            a.Play("Run", 0.15f);
            while (true)
            {
                Vector3 p = a.transform.position;
                Vector3 d = target - p;
                d.y = 0f;
                float step = runSpeed * Time.deltaTime;
                if (d.magnitude <= step) { a.transform.position = new Vector3(target.x, 0f, target.z); break; }
                a.transform.position = p + d.normalized * step;
                a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, Quaternion.LookRotation(d.normalized), 540f * Time.deltaTime);
                yield return null;
            }
        }
        a.Play("Idle", 0.2f);
        float t = 0f;
        while (t < 1.2f)
        {
            a.transform.rotation = Quaternion.RotateTowards(a.transform.rotation, a.homeRot, 360f * Time.deltaTime);
            if (Quaternion.Angle(a.transform.rotation, a.homeRot) < 1.5f) break;
            t += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator Teleport(DSEnemyActor a, Vector3 destination)
    {
        float len = a.Play("TeleportStart", 0.1f);
        float t = 0f;
        while (t < len - 0.02f && !skip) { t += Time.deltaTime; yield return null; }
        a.SetMeshVisible(false);
        a.transform.position = new Vector3(destination.x, 0f, destination.z);
        a.transform.rotation = Quaternion.LookRotation(a.FlatDirectionTo(PlayerFlat));
        yield return new WaitForSeconds(0.15f);
        len = a.Play("TeleportEnd", 0f);
        t = 0f;
        while (t < len && !skip) { t += Time.deltaTime; yield return null; }
        a.SetMeshVisible(true);
    }
}
