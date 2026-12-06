using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Ойын эффектілері (Juice): бөлшектер, экран дірілі, қысқа тоқтау (hit stop).
// Кез келген скрипт бір жолмен шақырады:  Juice.Play(FxEvent.EnemyHit, position);
// Сандар Resources/JuiceConfig.asset ішінде. J батырмасы эффектілерді қосып/өшіреді.
public static class Juice
{
    public static bool Enabled { get; private set; } = true;
    public static event System.Action Changed;

    static JuiceRunner runner;

    public static Vector3 ShakeOffset => runner != null ? runner.shakeOffset : Vector3.zero;
    public static float ShakeRoll => runner != null ? runner.shakeRoll : 0f;

    // редакторда Play қайта басылғанда тазалау
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Enabled = true;
        Changed = null;
        runner = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateRunner()
    {
        if (runner != null) return;
        GameObject go = new GameObject("[Juice]");
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<JuiceRunner>();
    }

    public static void Play(FxEvent e, Vector3 position)
    {
        Play(e, position, Quaternion.identity);
    }

    public static void Play(FxEvent e, Vector3 position, Quaternion rotation)
    {
        if (Enabled && runner != null) runner.Play(e, position, rotation);
    }

    public static void Shake(float trauma)
    {
        if (Enabled && runner != null) runner.AddTrauma(trauma);
    }

    public static void HitStop(float seconds)
    {
        if (Enabled && runner != null) runner.HitStop(seconds);
    }

    public static void Toggle()
    {
        SetEnabled(!Enabled);
    }

    public static void SetEnabled(bool on)
    {
        Enabled = on;
        if (runner != null) runner.OnToggled();
        Changed?.Invoke();
    }
}

public class JuiceRunner : MonoBehaviour
{
    [System.NonSerialized] public Vector3 shakeOffset;
    [System.NonSerialized] public float shakeRoll;

    JuiceConfig cfg;

    // әр эффекттің бірнеше дайын көшірмесі (Instantiate жасамау үшін)
    readonly Dictionary<FxEvent, ParticleSystem[]> pools = new Dictionary<FxEvent, ParticleSystem[]>();
    readonly Dictionary<FxEvent, int> next = new Dictionary<FxEvent, int>();

    float trauma;
    float stopStart, stopUntil;

    TextMeshProUGUI fpsText;
    int frames;
    float fpsTimer;
    int lastFps;

    void Awake()
    {
        cfg = JuiceConfig.Get();
        if (cfg == null)
        {
            Debug.LogWarning("Resources/JuiceConfig.asset not found");
            return;
        }

        Application.targetFrameRate = cfg.targetFps;
        MakePools();
        if (cfg.showFps) MakeFpsCounter();
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVolumes();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EndHitStop();
    }

    void OnDisable()
    {
        EndHitStop();
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        ApplyVolumes();
        trauma = 0f;
    }

    // ---------- бөлшектер ----------

    void MakePools()
    {
        foreach (FxEntry f in cfg.events)
        {
            if (f == null || f.prefab == null || pools.ContainsKey(f.evt)) continue;

            int n = Mathf.Max(1, f.pool);
            ParticleSystem[] arr = new ParticleSystem[n];
            for (int i = 0; i < n; i++)
            {
                arr[i] = Instantiate(f.prefab, transform);
                arr[i].name = f.prefab.name + " " + i;
            }
            pools[f.evt] = arr;
            next[f.evt] = 0;
        }
    }

    public void Play(FxEvent e, Vector3 pos, Quaternion rot)
    {
        if (cfg == null) return;
        FxEntry f = cfg.Find(e);
        if (f == null) return;

        if (pools.TryGetValue(e, out ParticleSystem[] arr))
        {
            int i = next[e];
            next[e] = (i + 1) % arr.Length;

            ParticleSystem ps = arr[i];
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.SetPositionAndRotation(pos, rot);
            ps.Play(true);
        }

        if (f.shake > 0f) AddTrauma(f.shake);
        if (f.hitStop > 0f) HitStop(f.hitStop);
    }

    // ---------- экран дірілі ----------

