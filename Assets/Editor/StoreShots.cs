using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// Мәзір: Release > Store screenshots
// Дүкен беті үшін суреттер: мәзір, баптаулар, деңгей таңдау, өлу панелі (3 тілде) және 5 деңгей.
// Нәтиже: Docs/Store/ папкасы.
public static class StoreShots
{
    const string Out = "Docs/Store";

    [MenuItem("Release/Store screenshots")]
    public static void Run()
    {
        Directory.CreateDirectory(Out);

        foreach (Loc.Lang lang in new[] { Loc.Lang.kk, Loc.Lang.ru, Loc.Lang.en })
        {
            SetLang(lang);
            MenuShot("menu_" + lang, null);
            MenuShot("settings_" + lang, "settings");
            MenuShot("levels_" + lang, "levels");
            StageShot(5, "death_" + lang, true);
        }

        SetLang(Loc.Lang.en);
        for (int i = 1; i <= 5; i++) StageShot(i, "stage" + i, false);

        // иконка мен баннерге HUD-сыз таза кадрлар
        StageShot(1, "_clean_stage1", false, true);
        StageShot(4, "_clean_stage4", false, true);
        StageShot(5, "_clean_stage5", false, true);
        Debug.Log("[Shots] done");
    }

    static void SetLang(Loc.Lang lang)
    {
        typeof(Loc).GetProperty("Current").GetSetMethod(true).Invoke(null, new object[] { lang });
    }

    // ---------- мәзір ----------

    static void MenuShot(string file, string panel)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        MenuButtons mb = Object.FindAnyObjectByType<MenuButtons>(FindObjectsInactive.Include);
        mb.mainMenuPanel.SetActive(panel == null);
        mb.settingsPanel.SetActive(panel == "settings");
        if (mb.levelSelectPanel != null) mb.levelSelectPanel.SetActive(panel == "levels");
        if (panel == "levels")
        {
            // редакторда LevelSelect.Awake жұмыс істемейді: батырмаларды қолмен жасаймыз
            LevelSelect ls = mb.levelSelectPanel.GetComponent<LevelSelect>();
            var build = typeof(LevelSelect).GetMethod("Build", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            build.Invoke(ls, null);
            ls.Refresh();
        }
        Render(file, 2160, 1080);
    }

    // ---------- деңгей ----------

    static void StageShot(int n, string file, bool death, bool clean = false)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Stages/Stage" + n + ".unity", OpenSceneMode.Single);
        LevelData level = GameConfig.Get().FindByNumber(n);

        // монстрлар ойын кезінде шығады - суретке қолмен қоямыз
        foreach (EnemySpawn s in level.enemies)
            if (s != null && s.type != null && s.type.prefab != null)
                Object.Instantiate(s.type.prefab, s.position, Quaternion.Euler(0f, s.yaw, 0f));

        Movement player = Object.FindAnyObjectByType<Movement>();
        Camera cam = Camera.main;
        CameraFollow follow = cam.GetComponent<CameraFollow>();
        if (player != null)
        {
            // ойыншыны бірінші монстрдан 8 м жерге, соған қаратып қоямыз, камера артында
            Vector3 p = player.transform.position;
            Vector3 look = player.transform.forward;
            EnemySpawn first = level.enemies.Find(e => e != null && e.type != null);
            if (first != null)
            {
                look = first.position - p;
                look.y = 0f;
                look.Normalize();
                p = first.position - look * (clean ? 5f : 8f);
                p.y = first.position.y + 0.1f;
                player.transform.position = p;
            }
            player.transform.rotation = Quaternion.LookRotation(look);

            // редакторда анимация жүрмейді: бір кадр есептеп, T-позадан шығарамыз
            if (player.anim != null && player.anim.runtimeAnimatorController != null)
            {
                AnimationClip pose = null;
                foreach (AnimationClip c in player.anim.runtimeAnimatorController.animationClips)
                    if (pose == null || c.name.ToLower().Contains("idle")) pose = c;
                if (pose != null)
                {
                    if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(player.anim.gameObject, pose, pose.length * 0.3f);
                    AnimationMode.EndSampling();
                }
            }
            Vector3 off = follow != null ? follow.offset : new Vector3(0f, 4f, -7f);
            cam.transform.position = p + Quaternion.LookRotation(look) * off;
            cam.transform.LookAt(p + Vector3.up * 1.2f + look * 4f);
        }

        HUD hud = Object.FindAnyObjectByType<HUD>(FindObjectsInactive.Include);
        if (hud != null) hud.SetHearts(death ? 0 : 2);
        if (player != null && player.coinText != null) player.coinText.text = level.enemies.Count.ToString();
        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (t.name == "TimerText") t.text = Loc.F("hud.time", Mathf.RoundToInt(level.timeLimit * 0.7f));
            if (t.name == "MessageTex" && !death) t.text = level.levelNumber + ". " + LevelRunner.LevelName(level);
        }

        if (death)
        {
            DeathScreen ds = Object.FindAnyObjectByType<DeathScreen>(FindObjectsInactive.Include);
            if (ds != null)
            {
                ds.panel.SetActive(true);
                ds.reviveLabel.text = Loc.T("death.revive");
            }
        }
        if (clean)
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                c.gameObject.SetActive(false);
        Render(file, 2160, 1080);
        if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
    }

    // ---------- суретке түсіру ----------

    static void Render(string file, int w, int h)
    {
        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();

        // Overlay канвас камераға көрінбейді: уақытша Screen Space - Camera
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!c.isRootCanvas) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
        }
        foreach (LocalizedText lt in Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include))
        {
            string s = Loc.T(lt.key);
            TMP_Text t = lt.GetComponent<TMP_Text>();
            if (t != null) t.text = s;
            Text legacy = lt.GetComponent<Text>();
            if (legacy != null) legacy.text = s;
        }
        foreach (LocalizedDropdown d in Object.FindObjectsByType<LocalizedDropdown>(FindObjectsInactive.Include))
        {
            TMP_Dropdown dd = d.GetComponent<TMP_Dropdown>();
            dd.captionText.text = Loc.T(d.keys[dd.value]);
        }
        foreach (JuiceToggle j in Object.FindObjectsByType<JuiceToggle>(FindObjectsInactive.Include))
            if (j.label != null) j.label.text = Loc.T("fx.on");
        foreach (VolumeSlider v in Object.FindObjectsByType<VolumeSlider>(FindObjectsInactive.Include))
            if (v.label != null) v.label.text = Loc.T(v.channel == VolumeSlider.Channel.Music ? "sound.music" : "sound.sfx") + "   -6 dB";

        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.aspect = (float)w / h;
        for (int i = 0; i < 2; i++)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();   // бірінші сурет кейде дұрыс шықпайды - екі рет
        }

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;

        File.WriteAllBytes(Out + "/" + file + ".png", tex.EncodeToPNG());
        Object.DestroyImmediate(rt);
    }
}
