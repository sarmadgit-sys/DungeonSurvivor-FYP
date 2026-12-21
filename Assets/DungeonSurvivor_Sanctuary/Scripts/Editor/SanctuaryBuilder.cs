using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSurvivor.Sanctuary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DungeonSurvivor.Sanctuary.EditorTools
{
    [Serializable] public class SanMaterial
    {
        public string name, shader, albedoTex, normalTex, maskTex, emissionTex, occlusionTex;
        public float[] baseColor, emissionColor;
        public float metallic, smoothness, emissionIntensity, alpha = 1f, normalScale = 1f;
        public bool bakedEmission;
    }

    [Serializable] public class SanLight
    {
        public string name, type;
        public float[] color, areaSize;
        public float intensity, range, spotAngle, innerSpotAngle, flicker, shadowRadius;
        public bool realtimeFlicker;
    }

    [Serializable] public class SanFog { public float[] color, portalColor; public float density; }
    [Serializable] public class SanObject { public string name; public int tris; }

    [Serializable] public class SanData
    {
        public int version;
        public SanMaterial[] materials;
        public SanLight[] lights;
        public string[] probeLit;
        public SanFog fog;
        public SanObject[] objects;
    }

    public class SanctuaryBuilder : EditorWindow
    {
        float lightScale = 1f;
        float emissionScale = 1f;
        bool realtimeFlicker = false;
        bool colliders = true;
        Vector2 scroll;

        [MenuItem("Tools/Dungeon Survivor/Sanctuary Builder")]
        static void Open() => GetWindow<SanctuaryBuilder>("Sanctuary Builder");

        void OnEnable()
        {
            lightScale = EditorPrefs.GetFloat("DS_San_LightScale", 1f);
            emissionScale = EditorPrefs.GetFloat("DS_San_EmissionScale", 1f);
            realtimeFlicker = EditorPrefs.GetBool("DS_San_Flicker", false);
            colliders = EditorPrefs.GetBool("DS_San_Colliders", true);
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Dungeon Survivor - Sanctuary", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("1) Build the scene. 2) Bake lighting (a few minutes on the GPU). " +
                                    "Light and emission scales calibrate the Blender values; 1 = converted 1:1.", MessageType.Info);
            lightScale = EditorGUILayout.Slider("Light intensity scale", lightScale, 0.1f, 5f);
            emissionScale = EditorGUILayout.Slider("Emission scale", emissionScale, 0.1f, 5f);
            realtimeFlicker = EditorGUILayout.Toggle(new GUIContent("Realtime flicker lights",
                "Chandelier, torches, lanterns and braziers become Mixed lights that flicker. Costs performance; " +
                "needs the Forward+ rendering path. Off = everything baked (fastest)."), realtimeFlicker);
            colliders = EditorGUILayout.Toggle("Add mesh colliders", colliders);
            EditorPrefs.SetFloat("DS_San_LightScale", lightScale);
            EditorPrefs.SetFloat("DS_San_EmissionScale", emissionScale);
            EditorPrefs.SetBool("DS_San_Flicker", realtimeFlicker);
            EditorPrefs.SetBool("DS_San_Colliders", colliders);
            EditorGUILayout.Space();
            if (GUILayout.Button("1. Build Sanctuary Scene", GUILayout.Height(32))) Build(lightScale, emissionScale, realtimeFlicker, colliders);
            if (GUILayout.Button("2. Bake Lighting", GUILayout.Height(32))) Bake();
            EditorGUILayout.Space();
            if (GUILayout.Button("Apply light scale / flicker to the open scene")) ApplyLights(lightScale, realtimeFlicker);
            EditorGUILayout.EndScrollView();
        }

        static string RootFolder()
        {
            var guid = AssetDatabase.FindAssets("SanctuaryBuilder t:MonoScript").FirstOrDefault();
            if (guid == null) throw new Exception("SanctuaryBuilder.cs not found");
            string p = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            return p.Substring(0, p.IndexOf("/Scripts/Editor/", StringComparison.Ordinal));
        }

        static string Folder(string root, string sub)
        {
            string p = root + "/" + sub;
            if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(root, sub);
            return p;
        }

        static Color Lin(float[] c, float mul = 1f)
        {
            if (c == null || c.Length < 3) return Color.black;
            return new Color(c[0] * mul, c[1] * mul, c[2] * mul, 1f).gamma;
        }

        public static void Build(float lightScale, float emissionScale, bool flicker, bool addColliders)
        {
            string root = RootFolder();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "/Data/sanctuary_data.json");
            if (json == null) { EditorUtility.DisplayDialog("Sanctuary", "Data/sanctuary_data.json is missing.", "OK"); return; }
            var data = JsonUtility.FromJson<SanData>(json.text);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Models/Sanctuary.fbx");
            if (model == null) { EditorUtility.DisplayDialog("Sanctuary", "Models/Sanctuary.fbx is missing.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                EditorUtility.DisplayProgressBar("Sanctuary", "Materials", 0.1f);
                var mats = BuildMaterials(root, data, emissionScale);

                EditorUtility.DisplayProgressBar("Sanctuary", "Scene", 0.25f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var env = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(env, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                env.name = "Sanctuary_Environment";
                var all = new Dictionary<string, Transform>(StringComparer.Ordinal);
                foreach (var t in env.GetComponentsInChildren<Transform>(true))
                    if (!all.ContainsKey(t.name)) all[t.name] = t;

                var markers = new GameObject("Sanctuary_Markers").transform;
                var fxRoot = new GameObject("Sanctuary_FX").transform;
                var lightRoot = new GameObject("Sanctuary_Lights").transform;
                var probeLit = new HashSet<string>(data.probeLit ?? new string[0]);

                EditorUtility.DisplayProgressBar("Sanctuary", "Renderers", 0.35f);
                var boxes = new Dictionary<string, Bounds>();
                foreach (var mr in env.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var go = mr.gameObject;
                    string n = go.name;
                    if (n.StartsWith("FXBOX_")) { boxes[n.Substring(6)] = mr.bounds; go.transform.SetParent(markers, true); go.SetActive(false); continue; }
                    if (n.StartsWith("FX_FlamePoints")) { go.transform.SetParent(markers, true); mr.enabled = false; continue; }
                    var shared = mr.sharedMaterials;
                    for (int i = 0; i < shared.Length; i++)
                    {
                        string key = WeaponMaterial(n) ?? (shared[i] != null ? Clean(shared[i].name) : "");
                        if (mats.TryGetValue(key, out var m)) shared[i] = m;
                    }
                    mr.sharedMaterials = shared;
                    if (n.StartsWith("FX_Shaft"))
                    {
                        go.transform.SetParent(fxRoot, true);
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        mr.lightProbeUsage = LightProbeUsage.Off;
                        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                        continue;
                    }
                    bool small = probeLit.Any(p => n.StartsWith(p, StringComparison.Ordinal));
                    var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic |
                                StaticEditorFlags.OccludeeStatic;
                    if (!small) flags |= StaticEditorFlags.OccluderStatic;
                    GameObjectUtility.SetStaticEditorFlags(go, flags);
                    mr.receiveGI = small ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;
                    var so = new SerializedObject(mr);
                    var sl = so.FindProperty("m_ScaleInLightmap");
                    if (sl != null) { sl.floatValue = n.StartsWith("SL_Bookcase") ? 0.6f : 1f; so.ApplyModifiedPropertiesWithoutUndo(); }
                    if (addColliders && !small && !n.StartsWith("SAN_Portal") && go.GetComponent<Collider>() == null)
                        go.AddComponent<MeshCollider>();
                }

                EditorUtility.DisplayProgressBar("Sanctuary", "Lights", 0.5f);
                BuildLights(data, all, lightRoot, lightScale, flicker);

                EditorUtility.DisplayProgressBar("Sanctuary", "Flames, dust, portal", 0.6f);
                BuildFlames(root, all, fxRoot);
                BuildMotes(root, boxes, fxRoot);
                if (all.TryGetValue("SAN_PortalMembrane", out var portal)) PortalSwirl(portal.gameObject);

                EditorUtility.DisplayProgressBar("Sanctuary", "Atmosphere and post-processing", 0.7f);
                Atmosphere(data);
                var vol = PostVolume(root);

                EditorUtility.DisplayProgressBar("Sanctuary", "Probes", 0.8f);
                Physics.SyncTransforms();
                Probes(boxes);
                LightingAsset(root);
                PreviewCamera();

                EditorUtility.DisplayProgressBar("Sanctuary", "Saving", 0.95f);
                string scenes = Folder(root, "Scenes");
                EditorSceneManager.SaveScene(scene, scenes + "/Sanctuary.unity");
                string prefabs = Folder(root, "Prefabs");
                var bundle = new GameObject("Sanctuary");
                foreach (var t in new[] { env.transform, lightRoot, fxRoot, markers }) t.SetParent(bundle.transform, true);
                PrefabUtility.SaveAsPrefabAssetAndConnect(bundle, prefabs + "/Sanctuary.prefab", InteractionMode.AutomatedAction);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Sanctuary] Built: {mats.Count} materials, {lightRoot.childCount} lights. Next: Tools > Dungeon Survivor > Sanctuary Builder > 2. Bake Lighting.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static string Clean(string n)
        {
            n = n.Replace(" (Instance)", "");
            int dot = n.LastIndexOf('.');
            if (dot > 0 && dot >= n.Length - 4 && n.Substring(dot + 1).All(char.IsDigit)) n = n.Substring(0, dot);
            return n;
        }

        static string WeaponMaterial(string obj)
        {
            if (obj.StartsWith("WR_Sword")) return "Sword_MAT";
            if (obj.StartsWith("WR_Revolver")) return "Peacemaker_MAT";
            if (obj == "WR_Gun_N1" || obj == "WR_Gun_S0") return "Shotgun_MAT";
            if (obj.StartsWith("WR_Gun")) return "Rifle_MAT";
            return null;
        }

        static Texture2D Tex(string root, string file) =>
            string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/" + file);

        static Dictionary<string, Material> BuildMaterials(string root, SanData data, float emissionScale)
        {
            string folder = Folder(root, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (lit == null) throw new Exception("URP Lit shader not found - is the project using URP?");
            var dict = new Dictionary<string, Material>();
            foreach (var d in data.materials)
            {
                string path = folder + "/" + d.name + ".mat";
                bool additive = d.shader == "Additive";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(additive ? particle : lit); AssetDatabase.CreateAsset(m, path); }
                m.shader = additive ? particle : lit;
                m.shaderKeywords = new string[0];
                if (additive) SetupAdditive(m, Tex(root, d.albedoTex), Lin(d.baseColor), d.alpha);
                else SetupLit(root, m, d, emissionScale);
                EditorUtility.SetDirty(m);
                dict[d.name] = m;
            }
            dict["FX_Flame"] = FxMaterial(folder, "FX_Flame", Tex(root, "FX_Flame.png"), particle, new Color(1f, 1f, 1f, 1f));
            dict["FX_Mote"] = FxMaterial(folder, "FX_Mote", Tex(root, "FX_Mote.png"), particle, new Color(1f, 0.9f, 0.75f, 0.5f));
            AssetDatabase.SaveAssets();
            return dict;
        }

        static void SetupLit(string root, Material m, SanMaterial d, float emissionScale)
        {
            var albedo = Tex(root, d.albedoTex);
            var normal = Tex(root, d.normalTex);
            var mask = Tex(root, d.maskTex);
            var occl = Tex(root, d.occlusionTex);
            var emis = Tex(root, d.emissionTex);
            m.SetFloat("_WorkflowMode", 1f);
            m.SetTexture("_BaseMap", albedo);
            var bc = Lin(d.baseColor);
            bc.a = d.alpha;
            m.SetColor("_BaseColor", bc);
            m.SetFloat("_Cull", 2f);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", d.normalScale); m.EnableKeyword("_NORMALMAP"); }
            if (mask != null)
            {
                m.SetTexture("_MetallicGlossMap", mask);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", 1f);
                m.SetFloat("_GlossMapScale", 1f);
                m.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            else
            {
                m.SetFloat("_Metallic", d.metallic);
                m.SetFloat("_Smoothness", d.smoothness);
            }
            if (occl != null) { m.SetTexture("_OcclusionMap", occl); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
            if (d.emissionIntensity > 0f)
            {
                var ec = new Color(d.emissionColor[0], d.emissionColor[1], d.emissionColor[2]) * (d.emissionIntensity * emissionScale);
                m.SetColor("_EmissionColor", ec.gamma);
                if (emis != null) m.SetTexture("_EmissionMap", emis);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = d.bakedEmission ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (d.shader == "LitTransparent")
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = (int)RenderQueue.Geometry;
            }
        }

        static void SetupAdditive(Material m, Texture2D tex, Color tint, float alpha)
        {
            m.SetTexture("_BaseMap", tex);
            tint.a = alpha;
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.Zero);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material FxMaterial(string folder, string name, Texture2D tex, Shader particle, Color tint)
        {
            string path = folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(particle); AssetDatabase.CreateAsset(m, path); }
            m.shader = particle;
            m.shaderKeywords = new string[0];
            SetupAdditive(m, tex, tint, tint.a);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildLights(SanData data, Dictionary<string, Transform> all, Transform parent, float scale, bool flicker)
        {
            foreach (var d in data.lights)
            {
                if (!all.TryGetValue("L_" + d.name, out var t)) { Debug.LogWarning("[Sanctuary] marker missing for light " + d.name); continue; }
                var go = new GameObject(d.name);
                go.transform.SetParent(parent, false);
                go.transform.position = t.position;
                if (all.TryGetValue("L_" + d.name + "_Aim", out var aim)) go.transform.LookAt(aim.position);
                var l = go.AddComponent<Light>();
                switch (d.type)
                {
                    case "Spot":
                        l.type = LightType.Spot;
                        l.spotAngle = Mathf.Clamp(d.spotAngle, 1f, 179f);
                        l.innerSpotAngle = Mathf.Clamp(d.innerSpotAngle, 0f, l.spotAngle);
                        break;
                    case "Area":
                        l.type = LightType.Rectangle;
                        if (d.areaSize != null && d.areaSize.Length == 2) l.areaSize = new Vector2(d.areaSize[0], d.areaSize[1]);
                        break;
                    default:
                        l.type = LightType.Point;
                        break;
                }
                l.color = Lin(d.color);
                l.intensity = d.intensity * scale;
                l.range = d.range;
                l.bounceIntensity = 1f;
                l.shadows = LightShadows.Soft;
                l.shadowRadius = Mathf.Max(0.02f, d.shadowRadius);
                var info = go.AddComponent<SanctuaryLightInfo>();
                info.flickerCandidate = d.realtimeFlicker;
                info.flicker = d.flicker;
                info.baseIntensity = d.intensity;
                ConfigureMode(l, info, scale, flicker);
            }
        }

        static void ConfigureMode(Light l, SanctuaryLightInfo info, float scale, bool flicker)
        {
            l.intensity = info.baseIntensity * scale;
            bool rt = flicker && info.flickerCandidate;
            l.lightmapBakeType = rt ? LightmapBakeType.Mixed : LightmapBakeType.Baked;
            if (rt) l.shadows = LightShadows.None;
            else l.shadows = LightShadows.Soft;
            var f = l.GetComponent<SanctuaryLightFlicker>();
            if (rt)
            {
                if (f == null) f = l.gameObject.AddComponent<SanctuaryLightFlicker>();
                f.amount = Mathf.Max(0.04f, info.flicker);
            }
            else if (f != null) DestroyImmediate(f);
        }

        static void ApplyLights(float scale, bool flicker)
        {
            int n = 0;
            foreach (var info in FindObjectsByType<SanctuaryLightInfo>(FindObjectsSortMode.None))
            {
                ConfigureMode(info.GetComponent<Light>(), info, scale, flicker);
                n++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Sanctuary] Updated {n} lights. Re-bake lighting to see the change in the lightmaps.");
        }

        static ParticleSystem NewParticles(string name, Transform parent, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startSpeed = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return ps;
        }

        static void BuildFlames(string root, Dictionary<string, Transform> all, Transform parent)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(root + "/Materials/FX_Flame.mat");
            string[] keys = { "FX_FlamePoints_Fire", "FX_FlamePoints_Purple" };
            Color[] tints = { new Color(1f, 0.62f, 0.3f, 1f), new Color(0.7f, 0.35f, 1f, 1f) };
            for (int k = 0; k < keys.Length; k++)
            {
                string key = keys[k];
                Color tint = tints[k];
                if (!all.TryGetValue(key, out var t)) continue;
                var mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                var v = mesh.vertices;
                var tri = mesh.triangles;
                var pts = new List<Vector3>();
                var hs = new List<float>();
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    var a = t.TransformPoint(v[tri[i]]);
                    var b = t.TransformPoint(v[tri[i + 1]]);
                    var c = t.TransformPoint(v[tri[i + 2]]);
                    float ab = (a - b).magnitude, bc = (b - c).magnitude, ca = (c - a).magnitude;
                    Vector3 corner = (bc >= ab && bc >= ca) ? a : (ca >= ab && ca >= bc) ? b : c;
                    float leg = Mathf.Min(ab, Mathf.Min(bc, ca));
                    pts.Add(corner);
                    hs.Add(Mathf.Clamp(leg / 0.01f, 0.04f, 1.2f));
                }
                var ps = NewParticles(key.Replace("FX_FlamePoints", "FX_Flames"), parent, mat, Mathf.Max(256, pts.Count * 10));
                var main = ps.main;
                main.startLifetime = 0.3f;
                main.startSize3D = true;
                var em = ps.emission; em.enabled = false;
                var shape = ps.shape; shape.enabled = false;
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.25f), 0.5f), new GradientColorKey(new Color(0.9f, 0.3f, 0.08f), 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);
                var size = ps.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.35f));
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                var ff = ps.gameObject.AddComponent<SanctuaryFlameField>();
                ff.points = pts.ToArray();
                ff.heights = hs.ToArray();
                ff.tint = tint;
                ps.Play();
            }
        }

        static void BuildMotes(string root, Dictionary<string, Bounds> boxes, Transform parent)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(root + "/Materials/FX_Mote.mat");
            foreach (var kv in boxes)
            {
                if (!kv.Key.Contains("Motes")) continue;
                var b = kv.Value;
                bool spawn = kv.Key.StartsWith("Spawn");
                float vol = b.size.x * b.size.y * b.size.z;
                var ps = NewParticles("FX_" + kv.Key, parent, mat, spawn ? 150 : Mathf.Clamp((int)(vol * 0.35f), 200, 1500));
                ps.transform.position = b.center;
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 12f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
                main.startColor = spawn ? new Color(0.5f, 1f, 0.9f, 0.6f) : new Color(1f, 0.85f, 0.65f, 0.35f);
                main.prewarm = true;
                var em = ps.emission; em.rateOverTime = main.maxParticles / 9f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = b.size;
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
                vel.y = spawn ? new ParticleSystem.MinMaxCurve(0.15f, 0.35f) : new ParticleSystem.MinMaxCurve(-0.01f, 0.03f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.04f; noise.frequency = 0.3f; noise.quality = ParticleSystemNoiseQuality.Low;
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);
                ps.Play();
            }
        }

        static void PortalSwirl(GameObject portal)
        {
            var mf = portal.GetComponent<MeshFilter>();
            var mr = portal.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) return;
            var mesh = mf.sharedMesh;
            var n = Vector3.zero;
            var tri = mesh.triangles; var v = mesh.vertices;
            for (int i = 0; i + 2 < tri.Length; i += 3)
                n += Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
            var rot = portal.AddComponent<SanctuaryRotator>();
            rot.worldAxis = portal.transform.TransformDirection(n.normalized);
            rot.worldPivot = mr.bounds.center;
            GameObjectUtility.SetStaticEditorFlags(portal, (StaticEditorFlags)0);
            mr.receiveGI = ReceiveGI.LightProbes;
        }

        static void Atmosphere(SanData data)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.012f, 0.009f, 0.007f).gamma;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = data.fog != null ? data.fog.density : 0.018f;
            RenderSettings.fogColor = new Color(0.075f, 0.052f, 0.034f).gamma;
        }

        static Volume PostVolume(string root)
        {
            string folder = Folder(root, "Settings");
            string path = folder + "/Sanctuary_PostProcess.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.85f, 0.7f));
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.3f);
            ca.contrast.Override(8f);
            ca.saturation.Override(-6f);
            var wb = profile.Add<WhiteBalance>(true); wb.temperature.Override(6f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Sanctuary_PostProcess");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return vol;
        }

        static void Probes(Dictionary<string, Bounds> boxes)
        {
            var go = new GameObject("Sanctuary_Probes");
            var pts = new List<Vector3>();
            foreach (var kv in boxes)
            {
                if (!kv.Key.StartsWith("Haze")) continue;
                var b = kv.Value;
                var rp = new GameObject("ReflectionProbe_" + kv.Key.Substring(5)).AddComponent<ReflectionProbe>();
                rp.transform.SetParent(go.transform, false);
                rp.transform.position = new Vector3(b.center.x, b.min.y + 1.7f, b.center.z);
                rp.mode = ReflectionProbeMode.Baked;
                rp.boxProjection = true;
                rp.size = b.size;
                rp.center = b.center - rp.transform.position;
                rp.resolution = 256;
                rp.hdr = true;
                float step = 2.5f;
                var heights = new List<float> { 0.6f, 1.8f, 3.6f };
                if (b.size.y > 8f) { heights.Add(6.8f); heights.Add(8.2f); heights.Add(b.size.y - 1.5f); }
                for (float x = b.min.x + 1f; x <= b.max.x - 0.9f; x += step)
                    for (float z = b.min.z + 1f; z <= b.max.z - 0.9f; z += step)
                        foreach (float h in heights)
                        {
                            var p = new Vector3(x, b.min.y + h, z);
                            if (!Physics.CheckSphere(p, 0.25f)) pts.Add(p);
                        }
            }
            var lpg = go.AddComponent<LightProbeGroup>();
            lpg.probePositions = pts.Select(p => go.transform.InverseTransformPoint(p)).ToArray();
        }

        static void LightingAsset(string root)
        {
            string path = Folder(root, "Settings") + "/Sanctuary_Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls == null) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, path); }
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 10f;
            ls.lightmapPadding = 2;
            ls.lightmapMaxSize = 2048;
            ls.directSampleCount = 32;
            ls.indirectSampleCount = 256;
            ls.environmentSampleCount = 64;
            ls.maxBounces = 3;
            ls.ao = true;
            ls.aoMaxDistance = 0.6f;
            ls.aoExponentIndirect = 1f;
            ls.aoExponentDirect = 0f;
            ls.directionalityMode = LightmapsMode.CombinedDirectional;
            ls.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
        }

        static void PreviewCamera()
        {
            var go = new GameObject("Preview Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 1.7f, -9f);
            go.transform.LookAt(new Vector3(0f, 2.2f, 0f));
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.AddComponent<AudioListener>();
        }

        static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.StartsWith("Sanctuary"))
            {
                string root = RootFolder();
                string path = root + "/Scenes/Sanctuary.unity";
                if (!File.Exists(path)) { EditorUtility.DisplayDialog("Sanctuary", "Build the scene first (button 1).", "OK"); return; }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(path);
            }
            Lightmapping.BakeAsync();
            Debug.Log("[Sanctuary] Lighting bake started (Window > Rendering > Lighting shows progress).");
        }
    }
}
