using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FitQuest.Tests
{
    public class PrototypeTests
    {
        private string directory;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            directory = Path.Combine(Application.temporaryCachePath, "FitQuestTest-" + Guid.NewGuid());
#if UNITY_EDITOR
            GameController.EditorSaveDirectory = directory;
#endif
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (int i = 0; i < 120 && SceneManager.GetActiveScene().name != "Main"; i++)
                yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootstrapBattleButtonsAndReloadWork()
        {
            Assert.AreEqual("Main", SceneManager.GetActiveScene().name);
            var controller = UnityEngine.Object.FindFirstObjectByType<GameController>();
            Assert.IsTrue(controller.Ready);
            controller.CompleteOnboarding();
            var view = UnityEngine.Object.FindAnyObjectByType<GameView>();
            view.Interface.DismissModal();view.Select("Activity");yield return null;
            var mock = view.GetComponentsInChildren<Button>().First(b => b.name == "Button_MOCK +1,000 STEPS");
            mock.onClick.Invoke();
            Assert.AreEqual(100, controller.Data.ExerciseExperience);
            controller.SyncHealth();
            Assert.AreEqual(100, controller.Data.ExerciseExperience);
            Assert.Greater(controller.Data.Character.Level, 1);
            yield return new WaitForSeconds(3.5f);
            Assert.Greater(controller.Data.Character.Gold, 0);
            foreach (var page in new[] { "Character", "Activity", "Quest", "Shop", "Battle", "SET" })
            {
                if(page=="SET")view.Settings();else view.Select(page);
                yield return null;
                Assert.IsNotEmpty(UnityEngine.Object.FindFirstObjectByType<GameView>().Details.text);
            }
            view.Select("Battle");
            controller.Persist();
            long gold = controller.Data.Character.Gold;
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            controller = UnityEngine.Object.FindFirstObjectByType<GameController>();
            Assert.AreEqual(100, controller.Data.ExerciseExperience);
            Assert.AreEqual(gold, controller.Data.Character.Gold);
            controller.AddMockSteps();
            Assert.AreEqual(200, controller.Data.ExerciseExperience);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PhaseThreeButtonsUpgradeAndRestoreProgress()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<GameController>();
            game.Data.Character.Level=3;game.Data.Character.GrowthPoints=5;game.Data.Character.Gold=1000;
            game.Data.AutoSkill=false;game.CompleteOnboarding();
            var view=UnityEngine.Object.FindAnyObjectByType<GameView>();view.Interface.DismissModal();view.Select("Character");
            yield return new WaitForSeconds(.2f);
            view.GetComponentsInChildren<Button>().First(x=>x.name=="Button_job_select").onClick.Invoke();
            Assert.AreEqual("warrior",game.Data.JobId);
            yield return new WaitForSeconds(.2f);
            view.GetComponentsInChildren<Button>().First(x=>x.GetComponentInChildren<Text>()?.text==LocalizationService.Text("skill_upgrade",1)).onClick.Invoke();
            Assert.AreEqual(2,game.Data.SkillLevel);
            ProgressionService.Drop(game.Data,1,game.Balance);view.Select("Shop");yield return new WaitForSeconds(.2f);
            view.GetComponentsInChildren<Button>().First(x=>x.GetComponentInChildren<Text>()?.text==LocalizationService.Text("enhance_cost",game.Balance.EnhanceBaseCost)).onClick.Invoke();
            Assert.AreEqual(1,game.Data.Inventory[0].Enhancement);
            game.Persist();yield return SceneManager.LoadSceneAsync("Main");yield return null;
            game=UnityEngine.Object.FindAnyObjectByType<GameController>();
            Assert.AreEqual("warrior",game.Data.JobId);Assert.AreEqual(2,game.Data.SkillLevel);
            Assert.AreEqual(1,game.Data.Inventory[0].Enhancement);Assert.IsFalse(game.Data.AutoSkill);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WalkingGoalOnlyPaysRecordedRealStepsAndKeepsRewardLedger()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<GameController>();var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
            view.Interface.DismissModal();view.Select("Activity");yield return null;
            Assert.IsFalse(WalkingJourney.CanClaim(game.Data,game.Day));
            game.Data.HealthHistory.Add(new HealthRecord{Day=game.Day,RewardedSteps=game.Data.WalkGoal});
            Assert.IsTrue(WalkingJourney.CanClaim(game.Data,game.Day));
            long gold=game.Data.Character.Gold;game.ClaimWalk();long claimed=game.Data.Character.Gold;Assert.Greater(claimed,gold);
            game.ClaimWalk();Assert.AreEqual(claimed,game.Data.Character.Gold);Assert.IsTrue(game.Data.ClaimedWalkDays.Contains(game.Day));
            view.Select("Battle");yield return new WaitForSeconds(.15f);
            var aura=UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name=="WalkAura");Assert.IsNotNull(aura);
            Assert.AreEqual("weapon_1",game.Data.Inventory[0].Id);
            LogAssert.NoUnexpectedReceived();yield return null;
        }

        [UnityTest]
        public IEnumerator BackgroundFocusDoesNotResumeUntilPauseEnds()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<GameController>();
            game.SendMessage("OnApplicationFocus",false);game.SendMessage("OnApplicationPause",true);
            game.SendMessage("OnApplicationFocus",true);
            float before=game.Battle.MonsterAttackProgress;
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(before,game.Battle.MonsterAttackProgress);
            game.SendMessage("OnApplicationPause",false);
            yield return new WaitForSeconds(.3f);
            Assert.AreNotEqual(before,game.Battle.MonsterAttackProgress);
        }
        [UnityTest]
        public IEnumerator OpenInventoryRefreshesWhenBossLootArrives()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<GameController>();var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
            view.Interface.DismissModal();view.Select("Shop");yield return null;
            ProgressionService.Drop(game.Data,1,game.Balance);yield return new WaitForSeconds(.2f);
            Assert.IsTrue(view.GetComponentsInChildren<Button>().Any(b=>b.name=="Button_equip"));
            game.Data.Stage=2;game.ClaimJourney(1);long gold=game.Data.Character.Gold;
            game.ClaimJourney(1);Assert.AreEqual(gold,game.Data.Character.Gold);
        }

        [UnityTest]
        public IEnumerator CorruptSaveShowsRecoveryScreenWithoutOverwritingFiles()
        {
            var current=SceneManager.GetActiveScene();var empty=SceneManager.CreateScene("CorruptSaveFixture");
            SceneManager.SetActiveScene(empty);yield return SceneManager.UnloadSceneAsync(current);
            string path=Path.Combine(directory,"save.json");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak","broken backup");
            LogAssert.Expect(LogType.Exception,new System.Text.RegularExpressions.Regex("InvalidDataException"));
            yield return SceneManager.LoadSceneAsync("Main");yield return null;
            var game=UnityEngine.Object.FindAnyObjectByType<GameController>();Assert.IsFalse(game.Ready);
            var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
            Assert.IsTrue(view.GetComponentsInChildren<Button>().Any(b=>b.name=="Button_retry_load"));
            Assert.AreEqual("broken",File.ReadAllText(path));Assert.AreEqual("broken backup",File.ReadAllText(path+".bak"));
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            // 컨트롤러가 임시 저장을 사용하는 동안 먼저 씬을 비운다.
            var scene = SceneManager.CreateScene("TestCleanup");
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            yield return SceneManager.UnloadSceneAsync(previous);
#if UNITY_EDITOR
            GameController.EditorSaveDirectory = null;
#endif
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
