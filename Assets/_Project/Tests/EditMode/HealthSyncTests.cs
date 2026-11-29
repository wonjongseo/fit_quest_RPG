using System;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class HealthSyncTests
    {
        [Test] public void AdditionalMetricsWithoutStepsNeverGrantExerciseRewards()
        {
            var data=new GameData();var balance=ScriptableObject.CreateInstance<GameBalance>();
            try {
                var snapshot=new HealthSnapshot{Day="2026-11-22",HasDistance=true,DistanceMeters=3000,HasExercise=true,ExerciseMinutes=30,HasCalories=true,ActiveCalories=200,HasSleep=true,SleepMinutes=420};
                Assert.AreEqual(0,HealthRewards.Apply(data,snapshot,balance));
                Assert.IsEmpty(data.HealthHistory);Assert.AreEqual(0,data.Character.GrowthPoints);
            } finally {UnityEngine.Object.DestroyImmediate(balance);}
        }
        [Test] public void InvalidNativeMetricsAreUnavailableRatherThanDisplayedAsMeasurements()
        {
            var result=HealthResults.Normalize(new HealthSyncResult{State="ready",Days=new[]{null,
                new HealthSnapshot{Day="invalid"},
                new HealthSnapshot{Day="2026-11-22",HasDistance=true,DistanceMeters=double.NaN,HasSleep=true,SleepMinutes=-1,HasExercise=true,ExerciseMinutes=30}}});
            Assert.AreEqual(1,result.Days.Length);Assert.IsFalse(result.Days[0].HasDistance);
            Assert.IsFalse(result.Days[0].HasSleep);Assert.IsTrue(result.Days[0].HasExercise);
            Assert.AreEqual(30,result.Days[0].ExerciseMinutes);
        }
        [Test] public void PermissionRevocationDoesNotErasePaidLedgerOrPayAgain()
        {
            var data=new GameData();var balance=ScriptableObject.CreateInstance<GameBalance>();
            try {
                var day=new HealthSnapshot{Day="2026-11-22",Steps=1000,HasData=true,Authorized=true};
                Assert.AreEqual(100,HealthRewards.Apply(data,day,balance));
                day.Authorized=false;day.Steps=2000;Assert.AreEqual(0,HealthRewards.Apply(data,day,balance));
                day.Authorized=true;Assert.AreEqual(100,HealthRewards.Apply(data,day,balance));
                Assert.AreEqual(0,HealthRewards.Apply(data,day,balance));Assert.AreEqual(200,data.ExerciseExperience);
            } finally {UnityEngine.Object.DestroyImmediate(balance);}
        }
        [Test] public async Task MockAndUnavailableProvidersReportExplicitStates()
        {
            var mock=new MockHealthDataProvider();mock.AddSteps(1234);var result=await mock.ReadAsync(false);
            Assert.AreEqual("ready",result.State);Assert.AreEqual(1234,result.Days[0].Steps);
            var absent=await new UnavailableHealthDataProvider().ReadAsync(false);Assert.AreEqual("unavailable",absent.State);Assert.IsEmpty(absent.Days);
        }
        [Test] public void LateHistoricalRecordsPayOnlyNewAmounts()
        {
            var d=new GameData();var balance=ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                var day=new HealthSnapshot{Day="2026-11-19",Authorized=true,HasData=true,Steps=3000};
                Assert.AreEqual(300,HealthRewards.Apply(d,day,balance));
                day.Steps=3500;Assert.AreEqual(50,HealthRewards.Apply(d,day,balance));
                day.Steps=3000;Assert.AreEqual(0,HealthRewards.Apply(d,day,balance));
                Assert.AreEqual(350,d.ExerciseExperience);Assert.AreEqual(3,d.Character.GrowthPoints);
            }finally{UnityEngine.Object.DestroyImmediate(balance);}
        }
        [Test] public void SavedAggregationOffsetDefinesQuestDayConsistently()
        {
            var d=new GameData{HealthUtcOffsetMinutes=540};
            var utc=new DateTime(2026,11,20,16,0,0,DateTimeKind.Utc);
            Assert.AreEqual("2026-11-21",ProgressionService.Day(d,utc));
        }
    }
}
