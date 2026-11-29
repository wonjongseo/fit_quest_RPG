using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests {
 public class GameTests {
  private GameBalance balance;
  [SetUp] public void Setup(){balance=ScriptableObject.CreateInstance<GameBalance>();}
  [TearDown] public void Teardown(){UnityEngine.Object.DestroyImmediate(balance);}
  private HealthSnapshot Snapshot(long steps,string day="2026-11-19")=>new HealthSnapshot{Day=day,Steps=steps,Authorized=true,HasData=true};
  [Test] public void RepeatedAndReducedTotalsNeverPayTwice(){var d=new GameData();Assert.AreEqual(100,HealthRewards.Apply(d,Snapshot(1000),balance));Assert.AreEqual(0,HealthRewards.Apply(d,Snapshot(1000),balance));Assert.AreEqual(0,HealthRewards.Apply(d,Snapshot(500),balance));Assert.AreEqual(50,HealthRewards.Apply(d,Snapshot(1500),balance));Assert.AreEqual(1,d.Character.GrowthPoints);}
  [Test] public void SmallIncrementsPreserveRemainder(){var d=new GameData();HealthRewards.Apply(d,Snapshot(9),balance);Assert.AreEqual(1,HealthRewards.Apply(d,Snapshot(10),balance));}
  [Test] public void DeniedOrAbsentDataGiveNoRewards(){var d=new GameData();var s=Snapshot(1000);s.Authorized=false;Assert.AreEqual(0,HealthRewards.Apply(d,s,balance));s.Authorized=true;s.HasData=false;Assert.AreEqual(0,HealthRewards.Apply(d,s,balance));Assert.IsEmpty(d.HealthHistory);}
  [Test] public void NewDayPaysSeparately(){var d=new GameData();HealthRewards.Apply(d,Snapshot(1000),balance);Assert.AreEqual(100,HealthRewards.Apply(d,Snapshot(1000,"2026-11-20"),balance));}
  [Test] public void ExperienceLevelsMultipleTimes(){var c=new CharacterData();balance.AddExperience(c,125);Assert.AreEqual(3,c.Level);Assert.AreEqual(0,c.Experience);Assert.AreEqual(130,c.MaxHealth);}
  [Test] public void DamageHasFloorAndCritical(){Assert.AreEqual(1,BattleService.Damage(1,100,false,2));Assert.AreEqual(20,BattleService.Damage(12,2,true,2));}
  [Test] public void KillsProgressThroughBoss(){var d=new GameData();d.Character.Attack=10000;var b=new BattleService(d,balance,1);for(int i=0;i<4;i++)b.Tick(1);Assert.IsTrue(b.Monster.IsBoss);b.Tick(1);Assert.AreEqual(2,d.Stage);Assert.AreEqual(0,d.Kills);Assert.Greater(d.Character.Gold,0);}
  [Test] public void DefeatResetsEncounter(){var d=new GameData();d.Character.Health=1;d.Character.Attack=1;var b=new BattleService(d,balance,1);b.Tick(1.6f);Assert.AreEqual(0,d.Character.Health);Assert.Greater(b.RecoveryRemaining,0);b.Tick(balance.RecoverySeconds);Assert.AreEqual(d.Character.MaxHealth,d.Character.Health);}
  [Test] public void SaveRoundTripPreservesDedupAndBackupRecovers(){string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());try{var store=new JsonSaveService(dir);var d=new GameData();HealthRewards.Apply(d,Snapshot(1000),balance);Assert.IsTrue(store.Save(d));Assert.AreEqual(0,HealthRewards.Apply(store.Load(),Snapshot(1000),balance));d.Character.Gold=99;Assert.IsTrue(store.Save(d));File.WriteAllText(Path.Combine(dir,"save.json"),"broken");Assert.AreEqual(100,store.Load().ExerciseExperience);Assert.AreEqual(0,store.Load().Character.Gold);}finally{Directory.Delete(dir,true);}}
  [Test] public void FutureVersionIsNotOverwritten(){string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());try{var store=new JsonSaveService(dir);var d=new GameData{Version=99};File.WriteAllText(Path.Combine(dir,"save.json"),JsonUtility.ToJson(d));Assert.Throws<NotSupportedException>(()=>store.Load());Assert.IsFalse(store.Save(new GameData()));}finally{Directory.Delete(dir,true);}}
 }
}
