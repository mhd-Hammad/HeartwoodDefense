using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// CommandLineBuild: Editor tool that builds the Android APK from the command line.
public static class CommandLineBuild
{
    const string OutputPath = "Builds/Android/HeartwoodDefense.apk";

    public static void BuildAndroid()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        EditorUserBuildSettings.buildAppBundle = false;

        ResolveAndroidLibraries();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        Debug.Log("CommandLineBuild: building " + string.Join(", ", scenes));

        BuildReport report = BuildPipeline.BuildPlayer(options);

        Debug.Log("CommandLineBuild: " + report.summary.result + ", " + report.summary.totalSize + " bytes, "
                  + report.summary.totalErrors + " errors");

        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // Firebase's Android libraries come through the External Dependency Manager.
    static void ResolveAndroidLibraries()
    {
        System.Type resolver = null;
        foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            resolver = a.GetType("GooglePlayServices.PlayServicesResolver");
            if (resolver != null) break;
        }

        if (resolver == null)
        {
            Debug.LogWarning("CommandLineBuild: External Dependency Manager not loaded, Android libraries not resolved");
            return;
        }

        System.Reflection.MethodInfo resolve = resolver.GetMethod("ResolveSync", new[] { typeof(bool) });
        bool ok = (bool)resolve.Invoke(null, new object[] { true });
        Debug.Log("CommandLineBuild: Android libraries resolved: " + ok);
        AssetDatabase.Refresh();
    }
}
