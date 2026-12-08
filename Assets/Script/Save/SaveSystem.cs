using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Сақтау жүйесі: save.json файлы (Application.persistentDataPath ішінде).
// JsonUtility арқылы жазамыз. Файл бұзылса ойын құламайды - әдепкі мәндермен басталады.
public static class SaveSystem
{
    public const int Version = 1;
    const string FileName = "save.json";
    const string TempName = "save.tmp";
    const string BrokenName = "save.broken.json";
    const int AudioSettingsVersion = 1;
    const int Campaign = 2;

    static SaveData data;
    static bool dirty;
    static float lastChange;

    // UI тыңдайды (деңгей таңдау, баптаулар)
    public static event Action Changed;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static string BrokenPath => Path.Combine(Application.persistentDataPath, BrokenName);
    public static bool IsDirty => dirty;
    public static float LastChangeTime => lastChange;

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static SettingsData Settings => Data.settings;

    // ойын басталғанда бір рет: файлды оқимыз
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        data = null;
        dirty = false;
        Load();

        GameObject hooks = new GameObject("SaveSystem");
        hooks.AddComponent<SaveHooks>();
        UnityEngine.Object.DontDestroyOnLoad(hooks);

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (!Application.isMobilePlatform && !Application.isEditor)
            Screen.fullScreen = data.settings.fullscreen;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioManager.ApplyVolumes();
    }

    // ---------- оқу / жазу ----------

    public static void Load()
    {
        data = null;
        bool broken = false;

        if (File.Exists(FilePath))
        {
            try
            {
                string json = File.ReadAllText(FilePath);
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded == null || loaded.version != Version)
                    throw new Exception("wrong save file");
                data = loaded;
            }
            catch (Exception e)
            {
                // бұзылған файлдың көшірмесін қалдырамыз
                broken = true;
                Debug.LogWarning("save.json is broken: " + e.Message);
                try { File.Copy(FilePath, BrokenPath, true); } catch { }
            }
        }

        if (data == null) data = NewSave();
        Clean(data);
        if (broken) Save();
        Changed?.Invoke();
    }

    public static bool Save()
    {
        if (data == null) return false;
        try
        {
            // алдымен уақытша файлға жазамыз, сосын ауыстырамыз
            Directory.CreateDirectory(Application.persistentDataPath);
            string tmp = Path.Combine(Application.persistentDataPath, TempName);
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
            dirty = false;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not write save.json: " + e.Message);
            return false;
        }
    }

    // слайдер сияқты жиі өзгеретін нәрселер үшін: SaveHooks сәл кейін жазады
    public static void RequestSave()
    {
        dirty = true;
        lastChange = Time.unscaledTime;
    }

    // ---------- прогресс ----------

    public static bool IsUnlocked(int level)
    {
        return Data.unlocked.Contains(level);
    }

    public static LevelRecord GetRecord(int level)
    {
        foreach (LevelRecord r in Data.records)
            if (r.level == level) return r;
        return null;
    }

    public static int BestScore(int level)
    {
        LevelRecord r = GetRecord(level);
        return r != null ? r.bestScore : 0;
    }

    public static void StartLevel(LevelData level)
    {
        if (level != null) Data.lastLevel = level.levelNumber;
    }

    // деңгей өткенде шақырылады. Жаңа рекорд болса true
    public static bool CompleteLevel(LevelData level, int score, float time)
    {
        LevelRecord r = GetRecord(level.levelNumber);
        if (r == null)
        {
            r = new LevelRecord { level = level.levelNumber };
            Data.records.Add(r);
        }

        bool newBest = score > r.bestScore;
        r.clears++;
        if (newBest) r.bestScore = score;
        if (r.bestTime <= 0f || time < r.bestTime) r.bestTime = time;

        // келесі деңгейді ашамыз
        if (level.nextLevel != null && !IsUnlocked(level.nextLevel.levelNumber))
            Data.unlocked.Add(level.nextLevel.levelNumber);

        RecountBest(Data);
        Save();
        Changed?.Invoke();
        return newBest;
    }

    public static void AddCoin() { Data.totalCoins++; }
    public static void AddDeath() { Data.deaths++; }

    // прогресті нөлдейміз, баптаулар қалады
    public static void ResetProgress()
    {
        SettingsData keep = Data.settings;
        data = NewSave();
        data.settings = keep;
        Clean(data);
        Save();
        Changed?.Invoke();
    }

    public static void SettingsChanged()
    {
        AudioManager.ApplyVolumes();
        RequestSave();
        Changed?.Invoke();
    }

    // ---------- көмекші ----------

    static SaveData NewSave()
    {
        GameConfig cfg = GameConfig.Get();
        SaveData d = new SaveData { version = Version, campaign = Campaign };
        if (cfg != null)
        {
            d.settings = cfg.defaultSettings.Copy();
            if (cfg.FirstLevel != null) d.unlocked.Add(cfg.FirstLevel.levelNumber);
        }
        return d;
    }

    // файлдағы мәндерді тексеріп, дұрыс емесін түзейміз
    static void Clean(SaveData d)
    {
        GameConfig cfg = GameConfig.Get();

        if (d.unlocked == null) d.unlocked = new List<int>();
        if (d.records == null) d.records = new List<LevelRecord>();
        if (d.settings == null) d.settings = cfg != null ? cfg.defaultSettings.Copy() : new SettingsData();

        // ескі деңгейлердің прогресі жаңа деңгейлерге жарамайды
        if (d.campaign < Campaign)
        {
            d.unlocked.Clear();
            d.records.Clear();
            d.lastLevel = 0;
            d.campaign = Campaign;
        }

        // бар деңгейлерді ғана қалдырамыз, бірінші деңгей әрқашан ашық
        List<int> unlocked = new List<int>();
        foreach (int n in d.unlocked)
            if (!unlocked.Contains(n) && (cfg == null || cfg.FindByNumber(n) != null)) unlocked.Add(n);
        if (cfg != null && cfg.FirstLevel != null && !unlocked.Contains(cfg.FirstLevel.levelNumber))
            unlocked.Add(cfg.FirstLevel.levelNumber);
        unlocked.Sort();
        d.unlocked = unlocked;

        d.records.RemoveAll(r => r == null || (cfg != null && cfg.FindByNumber(r.level) == null));
        foreach (LevelRecord r in d.records)
        {
            r.bestScore = Mathf.Max(0, r.bestScore);
            r.clears = Mathf.Max(0, r.clears);
            if (!IsNumber(r.bestTime) || r.bestTime < 0f) r.bestTime = 0f;
        }

        SettingsData s = d.settings;
        if (!IsNumber(s.musicVolume)) s.musicVolume = cfg != null ? cfg.defaultSettings.musicVolume : 0f;
        s.musicVolume = Mathf.Clamp01(s.musicVolume);

        // ескі сақтауда sfxVolume жоқ (0 болып оқылады), сондықтан әдепкі мән береміз
        if (s.audioVersion < AudioSettingsVersion || !IsNumber(s.sfxVolume))
        {
            s.sfxVolume = cfg != null && cfg.defaultSettings.sfxVolume > 0f ? cfg.defaultSettings.sfxVolume : 0.8f;
            s.audioVersion = AudioSettingsVersion;
        }
        s.sfxVolume = Mathf.Clamp01(s.sfxVolume);
        if (s.playerName == null) s.playerName = "";
        if (s.language == null) s.language = "";
        s.playerColor = Mathf.Max(0, s.playerColor);

        d.totalCoins = Mathf.Max(0, d.totalCoins);
        d.deaths = Mathf.Max(0, d.deaths);
        RecountBest(d);
    }

    static bool IsNumber(float f)
    {
        return !float.IsNaN(f) && !float.IsInfinity(f);
    }

    // жалпы рекорд = әр деңгейдің рекордтарының қосындысы
    static void RecountBest(SaveData d)
    {
        int sum = 0;
        foreach (LevelRecord r in d.records) sum += r.bestScore;
        d.bestScore = sum;
    }
}
