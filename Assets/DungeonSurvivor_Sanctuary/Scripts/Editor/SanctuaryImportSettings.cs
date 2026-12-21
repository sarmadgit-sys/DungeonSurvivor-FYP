using UnityEditor;
using UnityEngine;

namespace DungeonSurvivor.Sanctuary.EditorTools
{
    public class SanctuaryImportSettings : AssetPostprocessor
    {
        const string Root = "DungeonSurvivor_Sanctuary";

        static bool InPackage(string path) => path.Replace('\\', '/').Contains("/" + Root + "/");

        void OnPreprocessModel()
        {
            if (!InPackage(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.meshOptimizationFlags = MeshOptimizationFlags.Everything;
            mi.indexFormat = ModelImporterIndexFormat.Auto;
            mi.isReadable = true;
            mi.addCollider = false;
            mi.generateSecondaryUV = true;
            mi.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate;
            mi.secondaryUVMinLightmapResolution = 10f;
            mi.secondaryUVMinObjectScale = 1f;
        }

        void OnPreprocessTexture()
        {
            if (!InPackage(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = TextureWrapMode.Repeat;
            if (n.EndsWith("_Normal"))
            {
                ti.textureType = TextureImporterType.NormalMap;
            }
            else if (n.EndsWith("_Mask") || n.EndsWith("_MetallicSmoothness") || n.EndsWith("_AO"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }
            if (n.StartsWith("FX_"))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 512;
            }
            if (n.StartsWith("M_RugPersian") || n.StartsWith("GB_Glow_Portal") || n.StartsWith("M_BookLeather"))
                ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
