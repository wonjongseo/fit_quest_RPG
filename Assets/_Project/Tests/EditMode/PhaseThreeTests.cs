using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class PhaseThreeTests
    {
        private GameBalance balance;private string directory;
        [SetUp] public void Setup(){balance=ScriptableObject.CreateInstance<GameBalance>();directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());}
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(balance);if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [Test] public void JobUnlockAndSwitchPreserveHealthAndCooldown()
        {
            var d=new GameData();Assert.IsFalse(AdventureProgression.SelectJob(d,balance,"warrior"));
            d.Character.Level=3;d.Character.Health=1;d.SkillCooldownRemaining=8;
            Assert.IsTrue(AdventureProgression.SelectJob(d,balance,"warrior"));
            Assert.AreEqual(d.Character.Attack+5,ProgressionService.Attack(d,balance));
            Assert.IsTrue(AdventureProgression.SelectJob(d,balance,"guardian"));
            Assert.AreEqual(1,d.Character.Health);Assert.AreEqual(8,d.SkillCooldownRemaining);
            Assert.AreEqual(d.Character.Defense+6,AdventureProgression.Defense(d,balance));
            Assert.IsFalse(AdventureProgression.SelectJob(d,balance,"invalid"));
        }
        [Test] public void SkillKillPaysOneRewardAndCooldownSurvivesReload()
        {
            var d=new GameData{JobId="warrior"};d.Character.Level=3;d.Character.Attack=10000;
            var battle=new BattleService(d,balance,1);int count=0;battle.SkillUsed+=id=>count++;
            battle.Tick(.01f);Assert.AreEqual(1,count);Assert.AreEqual(1,d.Kills);Assert.AreEqual(balance.KillGold,d.Character.Gold);
            var save=new JsonSaveService(directory);Assert.IsTrue(save.Save(d));var loaded=save.Load();
            var restored=new BattleService(loaded,balance,1);restored.SkillUsed+=id=>count++;
            restored.Tick(.01f);Assert.AreEqual(1,count);Assert.Greater(loaded.SkillCooldownRemaining,0);
        }
        [Test] public void DisabledAndDeadCharactersCannotCastSkills()
        {
            var d=new GameData{JobId="guardian",AutoSkill=false};d.Character.Level=3;d.Character.Health=0;
            var battle=new BattleService(d,balance,1);int count=0;battle.SkillUsed+=id=>count++;
            battle.Tick(1);Assert.AreEqual(0,d.Character.Health);Assert.AreEqual(0,count);
            battle.Tick(balance.RecoverySeconds);battle.Tick(.1f);Assert.AreEqual(0,count);
            d.AutoSkill=true;d.Character.Health=1;battle.Tick(.1f);Assert.AreEqual(1,count);
            Assert.Greater(d.Character.Health,1);Assert.LessOrEqual(d.Character.Health,ProgressionService.MaxHealth(d,balance));
        }
        [Test] public void SkillAndEquipmentUpgradesConsumeCurrencyAndRespectCaps()
        {
            var d=new GameData{JobId="ranger"};d.Character.Level=3;d.Character.GrowthPoints=1;
            Assert.IsTrue(AdventureProgression.UpgradeSkill(d,balance));Assert.AreEqual(2,d.SkillLevel);
            Assert.AreEqual(0,d.Character.GrowthPoints);Assert.IsFalse(AdventureProgression.UpgradeSkill(d,balance));
            d.SkillLevel=balance.MaxSkillLevel;d.Character.GrowthPoints=100;Assert.IsFalse(AdventureProgression.UpgradeSkill(d,balance));
            ProgressionService.Drop(d,1,balance);d.Character.Gold=balance.EnhanceBaseCost;
            int attack=ProgressionService.Attack(d,balance);
            Assert.IsTrue(AdventureProgression.Enhance(d,balance,"weapon_1"));Assert.AreEqual(0,d.Character.Gold);
            Assert.AreEqual(attack+balance.EnhanceAttack,ProgressionService.Attack(d,balance));
            Assert.IsFalse(AdventureProgression.Enhance(d,balance,"weapon_1"));
            d.Inventory[0].Enhancement=balance.MaxEnhancement;d.Character.Gold=100000;
            Assert.IsFalse(AdventureProgression.Enhance(d,balance,"weapon_1"));
        }
        [TestCase(1,"forest",3)][TestCase(6,"ruins",2)][TestCase(11,"frost",3)][TestCase(16,"volcano",2)]
        public void RegionsUseTheirConfiguredBossPatterns(int stage,string region,int heavyEvery)
        {
            var d=new GameData{Stage=stage,Kills=balance.MonstersPerStage-1};
            var battle=new BattleService(d,balance,1);
            Assert.AreEqual(region,battle.Region.Id);Assert.IsTrue(battle.Monster.IsBoss);
            Assert.AreEqual(heavyEvery,battle.Region.HeavyEvery);Assert.AreEqual("monster_"+region+"_boss",battle.Monster.Name);
        }
        [Test] public void VersionThreeMigrationPreservesRewardsAndAddsSafeDefaults()
        {
            Directory.CreateDirectory(directory);var old=new GameData{Version=3,Stage=8};old.Character.Gold=123;
            old.HealthHistory.Add(new HealthRecord{Day="2026-11-21",RewardedSteps=4000});
            File.WriteAllText(Path.Combine(directory,"save.json"),JsonUtility.ToJson(old));
            var save=new JsonSaveService(directory);var d=save.Load();Assert.AreEqual(5,d.Version);
            Assert.AreEqual("adventurer",d.JobId);Assert.AreEqual(1,d.SkillLevel);Assert.IsTrue(d.AutoSkill);
            Assert.AreEqual(123,d.Character.Gold);Assert.AreEqual(4000,d.HealthHistory[0].RewardedSteps);Assert.AreEqual(8,d.Stage);
        }
        [Test] public void VersionFourBackupRestoresJobGearAndSkillTogether()
        {
            var d=new GameData{JobId="guardian",SkillLevel=4,SkillCooldownRemaining=7,AutoSkill=false};
            ProgressionService.Drop(d,2,balance);d.Inventory[0].Enhancement=3;
            var save=new JsonSaveService(directory);Assert.IsTrue(save.Save(d));d.Character.Gold=10;Assert.IsTrue(save.Save(d));
            File.WriteAllText(Path.Combine(directory,"save.json"),"broken");var restored=save.Load();
            Assert.AreEqual("guardian",restored.JobId);Assert.AreEqual(4,restored.SkillLevel);Assert.AreEqual(7,restored.SkillCooldownRemaining);
            Assert.IsFalse(restored.AutoSkill);Assert.AreEqual(3,restored.Inventory[0].Enhancement);Assert.AreEqual(0,restored.Character.Gold);
            restored.SkillCooldownRemaining=float.NaN;Assert.IsFalse(save.Save(restored));
        }
    }
}
