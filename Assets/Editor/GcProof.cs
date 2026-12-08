using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;

// Мәзір: Release > GC Alloc test (pool OFF vs ON)
// Stage1-ді екі рет ойнатады: алдымен пулсыз (Instantiate/Destroy), сосын ObjectPool-мен.
// Әр жолы 6 секунд секундына 30 оқ атады және "GC Allocated In Frame" санын жазады.
// Нәтиже: Docs/Profiler/*.txt. Profiler терезесінің скриншотын өзің түсіресің.
public static class GcProof
{
    const string Out = "Docs/Profiler";
    const string StepKey = "gcproof.step";

    [MenuItem("Release/GC Alloc test (pool OFF vs ON)")]
    public static void Run()
    {
        Directory.CreateDirectory(Out);
        SessionState.SetInt(StepKey, 1);
        StartStep();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    static void StartStep()
    {
        int step = SessionState.GetInt(StepKey, 0);
        GameConfig.Get().player.useBulletPool = step == 2;
        EditorSceneManager.OpenScene("Assets/Scenes/Stages/Stage1.unity", OpenSceneMode.Single);

        EditorWindow w = EditorWindow.GetWindow<ProfilerWindow>();
        w.position = new Rect(60, 60, 1400, 860);
        ProfilerDriver.ClearAllFrames();
        ProfilerDriver.enabled = true;

        EditorApplication.EnterPlaymode();
    }

    static void OnPlayMode(PlayModeStateChange s)
    {
        int step = SessionState.GetInt(StepKey, 0);
        if (step == 0) return;

        if (s == PlayModeStateChange.EnteredPlayMode)
            new GameObject("[GC Probe]").AddComponent<GcProbe>().step = step;

        if (s == PlayModeStateChange.EnteredEditMode)
        {
            if (step == 1)
            {
                SessionState.SetInt(StepKey, 2);
                EditorApplication.delayCall += StartStep;
            }
            else
            {
                SessionState.SetInt(StepKey, 0);
                GameConfig.Get().player.useBulletPool = true;   // соңында пул қосулы қалады
                EditorUtility.SetDirty(GameConfig.Get().player);
                AssetDatabase.SaveAssets();
                Debug.Log("[GC] done");
                if (SessionState.GetBool("gcproof.exit", false))
                    EditorApplication.delayCall += () => EditorApplication.Exit(0);
            }
        }
    }

    // -executeMethod арқылы іске қосылса соңында Unity жабылады
    public static void RunAndExit()
    {
        SessionState.SetBool("gcproof.exit", true);
        Run();
    }
}

// Ойын кезінде оқ атып, GC Alloc-ты өлшейді
public class GcProbe : MonoBehaviour
{
    public int step;

    ProfilerRecorder gc;
    Shooter shooter;
    MethodInfo spawn;
    FieldInfo invincible;
    Health health;
    float start;
    int frames, allocFrames, shots;
    long total, max;

    void Start()
    {
        gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        shooter = FindAnyObjectByType<Shooter>();
        health = FindAnyObjectByType<Health>();
        spawn = typeof(Shooter).GetMethod("Spawn", BindingFlags.NonPublic | BindingFlags.Instance);
        invincible = typeof(Health).GetField("invincible", BindingFlags.NonPublic | BindingFlags.Instance);
        start = Time.realtimeSinceStartup;
    }

    void Update()
    {
        float t = Time.realtimeSinceStartup - start;
        if (health != null) invincible.SetValue(health, true);   // тест кезінде ойыншы өлмейді
        if (t < 1.5f) return;                                      // деңгей жүктеліп болсын

        if (t < 7.5f)
        {
            if (Time.frameCount % 2 == 0)
            {
                spawn.Invoke(shooter, new object[] { shooter.transform.forward });
                shots++;
            }
            long b = gc.LastValue;
            frames++;
            total += b;
            if (b > 0) allocFrames++;
            if (b > max) max = b;
            return;
        }

        if (t < 8.5f) return;
        enabled = false;
        string name = step == 1 ? "before_pool_OFF" : "after_pool_ON";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine(name);
        sb.AppendLine("frames " + frames + ", shots " + shots);
        sb.AppendLine("GC alloc total bytes (editor incl.) " + total);
        sb.AppendLine("GC alloc per shot bytes " + (shots > 0 ? total / shots : 0));
        sb.AppendLine("frames with GC alloc " + allocFrames);
        sb.AppendLine("max in one frame bytes " + max);
        File.WriteAllText("Docs/Profiler/" + name + ".txt", sb.ToString());
        Debug.Log("[GC] " + sb.ToString().Replace("\n", " | "));

        gc.Dispose();
        EditorApplication.ExitPlaymode();
    }
}
