using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Week 13 - restyle. "Week13 > 3. Restyle (toxic spill, prison outfit, zombies)". Safe to run again.
//  1. Zombies: the 3 monster prefabs get new bodies (MonsterStagesSetup.RebuildMonsters), all their
//     materials go to the HitFlashLit shader, so the hit flash still works.
//  2. Toxic hazard: every old flat green "Toxic Pool" in the stages becomes a "Toxic Spill"
//     (MonsterStagesSetup.BuildToxic): leaking barrels, glossy puddle, stain, fumes, bubbles.
//     Same place, same size, same damage (ToxicZone).
//  3. Player: prison outfit. Orange jumpsuit (jacket + pants), dark slip-on shoes, skin color for
//     head and hands, no hat. Set on the Hero in every scene of the build.
public static class Week13Restyle
{
    const string HeroMatDir = "Assets/Materials/Hero";

    [MenuItem("Week13/3. Restyle (toxic spill, prison outfit, zombies)")]
    static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Week13", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string log = Run();
        Debug.Log("[Week13 Restyle]\n" + log);
        EditorUtility.DisplayDialog("Week13 - restyle done", log, "OK");
    }

    public static void RunBatch()
    {
        string log = Run();
        Debug.Log("[Week13 Restyle]\n" + log);
        EditorApplication.Exit(log.Contains("! ") ? 1 : 0);
    }

    static string Run()
    {
        StringBuilder log = new StringBuilder();

        MonsterStagesSetup.RebuildMonsters();                 // also makes all materials
        log.AppendLine("Zombies rebuilt: Ghoul (walker), Spitter (bloater), Brute (tank)");
        log.AppendLine("Monster materials -> HitFlashLit: " + Week13Setup.ConvertMonsterMaterials());

        Dictionary<string, Material> outfit = MakeOutfit();

        string scene0 = EditorSceneManager.GetActiveScene().path;
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (!s.enabled || !File.Exists(s.path)) continue;
            var scene = EditorSceneManager.OpenScene(s.path);
            int pools = ReplaceToxicPools();
            int heroes = DressHeroes(outfit);
            if (pools == 0 && heroes == 0) continue;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine(Path.GetFileNameWithoutExtension(s.path) + ": toxic spills " + pools + ", hero dressed " + heroes);
        }
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(scene0) && File.Exists(scene0)) EditorSceneManager.OpenScene(scene0);
        return log.ToString();
    }

    // ---------------------------------------------------------------- toxic
    static int ReplaceToxicPools()
    {
        int n = 0;
        foreach (ToxicZone z in Object.FindObjectsByType<ToxicZone>(FindObjectsInactive.Include))
        {
            if (z.name != "Toxic Pool") continue;            // already a "Toxic Spill"
            Transform t = z.transform;
            Vector3 p = t.localPosition, sc = t.localScale;
            Transform parent = t.parent;
            int index = t.GetSiblingIndex();
            Object.DestroyImmediate(z.gameObject);
            GameObject spill = MonsterStagesSetup.BuildToxic(parent, p.x, p.z, sc.x, sc.z);
            spill.transform.SetSiblingIndex(index);
            n++;
        }
        return n;
    }

    // ---------------------------------------------------------------- prison outfit
    static Dictionary<string, Material> MakeOutfit()
    {
        if (!AssetDatabase.IsValidFolder(HeroMatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Hero");
        return new Dictionary<string, Material>
        {
            { "Jacket_Geo", HeroMat("Prison_Orange", new Color(0.93f, 0.38f, 0.07f), 0.18f) },
            { "Pants_Geo",  HeroMat("Prison_Orange", new Color(0.93f, 0.38f, 0.07f), 0.18f) },
            { "Shoes_Geo",  HeroMat("Prison_Shoes",  new Color(0.1f, 0.1f, 0.11f), 0.35f) },
            { "Head_Geo",   HeroMat("Hero_Skin",     new Color(0.82f, 0.62f, 0.5f), 0.3f) },
            { "Arms_Geo",   HeroMat("Hero_Skin",     new Color(0.82f, 0.62f, 0.5f), 0.3f) },
            { "Cigar_Geo",  HeroMat("Hero_Cigar",    new Color(0.36f, 0.22f, 0.12f), 0.2f) },
        };
    }

    static Material HeroMat(string name, Color c, float smooth)
    {
        string path = HeroMatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.color = c;
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static int DressHeroes(Dictionary<string, Material> outfit)
    {
        int n = 0;
        foreach (SkinnedMeshRenderer jacket in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include))
        {
            if (Part(jacket.name) != "Jacket_Geo") continue;
            if (jacket.GetComponentInParent<Movement>(true) == null) continue;   // only the player (the boss uses the same model)
            Transform hero = jacket.transform.parent;
            foreach (SkinnedMeshRenderer r in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string part = Part(r.name);
                if (part == "Hat_Geo")
                {
                    // inactive object, not a disabled renderer: Health's hurt blink turns renderers back on
                    r.gameObject.SetActive(false);
                    continue;
                }
                if (!outfit.TryGetValue(part, out Material m)) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
                EditorUtility.SetDirty(r);
            }
            n++;
        }
        return n;
    }

    // "mixamorig:Jacket_Geo" -> "Jacket_Geo"
    static string Part(string name) { return name.Substring(name.LastIndexOf(':') + 1); }
}
