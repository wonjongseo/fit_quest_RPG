using UnityEngine;
namespace FitQuest {
 [CreateAssetMenu(menuName="FitQuest/Game Balance")]
 public class GameBalance : ScriptableObject {
  [Min(1)] public int BaseExperience=50, ExperiencePerLevel=25, HealthPerLevel=15, AttackPerLevel=3;
  [Min(1)] public int StepsPerExperience=10, StepsPerGrowthPoint=1000, MonstersPerStage=5;
  [Min(0.1f)] public float PlayerAttackSeconds=1, MonsterAttackSeconds=1.5f, CriticalMultiplier=1.75f;
  [Min(1)] public int MonsterHealth=35, MonsterAttack=6, KillExperience=2, KillGold=8;
  [Min(1)] public int UpgradeBaseCost=60, UpgradeCostStep=40, AttackPerUpgrade=3, HealthPerUpgrade=20;
  [Min(1)] public int GrowthAttackBonus=4, GrowthHealthBonus=25, MaxOfflineHours=8, OfflineGoldPerMinute=2;
  [Min(1)] public int DailyStepTarget=6000, QuestStepTarget=3000, QuestKillTarget=20;
  [Min(1)] public float RecoverySeconds=5;
  [Min(1)] public int JobUnlockLevel=3,MaxSkillLevel=10,MaxEnhancement=10,EnhanceBaseCost=60,EnhanceAttack=2,EnhanceHealth=10;
  [Min(0)] public float SkillPowerPerLevel=.15f;
  public JobDefinition[] Jobs={
   new JobDefinition{Id="warrior",AttackBonus=5,SkillMultiplier=2.5f,SkillCooldown=10},
   new JobDefinition{Id="ranger",SpeedMultiplier=1.25f,SkillMultiplier=2,SkillCooldown=8},
   new JobDefinition{Id="guardian",DefenseBonus=6,SkillMultiplier=1.5f,HealFraction=.15f,SkillCooldown=12}};
  public RegionDefinition[] Regions={
   new RegionDefinition{Id="forest",FirstStage=1},
   new RegionDefinition{Id="ruins",FirstStage=6,HealthMultiplier=1.15f,HeavyEvery=2,HeavyMultiplier=1.5f},
   new RegionDefinition{Id="frost",FirstStage=11,HealthMultiplier=1.25f,AttackMultiplier=1.1f,HeavyEvery=3,HeavyMultiplier=2},
   new RegionDefinition{Id="volcano",FirstStage=16,HealthMultiplier=1.4f,AttackMultiplier=1.2f,HeavyEvery=2,HeavyMultiplier=1.8f}};
  public int[] WalkJourneyGold={100,150,200,250,300,350,500};
  [Min(1)] public int WalkDailyGold=100,WalkGrowthReward=1;
  public int[] JourneyStages={1,3,5,10,20};
  public int[] JourneyGold={80,150,250,500,1000};
  public long RequiredExperience(int level)=>BaseExperience+(long)(level-1)*ExperiencePerLevel;
  public void AddExperience(CharacterData c,long amount) {
   c.Experience+=System.Math.Max(0,amount);
   while(c.Experience>=RequiredExperience(c.Level)) { c.Experience-=RequiredExperience(c.Level);c.Level++;c.MaxHealth+=HealthPerLevel;c.Health=c.MaxHealth;c.Attack+=AttackPerLevel;c.Defense++; }
  }
 }
}
