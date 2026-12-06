using System.Collections.Generic;
using UnityEngine;

// Эффект шығатын ойын сәттері
public enum FxEvent { EnemyHit, EnemyDeath, PlayerHurt, Pickup, Heal, Jump, Land, Win, Muzzle }

[System.Serializable]
public class FxEntry
{
    public FxEvent evt;
    public ParticleSystem prefab;
    [Range(0f, 1f)] public float shake;
    [Tooltip("s, 0 = no hit stop")] public float hitStop;
    [Tooltip("copies made at start")] public int pool = 4;
}

// Эффектілердің барлық сандары. Resources ішінде тұрады.
[CreateAssetMenu(fileName = "JuiceConfig", menuName = "Jump High/Juice Config")]
public class JuiceConfig : ScriptableObject
{
    public List<FxEntry> events = new List<FxEntry>();

    [Header("Screen shake")]
    public float shakeMaxOffset = 0.35f;
    public float shakeMaxRoll = 2.5f;
    public float shakeDecay = 2.2f;
    public float shakeFrequency = 22f;

    [Header("Hit stop")]
    [Tooltip("not 0, because 0 means pause")] public float hitStopScale = 0.02f;
    public float hitStopMax = 0.12f;

    [Header("Hit flash")]
    public float flashTime = 0.12f;

    [Header("Landing dust")]
    public float landMinFallSpeed = 4f;

    [Header("FPS")]
    public bool showFps = true;
    public int targetFps = 60;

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
