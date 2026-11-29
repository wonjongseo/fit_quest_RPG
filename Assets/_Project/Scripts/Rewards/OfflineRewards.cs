using System;
using System.Globalization;
namespace FitQuest
{
    public static class OfflineRewards
    {
        public static long Accrue(GameData data,GameBalance balance,DateTime now)
        {
            if(!DateTime.TryParse(data.LastPlayedUtc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var last))
            {data.LastPlayedUtc=now.ToString("O");return 0;}
            last=last.ToUniversalTime();if(now<=last)return 0;
            double elapsed=(now-last).TotalSeconds;
            double seconds=Math.Min(Math.Max(0,balance.MaxOfflineHours*3600-data.PendingOfflineSeconds),elapsed);
            long minutesBefore=(long)(data.PendingOfflineSeconds/60);
            data.PendingOfflineSeconds+=seconds;
            long gold=((long)(data.PendingOfflineSeconds/60)-minutesBefore)*balance.OfflineGoldPerMinute;
            data.PendingOfflineGold+=gold;data.LastPlayedUtc=now.ToString("O");return gold;
        }
        public static long Claim(GameData data)
        {
            long gold=data.PendingOfflineGold;if(gold<=0)return 0;
            data.Character.Gold+=gold;data.OfflineGoldEarned+=gold;
            data.PendingOfflineGold=0;data.PendingOfflineSeconds=0;
            ProgressionService.Record(data,"offline",gold,0,0);return gold;
        }
    }
}
