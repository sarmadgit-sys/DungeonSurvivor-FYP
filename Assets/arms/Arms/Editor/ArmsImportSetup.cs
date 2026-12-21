using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FinalArmAssets.EditorTools
{
    public class ArmsImportPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (ArmsSetup.IsArmsTexture(assetPath))
                ArmsSetup.ConfigureTexture((TextureImporter)assetImporter, Path.GetFileNameWithoutExtension(assetPath));
        }

        void OnPreprocessModel()
        {
            if (ArmsSetup.IsArmsModel(assetPath))
                ArmsSetup.ConfigureModel((ModelImporter)assetImporter);
        }

        void OnPreprocessAnimation()
        {
            if (ArmsSetup.IsArmsModel(assetPath))
                ArmsSetup.ConfigureClips((ModelImporter)assetImporter);
        }
    }

    [InitializeOnLoad]
    public static class ArmsSetup
    {
        const string ModelFile = "Arms.fbx";
        const string FbxMaterialName = "Arms";

        static ArmsSetup()
        {
            EditorApplication.delayCall += () => Run(false);
        }

        [MenuItem("Tools/FP Arms/Set Up Arms Again")]
        static void RunFromMenu()
        {
            Run(true);
        }

        public static bool IsArmsModel(string path)
        {
            return Path.GetFileName(path) == ModelFile && File.Exists(Path.Combine(Path.GetDirectoryName(path), "Textures", "Arms_BaseColor.png"));
        }

        public static bool IsArmsTexture(string path)
        {
            string dir = Path.GetDirectoryName(path);
            return Path.GetFileName(path).StartsWith("Arms_") && Path.GetFileName(dir) == "Textures"
                   && File.Exists(Path.Combine(Path.GetDirectoryName(dir), ModelFile));
        }

        public static bool ConfigureTexture(TextureImporter ti, string name)
        {
            bool changed = false;
            bool normal = name.EndsWith("_Normal");
            bool colour = name.EndsWith("_BaseColor");
            bool alpha = name.EndsWith("_MetallicSmoothness") || name.EndsWith("_MaskMap");
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != type) { ti.textureType = type; changed = true; }
            if (!normal && ti.sRGBTexture != colour) { ti.sRGBTexture = colour; changed = true; }
            var alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (ti.alphaSource != alphaSource) { ti.alphaSource = alphaSource; changed = true; }
            if (ti.alphaIsTransparency) { ti.alphaIsTransparency = false; changed = true; }
            if (ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; changed = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; changed = true; }
            if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
            return changed;
        }

        public static bool ConfigureModel(ModelImporter mi)
        {
            bool changed = false;
            if (!mi.bakeAxisConversion) { mi.bakeAxisConversion = true; changed = true; }
            if (!mi.useFileScale) { mi.useFileScale = true; changed = true; }
            if (Math.Abs(mi.globalScale - 1f) > 1e-5f) { mi.globalScale = 1f; changed = true; }
            if (mi.importCameras) { mi.importCameras = false; changed = true; }
            if (mi.importLights) { mi.importLights = false; changed = true; }
            if (mi.importBlendShapes) { mi.importBlendShapes = false; changed = true; }
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; changed = true; }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
            if (!mi.importAnimation) { mi.importAnimation = true; changed = true; }
            if (mi.optimizeGameObjects) { mi.optimizeGameObjects = false; changed = true; }
            if (mi.animationCompression != ModelImporterAnimationCompression.KeyframeReduction)
            {
                mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                mi.animationRotationError = 0.1f;
                mi.animationPositionError = 0.1f;
                mi.animationScaleError = 0.1f;
                changed = true;
            }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }
            return changed;
        }

        static string CleanClipName(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        public static bool ConfigureClips(ModelImporter mi)
        {
            var current = mi.clipAnimations;
            if (current != null && current.Length > 0 && !current.Any(c => c.name.Contains("|")))
                return false;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
                return false;
            foreach (var c in clips)
            {
                c.name = CleanClipName(c.takeName);
                c.loopTime = c.name.EndsWith("_Idle");
            }
            mi.clipAnimations = clips;
            return true;
        }

        enum Pipeline { BuiltIn, Universal, HighDefinition }

        static Pipeline CurrentPipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return Pipeline.BuiltIn;
            string type = rp.GetType().FullName ?? "";
            if (type.Contains("HighDefinition")) return Pipeline.HighDefinition;
            if (type.Contains("Universal")) return Pipeline.Universal;
            return Pipeline.BuiltIn;
        }

        static Texture2D Tex(string folder, string name)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Textures/" + name + ".png");
        }

        static Material BuildMaterial(string folder)
        {
            var pipeline = CurrentPipeline();
            string shaderName = pipeline == Pipeline.Universal ? "Universal Render Pipeline/Lit"
                              : pipeline == Pipeline.HighDefinition ? "HDRP/Lit" : "Standard";
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("FP Arms: shader '" + shaderName + "' not found; the arms keep their imported material.");
                return null;
            }
            string matFolder = folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(matFolder))
                AssetDatabase.CreateFolder(folder, "Materials");
            string path = matFolder + "/Arms_" + pipeline + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Arms_" + pipeline };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            Texture2D baseMap = Tex(folder, "Arms_BaseColor"), normal = Tex(folder, "Arms_Normal"),
                      ms = Tex(folder, "Arms_MetallicSmoothness"), ao = Tex(folder, "Arms_AO"), mask = Tex(folder, "Arms_MaskMap");
            if (pipeline == Pipeline.Universal)
            {
                mat.SetFloat("_WorkflowMode", 1f);
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTexture("_MainTex", baseMap);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetColor("_Color", Color.white);
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1f);
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            else if (pipeline == Pipeline.HighDefinition)
            {
                mat.SetTexture("_BaseColorMap", baseMap);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_NormalMap", normal);
                mat.SetFloat("_NormalScale", 1f);
                mat.SetTexture("_MaskMap", mask);
                mat.SetFloat("_MetallicRemapMin", 0f); mat.SetFloat("_MetallicRemapMax", 1f);
                mat.SetFloat("_SmoothnessRemapMin", 0f); mat.SetFloat("_SmoothnessRemapMax", 1f);
                mat.SetFloat("_AORemapMin", 0f); mat.SetFloat("_AORemapMax", 1f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
                mat.EnableKeyword("_MASKMAP");
                var utils = Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
                var reset = utils?.GetMethod("ResetMaterialKeywords", BindingFlags.Public | BindingFlags.Static);
                reset?.Invoke(null, new object[] { mat });
            }
            else
            {
                mat.SetTexture("_MainTex", baseMap);
                mat.SetColor("_Color", Color.white);
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1f);
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_GlossMapScale", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICGLOSSMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Run(bool verbose)
        {
            foreach (string guid in AssetDatabase.FindAssets("Arms t:Model"))
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsArmsModel(modelPath))
                    continue;
                string folder = Path.GetDirectoryName(modelPath).Replace('\\', '/');
                int fixedTextures = 0;
                foreach (string texGuid in AssetDatabase.FindAssets("Arms_ t:Texture2D", new[] { folder + "/Textures" }))
                {
                    string texPath = AssetDatabase.GUIDToAssetPath(texGuid);
                    var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (ti != null && ConfigureTexture(ti, Path.GetFileNameWithoutExtension(texPath)))
                    {
                        ti.SaveAndReimport();
                        fixedTextures++;
                    }
                }
                var mi = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (mi == null)
                    continue;
                bool reimport = ConfigureModel(mi);
                reimport |= ConfigureClips(mi);
                var mat = BuildMaterial(folder);
                if (mat != null)
                {
                    var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), FbxMaterialName);
                    var map = mi.GetExternalObjectMap();
                    if (!map.TryGetValue(key, out var existing) || existing != mat)
                    {
                        mi.AddRemap(key, mat);
                        reimport = true;
                    }
                }
                AssetDatabase.SaveAssets();
                if (reimport)
                    mi.SaveAndReimport();
                if (verbose || reimport || fixedTextures > 0)
                    Debug.Log("FP Arms: set up " + modelPath + " (" + CurrentPipeline() + " material, "
                              + mi.clipAnimations.Length + " clips, " + fixedTextures + " textures fixed).");
            }
        }
    }
}
