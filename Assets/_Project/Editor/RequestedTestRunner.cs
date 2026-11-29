using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class RequestedTestRunner
    {
        private static TestRunnerApi runner;
        static RequestedTestRunner(){EditorApplication.update+=Check;}
        private static void Check()
        {
            bool play=File.Exists("Temp/fitquest-playmode.request");
            string request=play?"Temp/fitquest-playmode.request":"Temp/fitquest-editmode.request";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            File.Delete(request);
            runner=ScriptableObject.CreateInstance<TestRunnerApi>();
            SessionState.SetString("FitQuest.TestResult",play?"PlayMode-Adventure.xml":"EditMode-Adventure.xml");
            runner.RegisterCallbacks(new Results());
            runner.Execute(new ExecutionSettings(new Filter{testMode=play?TestMode.PlayMode:TestMode.EditMode}));
        }
        private class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor test){}
            public void TestStarted(ITestAdaptor test){}
            public void TestFinished(ITestResultAdaptor result){}
            public void RunFinished(ITestResultAdaptor result)
            {
                Directory.CreateDirectory("TestResults");
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath("TestResults/"+SessionState.GetString("FitQuest.TestResult","EditMode-Adventure.xml")));
                Debug.Log("FITQUEST_ADVENTURE_TESTS "+result.ResultState);
                // 테스트 러너의 씬 복구가 끝나기 전에 Play 모드로 전환하지 않는다.
            }
        }
    }
}
