// Run through tools/unity.ps1 -Task Build. Setup must have run before, as its own Unity start.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Build
{
    /// Makes C:/GameDev/conditions-met/build/ConditionsMet.exe
    public static void Windows()
    {
        try
        {
            string file = Path.GetFullPath("../build/ConditionsMet.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Setup.MainScene },
                locationPathName = file,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            var s = report.summary;
            Debug.Log("CM BUILD " + s.result + ", errors " + s.totalErrors + ", MB " + s.totalSize / 1048576 + ", s " + (int)s.totalTime.TotalSeconds);
            EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 3);
        }
        catch (Exception e) { Debug.LogError("CM BUILD FAILED " + e); EditorApplication.Exit(4); }
    }
}
