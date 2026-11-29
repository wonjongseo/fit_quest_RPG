using System;
using System.Collections.Generic;
namespace FitQuest
{
    [Serializable] public class CharacterData
    {
        public int Level=1; public long Experience;
        public int MaxHealth=100, Health=100, Attack=12, Defense=3;
        public float Agility=1, CriticalRate=.1f;
        public int Stamina=100; public long Gold, Gems, GrowthPoints;
    }
    [Serializable] public class HealthRecord { public string Day; public long RewardedSteps; }
    [Serializable] public class EquipmentData { public string Slot, ItemId; }
    [Serializable] public class ItemData { public string Id, Kind; public int Tier=1; public int Enhancement; }
    [Serializable] public class DailyProgress { public string Day; public int Kills; public List<string> Claimed=new List<string>(); }
    [Serializable] public class RewardEntry { public string Source, Utc; public long Gold, Experience, Growth; }
    [Serializable] public class UserSettings
    {
        public bool SoundEnabled=true; public string Language="ko";
        public bool OnboardingSeen, HealthConsent;
    }
    [Serializable] public class GameData
    {
        public int Version=5;
        public string WalkStartDay,WalkAura="none";public int WalkGoal=1000;
        public string[] RecentWalkClaims=new string[0];
        public List<string> ClaimedWalkDays=new List<string>();
        public string JobId="adventurer"; public int SkillLevel=1;
        public bool AutoSkill=true; public float SkillCooldownRemaining;
        public List<int> ClaimedJourneyStages=new List<int>();
        public CharacterData Character=new CharacterData(); public int Stage=1, Kills;
        public List<EquipmentData> Equipment=new List<EquipmentData>();
        public List<ItemData> Inventory=new List<ItemData>();
        public List<HealthRecord> HealthHistory=new List<HealthRecord>();
        public List<DailyProgress> Days=new List<DailyProgress>();
        public List<RewardEntry> Journal=new List<RewardEntry>();
        public int AttackUpgrade, HealthUpgrade, GrowthAttack, GrowthHealth;
        public int HealthUtcOffsetMinutes=9999;
        public long ExerciseExperience, PendingOfflineGold, OfflineGoldEarned;
        public double PendingOfflineSeconds;
        public string LastPlayedUtc, LastSyncUtc;
        public UserSettings Settings=new UserSettings();
    }
    public class MonsterData { public string Name; public int MaxHealth, Health, Attack, Defense; public bool IsBoss; }
}
