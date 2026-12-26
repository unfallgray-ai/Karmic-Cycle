using UnityEditor;
using UnityEditor.Build.Reporting;

namespace KarmicCycle.Editor
{
    public static class JourneyBuild
    {
        [MenuItem("Karmic Cycle/Build First Journey (Windows x64)")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/KarmicCycle/Scenes/FirstJourney.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = "../Builds/FirstJourney/FirstJourney.exe"
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("First Journey build failed: " + report.summary.result);
        }
    }
}
