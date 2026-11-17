using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public sealed class WindowsBuild : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.StandaloneWindows64 || scene.name != "SeanceTest")
            return;

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var debug in root.GetComponentsInChildren<SessionDebugView>(true))
                Object.DestroyImmediate(debug);
            foreach (var manager in root.GetComponentsInChildren<OVRManager>(true))
                manager.enabled = false;
            foreach (var session in root.GetComponentsInChildren<SessionController>(true))
            {
                var settings = new SerializedObject(session);
                settings.FindProperty("startAtPlacement").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    [MenuItem("Build/Don’t Say Goodbye for Windows")]
    public static void Run()
    {
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/SeanceTest.unity" },
            "Build/Windows/DontSayGoodbye.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Windows build failed: " + report.summary.result);
        Debug.Log("WINDOWS BUILD PASS");
    }
}
