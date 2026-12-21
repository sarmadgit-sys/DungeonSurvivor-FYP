using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class EnemyAnimPostprocessor : AssetPostprocessor
{
    [System.Serializable] public class AnimEvt { public string name; public int frame; }

    [System.Serializable]
    public class AnimClipInfo
    {
        public string take; public string name; public bool loop; public bool rootMotion;
        public int frames; public float fps; public string note; public AnimEvt[] events;
    }

    [System.Serializable] public class AnimFile { public string character; public string rig; public int fps; public AnimClipInfo[] clips; }

    static AnimFile Load(string modelPath)
    {
        string dir = Path.GetDirectoryName(modelPath);
        string json = Path.Combine(dir, Path.GetFileNameWithoutExtension(modelPath) + "_anim.json");
        if (!File.Exists(json)) return null;
        return JsonUtility.FromJson<AnimFile>(File.ReadAllText(json));
    }

    void OnPreprocessModel()
    {
        AnimFile data = Load(assetPath);
        if (data == null) return;
        var imp = (ModelImporter)assetImporter;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.motionNodeName = data.rig + "/Root";
        imp.importAnimation = true;
    }

    void OnPreprocessAnimation()
    {
        AnimFile data = Load(assetPath);
        if (data == null || data.clips == null) return;
        var imp = (ModelImporter)assetImporter;
        var byTake = new Dictionary<string, AnimClipInfo>();
        foreach (AnimClipInfo c in data.clips) { byTake[c.take] = c; byTake[c.name] = c; }

        var result = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation clip in imp.defaultClipAnimations)
        {
            AnimClipInfo info;
            string shortName = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
            if (!byTake.TryGetValue(clip.takeName, out info) && !byTake.TryGetValue(shortName, out info)) { result.Add(clip); continue; }
            clip.name = info.name;
            clip.loopTime = info.loop;
            clip.loopPose = false;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = !info.rootMotion;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            float span = Mathf.Max(1f, clip.lastFrame - clip.firstFrame);
            var events = new List<AnimationEvent>();
            if (info.events != null)
            {
                foreach (AnimEvt e in info.events)
                {
                    var ev = new AnimationEvent();
                    ev.functionName = "OnAnimEvent";
                    ev.stringParameter = e.name;
                    ev.time = Mathf.Clamp01((e.frame - 1 - clip.firstFrame) / span);
                    events.Add(ev);
                }
            }
            clip.events = events.ToArray();
            result.Add(clip);
        }
        imp.clipAnimations = result.ToArray();
    }
}
