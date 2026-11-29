using System;
using System.IO;
using System.Reflection;
using UnityEditor;
namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class IOSBuildEnvironment
    {
        static IOSBuildEnvironment(){EditorApplication.delayCall+=Report;}
        private static void Report()
        {
            var property=typeof(PlayerSettings.iOS).GetProperty("simulatorSdkArchitecture",BindingFlags.Public|BindingFlags.Static);
            Directory.CreateDirectory("TestResults");
            File.WriteAllText("TestResults/IOSBuildEnvironment.txt","Unity "+UnityEngine.Application.unityVersion+"\nSimulator architecture type: "+property?.PropertyType.FullName+"\n"+(property!=null&&property.PropertyType.IsEnum?string.Join(",",Enum.GetNames(property.PropertyType)):""));
        }
    }
}
