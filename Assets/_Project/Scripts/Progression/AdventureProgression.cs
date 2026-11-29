using System;
using System.Linq;
namespace FitQuest
{
    [Serializable] public class JobDefinition
    {
        public string Id; public int AttackBonus,DefenseBonus;
        public float SpeedMultiplier=1,SkillMultiplier=2,HealFraction,SkillCooldown=10;
    }
    [Serializable] public class RegionDefinition
    {
        public string Id; public int FirstStage=1,HeavyEvery=3;
        public float HealthMultiplier=1,AttackMultiplier=1,HeavyMultiplier=1.6f;
    }
    public static class AdventureProgression
    {
        public static JobDefinition Job(GameData data,GameBalance balance)=>balance.Jobs.FirstOrDefault(x=>x.Id==data.JobId);
        public static RegionDefinition Region(int stage,GameBalance balance)=>balance.Regions.Where(x=>x.FirstStage<=stage).OrderByDescending(x=>x.FirstStage).First();
        public static bool SelectJob(GameData data,GameBalance balance,string id)
        {
            if(data.Character.Level<balance.JobUnlockLevel||!balance.Jobs.Any(x=>x.Id==id)||data.JobId==id)return false;
            data.JobId=id;
            // 직업 변경은 회복이나 스킬 재사용 대기시간 초기화를 제공하지 않는다.
            data.Character.Health=Math.Min(data.Character.Health,ProgressionService.MaxHealth(data,balance));return true;
        }
        public static long SkillUpgradeCost(GameData data)=>data.SkillLevel;
        public static bool UpgradeSkill(GameData data,GameBalance balance)
        {
            long cost=SkillUpgradeCost(data);
            if(Job(data,balance)==null||data.SkillLevel>=balance.MaxSkillLevel||data.Character.GrowthPoints<cost)return false;
            data.Character.GrowthPoints-=cost;data.SkillLevel++;return true;
        }
        public static long EnhanceCost(ItemData item,GameBalance balance)=>(long)balance.EnhanceBaseCost*(item.Tier+item.Enhancement);
        public static bool Enhance(GameData data,GameBalance balance,string id)
        {
            var item=data.Inventory.FirstOrDefault(x=>x.Id==id);
            if(item==null||item.Enhancement>=balance.MaxEnhancement)return false;
            long cost=EnhanceCost(item,balance);if(data.Character.Gold<cost)return false;
            data.Character.Gold-=cost;item.Enhancement++;return true;
        }
        public static int EquipmentBonus(GameData data,GameBalance balance,string kind)
        {
            var slot=data.Equipment.FirstOrDefault(x=>x.Slot==kind);
            var item=data.Inventory.FirstOrDefault(x=>x.Id==slot?.ItemId);
            return item==null?0:item.Tier*(kind=="weapon"?5:25)+item.Enhancement*(kind=="weapon"?balance.EnhanceAttack:balance.EnhanceHealth);
        }
        public static int Defense(GameData data,GameBalance balance)=>data.Character.Defense+(Job(data,balance)?.DefenseBonus??0);
        public static float Agility(GameData data,GameBalance balance)=>data.Character.Agility*(Job(data,balance)?.SpeedMultiplier??1);
    }
}
