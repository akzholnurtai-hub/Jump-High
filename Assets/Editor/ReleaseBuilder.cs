using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Мәзір: Build > Android AAB (store)  және  Build > Android APK (test)
// Екеуі де keystore-мен қол қойылады. Keystore мен құпия сөздер РЕПОЗИТОРИЙДЕН ТЫС тұрады:
//   D:/unity/keys/keystore.properties  (storeFile, storePassword, keyAlias, keyPassword)
// .gitignore ішінде *.keystore, *.jks, keystore*.properties, *.aab, *.apk бар.
public static class ReleaseBuilder
{
    // Play Console әр жаңа жүктеуге үлкенірек versionCode талап етеді: әр релизде +1
    const int VersionCode = 2;
    const string VersionName = "1.0.0";

    const string OutDir = "D:/unity/Builds";
    const string KeyProps = "D:/unity/keys/keystore.properties";

    [MenuItem("Build/Android AAB (store)")]
    public static void BuildAab() { Build(true); }

    [MenuItem("Build/Android APK (test)")]
    public static void BuildApk() { Build(false); }

    static void Build(bool bundle)
    {
        NamedBuildTarget android = NamedBuildTarget.Android;

        PlayerSettings.companyName = "Akzhol";
        PlayerSettings.productName = "Jump High";
        PlayerSettings.SetApplicationIdentifier(android, "com.akzhol.jumphigh");
        PlayerSettings.bundleVersion = VersionName;
        PlayerSettings.Android.bundleVersionCode = VersionCode;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        EditorUserBuildSettings.buildAppBundle = bundle;

        if (!Sign())
        {
            Finish(false, "Keystore not found or incomplete: " + KeyProps, null);
            return;
        }
        AssetDatabase.SaveAssets();

        // Build Settings-тегі сахналар, MainMenu бірінші
        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.enabled && File.Exists(s.path)) scenes.Add(s.path);
        int menu = scenes.FindIndex(p => p.EndsWith("/MainMenu.unity"));
        if (menu > 0)
        {
            string m = scenes[menu];
            scenes.RemoveAt(menu);
            scenes.Insert(0, m);
        }

        string outFile = OutDir + "/JumpHigh-" + VersionName + "-" + VersionCode + (bundle ? ".aab" : ".apk");
        Directory.CreateDirectory(OutDir);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = outFile,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        });

        bool ok = report.summary.result == BuildResult.Succeeded;
        Finish(ok, ok
            ? (bundle ? "AAB" : "APK") + " is ready:\n" + outFile + "\nSize: " + (report.summary.totalSize / (1024 * 1024)) + " MB"
            : "Build failed: " + report.summary.result + ". See the Console.", ok ? outFile : null);

        // құпия сөздерді жобаның баптауларында қалдырмаймыз
        PlayerSettings.Android.keystorePass = "";
        PlayerSettings.Android.keyaliasPass = "";
    }

    // keystore.properties файлын оқып, PlayerSettings-ке қояды
    static bool Sign()
    {
        if (!File.Exists(KeyProps)) return false;

        Dictionary<string, string> p = new Dictionary<string, string>();
        foreach (string line in File.ReadAllLines(KeyProps))
        {
            int eq = line.IndexOf('=');
            if (eq > 0 && !line.StartsWith("#")) p[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }

        if (!p.ContainsKey("storeFile") || !p.ContainsKey("storePassword") ||
            !p.ContainsKey("keyAlias") || !p.ContainsKey("keyPassword") || !File.Exists(p["storeFile"]))
            return false;

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = p["storeFile"];
        PlayerSettings.Android.keystorePass = p["storePassword"];
        PlayerSettings.Android.keyaliasName = p["keyAlias"];
        PlayerSettings.Android.keyaliasPass = p["keyPassword"];
        return true;
    }

    static void Finish(bool ok, string msg, string file)
    {
        Debug.Log(msg);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok ? 0 : 1);
            return;
        }
        EditorUtility.DisplayDialog("Android build", msg, "OK");
        if (ok) EditorUtility.RevealInFinder(file);
    }
}
