using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class DSSceneBuilder
{
    const string Base = "Assets/DungeonSurvivor";
    const string ArmsFbx = Base + "/Arms/Arms.fbx";

    static readonly string[] Characters = { "TheMaiden", "Goblin", "FungalOgre", "BlindAssassin", "CinderElemental", "SkeletonArcher", "Spellcaster" };
    static readonly float[] Heights = { 1.6f, 1.55f, 3.4f, 1.8f, 3.2f, 1.9f, 3.0f };

    [MenuItem("Tools/Dungeon Survivor/6. Build Everything (assets + scene)")]
    public static void BuildEverything()
    {
        EnemyAssetBuilder.Build();
        WeaponAssetBuilder.Build();
        DSFxBuilder.BuildAll();
        BuildScene();
    }

    [MenuItem("Tools/Dungeon Survivor/7. Rebuild Player and Scene only")]
    public static void BuildScene()
    {
        EnsureFolder(Base, "Prefabs");
        EnsureFolder(Base, "Scenes");
        EnsureFolder(Base, "Animators");
        EnsureFolder(Base, "Environment");

        var armsModel = AssetDatabase.LoadAssetAtPath<GameObject>(ArmsFbx);
        if (armsModel == null) { Debug.LogError("DSSceneBuilder: " + ArmsFbx + " not found"); return; }

        AvatarMask left = MakeMask(armsModel, "L_Shoulder", Base + "/Animators/Arms_LeftArm.mask");
        AvatarMask right = MakeMask(armsModel, "R_Shoulder", Base + "/Animators/Arms_RightArm.mask");
        AnimatorController controller = BuildArmsController(Base + "/Animators/Arms_FP.controller", left, right);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.18f, 0.24f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.035f, 0.035f, 0.06f);

        var sun = new GameObject("Directional Light");
        var sl = sun.AddComponent<Light>();
        sl.type = LightType.Directional;
        sl.color = new Color(0.7f, 0.74f, 0.95f);
        sl.intensity = 0.9f;
        sl.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -25f, 0f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, 0f, 14f);
        ground.transform.localScale = new Vector3(8f, 1f, 6f);
        ground.GetComponent<Renderer>().sharedMaterial = BuildGroundMaterial();

        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = BuildVolumeProfile();

        GameObject player = BuildPlayer(armsModel, controller);
        string playerPath = Base + "/Prefabs/DS_Player.prefab";
        GameObject playerPrefab = PrefabUtility.SaveAsPrefabAsset(player, playerPath);
        Object.DestroyImmediate(player);
        GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        playerInstance.transform.position = Vector3.zero;

        var dirGo = new GameObject("Enemy Director");
        var dir = dirGo.AddComponent<DSEnemyDirector>();
        dir.slots = new DSEnemyDirector.Slot[Characters.Length];
        for (int i = 0; i < Characters.Length; i++)
        {
            var s = new DSEnemyDirector.Slot();
            s.character = Characters[i];
            s.height = Heights[i];
            s.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Enemies/Prefabs/" + Characters[i] + ".prefab");
            if (s.prefab == null) Debug.LogWarning("DSSceneBuilder: enemy prefab missing for " + Characters[i]);
            dir.slots[i] = s;
        }
        var hudGo = new GameObject("HUD");
        var hud = hudGo.AddComponent<DSHud>();
        hud.player = playerInstance.GetComponent<DSPlayer>();

        EditorSceneManager.SaveScene(scene, Base + "/Scenes/VfxTest.unity");
        Debug.Log("DSSceneBuilder: scene saved to " + Base + "/Scenes/VfxTest.unity. Press Play.");
    }

    static GameObject BuildPlayer(GameObject armsModel, AnimatorController controller)
    {
        var player = new GameObject("DS_Player");
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 250f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.05f);
        camGo.AddComponent<AudioListener>();
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;

        var arms = (GameObject)PrefabUtility.InstantiatePrefab(armsModel);
        arms.name = "Arms";
        arms.transform.SetParent(camGo.transform, false);
        arms.transform.localRotation = Quaternion.identity;
        Vector3 armsPos = new Vector3(0f, -1.36f, -0.14f);
        Transform mount = FindDeep(arms.transform, "FP_Camera_Mount");
        if (mount != null) armsPos = -(mount.position - arms.transform.position);
        arms.transform.localPosition = armsPos;

        var anim = arms.GetComponent<Animator>();
        if (anim == null) anim = arms.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var smr in arms.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = ShadowCastingMode.Off;
        }

        var dp = player.AddComponent<DSPlayer>();
        dp.cam = cam;
        dp.arms = anim;
        dp.swordPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Weapons/Prefabs/Sword.prefab");
        dp.swordLength = 1.15f;
        dp.swordEuler = new Vector3(-22f, 0f, 0f);
        dp.swordBaked = true;
        dp.swordBakedPos = new Vector3(0.00212f, 0.08598f, 0.01601f);
        dp.swordBakedEuler = new Vector3(33.3f, 13.5f, 181.2f);
        dp.swordBakedScale = 0.2533f;
        dp.guns = new DSPlayer.Gun[3];
        dp.guns[0] = MakeGun("Peacemaker Revolver", "Revolver_Peacemaker", "Revolver_Idle", "Revolver_Shoot", "Muzzle_Revolver", 0.34f, 1, 0.3f, 0.04f, 0.035f);
        dp.guns[0].baked = true;
        dp.guns[0].bakedPos = new Vector3(-0.05989f, 0.24685f, -0.05846f);
        dp.guns[0].bakedEuler = new Vector3(80.8f, 42.5f, 231.2f);
        dp.guns[0].bakedScale = 0.2496f;
        dp.guns[1] = MakeGun("M16 Rifle", "Rifle_M16", "Rifle_Idle", "Rifle_Shoot", "Muzzle_Rifle", 0.95f, 1, 0.4f, 0.03f, 0.025f);
        dp.guns[2] = MakeGun("Pump Shotgun", "Shotgun_Pump", "Shotgun_Idle", "Shotgun_Shoot", "Muzzle_Shotgun", 1.0f, 8, 3.5f, 0.05f, 0.08f);
        dp.swordSeat = false;
        dp.guns[0].seat = dp.guns[1].seat = dp.guns[2].seat = false;
        dp.guns[0].aimTweak = new Vector3(9f, 0f, 0f);
        dp.guns[2].aimTweak = new Vector3(0f, 7f, 0f);
        dp.guns[2].handShift = new Vector3(-0.03f, 0f, 0f);
        dp.guns[0].gripFrac = new Vector2(0.85f, 0.28f);
        dp.guns[1].gripFrac = new Vector2(0.65f, 0.19f);
        dp.guns[2].gripFrac = new Vector2(0.79f, 0.59f);
        dp.guns[1].autoInterval = 0.09f;
        dp.guns[1].baked = true;
        dp.guns[1].bakedPos = new Vector3(-0.06915f, 0.18027f, -0.06149f);
        dp.guns[1].bakedEuler = new Vector3(68.5f, 73.3f, 260.4f);
        dp.guns[1].bakedScale = 0.1330f;
        dp.guns[2].baked = true;
        dp.guns[2].bakedPos = new Vector3(-0.06239f, 0.24051f, 0.01222f);
        dp.guns[2].bakedEuler = new Vector3(69.7f, 102.9f, 304.0f);
        dp.guns[2].bakedScale = 0.1152f;
        dp.guns[1].aim = new Vector3(0f, 0f, -1f);
        dp.guns[2].aim = new Vector3(0f, 0f, -1f);
        return player;
    }

    static DSPlayer.Gun MakeGun(string label, string prefabName, string idle, string shoot, string muzzle, float length, int pellets, float spread, float delay, float shake)
    {
        var g = new DSPlayer.Gun();
        g.label = label;
        g.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Weapons/Prefabs/" + prefabName + ".prefab");
        if (g.prefab == null) Debug.LogWarning("DSSceneBuilder: weapon prefab missing: " + prefabName);
        g.idleClip = idle;
        g.shootClip = shoot;
        g.muzzleFx = muzzle;
        g.length = length;
        g.pellets = pellets;
        g.spreadDeg = spread;
        g.fireDelay = delay;
        g.shake = shake;
        return g;
    }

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

    static AvatarMask MakeMask(GameObject model, string startBone, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<AvatarMask>(path) != null) AssetDatabase.DeleteAsset(path);
        var mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        Transform t = FindDeep(model.transform, startBone);
        if (t == null) Debug.LogError("DSSceneBuilder: bone not found for mask: " + startBone);
        else mask.AddTransformPath(t, true);
        AssetDatabase.CreateAsset(mask, path);
        Debug.Log("DSSceneBuilder: mask " + startBone + " has " + mask.transformCount + " transforms");
        return mask;
    }

    static AnimatorController BuildArmsController(string path, AvatarMask left, AvatarMask right)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
        var c = AnimatorController.CreateAnimatorControllerAtPath(path);
        var clips = new Dictionary<string, AnimationClip>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ArmsFbx))
        {
            var ac = o as AnimationClip;
            if (ac != null && !ac.name.StartsWith("__preview__")) clips[ac.name] = ac;
        }
        Debug.Log("DSSceneBuilder: arms clips found: " + string.Join(", ", new List<string>(clips.Keys).ToArray()));

        AnimatorStateMachine sm0 = c.layers[0].stateMachine;
        AddState(sm0, clips, "Sword_Idle", true);

        c.AddLayer("RightArm");
        c.AddLayer("LeftArm");
        AnimatorControllerLayer[] layers = c.layers;

        AnimatorStateMachine smR = layers[1].stateMachine;
        AddState(smR, clips, "Revolver_Idle", true);
        foreach (string n in new[] { "Rifle_Idle", "Shotgun_Idle", "Revolver_Shoot", "Rifle_Shoot", "Shotgun_Shoot" }) AddState(smR, clips, n, false);
        layers[1].avatarMask = right;
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;

        AnimatorStateMachine smL = layers[2].stateMachine;
        AddState(smL, clips, "Sword_Idle", true);
        foreach (string n in new[] { "Sword_Slash_LeftToRight", "Sword_Slash_RightToLeft", "Sword_Slash_Overhead", "Sword_Thrust" }) AddState(smL, clips, n, false);
        layers[2].avatarMask = left;
        layers[2].defaultWeight = 1f;
        layers[2].blendingMode = AnimatorLayerBlendingMode.Override;

        c.layers = layers;
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        return c;
    }

    static void AddState(AnimatorStateMachine sm, Dictionary<string, AnimationClip> clips, string name, bool isDefault)
    {
        AnimationClip clip;
        if (!clips.TryGetValue(name, out clip)) { Debug.LogWarning("DSSceneBuilder: arms clip not found: " + name); }
        AnimatorState st = sm.AddState(name);
        st.motion = clip;
        if (isDefault) sm.defaultState = st;
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }

    static Material BuildGroundMaterial()
    {
        string texPath = Base + "/Environment/DS_Floor.png";
        int size = 512;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.5f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.3f + Mathf.PerlinNoise(x * 0.4f, y * 0.4f) * 0.2f;
                float v = 0.16f + n * 0.14f;
                int gx = x % 128, gy = y % 128;
                if (gx < 3 || gy < 3) v *= 0.45f;
                byte b = (byte)(Mathf.Clamp01(v) * 255f);
                px[y * size + x] = new Color32(b, (byte)(b * 0.97f), (byte)(b * 1.05f > 255f ? 255 : b * 1.05f), 255);
            }
        t.SetPixels32(px);
        t.Apply();
        File.WriteAllBytes(texPath, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

        string matPath = Base + "/Environment/DS_Ground.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", new Vector2(12f, 9f));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.25f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static VolumeProfile BuildVolumeProfile()
    {
        string path = Base + "/Environment/DS_Volume.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.72f);
        AssetDatabase.AddObjectToAsset(bloom, profile);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        AssetDatabase.AddObjectToAsset(tone, profile);

        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.25f);
        AssetDatabase.AddObjectToAsset(vig, profile);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }
}
