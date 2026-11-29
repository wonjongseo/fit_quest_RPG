using System;
using System.Linq;
namespace FitQuest
{
    /// <summary>스테이지 목표의 최초 달성 보상. 운동 보상과 독립적으로 저장한다.</summary>
    public static class JourneyService
    {
        public static int NextIndex(GameData data,GameBalance balance)
        {
            for(int i=0;i<balance.JourneyStages.Length;i++)
                if(!data.ClaimedJourneyStages.Contains(balance.JourneyStages[i]))return i;
            return -1;
        }
        public static bool CanClaim(GameData data,int stage)=>data.Stage>stage&&!data.ClaimedJourneyStages.Contains(stage);
        public static bool Claim(GameData data,GameBalance balance,int stage)
        {
            int index=Array.IndexOf(balance.JourneyStages,stage);
            if(index<0||index>=balance.JourneyGold.Length||!CanClaim(data,stage))return false;
            data.ClaimedJourneyStages.Add(stage);long gold=Math.Max(0,balance.JourneyGold[index]);
            data.Character.Gold+=gold;ProgressionService.Record(data,"journey",gold,0,0);return true;
        }
    }
}
