using System;
namespace FitQuest
{
    public class BattleService
    {
        private readonly GameData data;private readonly GameBalance balance;private readonly Random random;
        private float playerClock,monsterClock;private int enemyAttacks;
        public MonsterData Monster {get;private set;}
        /// <summary>화면에서 영웅이 적의 공격 거리 안에 있는지 나타낸다.</summary>
        public bool PlayerInRange {get;private set;}=true;
        public RegionDefinition Region=>AdventureProgression.Region(data.Stage,balance);
        public float RecoveryRemaining {get;private set;}
        private float dodgeRemaining;private float dodgeCooldown;
        public float DodgeCooldownRemaining=>dodgeCooldown;
        public event Action<bool> DodgeChanged;
        public event Action<bool> DodgeResolved;
        public event Action PlayerDefeated;public event Action<string> SkillUsed;public event Action<bool,int,bool> AttackStarted;
        public float PlayerAttackProgress=>Math.Min(1,playerClock/(balance.PlayerAttackSeconds/Math.Max(.1f,AdventureProgression.Agility(data,balance))));
        public bool HeavyAttackPending=>Monster.IsBoss&&(enemyAttacks+1)%Region.HeavyEvery==0;
        public float MonsterAttackProgress=>Math.Min(1,monsterClock/balance.MonsterAttackSeconds);
        public event Action<bool,int,bool> Hit;public event Action Defeated;
        public BattleService(GameData data,GameBalance balance,int seed=0)
        {
            this.data=data;this.balance=balance;random=seed==0?new Random():new Random(seed);
            Spawn();if(data.Character.Health==0)RecoveryRemaining=balance.RecoverySeconds;
        }
        private void Spawn()
        {
            bool boss=data.Kills>=balance.MonstersPerStage-1;
            int hp=(int)Math.Round((balance.MonsterHealth+(data.Stage-1)*12)*(boss?3:1)*Region.HealthMultiplier);
            Monster=new MonsterData{Name="monster_"+Region.Id+(boss?"_boss":""),IsBoss=boss,MaxHealth=hp,Health=hp,
                Attack=(int)Math.Round((balance.MonsterAttack+data.Stage*2)*Region.AttackMultiplier),Defense=data.Stage};
            playerClock=monsterClock=0;enemyAttacks=0;
        }
        public static int Damage(int attack,int defense,bool critical,float multiplier)=>Math.Max(1,(int)Math.Round(Math.Max(1,attack-defense)*(critical?multiplier:1)));
        public bool TryDodge()
        {
            if(RecoveryRemaining>0||dodgeCooldown>0)return false;
            dodgeRemaining=1f;dodgeCooldown=1.8f;DodgeChanged?.Invoke(true);return true;
        }
        public void SetPlayerInRange(bool inRange)
        {
            PlayerInRange=inRange;
            if(!inRange)playerClock=0;
        }
        private bool PlayerHit(int damage,bool critical)
        {
            Monster.Health=Math.Max(0,Monster.Health-damage);Hit?.Invoke(true,damage,critical);
            if(Monster.Health>0)return false;
            data.Character.Gold+=balance.KillGold*data.Stage*(Monster.IsBoss?3:1);
            ProgressionService.AddExperience(data,balance,balance.KillExperience*Math.Min(data.Stage,20));
            ProgressionService.Daily(data,ProgressionService.Day(data,DateTime.UtcNow)).Kills++;
            data.Kills++;
            if(data.Kills>=balance.MonstersPerStage)
            {
                ProgressionService.Drop(data,data.Stage,balance);
                ProgressionService.Record(data,"boss",balance.KillGold*data.Stage*3,0,0);
                data.Stage++;data.Kills=0;data.Character.Health=ProgressionService.MaxHealth(data,balance);
            }
            Spawn();Defeated?.Invoke();return true;
        }
        private bool UseSkill()
        {
            var job=AdventureProgression.Job(data,balance);
            if(!data.AutoSkill||job==null||data.Character.Level<balance.JobUnlockLevel||data.SkillCooldownRemaining>0)return false;
            data.SkillCooldownRemaining=Math.Max(1,job.SkillCooldown);
            int heal=(int)(ProgressionService.MaxHealth(data,balance)*job.HealFraction);
            data.Character.Health=Math.Min(ProgressionService.MaxHealth(data,balance),data.Character.Health+heal);
            int attack=(int)Math.Round(ProgressionService.Attack(data,balance)*(job.SkillMultiplier+(data.SkillLevel-1)*balance.SkillPowerPerLevel));
            bool killed=PlayerHit(Damage(attack,Monster.Defense,false,1),false);
            // 지급 결과와 재사용 대기시간을 같은 저장 트랜잭션에 포함하도록 처리 후 알린다.
            SkillUsed?.Invoke(job.Id);return killed;
        }
        public void Tick(float delta)
        {
            if(delta<=0||float.IsNaN(delta)||float.IsInfinity(delta))return;
            if(RecoveryRemaining>0)
            {
                RecoveryRemaining=Math.Max(0,RecoveryRemaining-delta);
                if(RecoveryRemaining==0)data.Character.Health=ProgressionService.MaxHealth(data,balance);
                return;
            }
            if(dodgeRemaining>0){dodgeRemaining=Math.Max(0,dodgeRemaining-delta);if(dodgeRemaining==0)DodgeChanged?.Invoke(false);}
            dodgeCooldown=Math.Max(0,dodgeCooldown-delta);
            data.SkillCooldownRemaining=Math.Max(0,data.SkillCooldownRemaining-delta);
            if(PlayerInRange&&UseSkill())return;
            if(PlayerInRange)playerClock+=delta;
            monsterClock+=delta;
            float interval=balance.PlayerAttackSeconds/Math.Max(.1f,AdventureProgression.Agility(data,balance));
            if(PlayerInRange&&playerClock>=interval)
            {
                playerClock%=interval;bool critical=random.NextDouble()<data.Character.CriticalRate;AttackStarted?.Invoke(true,0,critical);
                if(PlayerHit(Damage(ProgressionService.Attack(data,balance),Monster.Defense,critical,balance.CriticalMultiplier),critical))return;
            }
            if(monsterClock>=balance.MonsterAttackSeconds)
            {
                monsterClock%=balance.MonsterAttackSeconds;enemyAttacks++;
                bool heavy=Monster.IsBoss&&enemyAttacks%Region.HeavyEvery==0;
                AttackStarted?.Invoke(false,0,heavy);
                bool dodged=dodgeRemaining>0;
                int hit=dodged?0:Damage(Monster.Attack,AdventureProgression.Defense(data,balance),heavy,Region.HeavyMultiplier);
                data.Character.Health=Math.Max(0,data.Character.Health-hit);Hit?.Invoke(false,hit,heavy);
                if(dodged){dodgeRemaining=0;DodgeChanged?.Invoke(false);DodgeResolved?.Invoke(true);}
                else DodgeResolved?.Invoke(false);
                if(data.Character.Health==0){data.Kills=0;Spawn();RecoveryRemaining=balance.RecoverySeconds;PlayerDefeated?.Invoke();}
            }
        }
    }
}