    public void AddTrauma(float t)
    {
        trauma = Mathf.Clamp01(trauma + t);
    }

    // ---------- hit stop: соққы кезінде уақыт бір сәтке баяулайды ----------

    public void HitStop(float seconds)
    {
        if (cfg == null || seconds <= 0f) return;

        bool alreadyStopped = stopUntil > 0f && Mathf.Approximately(Time.timeScale, cfg.hitStopScale);
        // пауза (timeScale = 0) кезінде уақытқа тиіспейміз
        if (!alreadyStopped && !Mathf.Approximately(Time.timeScale, 1f)) return;

        float now = Time.unscaledTime;
        if (!alreadyStopped) stopStart = now;
        stopUntil = Mathf.Min(Mathf.Max(stopUntil, now + seconds), stopStart + cfg.hitStopMax);
        Time.timeScale = cfg.hitStopScale;
    }

    void EndHitStop()
    {
        if (stopUntil <= 0f) return;
        stopUntil = 0f;
        if (cfg != null && Mathf.Approximately(Time.timeScale, cfg.hitStopScale)) Time.timeScale = 1f;
    }

    void Update()
    {
        if (cfg == null) return;
        float dt = Time.unscaledDeltaTime;

        if (stopUntil > 0f && Time.unscaledTime >= stopUntil) EndHitStop();

        // діріл уақыт өте азаяды, күші = trauma^2
        trauma = Mathf.Max(0f, trauma - cfg.shakeDecay * dt);
        float s = trauma * trauma;
        float t = Time.unscaledTime * cfg.shakeFrequency;
        shakeOffset = new Vector3(Noise(t, 1.3f), Noise(t, 7.7f), 0f) * (cfg.shakeMaxOffset * s);
        shakeRoll = Noise(t, 13.1f) * cfg.shakeMaxRoll * s;

        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) Juice.Toggle();

        UpdateFps(dt);
    }

    static float Noise(float t, float seed)
    {
        return Mathf.PerlinNoise(seed, t) * 2f - 1f;
    }

    // ---------- эффектілерді қосу / өшіру ----------

    public void OnToggled()
    {
        if (!Juice.Enabled)
        {
            trauma = 0f;
            shakeOffset = Vector3.zero;
            shakeRoll = 0f;
            EndHitStop();
            foreach (ParticleSystem[] arr in pools.Values)
                foreach (ParticleSystem ps in arr)
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        ApplyVolumes();
        UpdateFpsText();
    }

    // post-processing көлемін қосамыз/өшіреміз
    static void ApplyVolumes()
    {
        foreach (Volume v in FindObjectsByType<Volume>(FindObjectsInactive.Include))
            v.weight = Juice.Enabled ? 1f : 0f;
    }

    // ---------- FPS санауышы (экранның төменгі ортасында) ----------

    void MakeFpsCounter()
    {
        GameObject c = new GameObject("FPS Canvas", typeof(Canvas), typeof(CanvasScaler));
        c.transform.SetParent(transform, false);

        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject t = new GameObject("FPS", typeof(RectTransform));
        t.transform.SetParent(c.transform, false);
        RectTransform r = (RectTransform)t.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, 14f);
        r.sizeDelta = new Vector2(420f, 44f);

        fpsText = t.AddComponent<TextMeshProUGUI>();
        fpsText.fontSize = 30;
        fpsText.alignment = TextAlignmentOptions.Bottom;
        fpsText.raycastTarget = false;
        fpsText.outlineWidth = 0.2f;
        fpsText.outlineColor = Color.black;
        fpsText.text = "";
    }

    void UpdateFps(float dt)
    {
        if (fpsText == null) return;

        frames++;
        fpsTimer += dt;
        if (fpsTimer < 0.5f) return;

        lastFps = Mathf.RoundToInt(frames / fpsTimer);
        frames = 0;
        fpsTimer = 0f;
        UpdateFpsText();
    }

    void UpdateFpsText()
    {
        if (fpsText == null) return;
        fpsText.color = lastFps >= 30 ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.4f, 0.35f);
        fpsText.text = lastFps + " FPS" + (Juice.Enabled ? "" : "   <color=#FFB347>FX OFF</color>");
    }
}
