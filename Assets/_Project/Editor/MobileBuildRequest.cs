using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class MobileBuildRequest
    {
        static MobileBuildRequest(){EditorApplication.update+=Check;}
        private static void Check()
        {
            const string request="Temp/fitquest-build-android.request";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            File.Delete(request);Directory.CreateDirectory("TestResults");
            try{SimulationBuilder.BuildAndroid();File.WriteAllText("TestResults/AndroidBuild.txt",DateTime.UtcNow.ToString("O")+"\nAPK build succeeded\n");}
            catch(Exception error){File.WriteAllText("TestResults/AndroidBuild.txt",DateTime.UtcNow.ToString("O")+"\n"+error);Debug.LogException(error);}
        }
    }
}
