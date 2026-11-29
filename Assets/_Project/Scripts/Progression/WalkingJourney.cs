using System;
using System.Linq;
namespace FitQuest
{
    public sealed class ActivityReceipt
    {
        public long Experience,Growth;public int Levels,Attack,MaxHealth;
    }
    public static class WalkingJourney
    {
        public static int Goal(GameData data)=>data.WalkGoal;
        public static bool CanClaim(GameData data,string day)=>HealthResults.ValidDay(day)&&
            string.CompareOrdinal(day,data.WalkStartDay)>=0&&!data.ClaimedWalkDays.Contains(day)&&ProgressionService.Steps(data,day)>=Goal(data);
        public static bool Claim(GameData data,GameBalance balance,string day)
        {
            if(!CanClaim(data,day)||balance.WalkJourneyGold==null||balance.WalkJourneyGold.Length==0)return false;
            if(string.IsNullOrEmpty(data.WalkStartDay))data.WalkStartDay=day;
            data.ClaimedWalkDays.Add(day);int count=data.ClaimedWalkDays.Count;
            var recent=(data.RecentWalkClaims??new string[0]).Where(x=>!string.IsNullOrEmpty(x)).ToList();recent.Add(day);if(recent.Count>7)recent.RemoveAt(0);data.RecentWalkClaims=recent.ToArray();
            long gold=count<=balance.WalkJourneyGold.Length?balance.WalkJourneyGold[count-1]:balance.WalkDailyGold;
            data.Character.Gold+=gold;data.Character.GrowthPoints+=balance.WalkGrowthReward;
            // 첫 산책 장비는 확정 지급한다. 이미 소유했다면 추가 성장 포인트를 지급한다.
            if(count==1&&!data.Inventory.Any(x=>x.Id=="weapon_1"))ProgressionService.Drop(data,1,balance);
            if(count==3)data.WalkAura="lantern";
            if(count==7)data.WalkAura="dawn";
            ProgressionService.Record(data,"walk",gold,0,balance.WalkGrowthReward);return true;
        }
        public static bool SetGoal(GameData data,int goal)
        {
            if(goal!=500&&goal!=1000&&goal!=2000)return false;data.WalkGoal=goal;return true;
        }
        public static bool SelectAura(GameData data,string aura)
        {
            if(aura!="none"&&!(aura=="lantern"&&data.ClaimedWalkDays.Count>=3)&&!(aura=="dawn"&&data.ClaimedWalkDays.Count>=7))return false;
            data.WalkAura=aura;return true;
        }
    }
}
