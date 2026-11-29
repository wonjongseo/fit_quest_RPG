using System;
using System.Linq;
namespace FitQuest {
 [Serializable] public class HealthSnapshot {
  public string Day; public bool Authorized, HasData; public long Steps;
  public bool HasDistance, HasExercise, HasCalories, HasSleep;
  public double DistanceMeters, ExerciseMinutes, ActiveCalories, SleepMinutes;
 }
 [Serializable] public class HealthSyncResult { public string State; public HealthSnapshot[] Days; }
 public interface IHealthDataProvider { System.Threading.Tasks.Task<HealthSyncResult> ReadAsync(bool requestPermission); }
 // Editor에서만 선택하는 집계 데이터 공급자. 실제 기기에는 가상 보상을 지급하지 않는다.
 public class MockHealthDataProvider : IHealthDataProvider {
  private readonly Func<string> currentDay; private string day; private long steps; public bool Authorized=true;
  public MockHealthDataProvider(long initialSteps=0,Func<string> currentDay=null){this.currentDay=currentDay??(()=>DateTime.Now.ToString("yyyy-MM-dd"));RefreshDay();steps=Math.Max(0,initialSteps);}
  public void AddSteps(long value) { RefreshDay(); steps+=Math.Max(0,value); }
  private void RefreshDay() { string current=currentDay(); if(day!=current){day=current;steps=0;} }
  public System.Threading.Tasks.Task<HealthSyncResult> ReadAsync(bool requestPermission)=>System.Threading.Tasks.Task.FromResult(new HealthSyncResult{State=Authorized?"ready":"denied",Days=new[]{ReadToday()}});
  public HealthSnapshot ReadToday(){RefreshDay();return new HealthSnapshot{Day=day,Steps=steps,Authorized=Authorized,HasData=steps>0};}
 }
 public class UnavailableHealthDataProvider : IHealthDataProvider {
  public System.Threading.Tasks.Task<HealthSyncResult> ReadAsync(bool requestPermission)=>System.Threading.Tasks.Task.FromResult(new HealthSyncResult{State="unavailable",Days=new HealthSnapshot[0]});
 }
 public static class HealthResults {
  // 네이티브 콜백을 신뢰 경계에서 검사한다. 없는 항목을 0으로 측정한 것처럼 표시하지 않는다.
  public static HealthSyncResult Normalize(HealthSyncResult result) {
   if(result==null)return new HealthSyncResult{State="error",Days=new HealthSnapshot[0]};
   result.Days=(result.Days??new HealthSnapshot[0]).Where(x=>x!=null&&ValidDay(x.Day)).ToArray();
   foreach(var day in result.Days) {
    if(day.Steps<0){day.HasData=false;day.Authorized=false;day.Steps=0;}
    day.HasDistance&=ValidValue(day.DistanceMeters);day.HasExercise&=ValidValue(day.ExerciseMinutes);
    day.HasCalories&=ValidValue(day.ActiveCalories);day.HasSleep&=ValidValue(day.SleepMinutes);
   }
   return result;
  }
  public static bool ValidDay(string day)=>DateTime.TryParseExact(day,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _);
  private static bool ValidValue(double value)=>!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=0;
 }
 public static class HealthRewards {
  // 날짜별 누적 집계의 최고 지급값을 유지한다. 감소/재조회/재시작에도 재지급하지 않는다.
  public static long Apply(GameData data, HealthSnapshot snapshot, GameBalance balance) {
   if(snapshot==null || !snapshot.Authorized || !snapshot.HasData || snapshot.Steps<0 || !HealthResults.ValidDay(snapshot.Day)) return 0;
   var record=data.HealthHistory.FirstOrDefault(x=>x.Day==snapshot.Day);
   if(record==null){record=new HealthRecord{Day=snapshot.Day};data.HealthHistory.Add(record);}
   long previous=record.RewardedSteps, current=Math.Max(previous,snapshot.Steps);
   long xp=current/balance.StepsPerExperience-previous/balance.StepsPerExperience;
   long growth=current/balance.StepsPerGrowthPoint-previous/balance.StepsPerGrowthPoint;
   data.Character.GrowthPoints+=growth;
   record.RewardedSteps=current;data.ExerciseExperience+=xp;ProgressionService.AddExperience(data,balance,xp);if(xp>0||growth>0)ProgressionService.Record(data,"exercise",0,xp,growth);return xp;
  }
 }
}
