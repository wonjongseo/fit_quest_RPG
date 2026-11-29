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
    public static class AdventureVerification
    {
        private static int step=-1;private static double next;
        private const string Request="Temp/fitquest-adventure.request";
        private static readonly string[] pages={"Battle","Character","Activity","Quest","Shop"};
        static AdventureVerification(){EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
            next=EditorApplication.timeSinceStartup+2;
            if(step<0)
            {
                if(!File.Exists(Request))return;
                if(!EditorApplication.isPlaying){SimulatorLauncher.Play();return;}
                File.Delete(Request);AdventureAssetImporter.Import();
                GameController.EditorSaveDirectory=Path.Combine(Path.GetTempPath(),"FitQuest-Adventure-"+Guid.NewGuid());
                var data=new GameData();data.Settings.OnboardingSeen=true;data.Character.Gold=240;
                new JsonSaveService(GameController.EditorSaveDirectory).Save(data);
                SceneManager.LoadScene("Main");step=0;return;
            }
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<GameController>();var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
                if(game==null||!game.Ready||view==null)return;
                view.Interface.DismissModal();SimulatorLauncher.FocusSimulator();Directory.CreateDirectory("TestResults");
                if(step==0)
                {
                    game.AddMockSteps();game.AddMockSteps();game.AddMockSteps();
                    long xp=game.Data.ExerciseExperience;game.SyncHealth();if(game.Data.ExerciseExperience!=xp)throw new Exception("운동 중복 지급");
                    game.Upgrade(true,false);game.Upgrade(false,true);
                    if(game.Data.AttackUpgrade!=1||game.Data.GrowthHealth!=1)throw new Exception("강화 실패");
                    game.ClaimQuest("walk");long gold=game.Data.Character.Gold;game.ClaimQuest("walk");if(gold!=game.Data.Character.Gold)throw new Exception("퀘스트 중복 지급");
                    ProgressionService.Drop(game.Data,1,game.Balance);game.Equip("weapon_1");
                    game.Data.PendingOfflineGold=120;game.ClaimOffline();gold=game.Data.Character.Gold;game.ClaimOffline();if(game.Data.Character.Gold!=gold)throw new Exception("오프라인 중복 지급");
                    game.Persist();view.Select("Battle");step++;return;
                }
                if(step<=10)
                {
                    int index=(step-1)/2;
                    if(step%2==1)view.Select(pages[index]);
                    else ScreenCapture.CaptureScreenshot(Path.GetFullPath("TestResults/Adventure-"+pages[index]+".png"));
                    step++;return;
                }
                if(step==11)
                {
                    game.Persist();long gold=game.Data.Character.Gold;var loaded=new JsonSaveService(GameController.EditorSaveDirectory).Load();
                    if(loaded.Character.Gold!=gold||loaded.AttackUpgrade!=1||loaded.GrowthHealth!=1||loaded.Equipment.Count==0)throw new Exception("저장 복원 실패");
                    File.WriteAllText("TestResults/AdventureVerification.txt","새 UI 5개 화면 캡처\n가상 걸음 보상 및 중복 방지\n골드 강화·운동 성장\n퀘스트·오프라인 중복 수령 방지\n장비 장착과 저장 복원\n모두 확인됨 (별도 임시 저장 데이터 사용)\n");
                    GameController.EditorSaveDirectory=null;SceneManager.LoadScene("Main");step++;return;
                }
                view.Select("Battle");view.Interface.DismissModal();Debug.Log("FITQUEST_ADVENTURE_VERIFIED");step=-1;
            }
            catch(Exception e){step=-1;GameController.EditorSaveDirectory=null;Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/AdventureVerification.txt",e.ToString());Debug.LogException(e);if(EditorApplication.isPlaying)SceneManager.LoadScene("Main");}
        }
    }
}
