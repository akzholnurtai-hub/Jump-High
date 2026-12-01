using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;

// Week 13 - Juice Pass. One call per game moment:  Juice.Play(FxEvent.EnemyHit, position);
// It plays that moment's particle burst, adds screen shake and a short hit stop,
// all three read from Assets/Resources/JuiceConfig.asset.
// Effects ON/OFF (J key or the pause menu button) is for the before/after video:
// OFF = no particles, flash, shake, hit stop and no post-processing (Volume weight 0).
public static class Juice
{
    public static bool Enabled { get; private set; } = true;
    public static event System.Action Changed;           // JuiceToggle (pause button label) listens

    static JuiceRunner runner;

    public static Vector3 ShakeOffset => runner != null ? runner.shakeOffset : Vector3.zero;   // camera space, m
    public static float ShakeRoll => runner != null ? runner.shakeRoll : 0f;                   // degrees

    // "Enter Play Mode Options" keeps statics between Play sessions: start clean every time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Enabled = true; Changed = null; runner = null; }

    // One runner for the whole game (pools, shake, hit stop, FPS counter), made before the first scene starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateRunner()
    {
        if (runner != null) return;
        GameObject go = new GameObject("[Juice]");
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<JuiceRunner>();
    }

    public static void Play(FxEvent e, Vector3 position) { Play(e, position, Quaternion.identity); }

    public static void Play(FxEvent e, Vector3 position, Quaternion rotation)
    {
        if (!Enabled || runner == null) return;
        runner.Play(e, position, rotation);
    }

    public static void Shake(float trauma) { if (Enabled && runner != null) runner.AddTrauma(trauma); }
    public static void HitStop(float seconds) { if (Enabled && runner != null) runner.HitStop(seconds); }

    public static void Toggle() { SetEnabled(!Enabled); }

    // Not saved on purpose: the game always starts with effects ON (the teacher plays the APK).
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
    readonly Dictionary<FxEvent, ParticleSystem[]> pools = new Dictionary<FxEvent, ParticleSystem[]>();
    readonly Dictionary<FxEvent, int> next = new Dictionary<FxEvent, int>();
    float trauma;
    float stopStart, stopUntil;          // unscaled time; stopUntil 0 = no hit stop running

    TextMeshProUGUI fpsText;
    int frames;
    float fpsTimer;

    void Awake()
    {
        cfg = JuiceConfig.Get();
        if (cfg == null) { Debug.LogWarning("Assets/Resources/JuiceConfig.asset is missing: run Week13 > 1. Setup Juice Pass."); return; }

        Application.targetFrameRate = cfg.targetFps;
        MakePools();
        if (cfg.showFps) MakeFpsCounter();
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVolumes();                  // first scene: sceneLoaded already happened
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EndHitStop();
    }

    void OnDisable() { EndHitStop(); }   // never leave the game slowed down

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        ApplyVolumes();
        trauma = 0f;
    }

    // ---------- particles (pooled: made once, reused, no Instantiate while playing) ----------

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
            next[e] = (i + 1) % arr.Length;              // the oldest copy is reused
            ParticleSystem ps = arr[i];
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.SetPositionAndRotation(pos, rot);
            ps.Play(true);
        }
        if (f.shake > 0f) AddTrauma(f.shake);
        if (f.hitStop > 0f) HitStop(f.hitStop);
    }

    // ---------- screen shake (trauma: hits add, time removes; shake = trauma^2 so small hits stay small) ----------

    public void AddTrauma(float t) { trauma = Mathf.Clamp01(trauma + t); }

    // ---------- hit stop ----------

    public void HitStop(float seconds)
    {
        if (cfg == null || seconds <= 0f) return;
        float ts = Time.timeScale;
        bool stopped = stopUntil > 0f && Mathf.Approximately(ts, cfg.hitStopScale);
        if (!stopped && !Mathf.Approximately(ts, 1f)) return;   // paused (0) or slowed by someone else: leave time alone

        float now = Time.unscaledTime;
        if (!stopped) stopStart = now;
        stopUntil = Mathf.Min(Mathf.Max(stopUntil, now + seconds), stopStart + cfg.hitStopMax);   // stacked hits: capped
        Time.timeScale = cfg.hitStopScale;
    }

    void EndHitStop()
    {
        if (stopUntil <= 0f) return;
        stopUntil = 0f;
        // only give time back if it is still OUR freeze: the pause menu may have set 0 meanwhile
        if (cfg != null && Mathf.Approximately(Time.timeScale, cfg.hitStopScale)) Time.timeScale = 1f;
    }

    void Update()
    {
        if (cfg == null) return;
        float dt = Time.unscaledDeltaTime;     // real time: shake and the hit stop timer run during the freeze

        if (stopUntil > 0f && Time.unscaledTime >= stopUntil) EndHitStop();

        trauma = Mathf.Max(0f, trauma - cfg.shakeDecay * dt);
        float s = trauma * trauma;
        float t = Time.unscaledTime * cfg.shakeFrequency;
        shakeOffset = new Vector3(Noise(t, 1.3f), Noise(t, 7.7f), 0f) * (cfg.shakeMaxOffset * s);
        shakeRoll = Noise(t, 13.1f) * cfg.shakeMaxRoll * s;

        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) Juice.Toggle();

        UpdateFps(dt);
    }

    static float Noise(float t, float seed) { return Mathf.PerlinNoise(seed, t) * 2f - 1f; }

    // ---------- effects ON/OFF ----------

    public void OnToggled()
    {
        if (!Juice.Enabled)
        {
            trauma = 0f;
            shakeOffset = Vector3.zero;
            shakeRoll = 0f;
            EndHitStop();
            foreach (ParticleSystem[] arr in pools.Values)
                foreach (ParticleSystem ps in arr) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        ApplyVolumes();
        UpdateFpsText();
    }

    static void ApplyVolumes()
    {
        foreach (Volume v in FindObjectsByType<Volume>(FindObjectsInactive.Include))
            v.weight = Juice.Enabled ? 1f : 0f;
    }

    // ---------- FPS counter (for the phone screenshot) ----------

    void MakeFpsCounter()
    {
        GameObject c = new GameObject("FPS Canvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        c.transform.SetParent(transform, false);
        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;                                // above the HUD, but tiny and no raycasts
        var scaler = c.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        GameObject t = new GameObject("FPS", typeof(RectTransform));
        t.transform.SetParent(c.transform, false);
        RectTransform r = (RectTransform)t.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);  // bottom middle: between joystick and buttons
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

    int lastFps;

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
