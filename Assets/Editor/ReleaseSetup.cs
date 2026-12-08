using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

// Мәзір: Release > Setup scenes (kz/ru/en, ads UI)
// Бір рет іске қосылады (қайта қосса да зиян жоқ):
//   1) Noto Sans шрифтінен TMP шрифт жасайды (ә ғ қ ң ө ұ ү һ і бар) және барлық мәтінге қояды
//   2) мәзір мен деңгейдегі мәтіндерге LocalizedText қосады
//   3) баптауларға тіл батырмалары мен "Құпиялылық саясаты" батырмасын қосады
//   4) әр деңгейге өлу панелін (Rewarded жарнама көріп тірілу) қосады
//   5) AdMob тест App ID-ін қояды
public static class ReleaseSetup
{
    const string FontTtf = "Assets/Fonts/NotoSans-Regular.ttf";
    const string FontAssetPath = "Assets/Fonts/NotoSans SDF.asset";
    const string OutlineMatPath = "Assets/Fonts/NotoSans SDF - Outline.mat";
    const string OldOutlineMat = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat";
    const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";

    static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Win.unity",
        "Assets/Scenes/Stages/Stage1.unity", "Assets/Scenes/Stages/Stage2.unity",
        "Assets/Scenes/Stages/Stage3.unity", "Assets/Scenes/Stages/Stage4.unity",
        "Assets/Scenes/Stages/Stage5.unity",
    };

    // қазіргі мәтін -> аударма кілті
    static readonly Dictionary<string, string> Keys = new Dictionary<string, string>
    {
        { "PLAY", "menu.play" }, { "Settings", "menu.settings" }, { "How to play", "menu.howto" },
        { "Quit", "menu.quit" }, { "Back", "menu.back" }, { "Menu", "menu.menu" },
        { "Reset progress", "menu.reset" }, { "Yes, reset", "menu.yes_reset" }, { "No", "menu.no" },
        { "SELECT LEVEL", "menu.select_level" }, { "Full", "menu.fullscreen" }, { "Music", "menu.music_on" },
        { "FIRE", "hud.fire" }, { "JUMP", "hud.jump" }, { "BOSS", "hud.boss" }, { "PAUSED", "hud.paused" },
        { "Resume", "hud.resume" }, { "Restart", "hud.restart" }, { "VICTORY!", "win.victory" },
    };

    [MenuItem("Release/Setup scenes (kz-ru-en, ads UI)")]
    public static void Run()
    {
        TMP_FontAsset font = MakeFontAsset();
        Material outline = MakeOutlineMaterial(font);
        Font legacyFont = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
        SetAdMobAppId();

        // TMP-тің әдепкі шрифті де Noto болсын (жаңа мәтіндер үшін)
        TMP_Settings settings = Resources.Load<TMP_Settings>("TMP Settings");
        if (settings != null)
        {
            SerializedObject so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Fonts(font, outline, legacyFont);
            Localize();
            if (Object.FindAnyObjectByType<MenuButtons>(FindObjectsInactive.Include) != null) AddSettingsButtons();
            if (Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include) != null) AddDeathPanel();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Release] " + path + " done");
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Release] Setup finished");
    }

    // ---------- 1) шрифт ----------

    static TMP_FontAsset MakeFontAsset()
    {
        TMP_FontAsset fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fa != null)
        {
            AddGlyphs(fa);
            return fa;
        }

        Font ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
        fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
                                           AtlasPopulationMode.Dynamic, true);
        fa.name = "NotoSans SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);

        AddGlyphs(fa);

        fa.atlasTextures[0].name = "NotoSans SDF Atlas";
        fa.material.name = "NotoSans SDF Material";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // кестедегі барлық әріпті алдын ала атласқа саламыз
    static void AddGlyphs(TMP_FontAsset fa)
    {
        string chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~…—«»№";
        TextAsset tsv = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Localization/strings.txt");
        if (tsv != null) chars += tsv.text;
        fa.TryAddCharacters(chars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log("[Release] glyphs not in font: " + missing.Trim());
        Debug.Log("[Release] font glyphs: " + fa.characterTable.Count);
        EditorUtility.SetDirty(fa);
    }

    static Material MakeOutlineMaterial(TMP_FontAsset font)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(OutlineMatPath);
        if (m != null) return m;

        Material old = AssetDatabase.LoadAssetAtPath<Material>(OldOutlineMat);
        m = old != null ? new Material(old) : new Material(font.material);
        m.name = "NotoSans SDF - Outline";
        m.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
        m.SetFloat(ShaderUtilities.ID_TextureWidth, font.atlasWidth);
        m.SetFloat(ShaderUtilities.ID_TextureHeight, font.atlasHeight);
        m.SetFloat(ShaderUtilities.ID_GradientScale, font.atlasPadding + 1);
        AssetDatabase.CreateAsset(m, OutlineMatPath);
        return m;
    }

    static void Fonts(TMP_FontAsset font, Material outline, Font legacy)
    {
        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            bool hadOutline = t.fontSharedMaterial != null && t.fontSharedMaterial.name.Contains("Outline");
            t.font = font;
            t.fontSharedMaterial = hadOutline ? outline : font.material;
            EditorUtility.SetDirty(t);
        }
        foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
        {
            t.font = legacy;
            EditorUtility.SetDirty(t);
        }
    }

    // ---------- 2) аударма ----------

    static void Localize()
    {
        // скрипт өзі жазатын мәтіндерге тимейміз
        HashSet<Object> driven = new HashSet<Object>();
        foreach (VolumeSlider v in Object.FindObjectsByType<VolumeSlider>(FindObjectsInactive.Include)) driven.Add(v.label);
        foreach (TMP_InputField f in Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include)) driven.Add(f.textComponent);
        foreach (TMP_Dropdown d in Object.FindObjectsByType<TMP_Dropdown>(FindObjectsInactive.Include))
        {
            driven.Add(d.captionText);
            driven.Add(d.itemText);
        }

        foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            if (!driven.Contains(t)) Attach(t.gameObject, t.text, t);

        foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
            if (!driven.Contains(t)) Attach(t.gameObject, t.text, null);

        // деңгей батырмасындағы ұзын атаулар сыйсын
        foreach (LevelSelect ls in Object.FindObjectsByType<LevelSelect>(FindObjectsInactive.Include))
        {
            Button template = new SerializedObject(ls).FindProperty("template").objectReferenceValue as Button;
            TMP_Text label = template != null ? template.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null && !label.enableAutoSizing)
            {
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = label.fontSize * 0.4f;
                label.enableAutoSizing = true;
                label.textWrappingMode = TextWrappingModes.Normal;
                EditorUtility.SetDirty(label);
            }
        }

        // түс тізімі
        foreach (TMP_Dropdown d in Object.FindObjectsByType<TMP_Dropdown>(FindObjectsInactive.Include))
        {
            if (d.options.Count != 3 || d.options[0].text != "Red") continue;
            LocalizedDropdown ld = d.GetComponent<LocalizedDropdown>();
            if (ld == null) ld = d.gameObject.AddComponent<LocalizedDropdown>();
            ld.keys = new List<string> { "color.red", "color.blue", "color.green" };
            EditorUtility.SetDirty(ld);
        }
    }

    static void Attach(GameObject go, string text, TMP_Text tmp)
    {
        Text oldLegacy = go.GetComponent<Text>();
        if (oldLegacy != null && go.GetComponent<LocalizedText>() != null) oldLegacy.color = Color.white;
        if (go.GetComponent<LocalizedText>() != null) return;

        string key = null;
        string trimmed = text.Trim();
        if (Keys.TryGetValue(trimmed, out string k)) key = k;
        else if (trimmed.StartsWith("RESET ALL PROGRESS")) key = "menu.reset_confirm";
        else if (trimmed.StartsWith("<b><color=#FF8C1A>GOAL")) key = "menu.help";
        else if (trimmed.StartsWith("Your name")) key = "menu.name";
        if (key == null) return;

        LocalizedText lt = go.AddComponent<LocalizedText>();
        lt.key = key;
        EditorUtility.SetDirty(lt);

        // орысша/қазақша сөздер ұзынырақ: мәтін сыймаса өзі кішірейеді
        if (tmp != null && !tmp.enableAutoSizing)
        {
            tmp.fontSizeMax = tmp.fontSize;
            tmp.fontSizeMin = Mathf.Max(10f, tmp.fontSize * 0.5f);
            tmp.enableAutoSizing = true;
            EditorUtility.SetDirty(tmp);
        }
        Text legacy = go.GetComponent<Text>();
        if (legacy != null)
        {
            legacy.resizeTextForBestFit = true;
            legacy.resizeTextMaxSize = legacy.fontSize;
            legacy.resizeTextMinSize = Mathf.Max(6, legacy.fontSize / 2);
            legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
            legacy.color = Color.white;   // қараңғы фонда көрінуі үшін
            EditorUtility.SetDirty(legacy);
        }
    }

    // ---------- 3) тіл батырмалары + құпиялылық саясаты ----------

    static void AddSettingsButtons()
    {
        MenuButtons menu = Object.FindAnyObjectByType<MenuButtons>(FindObjectsInactive.Include);
        if (menu.settingsPanel == null) return;
        Transform panel = menu.settingsPanel.transform;
        if (panel.Find("LanguageRow") != null) return;

        Transform back = panel.Find("Btn_Back");
        if (back == null) return;
        RectTransform backRt = (RectTransform)back;

        // Back батырмасын сәл төмен, жанына Privacy батырмасы
        backRt.anchoredPosition = new Vector2(-215f, -330f);
        backRt.sizeDelta = new Vector2(400f, 110f);

        Button privacy = Copy(back, panel, "Btn_Privacy", new Vector2(215f, -330f), new Vector2(400f, 110f), "menu.privacy");
        PrivacyLink link = menu.gameObject.GetComponent<PrivacyLink>();
        if (link == null) link = menu.gameObject.AddComponent<PrivacyLink>();
        UnityEventTools.AddPersistentListener(privacy.onClick, link.Open);

        // тіл қатары
        GameObject row = new GameObject("LanguageRow", typeof(RectTransform));
        row.transform.SetParent(panel, false);
        RectTransform rowRt = (RectTransform)row.transform;
        rowRt.anchoredPosition = new Vector2(0f, -215f);
        rowRt.sizeDelta = new Vector2(660f, 80f);
        LanguageButtons lb = row.AddComponent<LanguageButtons>();

        lb.kazakh = Copy(back, row.transform, "Btn_KZ", new Vector2(-220f, 0f), new Vector2(200f, 80f), null, "Қазақша");
        lb.russian = Copy(back, row.transform, "Btn_RU", new Vector2(0f, 0f), new Vector2(200f, 80f), null, "Русский");
        lb.english = Copy(back, row.transform, "Btn_EN", new Vector2(220f, 0f), new Vector2(200f, 80f), null, "English");
        UnityEventTools.AddPersistentListener(lb.kazakh.onClick, lb.SetKazakh);
        UnityEventTools.AddPersistentListener(lb.russian.onClick, lb.SetRussian);
        UnityEventTools.AddPersistentListener(lb.english.onClick, lb.SetEnglish);
        Image img = back.GetComponent<Image>();
        if (img != null) lb.normal = img.color;
        EditorUtility.SetDirty(lb);
    }

    // батырманың көшірмесі: ескі onClick тазаланады, мәтіні жаңа кілт немесе тұрақты мәтін
    static Button Copy(Transform source, Transform parent, string name, Vector2 pos, Vector2 size, string key, string fixedText = null)
    {
        GameObject go = Object.Instantiate(source.gameObject, parent);
        go.name = name;
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Button b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();

        TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
        LocalizedText lt = label != null ? label.GetComponent<LocalizedText>() : null;
        if (key != null)
        {
            if (lt == null && label != null) lt = label.gameObject.AddComponent<LocalizedText>();
            if (lt != null) lt.key = key;
        }
        else
        {
            if (lt != null) Object.DestroyImmediate(lt);
            if (label != null) label.text = fixedText;   // тіл аты әр тілде өз атымен жазылады
        }
        return b;
    }

    // ---------- 4) өлу панелі ----------

    static void AddDeathPanel()
    {
        PauseMenu pause = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (pause.pausePanel == null) return;
        if (pause.GetComponent<DeathScreen>() != null) return;

        GameObject panel = Object.Instantiate(pause.pausePanel, pause.pausePanel.transform.parent);
        panel.name = "DeathPanel";
        panel.SetActive(false);

        DeathScreen ds = pause.gameObject.AddComponent<DeathScreen>();
        ds.panel = panel;

        foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Title")
            {
                LocalizedText lt = t.GetComponent<LocalizedText>();
                if (lt != null) lt.key = "death.title";
                TMP_Text tt = t.GetComponent<TMP_Text>();
                if (tt != null) tt.color = new Color(1f, 0.35f, 0.3f);
            }
        }

        foreach (Button b in panel.GetComponentsInChildren<Button>(true))
        {
            b.onClick = new Button.ButtonClickedEvent();
            switch (b.name)
            {
                case "Btn_Resume":
                    b.name = "Btn_Revive";
                    ds.reviveButton = b;
                    ds.reviveLabel = b.GetComponentInChildren<TMP_Text>(true);
                    LocalizedText lt = ds.reviveLabel.GetComponent<LocalizedText>();
                    if (lt != null) Object.DestroyImmediate(lt);   // мәтінін DeathScreen өзі жазады
                    ds.reviveLabel.text = "Watch ad: revive";
                    Image bg = b.GetComponent<Image>();
                    if (bg != null) bg.color = new Color(1f, 0.75f, 0.2f);
                    UnityEventTools.AddPersistentListener(b.onClick, ds.WatchAdToRevive);
                    break;
                case "Btn_Restart":
                    UnityEventTools.AddPersistentListener(b.onClick, ds.Restart);
                    break;
                case "Btn_Menu":
                    UnityEventTools.AddPersistentListener(b.onClick, ds.GoToMenu);
                    break;
                default:
                    Object.DestroyImmediate(b.gameObject);   // Effects батырмасы керек емес
                    break;
            }
        }
        EditorUtility.SetDirty(ds);
    }

    // ---------- 5) AdMob тест App ID ----------

    static void SetAdMobAppId()
    {
        const string path = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        ScriptableObject s = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
        if (s == null)
        {
            Directory.CreateDirectory("Assets/GoogleMobileAds/Resources");
            s = ScriptableObject.CreateInstance("GoogleMobileAdsSettings");
            AssetDatabase.CreateAsset(s, path);
        }
        SerializedObject so = new SerializedObject(s);
        so.FindProperty("adMobAndroidAppId").stringValue = TestAndroidAppId;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(s);
    }
}
