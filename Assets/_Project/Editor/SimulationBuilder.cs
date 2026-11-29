using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FitQuest.Editor
{
    public static class SimulationBuilder
    {
        [MenuItem("Tools/FitQuest/Build Android Simulation APK")]
        public static void BuildAndroid()
        {
            // 첫 IL2CPP 빌드 중 디스크가 가득 차는 것을 사전에 방지한다.
            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(".")));
            if (drive.AvailableFreeSpace < 8L * 1024 * 1024 * 1024)
                throw new IOException("Android 시뮬레이션 빌드에는 여유 공간을 최소 8GB 확보해 주세요.");
            byte[] originalSettings = File.ReadAllBytes("ProjectSettings/ProjectSettings.asset");
            var target = NamedBuildTarget.Android;
            string identifier = PlayerSettings.GetApplicationIdentifier(target);
            var backend = PlayerSettings.GetScriptingBackend(target);
            var architectures = PlayerSettings.Android.targetArchitectures;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            string product = PlayerSettings.productName;
            try
            {
                PlayerSettings.SetApplicationIdentifier(target, "com.fitquest.rpg.simulation");
                PlayerSettings.productName = "FitQuest Simulation";
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory("Builds/Android");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Project/Scenes/Bootstrap.unity", "Assets/_Project/Scenes/Main.unity" },
                    locationPathName = "Builds/Android/FitQuest-Simulation.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                    // 이 빌드에만 적용하며 프로젝트의 일반 빌드 설정에는 남기지 않는다.
                    extraScriptingDefines = new[] { "FITQUEST_SIMULATION" }
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("시뮬레이션 APK 빌드 실패: " + report.summary.result);
                Debug.Log("FITQUEST_SIMULATION_APK_READY");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(target, identifier);
                PlayerSettings.SetScriptingBackend(target, backend);
                PlayerSettings.Android.targetArchitectures = architectures;
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.productName = product;
                AssetDatabase.SaveAssets();
                // batchmode 예외 종료에서도 테스트 앱 ID가 일반 프로젝트에 남지 않도록 원본을 복구한다.
                File.WriteAllBytes("ProjectSettings/ProjectSettings.asset", originalSettings);
            }
        }
    }
}
