using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Әр деңгей сахнасында тұрады. LevelData ассетін оқып:
// монстрларды шығарады, ұпайды санайды, деңгей біткенде сақтап келесісін ашады.
[DefaultExecutionOrder(-100)]
public class LevelRunner : MonoBehaviour
{
    [SerializeField] LevelData level;

    static LevelData requested;

    public static LevelRunner Current { get; private set; }
    public static LevelData CurrentLevel => Current != null ? Current.level : null;

    // монстрлар саны өзгергенде (HUD мен есік тыңдайды)
    public static event Action MonstersChanged;

    public LevelData Level => level;
    public int Score { get; private set; }
    public int MonstersLeft { get; private set; }

    // барлық монстр өлгенде шығу ашылады
    public bool ExitOpen
    {
        get
        {
            if (level == null || level.goal != LevelGoal.KillAllMonsters) return true;
            return spawned && MonstersLeft <= 0;
        }
    }

    Movement player;
    HUD hud;
    bool spawned;
    bool finished;

    // мәзірден немесе алдыңғы деңгейден деңгей ашу
    public static void Load(LevelData lvl)
    {
        requested = lvl;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(lvl.sceneName);
    }

    void Awake()
    {
        Current = this;
        string scene = SceneManager.GetActiveScene().name;

        if (requested != null && requested.sceneName == scene) level = requested;
        if (level == null && GameConfig.Get() != null) level = GameConfig.Get().FindByScene(scene);
        if (level == null) Debug.LogError("No LevelData for scene " + scene);

        SaveSystem.StartLevel(level);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // редакторда Play қайта басылғанда ескі тыңдаушыларды тазалау
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        MonstersChanged = null;
    }

    IEnumerator Start()
    {
        player = FindAnyObjectByType<Movement>();
        hud = FindAnyObjectByType<HUD>();
        if (level == null) yield break;

        SpawnEnemies();

        yield return null;
        if (hud != null && !finished)
            hud.ShowMessage(level.levelNumber + ". " + LevelName(level) + "   " + GoalText());
    }

    void SpawnEnemies()
    {
        foreach (EnemySpawn s in level.enemies)
        {
            if (s == null || s.type == null || s.type.prefab == null) continue;

            GameObject go = Instantiate(s.type.prefab, s.position, Quaternion.Euler(0f, s.yaw, 0f));
            go.name = s.type.displayName;

            EnemyBase enemy = go.GetComponent<EnemyBase>();
            if (enemy != null) enemy.Init(s.type, s.route);
            if (go.GetComponent<EnemyHealth>() != null) MonstersLeft++;
        }
        spawned = true;
        MonstersChanged?.Invoke();
    }

    // EnemyHealth монстр өлгенде шақырады
    public void MonsterKilled()
    {
        if (MonstersLeft <= 0) return;

        MonstersLeft--;
        MonstersChanged?.Invoke();

        if (MonstersLeft == 0 && level != null && level.goal == LevelGoal.KillAllMonsters && !finished && hud != null)
            hud.ShowMessage(Loc.T("msg.all_down"));
    }

    string GoalText()
    {
        if (level.goal == LevelGoal.DefeatBoss) return Loc.T("msg.goal_boss");
        if (level.goal == LevelGoal.KillAllMonsters) return Loc.T("msg.goal_kill");
        return Loc.T("msg.goal_coins");
    }

    // деңгей аты таңдалған тілде (кесте: level.1, level.2 ...)
    public static string LevelName(LevelData lvl)
    {
        string key = "level." + lvl.levelNumber;
        return Loc.Has(key) ? Loc.T(key) : lvl.displayName;
    }

    public void AddScore(int points)
    {
        if (!finished) Score += points;
    }

    // шығу есігі немесе босс өлгенде шақырылады
    public void Complete()
    {
        if (finished || level == null) return;
        finished = true;

        float timeLeft = player != null ? player.TimeLeft : 0f;
        Score += level.clearBonus + Mathf.CeilToInt(timeLeft) * level.timeBonusPerSecond;

        bool newBest = SaveSystem.CompleteLevel(level, Score, level.timeLimit - timeLeft);
        AudioManager.Play(Sfx.Win);

        if (player != null)
        {
            Juice.Play(FxEvent.Win, player.transform.position + Vector3.up * 1.5f);

            string text = Loc.F("msg.level_clear", Score);
            if (newBest) text += "   " + Loc.T("msg.new_best");
            else text += "   " + Loc.F("msg.best", SaveSystem.BestScore(level.levelNumber));
            player.Finish(text);
        }

        StartCoroutine(LoadNext());
    }

    IEnumerator LoadNext()
    {
        yield return new WaitForSecondsRealtime(GameConfig.Get().levelEndDelay);

        // деңгейлер арасында Interstitial (3 минутта бір реттен жиі емес), сосын келесі деңгей
        if (level.nextLevel != null)
        {
            LevelData next = level.nextLevel;
            AdsManager.ShowInterstitial(() => Load(next));
        }
        else SceneManager.LoadScene(GameConfig.Get().winScene);
    }

    // Scene терезесінде монстрлар қай жерде шығатынын көрсетеді
    void OnDrawGizmos()
    {
        if (level == null) return;

        foreach (EnemySpawn s in level.enemies)
        {
            if (s == null) continue;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(s.position, 0.6f);
            Gizmos.DrawRay(s.position, Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward * 1.2f);

            Gizmos.color = Color.white;
            for (int k = 0; k < s.route.Count; k++)
                Gizmos.DrawLine(s.route[k], s.route[(k + 1) % s.route.Count]);
        }
    }
}
