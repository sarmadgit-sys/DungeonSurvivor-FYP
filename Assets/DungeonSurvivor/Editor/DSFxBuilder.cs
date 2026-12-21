using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DSFxBuilder
{
    const string Root = "Assets/DungeonSurvivor/VFX";
    const string TexDir = Root + "/Textures";
    const string MatDir = Root + "/Materials";
    const string PrefabDir = Root + "/Resources/DSVfx";

    static Texture2D tSoft, tSpark, tRing, tStar, tSmoke, tBolt, tBeam, tThorn, tBlood, tFlame;
    static Material mSoft, mSpark, mRing, mStar, mSmokeA, mSmokeAdd, mBolt, mBeam, mThorn, mBlood, mFlame, mSoftA;

    class Cfg
    {
        public string name = "ps";
        public Material mat;
        public float duration = 1f;
        public bool loop;
        public float life0 = 0.5f, life1 = 0.5f;
        public float speed0, speed1;
        public float size0 = 0.5f, size1 = 0.5f;
        public Color col0 = Color.white, col1 = Color.white;
        public Color endTint = Color.white;
        public float fadeIn = 0.08f;
        public int burst;
        public float burstTime;
        public float rate;
        public float gravity;
        public ParticleSystemShapeType shape = ParticleSystemShapeType.Cone;
        public float angle = 25f, radius = 0.1f;
        public Vector3 shapePos, shapeRot, shapeScale = Vector3.one;
        public float radiusThickness = 1f;
        public float sizeStart = 1f, sizeEnd = 1f;
        public AnimationCurve sizeCurve;
        public ParticleSystemRenderMode render = ParticleSystemRenderMode.Billboard;
        public float velScale, lenScale = 1f;
        public bool world = true;
        public float drag;
        public float rot0, rot1;
        public float spin;
        public float noise;
        public float orbital;
        public float liftY;
        public int maxParticles = 600;
        public Vector3 pos, rot;
        public float alignOffset;
    }

    [MenuItem("Tools/Dungeon Survivor/5. Build VFX Prefabs")]
    public static void BuildAll()
    {
        EnsureFolders();
        BuildTextures();
        BuildMaterials();
        BuildPrefabs();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Dungeon Survivor: VFX prefabs built in " + PrefabDir);
    }

    static void EnsureFolders()
    {
        string[] parts = { "Assets/DungeonSurvivor", Root, TexDir, MatDir, Root + "/Resources", PrefabDir };
        for (int i = 1; i < parts.Length; i++)
        {
            if (!AssetDatabase.IsValidFolder(parts[i]))
            {
                string parent = Path.GetDirectoryName(parts[i]).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(parts[i]));
            }
        }
    }

    static float Sat(float x) { return Mathf.Clamp01(x); }

    static Texture2D Gen(string name, int size, Func<float, float, float> alpha)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                byte a = (byte)(Sat(alpha(u, v)) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        t.SetPixels32(px);
        t.Apply();
        string path = TexDir + "/DSFx_" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true;
        imp.maxTextureSize = 256;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Fbm(float x, float y)
    {
        return Mathf.PerlinNoise(x, y) * 0.55f + Mathf.PerlinNoise(x * 2.1f + 7.3f, y * 2.1f + 3.1f) * 0.3f + Mathf.PerlinNoise(x * 4.3f + 1.7f, y * 4.3f + 9.2f) * 0.15f;
    }

    static void BuildTextures()
    {
        tSoft = Gen("Soft", 128, (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return r >= 1f ? 0f : Mathf.Pow(1f - r, 2f); });
        tSpark = Gen("Spark", 64, (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return r >= 1f ? 0f : Mathf.Pow(1f - r, 3.2f) * 1.15f; });
        tRing = Gen("Ring", 256, (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float d = (r - 0.82f) / 0.07f;
            return Mathf.Exp(-d * d) + Mathf.Exp(-Mathf.Pow((r - 0.7f) / 0.2f, 2f)) * 0.12f * (r < 1f ? 1f : 0f);
        });
        tStar = Gen("Star", 256, (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float th = Mathf.Atan2(v, u);
            float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(th * 2f)), 40f) * 0.9f + Mathf.Pow(Mathf.Abs(Mathf.Cos(th * 2f + 0.785f)), 60f) * 0.45f;
            float core = Mathf.Pow(1f - r, 3f) * 1.3f;
            return core + spikes * Mathf.Pow(1f - r, 1.6f);
        });
        tSmoke = Gen("Smoke", 256, (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float mask = Mathf.Pow(1f - r, 1.3f);
            float n = Fbm(u * 1.8f + 5f, v * 1.8f + 5f);
            return mask * Mathf.Clamp01((n - 0.18f) * 1.8f);
        });
        tBolt = Gen("Bolt", 256, (u, v) =>
        {
            float path = Mathf.Sin(v * 9f + 1.3f) * 0.12f + Mathf.Sin(v * 21f + 0.4f) * 0.06f + Mathf.Sin(v * 43f) * 0.025f;
            float d = Mathf.Abs(u - path);
            float core = Mathf.Exp(-Mathf.Pow(d / 0.035f, 2f));
            float glow = Mathf.Exp(-Mathf.Pow(d / 0.2f, 2f)) * 0.35f;
            float branchPath = path + (v - 0.1f) * 0.55f;
            float branch = Mathf.Exp(-Mathf.Pow((u - branchPath) / 0.03f, 2f)) * (v > 0.1f && v < 0.7f ? 0.8f : 0f);
            float fade = 1f - Mathf.Pow(Mathf.Abs(v), 5f);
            return (core + glow + branch) * fade;
        });
        tBeam = Gen("Beam", 128, (u, v) =>
        {
            float across = Mathf.Pow(1f - Mathf.Abs(v), 2.2f);
            float core = Mathf.Exp(-Mathf.Pow(v / 0.18f, 2f));
            float ends = 1f - Mathf.Pow(Mathf.Abs(u), 10f);
            return Mathf.Min(1f, across * 0.7f + core) * ends;
        });
        tThorn = Gen("Thorn", 256, (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r >= 1f) return 0f;
            float th = Mathf.Atan2(v, u);
            float k = Mathf.Cos(th * 9f + 0.6f) * 0.5f + 0.5f;
            float k2 = Mathf.Cos(th * 5f + 2.1f) * 0.5f + 0.5f;
            float len = 0.35f + 0.6f * Mathf.Pow(k, 3f) * (0.5f + 0.5f * k2);
            float body = r < len ? Mathf.Clamp01((len - r) / 0.08f) : 0f;
            float taper = Mathf.Pow(k, 2f) > (r / 1.1f) * 0.9f ? 1f : 0f;
            float disc = r < 0.22f ? 1f : 0f;
            float cracks = Fbm(u * 3f + 2f, v * 3f + 2f) > 0.5f && r < 0.7f ? 0.6f : 0f;
            return Mathf.Max(disc, body * taper, cracks * (1f - r));
        });
        tBlood = Gen("Blood", 128, (u, v) =>
        {
            var rng = new System.Random(7);
            float a = Mathf.Exp(-(u * u + v * v) / 0.12f);
            for (int i = 0; i < 9; i++)
            {
                float cx = (float)(rng.NextDouble() * 1.4 - 0.7);
                float cy = (float)(rng.NextDouble() * 1.4 - 0.7);
                float s = 0.01f + (float)rng.NextDouble() * 0.03f;
                a += Mathf.Exp(-((u - cx) * (u - cx) + (v - cy) * (v - cy)) / s);
            }
            return a > 0.45f ? 0.95f : a * 1.6f;
        });
        tFlame = Gen("Flame", 256, (u, v) =>
        {
            float y = (v + 1f) * 0.5f;
            float width = Mathf.Lerp(0.55f, 0.08f, Mathf.Pow(y, 0.8f));
            float x = u + (Fbm(u * 2f + 4f, v * 2f) - 0.4f) * 0.35f * y;
            float d = Mathf.Abs(x) / Mathf.Max(0.01f, width);
            float a = Mathf.Clamp01(1f - d * d);
            return a * (1f - Mathf.Pow(y, 3f)) * Mathf.Clamp01(y * 6f);
        });
    }

    static Material Mat(string name, Texture2D tex, bool additive)
    {
        string path = MatDir + "/DSFx_" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) { Debug.LogError("DSFxBuilder: URP Particles/Unlit shader not found"); return null; }
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", 5f);
        m.SetFloat("_DstBlend", additive ? 1f : 10f);
        m.SetFloat("_SrcBlendAlpha", 1f);
        m.SetFloat("_DstBlendAlpha", additive ? 1f : 10f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildMaterials()
    {
        mSoft = Mat("Soft_Add", tSoft, true);
        mSoftA = Mat("Soft_Alpha", tSoft, false);
        mSpark = Mat("Spark_Add", tSpark, true);
        mRing = Mat("Ring_Add", tRing, true);
        mStar = Mat("Star_Add", tStar, true);
        mSmokeA = Mat("Smoke_Alpha", tSmoke, false);
        mSmokeAdd = Mat("Smoke_Add", tSmoke, true);
        mBolt = Mat("Bolt_Add", tBolt, true);
        mBeam = Mat("Beam_Add", tBeam, true);
        mThorn = Mat("Thorn_Alpha", tThorn, false);
        mBlood = Mat("Blood_Alpha", tBlood, false);
        mFlame = Mat("Flame_Add", tFlame, true);
    }

    static ParticleSystem AddPS(Transform parent, Cfg c)
    {
        var go = new GameObject(c.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = c.pos;
        go.transform.localEulerAngles = c.rot;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();

        var m = ps.main;
        m.duration = c.duration;
        m.loop = c.loop;
        m.playOnAwake = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(c.life0, c.life1);
        m.startSpeed = new ParticleSystem.MinMaxCurve(c.speed0, c.speed1);
        m.startSize = new ParticleSystem.MinMaxCurve(c.size0, c.size1);
        m.startColor = new ParticleSystem.MinMaxGradient(c.col0, c.col1);
        m.startRotation = new ParticleSystem.MinMaxCurve(c.rot0 * Mathf.Deg2Rad, c.rot1 * Mathf.Deg2Rad);
        m.gravityModifier = c.gravity;
        m.simulationSpace = c.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        m.maxParticles = c.maxParticles;

        var s = ps.shape;
        s.enabled = true;
        s.shapeType = c.shape;
        s.angle = c.angle;
        s.radius = c.radius;
        s.radiusThickness = c.radiusThickness;
        s.position = c.shapePos;
        s.rotation = c.shapeRot;
        s.scale = c.shapeScale;

        var e = ps.emission;
        e.enabled = true;
        e.rateOverTime = c.rate;
        if (c.burst > 0)
            e.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(c.burstTime, (short)c.burst) });

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c.endTint, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.001f, c.fadeIn)), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        AnimationCurve curve = c.sizeCurve != null ? c.sizeCurve : new AnimationCurve(new Keyframe(0f, c.sizeStart), new Keyframe(1f, c.sizeEnd));
        sz.size = new ParticleSystem.MinMaxCurve(1f, curve);

        if (c.drag > 0f)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = new ParticleSystem.MinMaxCurve(1000f);
            lim.drag = new ParticleSystem.MinMaxCurve(c.drag);
        }
        if (c.noise > 0f)
        {
            var n = ps.noise;
            n.enabled = true;
            n.strength = new ParticleSystem.MinMaxCurve(c.noise);
            n.frequency = 0.6f;
            n.quality = ParticleSystemNoiseQuality.Low;
        }
        if (Mathf.Abs(c.orbital) > 0f || Mathf.Abs(c.liftY) > 0f)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0f);
            v.y = new ParticleSystem.MinMaxCurve(c.liftY);
            v.z = new ParticleSystem.MinMaxCurve(0f);
            v.orbitalX = new ParticleSystem.MinMaxCurve(0f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(c.orbital);
            v.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        }
        if (Mathf.Abs(c.spin) > 0f)
        {
            var ro = ps.rotationOverLifetime;
            ro.enabled = true;
            ro.z = new ParticleSystem.MinMaxCurve(-c.spin, c.spin);
        }

        r.sharedMaterial = c.mat;
        r.renderMode = c.render;
        if (c.render == ParticleSystemRenderMode.Stretch)
        {
            r.velocityScale = c.velScale;
            r.lengthScale = c.lenScale;
        }
        r.maxParticleSize = 4f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static Light AddLight(Transform parent, Color color, float intensity, float range, float fadeSeconds, Vector3 localPos)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        if (fadeSeconds > 0f)
        {
            var f = go.AddComponent<DSLightFade>();
            f.duration = fadeSeconds;
            f.startIntensity = intensity;
        }
        return l;
    }

    static GameObject Save(GameObject root, bool looping, float lifeOverride = -1f)
    {
        float life = 0.5f;
        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>())
        {
            var m = ps.main;
            float l = m.duration + m.startLifetime.constantMax + (m.startDelay.constantMax);
            if (l > life) life = l;
        }
        foreach (DSLightFade f in root.GetComponentsInChildren<DSLightFade>())
            if (f.duration > life) life = f.duration;
        var fl = root.AddComponent<DSFxLife>();
        fl.life = looping ? 120f : (lifeOverride > 0f ? lifeOverride : life + 0.3f);
        string path = PrefabDir + "/" + root.name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static Color C(float r, float g, float b, float a = 1f) { return new Color(r, g, b, a); }

    static void BuildPrefabs()
    {
        Hit_Blood(); Hit_Blade(); Hit_Lightning(); Hit_Fire(); Hit_Red();
        Dust_Land(); Thorns_Decal(); Shockwave_Red();
        Gas_Green(); Gas_Screen(); FireBreath(); Flame_Screen(); FireTornado(); Embers_Charge(); FireSword();
        Arrow_Red(); Orb_Glow(); Ring_Burst(); Beam_Purple(); Tracer(); Teleport_Purple(); Roar_Wave(); Warning_Flash();
        Muzzle("Muzzle_Revolver", 0.55f, 9, 0.9f); Muzzle("Muzzle_Rifle", 0.5f, 7, 0.8f); Muzzle("Muzzle_Shotgun", 0.95f, 16, 1.3f);
        Impact_Bullet(); Pillar_Burst();
    }

    static void Hit_Blood()
    {
        var root = new GameObject("Hit_Blood");
        AddPS(root.transform, new Cfg { name = "Droplets", mat = mSpark, burst = 30, life0 = 0.3f, life1 = 0.7f, speed0 = 3f, speed1 = 10f, size0 = 0.06f, size1 = 0.13f,
            col0 = C(1f, 0.1f, 0.08f), col1 = C(1f, 0.35f, 0.2f), gravity = 1.4f, angle = 50f, radius = 0.02f, drag = 1.2f, render = ParticleSystemRenderMode.Stretch, velScale = 0.06f, lenScale = 2.6f, sizeEnd = 0.4f });
        AddPS(root.transform, new Cfg { name = "Splat", mat = mBlood, burst = 7, life0 = 0.5f, life1 = 0.9f, speed0 = 0.6f, speed1 = 2.2f, size0 = 0.3f, size1 = 0.7f,
            col0 = C(0.55f, 0.02f, 0.02f), col1 = C(0.8f, 0.04f, 0.03f), shape = ParticleSystemShapeType.Sphere, radius = 0.05f, sizeEnd = 1.5f, rot0 = 0, rot1 = 360, gravity = 0.4f });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mStar, burst = 1, life0 = 0.12f, life1 = 0.15f, size0 = 1.2f, size1 = 1.2f, col0 = C(1f, 0.55f, 0.45f), col1 = C(1f, 0.55f, 0.45f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.4f, sizeEnd = 1.5f, fadeIn = 0.05f, rot0 = 0, rot1 = 90 });
        AddLight(root.transform, C(1f, 0.15f, 0.08f), 4f, 5f, 0.22f, Vector3.up * 0.2f);
        Save(root, false);
    }

    static void Hit_Blade()
    {
        var root = new GameObject("Hit_Blade");
        AddPS(root.transform, new Cfg { name = "Starburst", mat = mStar, burst = 1, life0 = 0.2f, life1 = 0.22f, size0 = 2.1f, size1 = 2.1f, col0 = C(1f, 0.85f, 0.8f), col1 = C(1f, 0.85f, 0.8f),
            endTint = C(1f, 0.2f, 0.15f), shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.3f, sizeEnd = 1.3f, fadeIn = 0.06f, rot0 = 0, rot1 = 45 });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSoft, burst = 1, life0 = 0.25f, life1 = 0.3f, size0 = 1.4f, size1 = 1.4f, col0 = C(1f, 0.3f, 0.25f), col1 = C(1f, 0.3f, 0.25f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.5f, sizeEnd = 1.2f });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 26, life0 = 0.25f, life1 = 0.6f, speed0 = 4f, speed1 = 13f, size0 = 0.05f, size1 = 0.11f,
            col0 = C(1f, 0.95f, 0.7f), col1 = C(1f, 0.25f, 0.15f), gravity = 0.8f, angle = 70f, radius = 0.02f, drag = 1.4f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.4f, sizeEnd = 0.3f });
        AddLight(root.transform, C(1f, 0.35f, 0.25f), 4f, 6f, 0.2f, Vector3.zero);
        Save(root, false);
    }

    static void Hit_Lightning()
    {
        var root = new GameObject("Hit_Lightning");
        AddPS(root.transform, new Cfg { name = "Bolts", mat = mBolt, burst = 6, life0 = 0.14f, life1 = 0.25f, size0 = 1.4f, size1 = 2.4f, col0 = C(0.85f, 0.65f, 1f), col1 = C(1f, 1f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.05f, rot0 = 0, rot1 = 360, sizeStart = 0.6f, sizeEnd = 1.1f, fadeIn = 0.1f });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mStar, burst = 1, life0 = 0.16f, life1 = 0.2f, size0 = 1.8f, size1 = 1.8f, col0 = C(0.8f, 0.6f, 1f), col1 = C(0.8f, 0.6f, 1f),
            endTint = C(0.5f, 0.2f, 1f), shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.3f, sizeEnd = 1.4f });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 24, life0 = 0.2f, life1 = 0.5f, speed0 = 5f, speed1 = 14f, size0 = 0.05f, size1 = 0.1f,
            col0 = C(1f, 1f, 1f), col1 = C(0.65f, 0.35f, 1f), gravity = 0.4f, angle = 90f, radius = 0.02f, drag = 1.5f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.6f, sizeEnd = 0.3f });
        AddLight(root.transform, C(0.65f, 0.4f, 1f), 5f, 7f, 0.2f, Vector3.zero);
        Save(root, false);
    }

    static void Hit_Fire()
    {
        var root = new GameObject("Hit_Fire");
        AddPS(root.transform, new Cfg { name = "Starburst", mat = mStar, burst = 1, life0 = 0.22f, life1 = 0.25f, size0 = 2.2f, size1 = 2.2f, col0 = C(1f, 0.85f, 0.4f), col1 = C(1f, 0.85f, 0.4f),
            endTint = C(1f, 0.25f, 0.05f), shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.3f, sizeEnd = 1.3f, rot0 = 0, rot1 = 45 });
        AddPS(root.transform, new Cfg { name = "Fireball", mat = mFlame, burst = 6, life0 = 0.3f, life1 = 0.5f, speed0 = 0.5f, speed1 = 2f, size0 = 0.8f, size1 = 1.3f, col0 = C(1f, 0.6f, 0.15f), col1 = C(1f, 0.35f, 0.1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.15f, sizeEnd = 1.6f, rot0 = -20, rot1 = 20, liftY = 1.5f });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 24, life0 = 0.3f, life1 = 0.8f, speed0 = 3f, speed1 = 10f, size0 = 0.05f, size1 = 0.1f,
            col0 = C(1f, 0.9f, 0.4f), col1 = C(1f, 0.35f, 0.1f), gravity = -0.15f, angle = 80f, radius = 0.03f, drag = 1.2f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.2f, sizeEnd = 0.3f });
        AddLight(root.transform, C(1f, 0.5f, 0.15f), 4.5f, 7f, 0.3f, Vector3.zero);
        Save(root, false);
    }

    static void Hit_Red()
    {
        var root = new GameObject("Hit_Red");
        AddPS(root.transform, new Cfg { name = "Flash", mat = mStar, burst = 1, life0 = 0.18f, life1 = 0.2f, size0 = 1.6f, size1 = 1.6f, col0 = C(1f, 0.4f, 0.35f), col1 = C(1f, 0.4f, 0.35f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.3f, sizeEnd = 1.4f });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 22, life0 = 0.25f, life1 = 0.6f, speed0 = 3f, speed1 = 9f, size0 = 0.05f, size1 = 0.1f,
            col0 = C(1f, 0.2f, 0.15f), col1 = C(1f, 0.55f, 0.3f), gravity = 0.9f, angle = 85f, radius = 0.03f, drag = 1.2f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.4f, sizeEnd = 0.3f });
        AddLight(root.transform, C(1f, 0.1f, 0.05f), 4f, 6f, 0.25f, Vector3.zero);
        Save(root, false);
    }

    static void Dust_Land()
    {
        var root = new GameObject("Dust_Land");
        AddPS(root.transform, new Cfg { name = "Cloud", mat = mSmokeA, burst = 16, life0 = 1.0f, life1 = 1.9f, speed0 = 1.2f, speed1 = 3.6f, size0 = 0.9f, size1 = 1.7f,
            col0 = C(0.5f, 0.45f, 0.4f, 0.55f), col1 = C(0.38f, 0.34f, 0.3f, 0.5f), shape = ParticleSystemShapeType.Circle, radius = 0.35f, shapeRot = new Vector3(90f, 0f, 0f),
            sizeEnd = 2.4f, rot0 = 0, rot1 = 360, spin = 0.5f, drag = 1.6f, gravity = -0.03f, fadeIn = 0.15f });
        AddPS(root.transform, new Cfg { name = "Puff", mat = mSmokeA, burst = 6, life0 = 0.8f, life1 = 1.4f, speed0 = 0.5f, speed1 = 1.6f, size0 = 0.8f, size1 = 1.3f,
            col0 = C(0.55f, 0.5f, 0.45f, 0.45f), col1 = C(0.45f, 0.4f, 0.35f, 0.4f), shape = ParticleSystemShapeType.Hemisphere, radius = 0.3f, shapeRot = new Vector3(-90f, 0f, 0f),
            sizeEnd = 2f, rot0 = 0, rot1 = 360, spin = 0.4f, drag = 1.2f });
        AddPS(root.transform, new Cfg { name = "Debris", mat = mSpark, burst = 14, life0 = 0.4f, life1 = 0.9f, speed0 = 3f, speed1 = 8f, size0 = 0.05f, size1 = 0.1f,
            col0 = C(0.35f, 0.3f, 0.25f), col1 = C(0.5f, 0.42f, 0.35f), gravity = 2.2f, shape = ParticleSystemShapeType.Cone, angle = 55f, radius = 0.2f, shapeRot = new Vector3(-90f, 0f, 0f),
            render = ParticleSystemRenderMode.Stretch, velScale = 0.04f, lenScale = 1.5f, sizeEnd = 0.6f });
        Save(root, false);
    }

    static void Thorns_Decal()
    {
        var root = new GameObject("Thorns_Decal");
        var curve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.08f, 1f), new Keyframe(1f, 1.04f));
        AddPS(root.transform, new Cfg { name = "Thorns", mat = mThorn, burst = 1, life0 = 3.8f, life1 = 3.8f, size0 = 3.4f, size1 = 3.4f, col0 = C(0.02f, 0.02f, 0.03f, 0.95f), col1 = C(0.04f, 0.02f, 0.05f, 0.95f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard, sizeCurve = curve, rot0 = 0, rot1 = 360, fadeIn = 0.03f, pos = new Vector3(0f, 0.03f, 0f), world = true });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mRing, burst = 1, life0 = 0.7f, life1 = 0.7f, size0 = 4f, size1 = 4f, col0 = C(0.5f, 0.1f, 0.6f, 0.6f), col1 = C(0.5f, 0.1f, 0.6f, 0.6f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard, sizeStart = 0.3f, sizeEnd = 1f, pos = new Vector3(0f, 0.05f, 0f) });
        Save(root, false);
    }

    static void Shockwave_Red()
    {
        var root = new GameObject("Shockwave_Red");
        AddPS(root.transform, new Cfg { name = "Ring", mat = mRing, burst = 1, life0 = 0.6f, life1 = 0.6f, size0 = 12f, size1 = 12f, col0 = C(1f, 0.12f, 0.08f), col1 = C(1f, 0.12f, 0.08f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard, sizeStart = 0.05f, sizeEnd = 1f, fadeIn = 0.05f, pos = new Vector3(0f, 0.08f, 0f) });
        AddPS(root.transform, new Cfg { name = "Ring2", mat = mRing, burst = 1, burstTime = 0.08f, life0 = 0.6f, life1 = 0.6f, size0 = 8f, size1 = 8f, col0 = C(1f, 0.5f, 0.4f), col1 = C(1f, 0.5f, 0.4f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard, sizeStart = 0.05f, sizeEnd = 1f, pos = new Vector3(0f, 0.1f, 0f) });
        AddPS(root.transform, new Cfg { name = "Streaks", mat = mSpark, burst = 44, life0 = 0.3f, life1 = 0.55f, speed0 = 9f, speed1 = 19f, size0 = 0.12f, size1 = 0.22f,
            col0 = C(1f, 0.15f, 0.1f), col1 = C(1f, 0.45f, 0.3f), shape = ParticleSystemShapeType.Circle, radius = 0.3f, shapeRot = new Vector3(90f, 0f, 0f),
            render = ParticleSystemRenderMode.Stretch, velScale = 0.12f, lenScale = 3.5f, sizeEnd = 0.4f, pos = new Vector3(0f, 0.15f, 0f) });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mSoft, burst = 1, life0 = 0.25f, life1 = 0.25f, size0 = 4f, size1 = 4f, col0 = C(1f, 0.3f, 0.2f), col1 = C(1f, 0.3f, 0.2f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.4f, sizeEnd = 1.2f, pos = new Vector3(0f, 0.8f, 0f) });
        AddLight(root.transform, C(1f, 0.1f, 0.05f), 7f, 12f, 0.5f, Vector3.up * 0.8f);
        Save(root, false);
    }

    static void Gas_Green()
    {
        var root = new GameObject("Gas_Green");
        AddPS(root.transform, new Cfg { name = "Cloud", mat = mSmokeA, loop = true, duration = 5f, rate = 38f, life0 = 2f, life1 = 3.2f, speed0 = 0.5f, speed1 = 1.8f, size0 = 2.6f, size1 = 4.6f,
            col0 = C(0.3f, 0.85f, 0.2f, 0.5f), col1 = C(0.5f, 1f, 0.25f, 0.4f), shape = ParticleSystemShapeType.Sphere, radius = 1.3f, sizeEnd = 1.8f, rot0 = 0, rot1 = 360, spin = 0.3f, fadeIn = 0.2f, drag = 0.4f, maxParticles = 300 });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSmokeAdd, loop = true, duration = 5f, rate = 12f, life0 = 1.5f, life1 = 2.6f, speed0 = 0.2f, speed1 = 1f, size0 = 3f, size1 = 5f,
            col0 = C(0.1f, 0.7f, 0.05f, 0.3f), col1 = C(0.25f, 1f, 0.1f, 0.25f), shape = ParticleSystemShapeType.Sphere, radius = 1.2f, sizeEnd = 1.5f, rot0 = 0, rot1 = 360, fadeIn = 0.25f, maxParticles = 120 });
        AddPS(root.transform, new Cfg { name = "Spores", mat = mSoft, loop = true, duration = 5f, rate = 30f, life0 = 1f, life1 = 2.2f, speed0 = 0.3f, speed1 = 1.2f, size0 = 0.06f, size1 = 0.14f,
            col0 = C(0.75f, 1f, 0.35f), col1 = C(0.5f, 1f, 0.2f), shape = ParticleSystemShapeType.Sphere, radius = 2f, noise = 0.6f, liftY = 0.4f, sizeEnd = 0.2f, maxParticles = 200 });
        AddLight(root.transform, C(0.3f, 1f, 0.2f), 3.5f, 10f, 0f, Vector3.zero);
        Save(root, true);
    }

    static void Gas_Screen()
    {
        var root = new GameObject("Gas_Screen");
        AddPS(root.transform, new Cfg { name = "Cloud", mat = mSmokeA, loop = false, duration = 2.2f, rate = 22f, life0 = 1.2f, life1 = 2f, speed0 = 0.2f, speed1 = 0.7f, size0 = 2.4f, size1 = 3.6f,
            col0 = C(0.3f, 0.85f, 0.2f, 0.45f), col1 = C(0.5f, 1f, 0.3f, 0.35f), shape = ParticleSystemShapeType.Sphere, radius = 1.4f, sizeEnd = 1.5f, rot0 = 0, rot1 = 360, spin = 0.3f, fadeIn = 0.3f, maxParticles = 120, world = false });
        Save(root, false, 4.5f);
    }

    static void FireBreath()
    {
        var root = new GameObject("FireBreath");
        AddPS(root.transform, new Cfg { name = "Flame", mat = mFlame, loop = true, duration = 3f, rate = 90f, life0 = 0.5f, life1 = 0.9f, speed0 = 9f, speed1 = 14f, size0 = 0.9f, size1 = 1.5f,
            col0 = C(1f, 0.8f, 0.35f), col1 = C(1f, 0.55f, 0.3f), endTint = C(1f, 0.25f, 0.2f), angle = 10f, radius = 0.12f, sizeStart = 0.5f, sizeEnd = 2.8f, rot0 = -12, rot1 = 12, fadeIn = 0.1f, maxParticles = 400 });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSmokeAdd, loop = true, duration = 3f, rate = 40f, life0 = 0.6f, life1 = 1.1f, speed0 = 8f, speed1 = 13f, size0 = 1.2f, size1 = 2f,
            col0 = C(1f, 0.55f, 0.3f, 0.6f), col1 = C(1f, 0.35f, 0.35f, 0.5f), angle = 12f, radius = 0.15f, sizeStart = 0.5f, sizeEnd = 3f, rot0 = 0, rot1 = 360, spin = 0.8f, maxParticles = 200 });
        AddPS(root.transform, new Cfg { name = "Smoke", mat = mSmokeA, loop = true, duration = 3f, rate = 22f, life0 = 1.2f, life1 = 2f, speed0 = 5f, speed1 = 9f, size0 = 1f, size1 = 1.8f,
            col0 = C(0.18f, 0.1f, 0.1f, 0.5f), col1 = C(0.3f, 0.15f, 0.12f, 0.4f), angle = 14f, radius = 0.2f, sizeStart = 0.5f, sizeEnd = 3.2f, rot0 = 0, rot1 = 360, spin = 0.5f, maxParticles = 120 });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, loop = true, duration = 3f, rate = 70f, life0 = 0.6f, life1 = 1.2f, speed0 = 10f, speed1 = 20f, size0 = 0.06f, size1 = 0.13f,
            col0 = C(1f, 0.9f, 0.4f), col1 = C(1f, 0.4f, 0.15f), angle = 16f, radius = 0.15f, gravity = 0.25f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2f, sizeEnd = 0.3f, maxParticles = 300 });
        AddLight(root.transform, C(1f, 0.5f, 0.2f), 5f, 14f, 0f, new Vector3(0f, 0f, 2f));
        Save(root, true);
    }

    static void Flame_Screen()
    {
        var root = new GameObject("Flame_Screen");
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSmokeAdd, loop = false, duration = 1.5f, rate = 24f, life0 = 0.8f, life1 = 1.3f, speed0 = 0.2f, speed1 = 0.8f, size0 = 2.4f, size1 = 3.8f,
            col0 = C(1f, 0.5f, 0.3f, 0.5f), col1 = C(1f, 0.35f, 0.4f, 0.4f), shape = ParticleSystemShapeType.Sphere, radius = 1.3f, sizeEnd = 1.5f, rot0 = 0, rot1 = 360, spin = 0.4f, fadeIn = 0.25f, maxParticles = 100, world = false });
        Save(root, false, 3f);
    }

    static void FireTornado()
    {
        var root = new GameObject("FireTornado");
        AddPS(root.transform, new Cfg { name = "Column", mat = mFlame, loop = true, duration = 5f, rate = 100f, life0 = 1.1f, life1 = 1.7f, speed0 = 3f, speed1 = 5f, size0 = 1.2f, size1 = 2.2f,
            col0 = C(1f, 0.6f, 0.2f), col1 = C(1f, 0.4f, 0.15f), endTint = C(1f, 0.2f, 0.1f), shape = ParticleSystemShapeType.Circle, radius = 1.1f, radiusThickness = 0.3f, shapeRot = new Vector3(-90f, 0f, 0f),
            sizeStart = 0.6f, sizeEnd = 1.6f, rot0 = -10, rot1 = 10, orbital = 2.6f, liftY = 0f, maxParticles = 500, world = false });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSmokeAdd, loop = true, duration = 5f, rate = 22f, life0 = 1.2f, life1 = 1.8f, speed0 = 2f, speed1 = 4f, size0 = 2.2f, size1 = 3.2f,
            col0 = C(1f, 0.45f, 0.15f, 0.45f), col1 = C(1f, 0.3f, 0.1f, 0.4f), shape = ParticleSystemShapeType.Circle, radius = 0.8f, shapeRot = new Vector3(-90f, 0f, 0f),
            sizeEnd = 1.6f, rot0 = 0, rot1 = 360, orbital = 2f, maxParticles = 120, world = false });
        AddPS(root.transform, new Cfg { name = "Embers", mat = mSpark, loop = true, duration = 5f, rate = 70f, life0 = 1f, life1 = 2f, speed0 = 4f, speed1 = 8f, size0 = 0.06f, size1 = 0.14f,
            col0 = C(1f, 0.85f, 0.35f), col1 = C(1f, 0.4f, 0.1f), shape = ParticleSystemShapeType.Circle, radius = 1.4f, shapeRot = new Vector3(-90f, 0f, 0f), orbital = 3.5f,
            render = ParticleSystemRenderMode.Stretch, velScale = 0.04f, lenScale = 1.8f, sizeEnd = 0.3f, maxParticles = 300, world = false });
        AddPS(root.transform, new Cfg { name = "GroundRing", mat = mRing, loop = true, duration = 5f, rate = 1.6f, life0 = 1.4f, life1 = 1.4f, size0 = 7f, size1 = 7f,
            col0 = C(1f, 0.45f, 0.15f, 0.9f), col1 = C(1f, 0.45f, 0.15f, 0.9f), shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard,
            sizeStart = 0.3f, sizeEnd = 1f, pos = new Vector3(0f, 0.1f, 0f), maxParticles = 10, world = false });
        AddPS(root.transform, new Cfg { name = "Smoke", mat = mSmokeA, loop = true, duration = 5f, rate = 12f, life0 = 1.5f, life1 = 2.2f, speed0 = 3f, speed1 = 5f, size0 = 1.8f, size1 = 2.8f,
            col0 = C(0.15f, 0.08f, 0.06f, 0.4f), col1 = C(0.25f, 0.12f, 0.08f, 0.35f), shape = ParticleSystemShapeType.Circle, radius = 0.8f, shapeRot = new Vector3(-90f, 0f, 0f),
            pos = new Vector3(0f, 2.5f, 0f), sizeEnd = 1.8f, rot0 = 0, rot1 = 360, orbital = 1.5f, maxParticles = 80, world = false });
        AddLight(root.transform, C(1f, 0.5f, 0.2f), 5f, 14f, 0f, new Vector3(0f, 2f, 0f));
        Save(root, true);
    }

    static void Embers_Charge()
    {
        var root = new GameObject("Embers_Charge");
        AddPS(root.transform, new Cfg { name = "Embers", mat = mSpark, duration = 1.2f, rate = 70f, life0 = 0.5f, life1 = 0.9f, speed0 = 0.3f, speed1 = 1.5f, size0 = 0.06f, size1 = 0.14f,
            col0 = C(1f, 0.85f, 0.35f), col1 = C(1f, 0.4f, 0.1f), shape = ParticleSystemShapeType.Sphere, radius = 0.35f, noise = 0.8f, liftY = 0.8f, sizeEnd = 0.2f });
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSoft, duration = 1.2f, rate = 6f, life0 = 0.5f, life1 = 0.8f, size0 = 0.7f, size1 = 1.1f, col0 = C(1f, 0.5f, 0.15f, 0.6f), col1 = C(1f, 0.4f, 0.1f, 0.6f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.1f, sizeStart = 0.5f, sizeEnd = 1.1f });
        AddLight(root.transform, C(1f, 0.5f, 0.15f), 2.5f, 5f, 1.2f, Vector3.zero);
        Save(root, false);
    }

    static void FireSword()
    {
        var root = new GameObject("FireSword");
        AddPS(root.transform, new Cfg { name = "Blade", mat = mFlame, loop = true, duration = 3f, rate = 130f, life0 = 0.22f, life1 = 0.4f, speed0 = 0.1f, speed1 = 0.8f, size0 = 0.3f, size1 = 0.5f,
            col0 = C(1f, 0.75f, 0.3f), col1 = C(1f, 0.5f, 0.15f), endTint = C(1f, 0.25f, 0.1f), shape = ParticleSystemShapeType.Box, shapePos = new Vector3(0f, 0.6f, 0f), shapeScale = new Vector3(0.05f, 1.2f, 0.05f),
            sizeStart = 1f, sizeEnd = 0.4f, rot0 = -10, rot1 = 10, liftY = 0f, maxParticles = 300, world = true });
        AddPS(root.transform, new Cfg { name = "Core", mat = mSoft, loop = true, duration = 3f, rate = 60f, life0 = 0.12f, life1 = 0.2f, speed0 = 0f, speed1 = 0f, size0 = 0.2f, size1 = 0.32f,
            col0 = C(1f, 0.95f, 0.7f), col1 = C(1f, 0.85f, 0.5f), shape = ParticleSystemShapeType.Box, shapePos = new Vector3(0f, 0.6f, 0f), shapeScale = new Vector3(0.02f, 1.2f, 0.02f), maxParticles = 200, world = false });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, loop = true, duration = 3f, rate = 25f, life0 = 0.4f, life1 = 0.9f, speed0 = 1f, speed1 = 3f, size0 = 0.04f, size1 = 0.09f,
            col0 = C(1f, 0.9f, 0.4f), col1 = C(1f, 0.45f, 0.1f), shape = ParticleSystemShapeType.Box, shapePos = new Vector3(0f, 0.6f, 0f), shapeScale = new Vector3(0.05f, 1.2f, 0.05f), gravity = -0.2f,
            render = ParticleSystemRenderMode.Stretch, velScale = 0.04f, lenScale = 1.6f, sizeEnd = 0.3f, maxParticles = 100 });
        AddLight(root.transform, C(1f, 0.5f, 0.2f), 4f, 8f, 0f, new Vector3(0f, 0.6f, 0f));
        Save(root, true);
    }

    static void Arrow_Red()
    {
        var root = new GameObject("Arrow_Red");
        var tr = root.AddComponent<TrailRenderer>();
        tr.time = 0.32f;
        tr.minVertexDistance = 0.04f;
        tr.widthMultiplier = 0.2f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        tr.alignment = LineAlignment.View;
        tr.textureMode = LineTextureMode.Stretch;
        tr.sharedMaterial = mBeam;
        var gr = new Gradient();
        gr.SetKeys(new GradientColorKey[] { new GradientColorKey(C(1f, 0.55f, 0.45f), 0f), new GradientColorKey(C(1f, 0.1f, 0.08f), 1f) },
                   new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = gr;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        AddPS(root.transform, new Cfg { name = "Head", mat = mSoft, loop = true, duration = 2f, rate = 30f, life0 = 0.12f, life1 = 0.12f, size0 = 0.55f, size1 = 0.55f, col0 = C(1f, 0.25f, 0.2f), col1 = C(1f, 0.25f, 0.2f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, world = false, maxParticles = 20 });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, loop = true, duration = 2f, rate = 40f, life0 = 0.2f, life1 = 0.45f, speed0 = 0.5f, speed1 = 2f, size0 = 0.04f, size1 = 0.08f,
            col0 = C(1f, 0.3f, 0.2f), col1 = C(1f, 0.6f, 0.4f), shape = ParticleSystemShapeType.Sphere, radius = 0.05f, sizeEnd = 0.2f, maxParticles = 60 });
        AddLight(root.transform, C(1f, 0.15f, 0.1f), 2.5f, 5f, 0f, Vector3.zero);
        root.AddComponent<DSProjectile>();
        Save(root, true, 6f);
    }

    static void Orb_Glow()
    {
        var root = new GameObject("Orb_Glow");
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSoft, loop = true, duration = 2f, rate = 10f, life0 = 0.4f, life1 = 0.6f, size0 = 0.9f, size1 = 1.3f, col0 = C(0.75f, 0.45f, 1f, 0.8f), col1 = C(1f, 0.85f, 1f, 0.8f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.02f, sizeStart = 0.7f, sizeEnd = 1.2f, world = false, maxParticles = 20 });
        AddPS(root.transform, new Cfg { name = "Sparkles", mat = mSpark, loop = true, duration = 2f, rate = 35f, life0 = 0.4f, life1 = 0.9f, speed0 = 0.3f, speed1 = 1.5f, size0 = 0.04f, size1 = 0.1f,
            col0 = C(0.85f, 0.6f, 1f), col1 = C(1f, 1f, 1f), shape = ParticleSystemShapeType.Sphere, radius = 0.25f, noise = 0.6f, sizeEnd = 0.2f, maxParticles = 80 });
        AddLight(root.transform, C(0.7f, 0.4f, 1f), 3f, 7f, 0f, Vector3.zero);
        Save(root, true);
    }

    static void Ring_Burst()
    {
        var root = new GameObject("Ring_Burst");
        AddPS(root.transform, new Cfg { name = "Ring", mat = mRing, burst = 1, life0 = 0.4f, life1 = 0.4f, size0 = 2.2f, size1 = 2.2f, col0 = C(0.8f, 0.55f, 1f), col1 = C(0.8f, 0.55f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.1f, sizeEnd = 1f });
        AddPS(root.transform, new Cfg { name = "Core", mat = mSoft, burst = 1, life0 = 0.3f, life1 = 0.3f, size0 = 1.2f, size1 = 1.2f, col0 = C(0.9f, 0.75f, 1f), col1 = C(0.9f, 0.75f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.4f, sizeEnd = 1f });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 14, life0 = 0.25f, life1 = 0.6f, speed0 = 1.5f, speed1 = 5f, size0 = 0.04f, size1 = 0.09f,
            col0 = C(0.85f, 0.6f, 1f), col1 = C(1f, 1f, 1f), shape = ParticleSystemShapeType.Sphere, radius = 0.05f, sizeEnd = 0.2f, drag = 1f });
        AddLight(root.transform, C(0.7f, 0.4f, 1f), 3f, 6f, 0.3f, Vector3.zero);
        Save(root, false);
    }

    static GameObject BeamPrefab(string name, Color a, Color b, float width, float life)
    {
        var root = new GameObject(name);
        var lr = root.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View;
        lr.textureMode = LineTextureMode.Stretch;
        lr.sharedMaterial = mBeam;
        lr.widthMultiplier = width;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var gr = new Gradient();
        gr.SetKeys(new GradientColorKey[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                   new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        lr.colorGradient = gr;
        var beam = root.AddComponent<DSBeam>();
        beam.width = width;
        beam.life = life;
        return root;
    }

    static void Beam_Purple()
    {
        var root = BeamPrefab("Beam_Purple", C(1f, 0.95f, 1f), C(0.7f, 0.4f, 1f), 0.5f, 0.6f);
        Save(root, false, 3f);
    }

    static void Tracer()
    {
        var root = BeamPrefab("Tracer", C(1f, 0.95f, 0.7f), C(1f, 0.75f, 0.3f), 0.05f, 0.07f);
        Save(root, false, 2f);
    }

    static void Teleport_Purple()
    {
        var root = new GameObject("Teleport_Purple");
        AddPS(root.transform, new Cfg { name = "Burst", mat = mSpark, burst = 46, life0 = 0.4f, life1 = 0.9f, speed0 = 2f, speed1 = 7f, size0 = 0.05f, size1 = 0.12f,
            col0 = C(0.7f, 0.4f, 1f), col1 = C(1f, 0.9f, 1f), shape = ParticleSystemShapeType.Sphere, radius = 0.3f, drag = 1.5f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2f, sizeEnd = 0.3f });
        AddPS(root.transform, new Cfg { name = "Swirl", mat = mSoft, burst = 18, life0 = 0.5f, life1 = 0.9f, speed0 = 0.2f, speed1 = 1f, size0 = 0.25f, size1 = 0.55f,
            col0 = C(0.6f, 0.3f, 1f, 0.8f), col1 = C(0.85f, 0.6f, 1f, 0.8f), shape = ParticleSystemShapeType.Sphere, radius = 0.5f, orbital = 5f, sizeEnd = 0.2f, noise = 0.5f, world = false });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mStar, burst = 1, life0 = 0.25f, life1 = 0.25f, size0 = 2.2f, size1 = 2.2f, col0 = C(0.8f, 0.6f, 1f), col1 = C(0.8f, 0.6f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.3f, sizeEnd = 1.2f });
        AddLight(root.transform, C(0.65f, 0.35f, 1f), 4f, 8f, 0.5f, Vector3.zero);
        Save(root, false);
    }

    static void Roar_Wave()
    {
        var root = new GameObject("Roar_Wave");
        AddPS(root.transform, new Cfg { name = "Waves", mat = mRing, burst = 3, life0 = 0.8f, life1 = 0.8f, size0 = 5f, size1 = 5f, col0 = C(1f, 1f, 1f, 0.3f), col1 = C(1f, 1f, 1f, 0.3f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.05f, sizeEnd = 1f, world = true });
        Save(root, false);
    }

    static void Warning_Flash()
    {
        var root = new GameObject("Warning_Flash");
        AddPS(root.transform, new Cfg { name = "Glow", mat = mSoft, burst = 2, burstTime = 0f, life0 = 0.5f, life1 = 0.5f, size0 = 2.2f, size1 = 2.2f, col0 = C(1f, 0.1f, 0.1f, 0.8f), col1 = C(1f, 0.1f, 0.1f, 0.8f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.4f, sizeEnd = 1.2f });
        AddPS(root.transform, new Cfg { name = "Ring", mat = mRing, burst = 1, life0 = 0.5f, life1 = 0.5f, size0 = 3f, size1 = 3f, col0 = C(1f, 0.25f, 0.2f), col1 = C(1f, 0.25f, 0.2f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 1f, sizeEnd = 0.2f });
        AddLight(root.transform, C(1f, 0.1f, 0.1f), 3f, 6f, 0.5f, Vector3.zero);
        Save(root, false);
    }

    static void Muzzle(string name, float flashSize, int sparks, float smokeScale)
    {
        var root = new GameObject(name);
        AddPS(root.transform, new Cfg { name = "Flash", mat = mStar, burst = 1, life0 = 0.06f, life1 = 0.08f, size0 = flashSize * 1.4f, size1 = flashSize * 1.4f, col0 = C(1f, 0.85f, 0.5f), col1 = C(1f, 0.85f, 0.5f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.005f, sizeStart = 0.7f, sizeEnd = 1.2f, rot0 = 0, rot1 = 360, world = false, fadeIn = 0.05f, pos = new Vector3(0f, 0f, 0.1f) });
        AddPS(root.transform, new Cfg { name = "Core", mat = mSoft, burst = 1, life0 = 0.06f, life1 = 0.07f, size0 = flashSize, size1 = flashSize, col0 = C(1f, 0.95f, 0.8f), col1 = C(1f, 0.95f, 0.8f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.005f, world = false, pos = new Vector3(0f, 0f, 0.05f) });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = sparks, life0 = 0.1f, life1 = 0.28f, speed0 = 6f, speed1 = 16f, size0 = 0.03f, size1 = 0.07f,
            col0 = C(1f, 0.85f, 0.45f), col1 = C(1f, 0.55f, 0.2f), angle = 16f, radius = 0.02f, gravity = 0.4f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.2f, sizeEnd = 0.3f });
        AddPS(root.transform, new Cfg { name = "Smoke", mat = mSmokeA, burst = 3, life0 = 0.5f, life1 = 1f, speed0 = 0.4f, speed1 = 1.6f, size0 = 0.1f * smokeScale, size1 = 0.22f * smokeScale,
            col0 = C(0.75f, 0.75f, 0.75f, 0.3f), col1 = C(0.6f, 0.6f, 0.6f, 0.25f), angle = 20f, radius = 0.02f, sizeEnd = 3.2f, rot0 = 0, rot1 = 360, spin = 0.5f, drag = 1f, liftY = 0.3f });
        AddLight(root.transform, C(1f, 0.75f, 0.4f), 5f, 8f, 0.08f, new Vector3(0f, 0f, 0.15f));
        Save(root, false);
    }

    static void Impact_Bullet()
    {
        var root = new GameObject("Impact_Bullet");
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 14, life0 = 0.2f, life1 = 0.55f, speed0 = 2f, speed1 = 8f, size0 = 0.03f, size1 = 0.07f, col0 = C(1f, 0.9f, 0.5f), col1 = C(1f, 0.6f, 0.25f),
            angle = 55f, radius = 0.02f, gravity = 1.2f, drag = 0.8f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2f, sizeEnd = 0.3f });
        AddPS(root.transform, new Cfg { name = "Dust", mat = mSmokeA, burst = 4, life0 = 0.5f, life1 = 1f, speed0 = 0.3f, speed1 = 1.2f, size0 = 0.2f, size1 = 0.4f, col0 = C(0.5f, 0.45f, 0.4f, 0.4f), col1 = C(0.4f, 0.36f, 0.32f, 0.35f),
            angle = 40f, radius = 0.05f, sizeEnd = 2.5f, rot0 = 0, rot1 = 360, drag = 1.2f });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mSoft, burst = 1, life0 = 0.08f, life1 = 0.1f, size0 = 0.5f, size1 = 0.5f, col0 = C(1f, 0.85f, 0.55f), col1 = C(1f, 0.85f, 0.55f), shape = ParticleSystemShapeType.Sphere, radius = 0.01f });
        Save(root, false);
    }

    static void Pillar_Burst()
    {
        var root = new GameObject("Pillar_Burst");
        AddPS(root.transform, new Cfg { name = "Ring", mat = mRing, burst = 1, life0 = 0.5f, life1 = 0.5f, size0 = 5f, size1 = 5f, col0 = C(0.8f, 0.55f, 1f), col1 = C(0.8f, 0.55f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, render = ParticleSystemRenderMode.HorizontalBillboard, sizeStart = 0.1f, sizeEnd = 1f, pos = new Vector3(0f, 0.08f, 0f) });
        AddPS(root.transform, new Cfg { name = "Sparks", mat = mSpark, burst = 30, life0 = 0.5f, life1 = 1.1f, speed0 = 3f, speed1 = 9f, size0 = 0.05f, size1 = 0.12f, col0 = C(0.85f, 0.6f, 1f), col1 = C(1f, 1f, 1f),
            shape = ParticleSystemShapeType.Cone, angle = 40f, radius = 0.5f, shapeRot = new Vector3(-90f, 0f, 0f), gravity = 0.6f, drag = 0.8f, render = ParticleSystemRenderMode.Stretch, velScale = 0.05f, lenScale = 2.2f, sizeEnd = 0.3f });
        AddPS(root.transform, new Cfg { name = "Flash", mat = mSoft, burst = 1, life0 = 0.35f, life1 = 0.35f, size0 = 4f, size1 = 4f, col0 = C(0.8f, 0.55f, 1f), col1 = C(0.8f, 0.55f, 1f),
            shape = ParticleSystemShapeType.Sphere, radius = 0.01f, sizeStart = 0.4f, sizeEnd = 1.2f, pos = new Vector3(0f, 0.5f, 0f) });
        AddLight(root.transform, C(0.7f, 0.4f, 1f), 5f, 9f, 0.5f, Vector3.up * 0.8f);
        Save(root, false);
    }
}
