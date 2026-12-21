using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DungeonSurvivor.EditorTools
{
    public static class DSExport
    {
        const string Root = "Assets/DungeonSurvivor";

        [MenuItem("Tools/Dungeon Survivor/8. Export Developer Package")]
        public static void ExportPackage()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string outDir = Path.GetFullPath(Path.Combine(projectRoot, "..", "..", "developer package"));
            Directory.CreateDirectory(outDir);

            var paths = new List<string>();
            foreach (string p in AssetDatabase.GetAllAssetPaths())
            {
                if (!p.StartsWith(Root + "/")) continue;
                if (AssetDatabase.IsValidFolder(p)) continue;
                if (p.EndsWith("/DSImport.cs")) continue;
                paths.Add(p);
            }

            string file = Path.Combine(outDir, "DungeonSurvivor_VFX.unitypackage");
            AssetDatabase.ExportPackage(paths.ToArray(), file, ExportPackageOptions.Default);

            foreach (string doc in new[] { "README_VFX.md", "CONTEXT_MEMORY.md" })
            {
                string src = Path.Combine(projectRoot, Root, doc);
                if (File.Exists(src)) File.Copy(src, Path.Combine(outDir, doc), true);
            }
            Debug.Log("DSExport: " + paths.Count + " assets -> " + file);
        }
    }
}
