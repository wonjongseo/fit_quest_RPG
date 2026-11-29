using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class WalkingJourneyTests
    {
        private GameBalance balance;private string directory;
        [SetUp] public void Setup(){balance=ScriptableObject.CreateInstance<GameBalance>();directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());}
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(balance);if(Directory.Exists(directory))Directory.Delete(directory,true);}
        private GameData Ready(string day="2026-11-24")
        {var d=new GameData{WalkStartDay="2026-11-22",WalkGoal=500};d.HealthHistory.Add(new HealthRecord{Day=day,RewardedSteps=500});return d;}
        [Test] public void SelectedGoalRequiresRealPaidStepsAndCanBeClaimedOnlyOnce()
        {
            var d=Ready();Assert.IsFalse(WalkingJourney.CanClaim(d,"2026-11-21"));Assert.IsTrue(WalkingJourney.CanClaim(d,"2026-11-24"));
            Assert.IsTrue(WalkingJourney.Claim(d,balance,"2026-11-24"));long gold=d.Character.Gold;long growth=d.Character.GrowthPoints;
            Assert.IsFalse(WalkingJourney.Claim(d,balance,"2026-11-24"));Assert.AreEqual(gold,d.Character.Gold);Assert.AreEqual(growth,d.Character.GrowthPoints);Assert.AreEqual(100,gold);Assert.AreEqual(1,growth);
            Assert.IsFalse(WalkingJourney.SetGoal(d,0));Assert.IsTrue(WalkingJourney.SetGoal(d,2000));Assert.IsFalse(WalkingJourney.CanClaim(d,"2026-11-24"));
        }
        [Test] public void SevenWalkRewardsSurviveRestDaysAndUnlockAura()
        {
            var d=Ready();for(int index=0;index<7;index++)
            {string day=new DateTime(2026,11,24).AddDays(index*2).ToString("yyyy-MM-dd");
             d.HealthHistory.Add(new HealthRecord{Day=day,RewardedSteps=500});Assert.IsTrue(WalkingJourney.Claim(d,balance,day));}
            Assert.AreEqual(7,d.ClaimedWalkDays.Count);Assert.AreEqual("dawn",d.WalkAura);Assert.AreEqual(7,d.RecentWalkClaims.Length);
            Assert.AreEqual(4,d.Character.GrowthPoints);Assert.AreEqual(1850,d.Character.Gold);
            Assert.IsTrue(WalkingJourney.SelectAura(d,"lantern"));Assert.IsFalse(WalkingJourney.SelectAura(d,"locked"));
        }
        [Test] public void FirstWalkGrantsDeterministicEquipmentAndSavesDailyClaimTogether()
        {
            var d=Ready();var save=new JsonSaveService(directory);Assert.IsTrue(WalkingJourney.Claim(d,balance,"2026-11-24"));Assert.IsTrue(save.Save(d));
            var loaded=save.Load();Assert.AreEqual(1,loaded.Inventory.Count);Assert.AreEqual("weapon_1",loaded.Inventory[0].Id);
            Assert.IsFalse(WalkingJourney.Claim(loaded,balance,"2026-11-24"));Assert.AreEqual("2026-11-24",loaded.ClaimedWalkDays[0]);
        }
        [Test] public void VersionFourMigrationPreservesOlderJourneyAndHealthLedger()
        {
            Directory.CreateDirectory(directory);var old=new GameData{Version=4,Stage=15,JobId="ranger",SkillLevel=5};
            old.HealthHistory.Add(new HealthRecord{Day="2026-11-24",RewardedSteps=1234});old.Character.Gold=543;
            File.WriteAllText(Path.Combine(directory,"save.json"),JsonUtility.ToJson(old));var loaded=new JsonSaveService(directory).Load();
            Assert.AreEqual(5,loaded.Version);Assert.AreEqual(0,loaded.RecentWalkClaims.Length);Assert.AreEqual(15,loaded.Stage);Assert.AreEqual("ranger",loaded.JobId);Assert.AreEqual(5,loaded.SkillLevel);
            Assert.AreEqual(1234,loaded.HealthHistory[0].RewardedSteps);Assert.AreEqual(543,loaded.Character.Gold);Assert.IsEmpty(loaded.ClaimedWalkDays);
        }
    }
}
