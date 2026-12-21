using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WeaponAssetBuilder
{
    static readonly string[] Weapons = { "Sword", "Rifle_M16", "Revolver_Peacemaker", "Shotgun_Pump" };

    static readonly Dictionary<string, float> Glow = new Dictionary<string, float> { { "Sword", 3f } };

    static readonly HashSet<string> DoubleSided = new HashSet<string> { "Sword" };

    static string PackageRoot()
    {
        foreach (string guid in AssetDatabase.FindAssets("WeaponAssetBuilder t:MonoScript"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            const string tail = "/Scripts/Editor/WeaponAssetBuilder.cs";
            if (path.EndsWith(tail)) return path.Substring(0, path.Length - tail.Length);
        }
        return null;
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }

    static Texture2D Tex(string dir, string name, string suffix, bool srgb, bool normal = false)
    {
        string path = dir + "/Textures/" + name + "_" + suffix + ".png";
        if (!File.Exists(path)) return null;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool dirty = false;
            var wantType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
            if (!normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
            if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (dirty) imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem("Tools/Dungeon Survivor/3. Build Weapon Assets")]
    public static void Build()
    {
        string root = PackageRoot();
        if (root == null) { Debug.LogError("Keep the package folder layout: .../Scripts/Editor/WeaponAssetBuilder.cs"); return; }
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            EditorUtility.DisplayDialog("Dungeon Survivor", "URP Lit shader not found. This package needs a URP project.", "OK");
            return;
        }
        EnsureFolder(root, "Materials");
        EnsureFolder(root, "Prefabs");

        int built = 0;
        foreach (string w in Weapons)
        {
            string dir = root + "/" + w;
            string fbx = dir + "/" + w + ".fbx";
            if (!File.Exists(fbx)) { Debug.LogWarning("Missing " + fbx); continue; }

            var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi != null && mi.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importTangents = ModelImporterTangents.CalculateMikk;
                mi.SaveAndReimport();
            }

            string matPath = root + "/Materials/" + w + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = lit;

            var baseMap = Tex(dir, w, "BaseColor", true);
            var msMap = Tex(dir, w, "MetallicSmoothness", false);
            var nrmMap = Tex(dir, w, "Normal", false, true);
            var aoMap = Tex(dir, w, "AO", false);
            var emMap = Tex(dir, w, "Emission", true);

            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            if (msMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", msMap);
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (nrmMap != null)
            {
                mat.SetTexture("_BumpMap", nrmMap);
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (aoMap != null)
            {
                mat.SetTexture("_OcclusionMap", aoMap);
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            if (emMap != null && Glow.TryGetValue(w, out float g))
            {
                mat.SetTexture("_EmissionMap", emMap);
                mat.SetColor("_EmissionColor", Color.white * g);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            if (DoubleSided.Contains(w)) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);

            string prefabPath = root + "/Prefabs/" + w + ".prefab";
            if (!File.Exists(prefabPath))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
                Object.DestroyImmediate(inst);
            }
            built++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Dungeon Survivor: built " + built + " weapon(s) in " + root);
    }

    [MenuItem("Tools/Dungeon Survivor/4. Create Weapon Preview Scene")]
    public static void CreatePreviewScene()
    {
        string root = PackageRoot();
        if (root == null) { Debug.LogError("Keep the package folder layout: .../Scripts/Editor/WeaponAssetBuilder.cs"); return; }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        float x = 0f;
        foreach (string w in Weapons)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Prefabs/" + w + ".prefab");
            if (prefab == null) { Debug.LogWarning("Run '3. Build Weapon Assets' first (missing prefab for " + w + ")"); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = new Vector3(x, 1.5f, 0f);
            x += 6f;
        }
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(x * 0.5f - 3f, 2f, -12f);
            cam.transform.rotation = Quaternion.identity;
        }
        string dir = root + "/Scenes";
        EnsureFolder(root, "Scenes");
        EditorSceneManager.SaveScene(scene, dir + "/WeaponPreview.unity");
    }
}
