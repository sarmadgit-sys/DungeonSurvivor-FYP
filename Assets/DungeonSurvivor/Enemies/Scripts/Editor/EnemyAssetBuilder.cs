using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyAssetBuilder
{
    static readonly string[] Characters =
        { "Goblin", "FungalOgre", "BlindAssassin", "CinderElemental", "SkeletonArcher", "Spellcaster", "TheMaiden" };

    static readonly Dictionary<string, float> Glow = new Dictionary<string, float>
        { { "FungalOgre", 3f }, { "CinderElemental", 6f }, { "Spellcaster", 8f } };

    static string PackageRoot()
    {
        foreach (string guid in AssetDatabase.FindAssets("EnemyAssetBuilder t:MonoScript"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith("/Scripts/Editor/EnemyAssetBuilder.cs")) continue;
            return path.Substring(0, path.Length - "/Scripts/Editor/EnemyAssetBuilder.cs".Length);
        }
        return null;
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }

    [MenuItem("Tools/Dungeon Survivor/1. Build Enemy Assets")]
    public static void Build()
    {
        string root = PackageRoot();
        if (root == null) { Debug.LogError("Keep the package folder layout: .../Scripts/Editor/EnemyAssetBuilder.cs"); return; }
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            EditorUtility.DisplayDialog("Dungeon Survivor", "URP Lit shader not found. This package needs a URP project.", "OK");
            return;
        }
        EnsureFolder(root, "Materials");
        EnsureFolder(root, "Animators");
        EnsureFolder(root, "Prefabs");

        int built = 0;
        foreach (string c in Characters)
        {
            string dir = root + "/Characters/" + c;
            string fbx = dir + "/" + c + ".fbx";
            if (!File.Exists(fbx)) { Debug.LogWarning("Missing " + fbx); continue; }
            EditorUtility.DisplayProgressBar("Dungeon Survivor", c, built / (float)Characters.Length);

            Material mat = BuildMaterial(root, c, lit);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), c + "_MAT"), mat);
            AssetDatabase.WriteImportSettingsIfDirty(fbx);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);

            AnimatorController controller = BuildController(root, c, fbx);
            BuildPrefab(root, c, fbx, dir + "/" + c + "_anim.json", controller);
            built++;
        }
        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        Debug.Log("Dungeon Survivor: built " + built + " enemies. Prefabs are in " + root + "/Prefabs");
    }

    static Texture2D LoadTexture(string path, bool normal, bool linear)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool srgb = !linear && !normal;
        if (imp.textureType != type || (!normal && imp.sRGBTexture != srgb))
        {
            imp.textureType = type;
            if (!normal) imp.sRGBTexture = srgb;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material BuildMaterial(string root, string c, Shader lit)
    {
        string path = root + "/Materials/" + c + "_MAT.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = lit;
        string t = root + "/Characters/" + c + "/Textures/" + c + "_";

        Texture2D baseMap = LoadTexture(t + "BaseColor.png", false, false);
        mat.SetTexture("_BaseMap", baseMap);
        mat.SetColor("_BaseColor", Color.white);

        Texture2D normal = LoadTexture(t + "Normal.png", true, true);
        if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }

        Texture2D metal = LoadTexture(t + "MetallicSmoothness.png", false, true);
        if (metal != null)
        {
            mat.SetTexture("_MetallicGlossMap", metal);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);
        }
        else { mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", 0.3f); }

        Texture2D ao = LoadTexture(t + "AO.png", false, true);
        if (ao != null) { mat.SetTexture("_OcclusionMap", ao); mat.EnableKeyword("_OCCLUSIONMAP"); }

        float glow;
        Texture2D emission = Glow.TryGetValue(c, out glow) ? LoadTexture(t + "Emission.png", false, false) : null;
        if (emission != null)
        {
            mat.SetTexture("_EmissionMap", emission);
            mat.SetColor("_EmissionColor", new Color(glow, glow, glow, 1f));
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static AnimatorController BuildController(string root, string c, string fbx)
    {
        string path = root + "/Animators/" + c + ".controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .Where(a => !a.name.StartsWith("__preview__")).OrderBy(a => a.name);
        foreach (AnimationClip clip in clips)
        {
            AnimatorState state = machine.AddState(clip.name);
            state.motion = clip;
            if (clip.name == c + "_Idle") machine.defaultState = state;
        }
        return controller;
    }

    static void BuildPrefab(string root, string c, string fbx, string jsonPath, AnimatorController controller)
    {
        string path = root + "/Prefabs/" + c + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        var animator = go.GetComponent<Animator>();
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        go.AddComponent<EnemyAnimEvents>();
        var motion = go.AddComponent<EnemyClipMotion>();
        motion.animJson = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
        motion.enabled = false;
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    [MenuItem("Tools/Dungeon Survivor/2. Create VFX Preview Scene")]
    public static void PreviewScene()
    {
        string root = PackageRoot();
        if (root == null) return;
        if (!AssetDatabase.IsValidFolder(root + "/Prefabs")) Build();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(5f, 1f, 3f);

        for (int i = 0; i < Characters.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Prefabs/" + Characters[i] + ".prefab");
            if (prefab == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = new Vector3((i - 3) * 5f, 0f, 0f);
        }
        new GameObject("VfxPreviewPanel").AddComponent<VfxPreviewPanel>();
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 4f, 22f);
            cam.transform.rotation = Quaternion.Euler(7f, 180f, 0f);
        }
        EnsureFolder(root, "Scenes");
        EditorSceneManager.SaveScene(scene, root + "/Scenes/VfxPreview.unity");
    }
}
