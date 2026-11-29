using System;
using System.Linq;
namespace FitQuest
{
    public static class ProgressionService
    {
        public static void AddExperience(GameData data,GameBalance balance,long amount)
        {
            int level=data.Character.Level;balance.AddExperience(data.Character,amount);
            if(data.Character.Level>level)data.Character.Health=MaxHealth(data,balance);
        }
        public static string Day(GameData data,DateTime utc) => utc.AddMinutes(data.HealthUtcOffsetMinutes==9999?0:data.HealthUtcOffsetMinutes).ToString("yyyy-MM-dd");
        public static DailyProgress Daily(GameData data,string day)
        {
            var value=data.Days.FirstOrDefault(x=>x.Day==day);
            if(value==null){value=new DailyProgress{Day=day};data.Days.Add(value);}return value;
        }
        public static long Steps(GameData data,string day)=>data.HealthHistory.FirstOrDefault(x=>x.Day==day)?.RewardedSteps??0;
        public static long UpgradeCost(GameData data,GameBalance balance,bool attack)=>balance.UpgradeBaseCost+(long)(attack?data.AttackUpgrade:data.HealthUpgrade)*balance.UpgradeCostStep;
        public static int EquipmentTier(GameData data,string kind)
        {
            var slot=data.Equipment.FirstOrDefault(x=>x.Slot==kind);
            return data.Inventory.FirstOrDefault(x=>x.Id==slot?.ItemId)?.Tier??0;
        }
        public static int Attack(GameData d,GameBalance b)=>d.Character.Attack+d.AttackUpgrade*b.AttackPerUpgrade+d.GrowthAttack*b.GrowthAttackBonus+AdventureProgression.EquipmentBonus(d,b,"weapon")+(AdventureProgression.Job(d,b)?.AttackBonus??0);
        public static int MaxHealth(GameData d,GameBalance b)=>d.Character.MaxHealth+d.HealthUpgrade*b.HealthPerUpgrade+d.GrowthHealth*b.GrowthHealthBonus+AdventureProgression.EquipmentBonus(d,b,"armor");
        public static bool Upgrade(GameData d,GameBalance b,bool attack,bool growth)
        {
            long cost=growth?1:UpgradeCost(d,b,attack);
            if((growth?d.Character.GrowthPoints:d.Character.Gold)<cost)return false;
            if(growth){d.Character.GrowthPoints-=cost;if(attack)d.GrowthAttack++;else d.GrowthHealth++;}
            else{d.Character.Gold-=cost;if(attack)d.AttackUpgrade++;else d.HealthUpgrade++;}
            if(!attack)d.Character.Health=MaxHealth(d,b);
            return true;
        }
        public static bool Equip(GameData d,string id,GameBalance balance)
        {
            var item=d.Inventory.FirstOrDefault(x=>x.Id==id);if(item==null)return false;
            var equipped=d.Equipment.FirstOrDefault(x=>x.Slot==item.Kind);
            if(equipped==null){equipped=new EquipmentData{Slot=item.Kind};d.Equipment.Add(equipped);}
            // 장비 변경은 회복 효과가 없다. 낮아진 최대 체력만 적용하며 사망 상태를 유지한다.
            equipped.ItemId=id;
            d.Character.Health=Math.Min(d.Character.Health,MaxHealth(d,balance));
            return true;
        }
        public static void Drop(GameData d,int clearedStage,GameBalance balance)
        {
            string kind=clearedStage%2==1?"weapon":"armor";int tier=1+(clearedStage-1)/4;
            string id=kind+"_"+tier;
            if(d.Inventory.Any(x=>x.Id==id)){d.Character.Gold+=30*tier;return;}
            d.Inventory.Add(new ItemData{Id=id,Kind=kind,Tier=tier});
            if(!d.Equipment.Any(x=>x.Slot==kind))Equip(d,id,balance);
        }
        public static bool ClaimQuest(GameData d,GameBalance b,string day,string quest)
        {
            var daily=Daily(d,day);if(daily.Claimed.Contains(quest))return false;
            long gold=0,growth=0;
            if(quest=="walk"&&Steps(d,day)>=b.QuestStepTarget)gold=150;
            else if(quest=="journey"&&Steps(d,day)>=b.DailyStepTarget)growth=2;
            else if(quest=="hunt"&&daily.Kills>=b.QuestKillTarget)gold=200;
            else return false;
            daily.Claimed.Add(quest);d.Character.Gold+=gold;d.Character.GrowthPoints+=growth;
            Record(d,"quest",gold,0,growth);return true;
        }
        public static void Record(GameData d,string source,long gold,long xp,long growth)
        {
            d.Journal.Insert(0,new RewardEntry{Source=source,Utc=DateTime.UtcNow.ToString("O"),Gold=gold,Experience=xp,Growth=growth});
            if(d.Journal.Count>30)d.Journal.RemoveAt(d.Journal.Count-1);
        }
    }
}
