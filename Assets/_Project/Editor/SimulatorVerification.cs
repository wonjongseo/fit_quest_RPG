using System.IO;
using UnityEditor;
namespace FitQuest.Editor
{
    public static class SimulatorVerification
    {
        [MenuItem("Tools/FitQuest/Verify Running Simulator")]
        public static void Verify(){Directory.CreateDirectory("Temp");File.WriteAllText("Temp/fitquest-adventure.request","");}
    }
}
