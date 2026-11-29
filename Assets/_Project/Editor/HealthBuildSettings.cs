using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
namespace FitQuest.Editor
{
    public static class HealthBuildSettings
    {
        [PostProcessBuild(50)] public static void Configure(BuildTarget target,string path)
        {
            if(target!=BuildTarget.iOS)return;
            var plist=new PlistDocument();string info=Path.Combine(path,"Info.plist");plist.ReadFromFile(info);
            plist.root.SetString("NSHealthShareUsageDescription","걸음 수로 성장 보상을 지급하고 거리·운동 시간·활동 칼로리·수면 시간을 표시합니다. Steps provide rewards; distance, exercise, active calories and sleep are displayed.");
            plist.WriteToFile(info);
            string projectPath=PBXProject.GetPBXProjectPath(path);var project=new PBXProject();project.ReadFromFile(projectPath);
            string framework=project.GetUnityFrameworkTargetGuid();project.AddFrameworkToProject(framework,"HealthKit.framework",false);project.WriteToFile(projectPath);
            var capabilities=new ProjectCapabilityManager(projectPath,"FitQuest.entitlements",null,project.GetUnityMainTargetGuid());capabilities.AddHealthKit();capabilities.WriteToFile();
        }
    }
}
