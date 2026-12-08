using System;
using System.Collections.Generic;
using UnityEngine;

// Тілдер: қазақша, орысша, ағылшынша.
// Барлық мәтін Resources/Localization/strings.txt кестесінде (табпен бөлінген): кілт, kk, ru, en.
// Код мәтінді кілт арқылы алады:  Loc.T("menu.play")  немесе  Loc.F("hud.time", 60)
public static class Loc
{
    public enum Lang { kk, ru, en }

    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>();
    static bool loaded;

    public static Lang Current { get; private set; } = Lang.kk;

    // тіл ауысқанда барлық LocalizedText жаңарады
    public static event Action Changed;

    // редакторда Play қайта басылғанда тазалау
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Changed = null;
        loaded = false;
        table.Clear();
    }

    // сақталған тілді аламыз (бірінші рет болса - телефонның тілі)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        string saved = SaveSystem.Settings.language;
        if (!Enum.TryParse(saved, out Lang lang)) lang = FromSystem();
        Current = lang;
    }

    static Lang FromSystem()
    {
        if (Application.systemLanguage == SystemLanguage.Russian) return Lang.ru;
        if (Application.systemLanguage == SystemLanguage.English) return Lang.en;
        return Lang.kk;
    }

    public static void Set(Lang lang)
    {
        Current = lang;
        SaveSystem.Settings.language = lang.ToString();
        SaveSystem.SettingsChanged();
        Changed?.Invoke();
    }

    // кілт бойынша мәтін. Аударма жоқ болса - ағылшыншасы, ол да жоқ болса - кілттің өзі
    public static string T(string key)
    {
        Load();
        if (string.IsNullOrEmpty(key)) return "";
        if (!table.TryGetValue(key, out string[] row)) return key;

        string s = row[(int)Current];
        if (string.IsNullOrEmpty(s)) s = row[(int)Lang.en];
        return s;
    }

    // {0}, {1} орнына сандарды қояды
    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    public static bool Has(string key)
    {
        Load();
        return key != null && table.ContainsKey(key);
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;

        TextAsset file = Resources.Load<TextAsset>("Localization/strings");
        if (file == null)
        {
            Debug.LogError("Resources/Localization/strings.txt is missing");
            return;
        }

        // әр жол: key <TAB> kk <TAB> ru <TAB> en.  # басталса - түсініктеме
        foreach (string raw in file.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;

            string[] cols = line.Split('\t');
            if (cols.Length < 4) continue;

            string[] row = new string[3];
            for (int i = 0; i < 3; i++) row[i] = cols[i + 1].Replace("\\n", "\n");
            table[cols[0].Trim()] = row;
        }
    }
}
