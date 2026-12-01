using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// Week 13 - Juice Pass. Run "Week13 > 1. Setup Juice Pass" once (safe to run again).
//  1. Monster materials -> HitFlashLit Shader Graph (Assets/Shaders, made by Tools/make_hitflash_graph.py).
//     Colors, smoothness and glow of the eyes are kept. Monster prefabs get HitFlash.
//  2. Particle textures + 2 particle materials (additive for glow, alpha for dust) and 9 short bursts
//     in Assets/Prefabs/FX (made in code, so every number is visible below).
//  3. Assets/Resources/JuiceConfig.asset: which burst, how much shake and hit stop for each event
//     (only empty entries are filled, so Inspector changes are kept).
//  4. Assets/Settings/JuiceProfile.asset (URP Volume): Bloom, Color Adjustments, Vignette, Tonemapping,
//     on the Global Volume of every stage; camera post-processing on.
//  5. Pause menu of every stage: an "Effects: ON/OFF" button for the before/after video.
// "Week13 > 2. Check" prints what is still missing.
public static class Week13Setup
{
    const string ShaderPath = "Assets/Shaders/HitFlashLit.shadergraph";
    const string MatDir = "Assets/Materials/Abandoned";
    const string FxMatDir = "Assets/Materials/FX";
    const string FxTexDir = "Assets/Textures/FX";
    const string FxDir = "Assets/Prefabs/FX";
    const string MonsterDir = "Assets/Prefabs/Monsters";
    const string ConfigPath = "Assets/Resources/JuiceConfig.asset";
    const string ProfilePath = "Assets/Settings/JuiceProfile.asset";
    const string StageDir = "Assets/Scenes/Stages";

    // every material on the monsters (MonsterStagesSetup makes them)
    static readonly string[] MonsterMats = { "GhoulSkin", "SpitterSkin", "BruteSkin", "BossSkin", "Bone", "Mouth", "EyeYellow", "EyeRed",
        "ZombieSkin", "BloaterSkin", "TankSkin", "ZombieShirt", "ZombiePants", "ZombieShoe", "Blood", "Flesh", "Toxic" };

    // Week13Restyle calls this after the zombies get new materials.
    public static string ConvertMonsterMaterials()
    {
        Shader flash = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        return flash != null ? ConvertMaterials(flash) : "! " + ShaderPath + " is missing";
    }

