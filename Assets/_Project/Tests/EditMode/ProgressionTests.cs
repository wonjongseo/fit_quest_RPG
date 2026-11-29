using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class ProgressionTests
    {
        private GameBalance balance;
        [SetUp] public void Setup(){balance=ScriptableObject.CreateInstance<GameBalance>();}
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(balance);}
        [Test] public void GoldUpgradeCostsAndInsufficientBalanceAreEnforced()
        {
            var d=new GameData();int initial=ProgressionService.Attack(d,balance);
            Assert.IsFalse(ProgressionService.Upgrade(d,balance,true,false));
            d.Character.Gold=balance.UpgradeBaseCost;
            Assert.IsTrue(ProgressionService.Upgrade(d,balance,true,false));
            Assert.AreEqual(0,d.Character.Gold);Assert.AreEqual(initial+balance.AttackPerUpgrade,ProgressionService.Attack(d,balance));
            Assert.AreEqual(balance.UpgradeBaseCost+balance.UpgradeCostStep,ProgressionService.UpgradeCost(d,balance,true));
        }
        [Test] public void ExerciseGrowthConsumesPointsAndChangesPermanentStats()
        {
            var d=new GameData();d.Character.GrowthPoints=1;
            Assert.IsTrue(ProgressionService.Upgrade(d,balance,false,true));
            Assert.AreEqual(125,ProgressionService.MaxHealth(d,balance));Assert.AreEqual(125,d.Character.Health);
            Assert.IsFalse(ProgressionService.Upgrade(d,balance,false,true));
        }
        [Test] public void GearMustBeOwnedAndDuplicatesDoNotStack()
        {
            var d=new GameData();Assert.IsFalse(ProgressionService.Equip(d,"weapon_99",balance));
            ProgressionService.Drop(d,1,balance);Assert.AreEqual(1,d.Inventory.Count);
            int attack=ProgressionService.Attack(d,balance);ProgressionService.Equip(d,"weapon_1",balance);
            Assert.AreEqual(attack,ProgressionService.Attack(d,balance));
            ProgressionService.Drop(d,1,balance);Assert.AreEqual(1,d.Inventory.Count);Assert.AreEqual(30,d.Character.Gold);
        }
        [Test] public void DailyQuestCanOnlyBeClaimedOncePerDay()
        {
            var d=new GameData();const string day="2026-11-21";
            Assert.IsFalse(ProgressionService.ClaimQuest(d,balance,day,"walk"));
            d.HealthHistory.Add(new HealthRecord{Day=day,RewardedSteps=3000});
            Assert.IsTrue(ProgressionService.ClaimQuest(d,balance,day,"walk"));
            Assert.IsFalse(ProgressionService.ClaimQuest(d,balance,day,"walk"));Assert.AreEqual(150,d.Character.Gold);
            Assert.IsFalse(ProgressionService.ClaimQuest(d,balance,"2026-11-22","walk"));
        }
        [Test] public void OfflineRewardsCapAtEightHoursAndCannotRepeat()
        {
            var now=new DateTime(2026,11,21,12,0,0,DateTimeKind.Utc);var d=new GameData{LastPlayedUtc=now.AddHours(-30).ToString("O")};
            Assert.AreEqual(960,OfflineRewards.Accrue(d,balance,now));
            Assert.AreEqual(0,OfflineRewards.Accrue(d,balance,now));
            Assert.AreEqual(960,OfflineRewards.Claim(d));Assert.AreEqual(0,OfflineRewards.Claim(d));
            Assert.AreEqual(960,d.Character.Gold);Assert.AreEqual(0,d.ExerciseExperience);
        }
        [Test] public void OfflineRewardIgnoresClockRollbackAndPreservesSubMinuteRemainder()
        {
            var now=DateTime.UtcNow;var d=new GameData{LastPlayedUtc=now.ToString("O")};
            Assert.AreEqual(0,OfflineRewards.Accrue(d,balance,now.AddHours(-1)));
            Assert.AreEqual(0,OfflineRewards.Accrue(d,balance,now.AddSeconds(35)));
            Assert.AreEqual(2,OfflineRewards.Accrue(d,balance,now.AddSeconds(65)));
        }
        [Test] public void CorruptSaveAndBackupArePreservedInsteadOfResettingProgress()
        {
            string directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(directory);
            try
            {
                string path=Path.Combine(directory,"save.json");File.WriteAllText(path,"broken");File.WriteAllText(path+".bak","broken backup");
                Assert.Throws<InvalidDataException>(()=>new JsonSaveService(directory).Load());
                Assert.AreEqual("broken",File.ReadAllText(path));Assert.AreEqual("broken backup",File.ReadAllText(path+".bak"));
            }
            finally{Directory.Delete(directory,true);}
        }
        [Test] public void VersionOneMigrationPreservesHealthLedgerAndCharacter()
        {
            string directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory,"save.json"),"{\"Version\":1,\"Stage\":4,\"Character\":{\"Level\":3,\"Gold\":123,\"Health\":100,\"MaxHealth\":100},\"HealthHistory\":[{\"Day\":\"2026-11-20\",\"RewardedSteps\":2000}],\"Settings\":{\"Language\":\"ja\"}}");
                var save=new JsonSaveService(directory);var d=save.Load();
                Assert.AreEqual(5,d.Version);Assert.AreEqual(123,d.Character.Gold);Assert.AreEqual(4,d.Stage);Assert.AreEqual("ja",d.Settings.Language);
                Assert.AreEqual(2000,d.HealthHistory[0].RewardedSteps);Assert.IsNotNull(d.Inventory);
                d.PendingOfflineGold=100;Assert.IsTrue(save.Save(d));Assert.AreEqual(100,save.Load().PendingOfflineGold);
            }
            finally{Directory.Delete(directory,true);}
        }
    }
}
