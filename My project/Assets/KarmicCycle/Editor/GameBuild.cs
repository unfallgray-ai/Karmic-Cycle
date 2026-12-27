using System;
using System.Linq;
using KarmicCycle.Presentation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KarmicCycle.Editor
{
    public static class GameBuild
    {
        private static T RequireRoot<T>(Scene scene) where T : Component
        {
            var roots = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            if (roots.Length != 1 || !roots[0].gameObject.activeInHierarchy)
                throw new InvalidOperationException(scene.path + " 需要唯一且启用的 " + typeof(T).Name);
            return roots[0];
        }

        [MenuItem("Karmic Cycle/Validate Game Content")]
        public static void Validate()
        {
            var boot = EditorSceneManager.OpenPreviewScene(GameBootstrap.Boot);
            try
            {
                if (!RequireRoot<GameBootstrap>(boot).enabled)
                    throw new InvalidOperationException("启动组件未启用。");
            }
            finally { EditorSceneManager.ClosePreviewScene(boot); }

            var world = EditorSceneManager.OpenPreviewScene(GameBootstrap.World);
            try
            {
                var entry = RequireRoot<JourneyRuntime>(world);
                if (entry is MovementLab || !entry.Profile || !entry.enabled || !entry.ReadKeyboard)
                    throw new InvalidOperationException("正式入口需要配置、输入与 JourneyRuntime。");
                entry.Profile.Validate();
                Debug.Log("Journey profile OK: " + entry.Profile.MapId);
            }
            finally { EditorSceneManager.ClosePreviewScene(world); }
        }

        [MenuItem("Karmic Cycle/Build Game (Windows x64)")]
        public static void Build()
        {
            Validate();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameBootstrap.Boot, GameBootstrap.World },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = "../Builds/KarmicCycle/KarmicCycle.exe"
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Game build failed: " + report.summary.result);
        }
    }
}
