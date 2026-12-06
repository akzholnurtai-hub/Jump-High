using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Ойынның барлық дыбысы осы жерден ойнайды.
// Сахна ауысқанда жойылмайды (DontDestroyOnLoad), сондықтан музыка қайта басталмайды.
// Музыка ауысқанда бірінен біріне ақырын өтеді (crossfade).
// Дыбыс деңгейі AudioMixer арқылы децибелмен беріледі.
public class AudioManager : MonoBehaviour
{
    const string MusicParam = "MusicVol";
    const string SfxParam = "SFXVol";
    public const float MinDb = -80f;
    const int PoolSize = 16;

    static AudioManager instance;

    public static SoundLibrary Lib => instance != null ? instance.lib : null;

    SoundLibrary lib;
    AudioMixerGroup musicGroup;
    AudioMixerGroup sfxGroup;
    AudioMixerSnapshot normal;
    AudioMixerSnapshot paused;

    // екі музыка көзі: біреуі сөніп жатқанда екіншісі қосылады
    readonly AudioSource[] music = new AudioSource[2];
    int current;
    Coroutine fade;

    AudioSource ui;
    readonly List<AudioSource> pool = new List<AudioSource>();
    int next;

    // бірінші сахнадан бұрын өзі жасалады
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        SoundLibrary l = Resources.Load<SoundLibrary>("SoundLibrary");
        if (l == null)
        {
            Debug.LogWarning("Resources/SoundLibrary.asset not found");
            return;
        }
        GameObject go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AudioManager>();
        instance.Init(l);
    }

    void Init(SoundLibrary l)
    {
        lib = l;
        if (lib.mixer != null)
        {
            lib.mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;
            musicGroup = FindGroup("Soundtrack");
            if (musicGroup == null) musicGroup = FindGroup("Music");
            sfxGroup = FindGroup("SFX");
            normal = lib.mixer.FindSnapshot("Normal");
            paused = lib.mixer.FindSnapshot("Paused");
        }

        for (int i = 0; i < music.Length; i++)
        {
            music[i] = NewSource("Music " + i, musicGroup);
            music[i].loop = true;
            music[i].ignoreListenerPause = true;   // паузада музыка тоқтамайды
        }

        ui = NewSource("UI", sfxGroup);
        ui.ignoreListenerPause = true;

        for (int i = 0; i < PoolSize; i++)
            pool.Add(NewSource("SFX " + i, sfxGroup));

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    // миксер Awake-те SetFloat-ты қабылдамайды, сондықтан Start-та
    void Start()
    {
        SetupScene(SceneManager.GetActiveScene().name);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetPaused(false);
        SetupScene(scene.name);
    }

    void SetupScene(string sceneName)
    {
        TidySceneSources();
        AddClickSounds();
        CrossfadeTo(MusicFor(sceneName));
        ApplyVolumes();
    }

    AudioMixerGroup FindGroup(string groupName)
    {
        foreach (AudioMixerGroup g in lib.mixer.FindMatchingGroups(groupName))
            if (g.name == groupName) return g;
        return null;
    }

    AudioSource NewSource(string sourceName, AudioMixerGroup group)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.outputAudioMixerGroup = group;
        return s;
    }

    // мәзірде бір музыка, деңгейлерде басқа музыка
    AudioClip MusicFor(string sceneName)
    {
        GameConfig cfg = GameConfig.Get();
        bool isLevel = cfg != null && cfg.FindByScene(sceneName) != null;
        return isLevel ? lib.levelMusic : lib.menuMusic;
    }

    // сахнадағы ескі музыка көзін өшіреміз, топсыз дыбыстарды SFX тобына қосамыз
    void TidySceneSources()
    {
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (s.transform.IsChildOf(transform)) continue;

            bool isMusic = s.name == "Music" || (s.clip != null && (s.clip == lib.menuMusic || s.clip == lib.levelMusic));
            if (isMusic)
            {
                s.Stop();
                s.enabled = false;
            }
            else if (s.outputAudioMixerGroup == null)
            {
                s.outputAudioMixerGroup = sfxGroup;
            }
        }
    }

    // барлық батырмаға басу дыбысын қосамыз
    static void AddClickSounds()
    {
        foreach (Selectable s in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
        {
            bool clickable = s is Button || s is Toggle || s is TMP_Dropdown;
            if (clickable && s.GetComponent<ClickSound>() == null)
                s.gameObject.AddComponent<ClickSound>();
        }
    }

    // ---------- музыка ----------

    public static void PlayMusic(AudioClip clip)
    {
        if (instance != null) instance.CrossfadeTo(clip);
    }

    void CrossfadeTo(AudioClip clip)
    {
        if (clip == null) return;
        AudioSource now = music[current];
        if (now.clip == clip && now.isPlaying) return;   // сол музыка - қайта бастамаймыз

        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Crossfade(clip));
    }

    IEnumerator Crossfade(AudioClip clip)
    {
        AudioSource from = music[current];
        current = 1 - current;
        AudioSource to = music[current];

        to.Stop();
        to.clip = clip;
        to.volume = 0f;
        to.Play();

        float fromStart = from.volume;
        float time = Mathf.Max(0.01f, lib.crossfadeTime);
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            // sin/cos қисықтары - ортасында дыбыс төмендеп кетпейді
            float k = t / time;
            to.volume = Mathf.Sin(k * Mathf.PI * 0.5f);
            from.volume = fromStart * Mathf.Cos(k * Mathf.PI * 0.5f);
            yield return null;
        }

        to.volume = 1f;
        from.volume = 0f;
        from.Stop();
        fade = null;
    }

    // ---------- дыбыс эффектілері ----------

    // 2D дыбыс (ойыншы, жеңіс, жеңіліс)
    public static void Play(Sfx s)
    {
        if (instance != null) instance.PlayEvent(instance.lib.Get(s), false, Vector3.zero, instance.NextSource());
    }

    // 3D дыбыс белгілі бір нүктеде (монстрлар, босс)
    public static void PlayAt(Sfx s, Vector3 position)
    {
        if (instance != null) instance.PlayEvent(instance.lib.Get(s), true, position, instance.NextSource());
    }

    // UI дыбысы паузада да естіледі
    public static void PlayUI(Sfx s)
    {
        if (instance != null) instance.PlayEvent(instance.lib.Get(s), false, Vector3.zero, instance.ui);
    }

    // бөлек клип (мысалы бомба жарылысы), SFX тобы арқылы
    public static void PlayClipAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (instance == null || clip == null) return;

        AudioSource src = instance.NextSource();
        instance.Setup3D(src, true, position);
        src.clip = clip;
        src.volume = volume;
        src.pitch = 1f;
        src.Play();
    }

    void PlayEvent(SoundEvent e, bool is3D, Vector3 position, AudioSource src)
    {
        if (e == null) return;
        AudioClip clip = e.Pick();
        if (clip == null) return;

        Setup3D(src, is3D, position);
        src.clip = clip;
        src.volume = e.volume;
        src.pitch = e.RandomPitch();
        src.Play();
    }

    void Setup3D(AudioSource src, bool is3D, Vector3 position)
    {
        src.transform.position = position;
        src.spatialBlend = is3D ? lib.spatialBlend : 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = lib.minDistance;
        src.maxDistance = lib.maxDistance;
    }

    // бос дыбыс көзін аламыз, бәрі бос емес болса ең ескісін
    AudioSource NextSource()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            AudioSource s = pool[(next + i) % pool.Count];
            if (!s.isPlaying)
            {
                next = (next + i + 1) % pool.Count;
                return s;
            }
        }
        AudioSource oldest = pool[next];
        next = (next + 1) % pool.Count;
        return oldest;
    }

    // ---------- миксер ----------

    // паузада музыка тынышталады
    public static void SetPaused(bool isPaused)
    {
        if (instance == null) return;
        AudioMixerSnapshot snap = isPaused ? instance.paused : instance.normal;
        if (snap != null) snap.TransitionTo(instance.lib.pauseFadeTime);
    }

    public static void ApplyVolumes()
    {
        if (instance == null || instance.lib.mixer == null) return;

        SettingsData s = SaveSystem.Settings;
        float musicDb = s.musicOn ? ToDb(s.musicVolume) : MinDb;
        instance.lib.mixer.SetFloat(MusicParam, musicDb);
        instance.lib.mixer.SetFloat(SfxParam, ToDb(s.sfxVolume));
    }

    // слайдер 0..1 -> децибел. 1 = 0 dB, 0.5 = -6 dB, 0 = -80 dB (тыныш)
    public static float ToDb(float linear)
    {
        if (linear <= 0.0001f) return MinDb;
        return Mathf.Log10(linear) * 20f;
    }
}
