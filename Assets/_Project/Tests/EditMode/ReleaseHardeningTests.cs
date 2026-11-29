using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class ReleaseHardeningTests
    {
        private GameBalance balance;
        [SetUp] public void Setup(){balance=ScriptableObject.CreateInstance<GameBalance>();}
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(balance);}
        [Test] public void ArmorSwitchCannotExceedMaximumHealOrRevive()
        {
            var d=new GameData{HealthUpgrade=2};
            d.Inventory.Add(new ItemData{Id="armor_3",Kind="armor",Tier=3});
            d.Inventory.Add(new ItemData{Id="armor_1",Kind="armor",Tier=1});
            ProgressionService.Equip(d,"armor_3",balance);
            d.Character.Health=ProgressionService.MaxHealth(d,balance)-10;
            ProgressionService.Equip(d,"armor_1",balance);
            Assert.AreEqual(ProgressionService.MaxHealth(d,balance),d.Character.Health);
            d.Character.Health=1;
            ProgressionService.Equip(d,"armor_3",balance);ProgressionService.Equip(d,"armor_1",balance);
            Assert.AreEqual(1,d.Character.Health);
            d.Character.Health=0;ProgressionService.Equip(d,"armor_3",balance);
            Assert.AreEqual(0,d.Character.Health);
        }
        [Test] public void FailedTemporaryWriteKeepsCommittedHealthAndAllowsRetry()
        {
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            try
            {
                var save=new JsonSaveService(dir);var d=new GameData();Assert.IsTrue(save.Save(d));
                var sample=new HealthSnapshot{Day="2026-11-21",Authorized=true,HasData=true,Steps=1000};
                HealthRewards.Apply(d,sample,balance);
                // 같은 이름의 디렉터리로 실제 파일 쓰기 오류를 재현한다. 기존 저장은 보존되어야 한다.
                Directory.CreateDirectory(Path.Combine(dir,"save.json.tmp"));
                Assert.IsFalse(save.Save(d));Assert.IsNotEmpty(save.LastError);
                var committed=save.Load();Assert.AreEqual(0,committed.ExerciseExperience);Assert.IsEmpty(committed.HealthHistory);
                Directory.Delete(Path.Combine(dir,"save.json.tmp"));
                Assert.IsTrue(save.Save(d));var restored=save.Load();
                Assert.AreEqual(100,restored.ExerciseExperience);
                Assert.AreEqual(0,HealthRewards.Apply(restored,sample,balance));
                Assert.AreEqual(1,restored.Character.GrowthPoints);
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [Test] public void ExerciseLevelUpRestoresUpgradedMaximumHealth()
        {
            var d=new GameData{HealthUpgrade=2,GrowthHealth=1};d.Character.Health=1;
            HealthRewards.Apply(d,new HealthSnapshot{Day="2026-11-21",Authorized=true,HasData=true,Steps=1000},balance);
            Assert.AreEqual(ProgressionService.MaxHealth(d,balance),d.Character.Health);
        }
        [Test] public void JourneyRequiresFirstClearAndCannotRepeatAfterReload()
        {
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            try
            {
                var d=new GameData();Assert.IsFalse(JourneyService.Claim(d,balance,1));d.Stage=2;
                Assert.IsTrue(JourneyService.Claim(d,balance,1));Assert.AreEqual(balance.JourneyGold[0],d.Character.Gold);
                Assert.AreEqual(0,d.ExerciseExperience);Assert.AreEqual(0,d.Character.GrowthPoints);
                var save=new JsonSaveService(dir);Assert.IsTrue(save.Save(d));d=save.Load();
                Assert.IsFalse(JourneyService.Claim(d,balance,1));Assert.IsFalse(JourneyService.Claim(d,balance,999));
                Assert.AreEqual(1,JourneyService.NextIndex(d,balance));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [Test] public void InvalidNumericSaveDoesNotReplaceHealthyFile()
        {
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            try
            {
                var save=new JsonSaveService(dir);var d=new GameData();Assert.IsTrue(save.Save(d));
                d.PendingOfflineSeconds=double.NaN;Assert.IsFalse(save.Save(d));
                Assert.AreEqual(0,save.Load().PendingOfflineSeconds);
                d.PendingOfflineSeconds=0;d.GrowthAttack=-1;Assert.IsFalse(save.Save(d));
            }
            finally{Directory.Delete(dir,true);}
        }
        [Test] public void VersionTwoMigrationKeepsExistingProgress()
        {
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
            try
            {
                var d=new GameData{Version=2,Stage=7};d.Character.Gold=456;
                File.WriteAllText(Path.Combine(dir,"save.json"),JsonUtility.ToJson(d));
                var loaded=new JsonSaveService(dir).Load();Assert.AreEqual(5,loaded.Version);
                Assert.AreEqual(7,loaded.Stage);Assert.AreEqual(456,loaded.Character.Gold);Assert.IsEmpty(loaded.ClaimedJourneyStages);
            }
            finally{Directory.Delete(dir,true);}
        }
        [Test] public void DefeatWaitsWithoutAttackingAndRecoversWithUpgrades()
        {
            var d=new GameData{HealthUpgrade=2};d.Character.Attack=1;d.Character.Health=1;
            var battle=new BattleService(d,balance,1);battle.Tick(1.6f);int hp=battle.Monster.Health;
            battle.Tick(1);Assert.AreEqual(hp,battle.Monster.Health);Assert.AreEqual(0,d.Character.Health);
            battle.Tick(balance.RecoverySeconds);Assert.AreEqual(ProgressionService.MaxHealth(d,balance),d.Character.Health);
        }
        [Test] public void MockUsesTheSameFixedDayBoundaryAsRewards()
        {
            string day="2026-11-21";var mock=new MockHealthDataProvider(500,()=>day);
            Assert.AreEqual(day,mock.ReadToday().Day);day="2026-11-22";
            Assert.AreEqual(0,mock.ReadToday().Steps);mock.AddSteps(1000);Assert.AreEqual(1000,mock.ReadToday().Steps);
        }
    }
}
