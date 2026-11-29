using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class LocalizationVerification
    {
        private const string Request="Temp/fitquest-localization.request";
        private static int step=-1;
        private static double next;
        private static readonly string[] languages={"ko","en","ja"};
        static LocalizationVerification(){EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            next=EditorApplication.timeSinceStartup+2;
            if(step<0)
            {
                if(!File.Exists(Request))return;
                if(!EditorApplication.isPlaying){SimulatorLauncher.Play();return;}
                File.Delete(Request);step=0;
                SceneManager.LoadScene("Main");return;
            }
            if(!EditorApplication.isPlaying)return;
            try
            {
                var controller=UnityEngine.Object.FindAnyObjectByType<GameController>();
                var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
                if(controller==null||!controller.Ready||view==null)return;
                SimulatorLauncher.FocusSimulator();
                Directory.CreateDirectory("TestResults");
                if(step<6)
                {
                    string language=languages[step/2];
                    if(step%2==0)
                    {
                        view.Settings();
                        var button=view.GetComponentsInChildren<Button>(true).First(b=>b.name=="Language_"+language);
                        button.onClick.Invoke();
                        if(controller.Data.Settings.Language!=language)throw new Exception("언어 버튼 반영 실패");
                        view.RefreshLanguage();
                        var settingsLabel=view.transform.Find("SafeArea/Button_SET").GetComponentInChildren<Text>();
                        if(settingsLabel.text!=LocalizationService.Text("SET"))throw new Exception("상단 설정 버튼 번역 갱신 실패");
                    }
                    else
                    {
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath("TestResults/Language-"+language+"-Settings.png"));
                        var font=LocalizationService.Font;
                        foreach(char c in string.Concat(LocalizationService.GetTable(language).Values).Distinct().Where(c=>!char.IsWhiteSpace(c)))
                            if(!font.HasCharacter(c))throw new Exception(language+" 폰트 글리프 누락: "+c);
                    }
                    step++;return;
                }
                if(step==6)
                {
                    controller.SetLanguage("ko");view.RefreshLanguage();
                    foreach(var panel in view.GetComponentsInChildren<LanguageSettingsPanel>(true))panel.gameObject.SetActive(false);
                    step++;return;
                }
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("TestResults/Language-ko-Battle.png"));
                if(controller.HasSaveError)throw new Exception("언어 설정 저장 실패");
                File.WriteAllText("TestResults/LocalizationVerification.txt","한국어/영어/일본어 설정 버튼 전환 성공\n전체 번역 글리프 확인\n한국어로 복귀 및 저장 성공\n");
                Debug.Log("FITQUEST_LOCALIZATION_VERIFIED");step=-1;
            }
            catch(Exception error){step=-1;File.WriteAllText("TestResults/LocalizationVerification.txt",error.ToString());Debug.LogException(error);}
        }
    }
}
