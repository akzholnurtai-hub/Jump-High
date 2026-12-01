using System.Collections.Generic;
using UnityEngine;

// Every game moment that gets "juice". Code only says WHICH moment happened (Juice.Play),
// the look and the strength of it are in JuiceConfig.
public enum FxEvent { EnemyHit, EnemyDeath, PlayerHurt, Pickup, Heal, Jump, Land, Win, Muzzle }

[System.Serializable]
public class FxEntry
{
    public FxEvent evt;
    public ParticleSystem prefab;                        // short burst, Play On Awake off
    [Range(0f, 1f)] public float shake;                  // trauma added, 0 = no shake
    [Tooltip("s, real time. 0 = no hit stop")] public float hitStop;
    [Tooltip("copies made once and reused (no Instantiate during play)")] public int pool = 4;
}

// All Juice Pass numbers. Lives in Assets/Resources so Juice can load it.
[CreateAssetMenu(fileName = "JuiceConfig", menuName = "Jump High/Juice Config")]
public class JuiceConfig : ScriptableObject
{
    public List<FxEntry> events = new List<FxEntry>();

    [Header("Screen shake (trauma 0..1, shake = trauma^2)")]
    [Tooltip("m, camera offset at trauma 1")] public float shakeMaxOffset = 0.35f;
    [Tooltip("degrees, camera roll at trauma 1")] public float shakeMaxRoll = 2.5f;
    [Tooltip("trauma lost per second")] public float shakeDecay = 2.2f;
    [Tooltip("noise speed")] public float shakeFrequency = 22f;

    [Header("Hit stop")]
    [Tooltip("Time.timeScale while frozen. Not 0: 0 means 'paused' for PauseMenu/CameraFollow")]
    public float hitStopScale = 0.02f;
    [Tooltip("s, the longest freeze, even when hits stack")] public float hitStopMax = 0.12f;

    [Header("Hit flash (HitFlashLit shader)")]
    [Tooltip("s, flash fades 1 -> 0")] public float flashTime = 0.12f;

    [Header("Landing dust")]
    [Tooltip("m/s, softer landings make no dust")] public float landMinFallSpeed = 4f;

    [Header("Performance proof")]
    public bool showFps = true;
    [Tooltip("Android runs at 30 by default")] public int targetFps = 60;

    static JuiceConfig instance;
    public static JuiceConfig Get()
    {
        if (instance == null) instance = Resources.Load<JuiceConfig>("JuiceConfig");
        return instance;
    }

    public FxEntry Find(FxEvent e)
    {
        foreach (FxEntry f in events)
            if (f != null && f.evt == e) return f;
        return null;
    }
}