    // =====================================================================
    [MenuItem("Week13/1. Setup Juice Pass")]
    static void SetupMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Week13", "Stop Play mode first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string log = Run();
        string check = Check();
        Debug.Log("[Week13]\n" + log + "\n" + check);
        EditorUtility.DisplayDialog("Week13 - done", log + "\n" + check +
            "\nPress Play in MainMenu. J key (or Pause > Effects) = effects ON/OFF.", "OK");
    }

    [MenuItem("Week13/2. Check")]
    static void CheckMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string check = Check();
        Debug.Log("[Week13]\n" + check);
        EditorUtility.DisplayDialog("Week13 - check", check, "OK");
    }

    [MenuItem("Week13/Open Hit Flash Shader Graph")]
    static void OpenGraph()
    {
        Object g = AssetDatabase.LoadMainAssetAtPath(ShaderPath);
        Selection.activeObject = g;
        EditorGUIUtility.PingObject(g);
        AssetDatabase.OpenAsset(g);
    }

    // Development build: the Profiler can connect to the phone (Window > Analysis > Profiler, pick the phone).
    [MenuItem("Week13/Build Development APK (Profiler)")]
    static void BuildDev()
    {
        Week10Build.Build(BuildOptions.Development | BuildOptions.ConnectWithProfiler, "D:/unity/Builds/JumpHigh_dev.apk");
    }

    // For the command line: Unity -batchmode -executeMethod Week13Setup.RunBatch
    public static void RunBatch()
    {
        string log = Run();
        string check = Check();
        Debug.Log("[Week13]\n" + log + "\n" + check);
        EditorApplication.Exit(check.Contains("FAIL") ? 1 : 0);
    }

    public static void CheckBatch()
    {
        string check = Check();
        Debug.Log("[Week13]\n" + check);
        EditorApplication.Exit(check.Contains("FAIL") ? 1 : 0);
    }

    static string Run()
    {
        StringBuilder log = new StringBuilder();
        AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate);
        Shader flash = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (flash == null) return "! " + ShaderPath + " is missing (run Tools/make_hitflash_graph.py).";

        log.AppendLine("Materials -> HitFlashLit: " + ConvertMaterials(flash));
        log.AppendLine("HitFlash on monster prefabs: " + AddHitFlashToPrefabs());

        Dictionary<FxEvent, ParticleSystem> fx = MakeParticles();
        log.AppendLine("Particle bursts: " + fx.Count + " in " + FxDir);

        log.AppendLine(MakeConfig(fx));
        VolumeProfile profile = MakeProfile();
        log.AppendLine("Volume profile: " + ProfilePath);

        string scene0 = EditorSceneManager.GetActiveScene().path;
        foreach (string path in StageScenes())
        {
            var scene = EditorSceneManager.OpenScene(path);
            string s = SetupScene(profile);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine(Path.GetFileNameWithoutExtension(path) + ": " + s);
        }
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(scene0) && File.Exists(scene0)) EditorSceneManager.OpenScene(scene0);
        return log.ToString();
    }

    static List<string> StageScenes()
    {
        List<string> list = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.enabled && s.path.StartsWith(StageDir) && File.Exists(s.path)) list.Add(s.path);
        return list;
    }

    // =====================================================================
    // 1. shader on the monsters
    static string ConvertMaterials(Shader flash)
    {
        int n = 0;
        foreach (string name in MonsterMats)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
            if (m == null) continue;
            if (m.shader == flash) { n++; continue; }

            Color baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
            float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            bool glows = m.IsKeywordEnabled("_EMISSION");
            Color emission = glows && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;

            m.shader = flash;
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetColor("_EmissionColor", emission);       // the graph always adds emission: black when Lit had it off
            m.SetFloat("_FlashAmount", 0f);
            EditorUtility.SetDirty(m);
            n++;
        }
        return n + " / " + MonsterMats.Length;
    }

    static int AddHitFlashToPrefabs()
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { MonsterDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<EnemyHealth>() != null)
            {
                if (root.GetComponent<HitFlash>() == null) root.AddComponent<HitFlash>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                n++;
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
        return n;
    }

    // =====================================================================
    // 2. particles
    static Material additive, alpha, confettiMat;

    static Dictionary<FxEvent, ParticleSystem> MakeParticles()
    {
        Directory.CreateDirectory(FxTexDir);
        Directory.CreateDirectory(FxMatDir);
        Directory.CreateDirectory(FxDir);
        Texture2D dot = MakeTexture("fx_dot", (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 1.6f));
        Texture2D square = MakeTexture("fx_square", (x, y) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < 0.8f ? 1f : 0f);
        additive = ParticleMat("FX_Additive", dot, true);
        alpha = ParticleMat("FX_Alpha", dot, false);
        confettiMat = ParticleMat("FX_Confetti", square, false);

        var d = new Dictionary<FxEvent, ParticleSystem>();
        // hot sparks fly back to the shooter
        d[FxEvent.EnemyHit] = Save("FX_HitSparks", Burst(additive, 16, (0.14f, 0.3f), (4f, 9f), (0.08f, 0.16f),
            Hdr(1f, 0.5f, 0.12f, 1.8f), Hdr(1f, 0.75f, 0.35f, 1.6f), ParticleSystemShapeType.Cone, 38f, 0.05f, 0.6f, true, true));
        // monster dies: dark goo chunks + one bright pop
        ParticleSystem death = Burst(alpha, 28, (0.45f, 0.8f), (2f, 5.5f), (0.18f, 0.4f),
            new Color(0.45f, 0.75f, 0.2f, 1f), new Color(0.7f, 0.3f, 0.75f, 1f), ParticleSystemShapeType.Sphere, 0f, 0.35f, 1.4f, false, true);
        death.gameObject.name = "FX_EnemyDeath";
        ParticleSystem pop = Burst(additive, 1, (0.14f, 0.14f), (0f, 0f), (2.4f, 2.4f),
            Hdr(1f, 0.6f, 0.3f, 1.3f), Hdr(1f, 0.6f, 0.3f, 1.3f), ParticleSystemShapeType.Sphere, 0f, 0.01f, 0f, false, false);
        pop.gameObject.name = "Pop";
        SetSizeCurve(pop, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.2f));
        pop.transform.SetParent(death.transform, false);
        d[FxEvent.EnemyDeath] = Save("FX_EnemyDeath", death);
        // player hurt: red sparks all around
        d[FxEvent.PlayerHurt] = Save("FX_PlayerHurt", Burst(additive, 18, (0.2f, 0.4f), (3f, 6.5f), (0.09f, 0.18f),
            Hdr(1f, 0.1f, 0.06f, 1.7f), Hdr(1f, 0.3f, 0.12f, 1.5f), ParticleSystemShapeType.Sphere, 0f, 0.3f, 0.4f, true, true));
        // coin: golden sparkle that floats up
        d[FxEvent.Pickup] = Save("FX_Pickup", Burst(additive, 18, (0.3f, 0.6f), (1.5f, 3.2f), (0.12f, 0.22f),
            Hdr(1f, 0.68f, 0.1f, 1.15f), Hdr(1f, 0.8f, 0.3f, 1.1f), ParticleSystemShapeType.Sphere, 0f, 0.25f, -0.35f, false, true));
        // heart: green crosses rising
        d[FxEvent.Heal] = Save("FX_Heal", Burst(additive, 16, (0.6f, 0.9f), (0.6f, 1.5f), (0.16f, 0.26f),
            Hdr(0.2f, 1f, 0.3f, 1.6f), Hdr(0.55f, 1f, 0.55f, 1.3f), ParticleSystemShapeType.Circle, 0f, 0.5f, -0.7f, false, true, flat: true));
        // jump / landing dust: a soft ring on the floor
        d[FxEvent.Jump] = Save("FX_JumpDust", Dust(8, (1.2f, 2.2f)));
        d[FxEvent.Land] = Save("FX_LandDust", Dust(16, (2f, 3.6f)));
        // level clear: confetti up in the air
        ParticleSystem win = Burst(confettiMat, 70, (1.6f, 2.4f), (7f, 11.5f), (0.16f, 0.26f),
            new Color(1f, 0.35f, 0.1f), new Color(0.2f, 0.8f, 1f), ParticleSystemShapeType.Cone, 28f, 0.3f, 1.3f, false, false);
        var col = win.main;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.38f, 0f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.1f), 0.25f),
                          new GradientColorKey(new Color(0.25f, 0.85f, 0.35f), 0.5f), new GradientColorKey(new Color(0.2f, 0.6f, 1f), 0.75f),
                          new GradientColorKey(new Color(0.9f, 0.3f, 0.8f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        col.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        col.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        col.duration = 2.5f;
        var rot = win.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        var drag = win.limitVelocityOverLifetime;          // air drag: confetti floats down slowly
        drag.enabled = true;
        drag.drag = 1.6f;
        d[FxEvent.Win] = Save("FX_Confetti", win);
        // gun: tiny short flash in front of the muzzle
        d[FxEvent.Muzzle] = Save("FX_Muzzle", Burst(additive, 6, (0.05f, 0.09f), (2.5f, 5f), (0.18f, 0.32f),
            Hdr(1f, 0.65f, 0.25f, 1.8f), Hdr(1f, 0.85f, 0.55f, 1.5f), ParticleSystemShapeType.Cone, 18f, 0.02f, 0f, false, true));
        AssetDatabase.SaveAssets();
        return d;
    }

    static Color Hdr(float r, float g, float b, float intensity) => new Color(r * intensity, g * intensity, b * intensity, 1f);

    static ParticleSystem Dust(int count, (float, float) speed)
    {
        return Burst(alpha, count, (0.3f, 0.5f), speed, (0.3f, 0.55f),
            new Color(0.62f, 0.57f, 0.5f, 0.6f), new Color(0.48f, 0.44f, 0.4f, 0.5f),
            ParticleSystemShapeType.Circle, 0f, 0.2f, 0f, false, false, flat: true, grow: true);
    }

    static ParticleSystem Burst(Material mat, int count, (float, float) life, (float, float) speed, (float, float) size,
        Color c1, Color c2, ParticleSystemShapeType shapeType, float angle, float radius,
        float gravity, bool stretch, bool shrink, bool flat = false, bool grow = false)
    {
        GameObject go = new GameObject("FX");
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = Mathf.Max(0.3f, life.Item2 + 0.1f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.Item1, life.Item2);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.Item1, speed.Item2);
        main.startSize = new ParticleSystem.MinMaxCurve(size.Item1, size.Item2);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = Mathf.Max(count, 1);
        main.stopAction = ParticleSystemStopAction.None;
        main.cullingMode = ParticleSystemCullingMode.Automatic;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var sh = ps.shape;
        sh.shapeType = shapeType;
        sh.angle = angle;
        sh.radius = radius;
        if (flat) sh.rotation = new Vector3(90f, 0f, 0f);    // circle lies on the floor, particles go outwards

        var colLife = ps.colorOverLifetime;                  // fade out at the end
        colLife.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        colLife.color = fade;

        if (shrink) SetSizeCurve(ps, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
        if (grow) SetSizeCurve(ps, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.5f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        if (stretch) { r.velocityScale = 0.035f; r.lengthScale = 1.5f; }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortMode = ParticleSystemSortMode.None;
        return ps;
    }

    static void SetSizeCurve(ParticleSystem ps, AnimationCurve c)
    {
        var s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, c);
    }

    static ParticleSystem Save(string name, ParticleSystem ps)
    {
        ps.gameObject.name = name;
        string path = FxDir + "/" + name + ".prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(ps.gameObject, path);
        Object.DestroyImmediate(ps.gameObject);
        return saved.GetComponent<ParticleSystem>();
    }

    static Texture2D MakeTexture(string name, System.Func<float, float, float> alphaAt)
    {
        string path = FxTexDir + "/" + name + ".png";
        if (!File.Exists(path))
        {
            const int N = 64;
            Texture2D t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, alphaAt(u, v)));
                }
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ParticleMat(string name, Texture2D tex, bool add)
    {
        string path = FxMatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        // transparent; additive = glow (adds light, Bloom picks up the HDR colors), alpha = dust / confetti
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", add ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // 3. data: shake / hit stop per event. Hit stop only on hits, never on pickups or moves.
    static string MakeConfig(Dictionary<FxEvent, ParticleSystem> fx)
    {
        JuiceConfig c = AssetDatabase.LoadAssetAtPath<JuiceConfig>(ConfigPath);
        bool created = c == null;
        if (created)
        {
            c = ScriptableObject.CreateInstance<JuiceConfig>();
            AssetDatabase.CreateAsset(c, ConfigPath);
        }
        //                 event               shake  stop   pool
        Entry(c, fx, FxEvent.EnemyHit,   0.18f, 0.045f, 6);
        Entry(c, fx, FxEvent.EnemyDeath, 0.45f, 0.09f, 3);
        Entry(c, fx, FxEvent.PlayerHurt, 0.55f, 0.06f, 2);
        Entry(c, fx, FxEvent.Pickup,     0f,    0f,    4);
        Entry(c, fx, FxEvent.Heal,       0f,    0f,    2);
        Entry(c, fx, FxEvent.Jump,       0f,    0f,    3);
        Entry(c, fx, FxEvent.Land,       0.1f,  0f,    3);
        Entry(c, fx, FxEvent.Win,        0.25f, 0f,    1);
        Entry(c, fx, FxEvent.Muzzle,     0.03f, 0f,    4);
        EditorUtility.SetDirty(c);
        return (created ? "Created " : "Updated ") + ConfigPath + " (" + c.events.Count + " events)";
    }

    static void Entry(JuiceConfig c, Dictionary<FxEvent, ParticleSystem> fx, FxEvent e, float shake, float stop, int pool)
    {
        FxEntry f = c.Find(e);
        if (f == null)
        {
            f = new FxEntry { evt = e, shake = shake, hitStop = stop, pool = pool };
            c.events.Add(f);
        }
        if (f.prefab == null && fx.TryGetValue(e, out ParticleSystem ps)) f.prefab = ps;
    }

    // =====================================================================
    // 4. post-processing: dark abandoned places -> a bit colder and less colorful, strong contrast;
    //    Bloom only above 1 (eyes, lamps, toxic water, flash, sparks), so the floor and the HUD do not glow.
    static VolumeProfile MakeProfile()
    {
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, ProfilePath);
        }
        if (!p.TryGet(out Bloom bloom))
        {
            bloom = Add<Bloom>(p);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(false);    // cheaper on phones
        }
        if (!p.TryGet(out ColorAdjustments color))
        {
            color = Add<ColorAdjustments>(p);
            color.postExposure.Override(0.15f);
            color.contrast.Override(14f);
            color.saturation.Override(-10f);
            color.colorFilter.Override(new Color(0.94f, 1f, 0.97f));
        }
        if (!p.TryGet(out Vignette vig))
        {
            vig = Add<Vignette>(p);
            vig.intensity.Override(0.28f);                 // corners only: the HUD is not under post-processing anyway
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);
        }
        if (!p.TryGet(out Tonemapping tone))
        {
            tone = Add<Tonemapping>(p);
            tone.mode.Override(TonemappingMode.Neutral);
        }
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return p;
    }

    static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        T c = p.Add<T>(false);
        c.name = typeof(T).Name;
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    // =====================================================================
    // 5. scene: volume, camera, pause button
    static string SetupScene(VolumeProfile profile)
    {
        List<string> done = new List<string>();

        Volume vol = null;
        foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            if (v.isGlobal) { vol = v; break; }
        if (vol == null)
        {
            vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            done.Add("new Global Volume");
        }
        vol.sharedProfile = profile;
        vol.priority = 1f;
        vol.weight = 1f;
        EditorUtility.SetDirty(vol);
        done.Add("volume");

        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            EditorUtility.SetDirty(data);
            done.Add("camera post");
        }

        done.Add(AddEffectsButton());
        return string.Join(", ", done);
    }

    static string AddEffectsButton()
    {
        PauseMenu pm = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (pm == null || pm.pausePanel == null) return "! no PauseMenu / pausePanel";
        Transform panel = pm.pausePanel.transform;
        JuiceToggle old = panel.GetComponentInChildren<JuiceToggle>(true);
        if (old != null) return "effects button (already)" + FitParent((RectTransform)old.transform);

        // copy the lowest button of the pause panel and put the copy under it
        Button lowest = null;
        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
            if (lowest == null || b.transform.position.y < lowest.transform.position.y) lowest = b;
        if (lowest == null) return "! no button in the pause panel";

        GameObject copy = Object.Instantiate(lowest.gameObject, lowest.transform.parent);
        copy.name = "EffectsButton";
        copy.transform.SetSiblingIndex(lowest.transform.GetSiblingIndex() + 1);
        RectTransform src = (RectTransform)lowest.transform, dst = (RectTransform)copy.transform;
        if (lowest.transform.parent.GetComponent<LayoutGroup>() == null)
            dst.anchoredPosition = src.anchoredPosition + Vector2.down * (src.rect.height * 1.25f);

        Button btn = copy.GetComponent<Button>();
        btn.onClick = new Button.ButtonClickedEvent();          // drop the copied Resume/Menu call
        JuiceToggle toggle = copy.AddComponent<JuiceToggle>();
        toggle.label = copy.GetComponentInChildren<TMP_Text>(true);
        if (toggle.label != null) toggle.label.text = "Effects: ON";
        UnityEventTools.AddPersistentListener(btn.onClick, toggle.Toggle);
        return "effects button (copy of '" + lowest.name + "')" + FitParent(dst);
    }

    // The pause card has a fixed size: make it taller so the new button is inside it,
    // and move everything up by half, so the title keeps its place at the top.
    static string FitParent(RectTransform button)
    {
        RectTransform card = button.parent as RectTransform;
        if (card == null || card.GetComponent<LayoutGroup>() != null || card.GetComponent<Canvas>() != null) return "";
        const float Pad = 40f;
        float buttonBottom = button.anchoredPosition.y - button.rect.height * button.pivot.y;
        float cardBottom = -card.rect.height * card.pivot.y;
        float grow = (cardBottom + Pad) - buttonBottom;
        if (grow <= 0.5f) return "";
        card.sizeDelta += new Vector2(0f, grow);
        foreach (RectTransform ch in card)
            ch.anchoredPosition += new Vector2(0f, grow / 2f);
        EditorUtility.SetDirty(card);
        return ", card +" + Mathf.RoundToInt(grow) + " px";
    }

    // =====================================================================
    static string Check()
    {
        StringBuilder r = new StringBuilder();
        Shader flash = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        Line(r, flash != null && !ShaderUtil.ShaderHasError(flash), "Shader Graph HitFlashLit compiles");
        if (flash != null)
        {
            int used = 0;
            foreach (string n in MonsterMats)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
                if (m != null && m.shader == flash) used++;
            }
            Line(r, used >= 3, "Monster materials use it: " + used + " / " + MonsterMats.Length);
        }

        JuiceConfig c = AssetDatabase.LoadAssetAtPath<JuiceConfig>(ConfigPath);
        int withFx = 0;
        if (c != null) foreach (FxEntry f in c.events) if (f != null && f.prefab != null) withFx++;
        Line(r, withFx >= 5, "Particle events in JuiceConfig: " + withFx + " (need 5+)");
        bool stop = false, shake = false;
        if (c != null) foreach (FxEntry f in c.events) { if (f.hitStop > 0f) stop = true; if (f.shake > 0f) shake = true; }
        Line(r, shake, "Screen shake on some events");
        Line(r, stop && c.hitStopMax <= 0.2f, "Hit stop on hits (max " + (c != null ? c.hitStopMax : 0f) + " s)");

        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        Line(r, p != null && p.Has<Bloom>() && p.Has<ColorAdjustments>() && p.Has<Vignette>(), "JuiceProfile: Bloom + Color Adjustments + Vignette");

        string scene0 = EditorSceneManager.GetActiveScene().path;
        foreach (string path in StageScenes())
        {
            EditorSceneManager.OpenScene(path);
            bool vol = false;
            foreach (Volume v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
                if (v.isGlobal && v.sharedProfile == p) vol = true;
            Camera cam = Camera.main;
            bool post = cam != null && cam.GetUniversalAdditionalCameraData().renderPostProcessing;
            PauseMenu pm = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            bool btn = pm != null && pm.pausePanel != null && pm.pausePanel.GetComponentInChildren<JuiceToggle>(true) != null;
            Line(r, vol && post && btn, Path.GetFileNameWithoutExtension(path) + ": volume " + vol + ", camera post " + post + ", effects button " + btn);
        }
        if (!string.IsNullOrEmpty(scene0) && File.Exists(scene0)) EditorSceneManager.OpenScene(scene0);
        return r.ToString();
    }

    static void Line(StringBuilder r, bool ok, string text) { r.AppendLine((ok ? "OK    " : "FAIL  ") + text); }
}
