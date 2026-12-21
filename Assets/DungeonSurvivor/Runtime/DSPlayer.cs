using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DSPlayer : MonoBehaviour
{
    [System.Serializable]
    public class Gun
    {
        public string label;
        public GameObject prefab;
        public string idleClip, shootClip, muzzleFx;
        public float length = 0.9f;
        public int pellets = 1;
        public float spreadDeg = 0.4f;
        public float fireDelay = 0.04f;
        public float shake = 0.03f;
        public Vector2 gripFrac = new Vector2(0.5f, 0.3f);
        public Vector3 aimTweak;
        public Vector3 handShift;
        public bool seat = true;
        public float autoInterval = 0f;
        public Vector3 aim = new Vector3(0f, 0f, 1f);
        public Vector3 euler;
        public Vector3 gripOffset;
        public bool baked;
        public Vector3 bakedPos, bakedEuler;
        public float bakedScale = 1f;
        [HideInInspector] public GameObject instance;
        [HideInInspector] public Transform muzzle;
    }

    public Camera cam;
    public Animator arms;
    public GameObject swordPrefab;
    public float swordLength = 1.1f;
    public Vector3 swordEuler = new Vector3(-22f, 0f, 0f);
    public Vector3 swordGripOffset = Vector3.zero;
    public float armSpread = 0.07f;
    Transform lSh, rSh;
    Vector3 lBase, rBase, lSet, rSet;
    bool lHas, rHas;
    public float swordRoll = 0f;
    public Vector3 swordMove = Vector3.zero;
    public bool swordSeat = true;
    public Vector3 swordNudge = Vector3.zero, gunNudge = Vector3.zero;
    public Vector3 swordAim = new Vector3(0.1f, 1f, 0.7f);
    public bool swordBaked;
    public Vector3 swordBakedPos, swordBakedEuler;
    public float swordBakedScale = 1f;
    public Gun[] guns;
    public float mouseSensitivity = 0.09f;
    public float hitFraction = 0.4f;
    public float swordReach = 4.5f;

    static readonly string[] Slashes = { "Sword_Slash_LeftToRight", "Sword_Slash_RightToLeft", "Sword_Slash_Overhead", "Sword_Thrust" };

    GameObject sword;
    Transform swordTip, swordBase;
    TrailRenderer trail;
    int gunIndex;
    int slashIndex;
    float nextSlash, nextFire;
    float yaw, pitch;
    bool captured;
    Material trailMat;

    public string CurrentGunLabel { get { return guns != null && guns.Length > 0 ? guns[gunIndex].label : ""; } }

    static Transform FindDeep(Transform root, string childName)
    {
        if (root.name == childName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform r = FindDeep(root.GetChild(i), childName);
            if (r != null) return r;
        }
        return null;
    }

    float ClipLength(string clipName, float fallback)
    {
        if (arms == null || arms.runtimeAnimatorController == null) return fallback;
        foreach (AnimationClip c in arms.runtimeAnimatorController.animationClips)
            if (c.name == clipName) return c.length;
        return fallback;
    }

    void Start()
    {
        if (cam == null) cam = Camera.main;
        if (arms == null)
        {
            Debug.LogError("DSPlayer: no arms Animator assigned");
            return;
        }
        arms.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        arms.Update(0f);

        var fill = new GameObject("ArmsFillLight");
        fill.transform.SetParent(cam.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0.3f, -0.1f);
        var fl = fill.AddComponent<Light>();
        fl.type = LightType.Point;
        fl.color = new Color(1f, 0.96f, 0.9f);
        fl.intensity = 0.8f;
        fl.range = 1.8f;
        fl.shadows = LightShadows.None;
        Transform lp = FindDeep(arms.transform, "L_Palm"), lf = FindDeep(arms.transform, "L_Lower_Arm");
        Transform rp = FindDeep(arms.transform, "R_Palm"), rf = FindDeep(arms.transform, "R_Lower_Arm");
        if (lp == null || rp == null || lf == null || rf == null)
        {
            Debug.LogError("DSPlayer: arm bones not found (L_Palm / L_Lower_Arm / R_Palm / R_Lower_Arm)");
            return;
        }

        lSh = FindDeep(arms.transform, "L_Shoulder");
        rSh = FindDeep(arms.transform, "R_Shoulder");

        arms.Play("Sword_Idle", 0, 0f);
        arms.Update(0f);
        sword = Mount(swordPrefab, lp, swordLength, swordAim, swordEuler, swordGripOffset, swordBaked, swordBakedPos, swordBakedEuler, swordBakedScale);
        swordPalm = lp;
        if (sword != null)
        {
            Transform sg = FindDeep(sword.transform, "Grip");
            if (sg != null && swordSeat) SeatGrip(sword, sword.transform.InverseTransformPoint(sg.position), "L_", swordNudge);
            swordTip = FindDeep(sword.transform, "BladeTip");
            swordBase = FindDeep(sword.transform, "BladeBase");
            if (swordTip != null && swordBase != null && Mathf.Abs(swordRoll) > 0.01f)
            {
                Transform g0 = FindDeep(sword.transform, "Grip");
                Vector3 axis = (swordTip.position - swordBase.position).normalized;
                sword.transform.RotateAround(g0 != null ? g0.position : sword.transform.position, axis, swordRoll);
            }
            if (swordMove != Vector3.zero && cam != null)
                sword.transform.position += cam.transform.right * swordMove.x + cam.transform.up * swordMove.y + cam.transform.forward * swordMove.z;
            AddTrail();
        }

        for (int i = 0; i < guns.Length; i++)
        {
            Gun g = guns[i];
            arms.Play(g.idleClip, 1, 0f);
            arms.Update(0f);
            g.instance = Mount(g.prefab, rp, g.length, g.aim, g.euler, g.gripOffset, g.baked, g.bakedPos, g.bakedEuler, g.bakedScale);
            gunPalm = rp;
            if (g.instance != null)
            {
                g.muzzle = MakeMuzzle(g.instance.transform);
                if (g.seat) SeatGrip(g.instance, GunGripLocal(g), "R_", gunNudge);
                ApplyAim(g);
                g.instance.SetActive(false);
            }
        }
        SelectGun(0, true);

        arms.Play("Sword_Idle", 0, 0f);
        arms.Play("Sword_Idle", 2, 0f);
        Cursor.lockState = CursorLockMode.Locked;
        captured = true;
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
    }

    GameObject Mount(GameObject prefab, Transform palm, float length, Vector3 aim, Vector3 extraEuler, Vector3 gripOffset,
                     bool baked, Vector3 bakedPos, Vector3 bakedEuler, float bakedScale)
    {
        if (prefab == null) return null;
        GameObject g = Instantiate(prefab);
        foreach (Collider col in g.GetComponentsInChildren<Collider>()) Destroy(col);
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
        {
            foreach (Material m in r.materials)
            {
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.35f));
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", Mathf.Min(m.GetFloat("_Metallic"), 0.55f));
            }
        }

        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float s = longest > 0.0001f ? length / longest : 1f;

        g.transform.SetParent(palm, false);
        float pal = Mathf.Max(0.0001f, palm.lossyScale.x);
        g.transform.localScale = Vector3.one * (s / pal);

        if (baked)
        {
            g.transform.localPosition = bakedPos;
            g.transform.localRotation = Quaternion.Euler(bakedEuler);
            g.transform.localScale = Vector3.one * bakedScale;
            return g;
        }

        Vector3 up = cam != null ? cam.transform.up : Vector3.up;
        Vector3 fwd = cam != null ? cam.transform.TransformDirection(aim.normalized) : aim.normalized;
        g.transform.rotation = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(extraEuler);

        Transform grip = FindDeep(g.transform, "Grip");
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        Vector3 target = palm.position + right * gripOffset.x + up * gripOffset.y + (cam != null ? cam.transform.forward : Vector3.forward) * gripOffset.z;
        if (grip != null) g.transform.position += target - grip.position;
        else g.transform.position = target;
        return g;
    }

    void Spread(Transform t, float sign, Vector3 extra, ref Vector3 lastBase, ref Vector3 lastSet, ref bool has)
    {
        if (t == null || cam == null) return;
        Vector3 lp = t.localPosition;
        Vector3 baseLp = (has && (lp - lastSet).sqrMagnitude < 1e-10f) ? lastBase : lp;
        t.localPosition = baseLp;
        t.position += cam.transform.right * (armSpread * sign) + cam.transform.TransformDirection(extra);
        lastBase = baseLp;
        lastSet = t.localPosition;
        has = true;
    }

    void SpreadArms()
    {
        if (armSpread == 0f || arms == null) return;
        handShiftNow = Vector3.Lerp(handShiftNow, handShiftTarget, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        Spread(lSh, -1f, Vector3.zero, ref lBase, ref lSet, ref lHas);
        Spread(rSh, 1f, handShiftNow, ref rBase, ref rSet, ref rHas);
    }

    static bool LocalBox(Transform root, out Vector3 mn, out Vector3 mx)
    {
        bool any = false;
        mn = mx = Vector3.zero;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Bounds lb;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
            if (mf != null && mf.sharedMesh != null) lb = mf.sharedMesh.bounds;
            else if (sk != null && sk.sharedMesh != null) lb = sk.sharedMesh.bounds;
            else continue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = root.InverseTransformPoint(r.transform.TransformPoint(c));
                if (!any) { mn = mx = p; any = true; }
                else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
            }
        }
        return any;
    }

    static Transform MakeMuzzle(Transform root)
    {
        Vector3 mn, mx;
        bool any = LocalBox(root, out mn, out mx);
        var m = new GameObject("MuzzleAuto").transform;
        m.SetParent(root, false);
        m.localPosition = any ? new Vector3((mn.x + mx.x) * 0.5f, Mathf.Lerp(mn.y, mx.y, 0.62f), mn.z) : Vector3.zero;
        m.localRotation = Quaternion.Euler(0f, 180f, 0f);
        return m;
    }

    static bool FistCenter(Transform armsRoot, string side, out Vector3 center)
    {
        string[] fingers = { "Index_Finger_", "Middle_Finger_", "Ring_Fingerl_", "Pinky_Finger_" };
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (string f in fingers)
            for (int j = 1; j <= 4; j++)
            {
                Transform t = FindDeep(armsRoot, side + f + "0" + j);
                if (t != null) { sum += t.position; n++; }
            }
        center = n > 0 ? sum / n : Vector3.zero;
        return n > 0;
    }

    void SeatGrip(GameObject w, Vector3 gripLocal, string side, Vector3 nudgeCam)
    {
        Vector3 fist;
        if (w == null || !FistCenter(arms.transform, side, out fist)) return;
        fist += cam.transform.right * nudgeCam.x + cam.transform.up * nudgeCam.y + cam.transform.forward * nudgeCam.z;
        Vector3 gripWorld = w.transform.TransformPoint(gripLocal);
        w.transform.position += fist - gripWorld;
    }

    Vector3 GunGripLocal(Gun g)
    {
        Vector3 mn, mx;
        if (!LocalBox(g.instance.transform, out mn, out mx)) return Vector3.zero;
        return new Vector3((mn.x + mx.x) * 0.5f, Mathf.Lerp(mn.y, mx.y, g.gripFrac.y), Mathf.Lerp(mn.z, mx.z, g.gripFrac.x));
    }

    Transform swordPalm, gunPalm;
    bool tuning, tuneSword;
    public static bool TuningActive;
    public static string TuneText = "";

    void TuneUpdate(Keyboard kb)
    {
        if (kb.tKey.wasPressedThisFrame) { tuning = !tuning; TuningActive = tuning; if (!tuning) TuneText = ""; }
        if (!tuning) return;
        if (kb.tabKey.wasPressedThisFrame) tuneSword = !tuneSword;
        GameObject t = tuneSword ? sword : (guns != null && guns.Length > 0 ? guns[gunIndex].instance : null);
        if (t == null || cam == null) return;
        float k = kb.shiftKey.isPressed ? 5f : 1f;
        float mv = 0.01f * k, rot = 3f * k;
        Vector3 d = Vector3.zero;
        if (kb.leftArrowKey.wasPressedThisFrame) d -= cam.transform.right * mv;
        if (kb.rightArrowKey.wasPressedThisFrame) d += cam.transform.right * mv;
        if (kb.upArrowKey.wasPressedThisFrame) d += cam.transform.up * mv;
        if (kb.downArrowKey.wasPressedThisFrame) d -= cam.transform.up * mv;
        if (kb.pageUpKey.wasPressedThisFrame) d += cam.transform.forward * mv;
        if (kb.pageDownKey.wasPressedThisFrame) d -= cam.transform.forward * mv;
        t.transform.position += d;
        if (kb.pKey.wasPressedThisFrame) t.transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
        Quaternion q = Quaternion.identity;
        if (kb.iKey.wasPressedThisFrame) q = Quaternion.AngleAxis(-rot, cam.transform.right) * q;
        if (kb.kKey.wasPressedThisFrame) q = Quaternion.AngleAxis(rot, cam.transform.right) * q;
        if (kb.jKey.wasPressedThisFrame) q = Quaternion.AngleAxis(-rot, cam.transform.up) * q;
        if (kb.lKey.wasPressedThisFrame) q = Quaternion.AngleAxis(rot, cam.transform.up) * q;
        if (kb.uKey.wasPressedThisFrame) q = Quaternion.AngleAxis(rot, cam.transform.forward) * q;
        if (kb.oKey.wasPressedThisFrame) q = Quaternion.AngleAxis(-rot, cam.transform.forward) * q;
        t.transform.rotation = q * t.transform.rotation;
        if (kb.equalsKey.wasPressedThisFrame) t.transform.localScale *= 1f + 0.03f * k;
        if (kb.minusKey.wasPressedThisFrame) t.transform.localScale /= 1f + 0.03f * k;
        Vector3 lp = t.transform.localPosition, le = t.transform.localEulerAngles;
        Vector3 cf = cam.transform.InverseTransformDirection(t.transform.forward), cu = cam.transform.InverseTransformDirection(t.transform.up);
        TuneText = "TUNE " + (tuneSword ? "sword" : guns[gunIndex].label) + "  pos(" + lp.x.ToString("F5") + "," + lp.y.ToString("F5") + "," + lp.z.ToString("F5") +
                   ")  euler(" + le.x.ToString("F1") + "," + le.y.ToString("F1") + "," + le.z.ToString("F1") + ")  scale " + t.transform.localScale.x.ToString("F4") +
                   "  fwd(" + cf.x.ToString("F2") + "," + cf.y.ToString("F2") + "," + cf.z.ToString("F2") + ") up(" + cu.x.ToString("F2") + "," + cu.y.ToString("F2") + "," + cu.z.ToString("F2") + ")";
    }

    void AddTrail()
    {
        if (swordTip == null) return;
        var go = new GameObject("SwordTrail");
        go.transform.SetParent(swordTip, false);
        trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.minVertexDistance = 0.02f;
        trail.widthMultiplier = 0.55f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        Gradient gr = new Gradient();
        gr.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.95f, 0.9f), 0f), new GradientColorKey(new Color(1f, 0.15f, 0.1f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gr;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject beam = DSFx.Prefab("Beam_Purple");
        if (beam != null)
        {
            var lr = beam.GetComponent<LineRenderer>();
            if (lr != null) trail.sharedMaterial = lr.sharedMaterial;
        }
        trail.emitting = false;
    }

    void SelectGun(int index, bool silent)
    {
        if (guns == null || guns.Length == 0) return;
        gunIndex = (index % guns.Length + guns.Length) % guns.Length;
        for (int i = 0; i < guns.Length; i++)
            if (guns[i].instance != null) guns[i].instance.SetActive(i == gunIndex);
        arms.CrossFadeInFixedTime(guns[gunIndex].idleClip, silent ? 0f : 0.15f, 1);
        nextFire = Time.time + 0.2f;
        handShiftTarget = guns[gunIndex].handShift;
        if (silent) handShiftNow = handShiftTarget;
    }

    Vector3 handShiftNow, handShiftTarget;

    void ApplyAim(Gun g)
    {
        if (g.aimTweak == Vector3.zero || cam == null) return;
        Vector3 gp = g.instance.transform.TransformPoint(GunGripLocal(g));
        g.instance.transform.RotateAround(gp, cam.transform.right, g.aimTweak.x);
        g.instance.transform.RotateAround(gp, cam.transform.up, g.aimTweak.y);
        g.instance.transform.RotateAround(gp, cam.transform.forward, g.aimTweak.z);
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || arms == null) return;
        Keyboard kb = Keyboard.current;

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            captured = false;
        }
        bool justCaptured = false;
        if (!captured && mouse.leftButton.wasPressedThisFrame && Application.isFocused)
        {
            Cursor.lockState = CursorLockMode.Locked;
            captured = true;
            justCaptured = true;
        }

        if (captured)
        {
            Vector2 d = mouse.delta.ReadValue();
            yaw += d.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - d.y * mouseSensitivity, -35f, 45f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        float wheel = mouse.scroll.ReadValue().y;
        if (wheel > 0.1f) SelectGun(gunIndex + 1, false);
        else if (wheel < -0.1f) SelectGun(gunIndex - 1, false);

        if (!justCaptured)
        {
            if (mouse.leftButton.wasPressedThisFrame && Time.time >= nextSlash) StartCoroutine(Slash());
            if ((mouse.rightButton.isPressed || (kb != null && kb.fKey.isPressed)) && Time.time >= nextFire && guns != null && guns.Length > 0) StartCoroutine(Fire(guns[gunIndex]));
        }

        if (kb != null && kb.bKey.wasPressedThisFrame) Time.timeScale = Time.timeScale < 0.5f ? 1f : 0.12f;
        if (kb != null) TuneUpdate(kb);
        DSShake.Tick(Time.deltaTime);
    }

    void LateUpdate()
    {
        if (cam == null) return;
        SpreadArms();
        if (DSShake.amount > 0.0001f)
            cam.transform.localPosition = restPos + Random.insideUnitSphere * DSShake.amount;
        else
            cam.transform.localPosition = restPos;
    }

    Vector3 restPos;
    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (cam != null) restPos = cam.transform.localPosition;
    }

    IEnumerator Slash()
    {
        string clip = Slashes[slashIndex % Slashes.Length];
        slashIndex++;
        float len = ClipLength(clip, 1.1f);
        nextSlash = Time.time + len * 0.8f;
        arms.CrossFadeInFixedTime(clip, 0.06f, 2);
        if (trail != null) { trail.Clear(); trail.emitting = true; }

        yield return new WaitForSeconds(len * hitFraction);
        SwordHitTest();
        yield return new WaitForSeconds(len * 0.25f);
        if (trail != null) trail.emitting = false;
        yield return new WaitForSeconds(Mathf.Max(0f, len * 0.35f - 0.1f));
        arms.CrossFadeInFixedTime("Sword_Idle", 0.2f, 2);
    }

    void SwordHitTest()
    {
        if (cam == null) return;
        Vector3 centre = cam.transform.position + cam.transform.forward * (swordReach * 0.55f);
        Collider[] hits = Physics.OverlapSphere(centre, swordReach * 0.6f);
        Vector3 from = swordTip != null ? swordTip.position : cam.transform.position + cam.transform.forward;
        float best = float.MaxValue;
        Vector3 bestPoint = Vector3.zero;
        bool found = false;
        foreach (Collider c in hits)
        {
            if (c.GetComponentInParent<DSEnemyActor>() == null) continue;
            Vector3 p = c.ClosestPoint(from);
            float d = (p - from).sqrMagnitude;
            if (d < best) { best = d; bestPoint = p; found = true; }
        }
        if (found)
        {
            Vector3 n = (cam.transform.position - bestPoint).normalized;
            DSFx.Spawn("Hit_Blood", bestPoint, Quaternion.LookRotation(n), 1f);
            DSShake.Add(0.03f, 0.2f);
        }
    }

    int fireToken;

    IEnumerator Fire(Gun g)
    {
        int token = ++fireToken;
        bool auto = g.autoInterval > 0f;
        float len = auto ? g.autoInterval : ClipLength(g.shootClip, 0.5f);
        nextFire = Time.time + len;
        if (auto) arms.Play(g.shootClip, 1, 0f);
        else arms.CrossFadeInFixedTime(g.shootClip, 0.03f, 1);
        yield return new WaitForSeconds(g.fireDelay);
        if (g.muzzle != null && cam != null)
        {
            DSFx.Spawn(g.muzzleFx, g.muzzle.position, Quaternion.LookRotation(cam.transform.forward), 1f, g.muzzle);
            DSFx.CameraLight(new Color(1f, 0.75f, 0.4f), 2.5f, 5f, auto ? 0.05f : 0.08f);
            for (int i = 0; i < g.pellets; i++) Shoot(g);
            DSShake.Add(g.shake, auto ? 0.08f : 0.15f);
        }
        if (auto)
        {
            yield return new WaitForSeconds(g.autoInterval + 0.06f);
            if (token == fireToken) arms.CrossFadeInFixedTime(g.idleClip, 0.12f, 1);
            yield break;
        }
        yield return new WaitForSeconds(Mathf.Max(0.05f, len - g.fireDelay - 0.12f));
        arms.CrossFadeInFixedTime(g.idleClip, 0.15f, 1);
    }

    void Shoot(Gun g)
    {
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        if (g.spreadDeg > 0f)
            dir = Quaternion.AngleAxis(Random.Range(0f, 360f), cam.transform.forward) * Quaternion.AngleAxis(Random.Range(0f, g.spreadDeg), cam.transform.up) * dir;
        Vector3 end = origin + dir * 90f;
        RaycastHit hit;
        if (Physics.Raycast(origin, dir, out hit, 90f))
        {
            end = hit.point;
            bool enemy = hit.collider.GetComponentInParent<DSEnemyActor>() != null;
            DSFx.Spawn(enemy ? "Hit_Blood" : "Impact_Bullet", hit.point, Quaternion.LookRotation(hit.normal), enemy ? 0.7f : 1f);
        }
        DSFx.Beam("Tracer", g.muzzle.position, end, 0.05f, 0.07f);
    }
}
