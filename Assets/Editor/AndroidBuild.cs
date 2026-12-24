using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the game for Android.
/// Quick APK:   -executeMethod AndroidBuild.QuickApk (for trying things out, skips the slow C++ step)
/// Test APK:    -executeMethod AndroidBuild.TestApk (built like the store version)
/// Store AAB:   -executeMethod AndroidBuild.StoreBundle (needs a keystore set in Player Settings)
/// </summary>
public static class AndroidBuild
{
    [MenuItem("Tools/Rotterdam Quest/Build Quick APK")]
    public static void QuickApk()
    {
        try
        {
            Build("Builds/RotterdamQuest-quick.apk", false, BuildOptions.Development | BuildOptions.CompressWithLz4, true);
        }
        finally
        {
            UseStoreCode(); // the quick settings must never end up in a store build
        }
    }

    [MenuItem("Tools/Rotterdam Quest/Build Test APK")]
    public static void TestApk() => Build("Builds/RotterdamQuest-test.apk", false, BuildOptions.Development);

    [MenuItem("Tools/Rotterdam Quest/Build Google Play Bundle")]
    public static void StoreBundle() => Build("Builds/RotterdamQuest.aab", true, BuildOptions.None);

    /// <summary>Google Play requires 64-bit code, which needs the slow C++ step.</summary>
    private static void UseStoreCode()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    }

    /// <summary>The game shows the same text that is published on the web page.</summary>
    [MenuItem("Tools/Rotterdam Quest/Copy the Privacy Policy into the Game")]
    public static void CopyPrivacyPolicy()
    {
        string policy = File.ReadAllText("Store/privacy-policy.md");
        if (policy.Contains("[CONTACT E-MAIL]")) Debug.LogWarning("Store/privacy-policy.md has no contact e-mail yet. Google Play will refuse it.");
        Directory.CreateDirectory("Assets/Resources");
        File.WriteAllText("Assets/Resources/privacy-policy.txt", policy);
        AssetDatabase.ImportAsset("Assets/Resources/privacy-policy.txt");
    }

    /// <summary>
    /// The privacy policy promises that nothing is collected. Reading the report of an earlier crash,
    /// which is a part of the same service, also crashed the game while it started.
    /// </summary>
    private static void SendNothingToUnity()
    {
        Debug.Log("Engine diagnostics were " + (UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled ? "on" : "off"));
        UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled = false;
        if (UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled) throw new Exception("The engine diagnostics could not be switched off");
    }

    private static void Build(string output, bool bundle, BuildOptions options, bool quick = false)
    {
        UseLocalTools();
        UseStoreCode();
        SendNothingToUnity();
        CopyPrivacyPolicy();
        if (quick)
        {
            // Mono runs only as 32-bit code on Android.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        }
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        EditorUserBuildSettings.buildAppBundle = bundle;

        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.Android,
            options = options,
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"The build failed with {report.summary.totalErrors} errors");
        Debug.Log($"BUILD OK {output}: {new FileInfo(output).Length / 1048576} MB in {report.summary.totalTime:mm\\:ss}");
    }

    /// <summary>Uses the tools in ../AndroidTools when the Editor was installed without its own.</summary>
    private static void UseLocalTools()
    {
        string tools = Path.GetFullPath(Path.Combine(Application.dataPath, "../../AndroidTools"));
        if (!Directory.Exists(tools)) return;
        UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = Path.Combine(tools, "SDK");
        UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = Path.Combine(tools, "NDK");
        // Java cannot open its local sockets in a temp folder with a shortened name such as KRISTI~1.
        string temp = Path.Combine(tools, "tmp");
        Directory.CreateDirectory(temp);
        Environment.SetEnvironmentVariable("TEMP", temp);
        Environment.SetEnvironmentVariable("TMP", temp);
        string jdk = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (string.IsNullOrEmpty(jdk)) jdk = Directory.GetDirectories(@"C:\Program Files\Microsoft", "jdk-17*").FirstOrDefault();
        if (!string.IsNullOrEmpty(jdk)) UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = jdk.TrimEnd('\\', '/');
    }
}
