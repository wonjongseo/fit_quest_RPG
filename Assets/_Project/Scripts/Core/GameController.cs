using System;
using System.Linq;
using UnityEngine;
namespace FitQuest
{
    [DefaultExecutionOrder(-100)]
    public class GameController : MonoBehaviour
    {
        public GameBalance Balance;
        public GameData Data {get;private set;}
        public BattleService Battle {get;private set;}
        public HealthSnapshot Today {get;private set;}
        public string HealthState {get;private set;}="unavailable";
        private string statusKey="health_unavailable";private long syncExperience;
        public bool HasSaveError {get;private set;}
        public string Status=>LocalizationService.Text(statusKey,syncExperience);
        public bool Ready=>Battle!=null;
        public bool Syncing {get;private set;}
        public string Day=>ProgressionService.Day(Data,DateTime.UtcNow);
        public event Action<string> Notice;
        public ActivityReceipt PendingActivityReceipt {get;private set;}
        private JsonSaveService save;private IHealthDataProvider health;
        private bool permissionRequestQueued;private string lastObservedDay;
        private float saveClock;private bool suspended,appPaused;private bool appFocused=true;
#if UNITY_EDITOR
        public static string EditorSaveDirectory;
#endif
        private void OnEnable()
        {
            if(Ready)return;
            string directory=SimulationMode.Enabled?System.IO.Path.Combine(Application.persistentDataPath,"SimulationMock"):Application.persistentDataPath;
#if UNITY_EDITOR
            directory=EditorSaveDirectory??System.IO.Path.Combine(directory,"EditorMock");
#endif
            try{save=new JsonSaveService(directory);Data=save.Load();}
            catch(Exception e){statusKey="load_error";Debug.LogException(e);enabled=false;return;}
            LocalizationService.SetLanguage(Data.Settings.Language);
            if(Data.HealthUtcOffsetMinutes==9999)Data.HealthUtcOffsetMinutes=(int)TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes;
            
            if(Balance==null)Balance=Resources.Load<GameBalance>("GameBalance");
            if(Balance==null){statusKey="balance_error";enabled=false;return;}
#if UNITY_EDITOR || FITQUEST_SIMULATION
            health=new MockHealthDataProvider(ProgressionService.Steps(Data,Day),()=>Day);
#else
            health=NativeHealthDataProvider.Create(gameObject,Data.HealthUtcOffsetMinutes);
#endif
            OfflineRewards.Accrue(Data,Balance,DateTime.UtcNow);
            Battle=new BattleService(Data,Balance);Battle.Defeated+=()=>{if(Data.Kills==0)Persist();};
            Battle.SkillUsed+=id=>{Persist();Notice?.Invoke(LocalizationService.Text("skill_used",LocalizationService.Text("skill_"+id)));};
            Application.targetFrameRate=60;lastObservedDay=Day;
            SyncHealth();
        }
        private void Update()
        {
            if(!Ready||suspended)return;
            if(string.IsNullOrEmpty(Data.WalkStartDay)&&health is NativeHealthDataProvider&&HealthState=="ready"&&Data.HealthHistory.Count>0)
            {Data.WalkStartDay=Data.HealthHistory.Min(x=>x.Day);Persist();}
            if(lastObservedDay!=Day){lastObservedDay=Day;SyncHealth();}
            Battle.Tick(Mathf.Min(Time.deltaTime,.25f));
            saveClock+=Time.deltaTime;if(saveClock>=15){saveClock=0;Persist();}
        }
        public async void SyncHealth()=>await Synchronize(false);
        public async void ConnectHealth(){Data.Settings.HealthConsent=true;Data.Settings.OnboardingSeen=true;Persist();await Synchronize(true);}
        private async System.Threading.Tasks.Task Synchronize(bool request)
        {
            if(health==null)return;
            if(Syncing){permissionRequestQueued|=request;return;}
#if FITQUEST_HEALTH_TEST && !UNITY_EDITOR
            if(!Data.Settings.HealthConsent){HealthState="not_connected";Today=new HealthSnapshot{Day=Day};Persist();return;}
#else
            if(!SimulationMode.Enabled&&!Data.Settings.HealthConsent){HealthState="not_connected";Today=new HealthSnapshot{Day=Day};Persist();return;}
#endif
            Syncing=true;
            try
            {
                var result=HealthResults.Normalize(await health.ReadAsync(request));
                if(this==null)return;
                int previousLevel=Data.Character.Level,previousAttack=ProgressionService.Attack(Data,Balance),previousHealth=ProgressionService.MaxHealth(Data,Balance);
                long previousGrowth=Data.Character.GrowthPoints;
                HealthState=result.State;syncExperience=0;
                foreach(var snapshot in result.Days??new HealthSnapshot[0])syncExperience+=HealthRewards.Apply(Data,snapshot,Balance);
                Today=result.Days?.FirstOrDefault(x=>x.Day==Day)??new HealthSnapshot{Day=Day};
                // 조회 성공 시각과 지급 기록을 같은 파일에 함께 저장한다.
                if(result.State=="ready"||result.State=="empty")Data.LastSyncUtc=DateTime.UtcNow.ToString("O");
                statusKey=result.State=="ready"?"synced":result.State=="error"?"sync_error":"health_"+result.State;
                Persist();if(syncExperience>0){
                    var receipt=PendingActivityReceipt??new ActivityReceipt();receipt.Experience+=syncExperience;
                    receipt.Growth+=Data.Character.GrowthPoints-previousGrowth;receipt.Levels+=Data.Character.Level-previousLevel;
                    receipt.Attack+=ProgressionService.Attack(Data,Balance)-previousAttack;receipt.MaxHealth+=ProgressionService.MaxHealth(Data,Balance)-previousHealth;
                    PendingActivityReceipt=receipt;
                }
            }
            catch(Exception e){HealthState="error";statusKey="sync_error";Debug.LogException(e);}
            finally{
                Syncing=false;
                // 자동 조회 도중 누른 명시적 연결 요청을 잃지 않는다.
                if(this!=null&&permissionRequestQueued){permissionRequestQueued=false;_ = Synchronize(true);}
            }
        }
        public ActivityReceipt TakeActivityReceipt(){var value=PendingActivityReceipt;PendingActivityReceipt=null;return value;}
        public void SetWalkGoal(int goal){if(WalkingJourney.SetGoal(Data,goal))Persist();}
        public void SelectAura(string aura){if(WalkingJourney.SelectAura(Data,aura))Persist();}
        public void ClaimWalk(){if(WalkingJourney.Claim(Data,Balance,Day)){Persist();Notice?.Invoke(LocalizationService.Text("walk_received"));}}
        public void SetLanguage(string language){Data.Settings.Language=LocalizationService.Normalize(language);LocalizationService.SetLanguage(Data.Settings.Language);Persist();}
        public void AddMockSteps(){if(health is MockHealthDataProvider mock){mock.AddSteps(1000);SyncHealth();}}
        public void CompleteOnboarding(){Data.Settings.OnboardingSeen=true;Persist();}
        public void Upgrade(bool attack,bool growth)
        {
            bool done=ProgressionService.Upgrade(Data,Balance,attack,growth);
            if(done)Persist();Notice?.Invoke(LocalizationService.Text(done?"upgrade_done":"not_enough"));
        }
        public void SelectJob(string id)
        {
            if(AdventureProgression.SelectJob(Data,Balance,id)){Persist();Notice?.Invoke(LocalizationService.Text("job_changed"));}
        }
        public void UpgradeSkill(){if(AdventureProgression.UpgradeSkill(Data,Balance)){Persist();Notice?.Invoke(LocalizationService.Text("upgrade_done"));}}
        public void ToggleAutoSkill(){Data.AutoSkill=!Data.AutoSkill;Persist();}
        public void Enhance(string id){if(AdventureProgression.Enhance(Data,Balance,id)){Persist();Notice?.Invoke(LocalizationService.Text("upgrade_done"));}}
        public void Equip(string id){if(ProgressionService.Equip(Data,id,Balance)){Persist();Notice?.Invoke(LocalizationService.Text("equipped"));}}
        public void ClaimQuest(string quest)
        {
            bool done=ProgressionService.ClaimQuest(Data,Balance,Day,quest);if(done)Persist();
            Notice?.Invoke(LocalizationService.Text(done?"quest_claimed":"quest_not_ready"));
        }
        public void ClaimJourney(int stage)
        {
            if(JourneyService.Claim(Data,Balance,stage)){Persist();Notice?.Invoke(LocalizationService.Text("journey_claimed"));}
        }
        public void ClaimOffline(){long gold=OfflineRewards.Claim(Data);Persist();if(gold>0)Notice?.Invoke(LocalizationService.Text("offline_claimed",gold));}
        public void Persist()
        {
            if(Data==null||save==null)return;
            var now=DateTime.UtcNow;
            if(!suspended&&(!DateTime.TryParse(Data.LastPlayedUtc,null,System.Globalization.DateTimeStyles.RoundtripKind,out var last)||now>last.ToUniversalTime()))Data.LastPlayedUtc=now.ToString("O");
            HasSaveError=!save.Save(Data);if(HasSaveError){statusKey="save_error";Debug.LogError(save.LastError);}
        }
        private void Suspend(){if(!Ready||suspended)return;Persist();suspended=true;}
        private void Resume(){if(!Ready)return;if(suspended){OfflineRewards.Accrue(Data,Balance,DateTime.UtcNow);suspended=false;Persist();}SyncHealth();}
        // 권한 창과 홈 이동의 pause/focus 콜백 순서가 달라도 백그라운드 전투를 재개하지 않는다.
        private void ReconcileActivity(){if(appPaused||!appFocused)Suspend();else Resume();}
        private void OnApplicationPause(bool paused){appPaused=paused;ReconcileActivity();}
        private void OnApplicationFocus(bool focused){appFocused=focused;ReconcileActivity();}
        private void OnDisable()=>Persist();
        private void OnApplicationQuit()=>Persist();
    }
}
