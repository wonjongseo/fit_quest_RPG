using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class IOSBuilder
    {
        static IOSBuilder(){EditorApplication.update+=CheckRequest;}
        private static void CheckRequest()
        {
            const string request="Temp/fitquest-build-ios.request";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            bool simulator=File.ReadAllText(request).Trim()!="device";File.Delete(request);
            Directory.CreateDirectory("TestResults");
            try{Export(simulator);File.WriteAllText("TestResults/IOSExport.txt",DateTime.UtcNow.ToString("O")+"\n"+(simulator?"Simulator":"Device")+" Xcode export succeeded\n");}
            catch(Exception e){File.WriteAllText("TestResults/IOSExport.txt",DateTime.UtcNow.ToString("O")+"\n"+e);Debug.LogException(e);}
        }
        [MenuItem("Tools/FitQuest/Export iOS Health Simulator")]
        public static void ExportSimulator()=>Export(true);
        [MenuItem("Tools/FitQuest/Export iOS Device")]
        public static void ExportDevice()=>Export(false);
        [MenuItem("Tools/FitQuest/Build and Install on Connected iPhone")]
        public static void BuildAndInstallOnConnectedIPhone()
        {
            if(EditorApplication.isPlaying)throw new BuildFailedException("먼저 Play 모드를 종료해 주세요.");
            Export(false);
            string script=Path.GetFullPath("Tools/Build-Install-iPhone.command");
            var start=new System.Diagnostics.ProcessStartInfo
            {
                FileName="/bin/bash",Arguments="\""+script+"\"",WorkingDirectory=Path.GetFullPath("."),
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            var process=System.Diagnostics.Process.Start(start);
            if(process==null)throw new BuildFailedException("iPhone 빌드 프로세스를 시작하지 못했습니다.");
            string stdout=process.StandardOutput.ReadToEnd(),stderr=process.StandardError.ReadToEnd();process.WaitForExit();
            if(process.ExitCode!=0)throw new BuildFailedException("iPhone 빌드/설치에 실패했습니다. 연결 상태, 개발자 모드, 서명 오류를 확인하세요.\n"+stderr+stdout);
            Debug.Log("FitQuest iPhone 빌드 및 설치 완료. 기존 저장 데이터는 유지됩니다.\n"+stdout);
        }
        private static void Export(bool simulator)
        {
            string output=Path.GetFullPath(simulator?"Builds/iOS/Simulator":"Builds/iOS/Device");
            if(new DriveInfo(Path.GetPathRoot(output)).AvailableFreeSpace<8L*1024*1024*1024)
                throw new IOException("iOS 내보내기와 Xcode 빌드를 위해 여유 공간을 8GiB 이상 확보해 주세요.");
            var target=NamedBuildTarget.iOS;string identifier=PlayerSettings.GetApplicationIdentifier(target);
            var sdk=PlayerSettings.iOS.sdkVersion;var architecture=PlayerSettings.iOS.simulatorSdkArchitecture;
            var backend=PlayerSettings.GetScriptingBackend(target);
            try
            {
                // 실제 HealthKit 공급자를 사용하며 시뮬레이션 Mock 심벌을 넣지 않는다.
                PlayerSettings.SetApplicationIdentifier(target,simulator?"com.fitquest.rpg.ioshealthtest":"com.fitquest.rpg");
                PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
                PlayerSettings.iOS.sdkVersion=simulator?iOSSdkVersion.SimulatorSDK:iOSSdkVersion.DeviceSDK;
                if(simulator)PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{"Assets/_Project/Scenes/Bootstrap.unity","Assets/_Project/Scenes/Main.unity"},
                    target=BuildTarget.iOS,locationPathName=output,options=BuildOptions.Development});
                if(report.summary.result!=BuildResult.Succeeded)throw new Exception("iOS 내보내기 실패: "+report.summary.result);
                Debug.Log("FITQUEST_IOS_EXPORTED "+output);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(target,identifier);PlayerSettings.SetScriptingBackend(target,backend);
                PlayerSettings.iOS.sdkVersion=sdk;PlayerSettings.iOS.simulatorSdkArchitecture=architecture;AssetDatabase.SaveAssets();
            }
        }
    }
}
