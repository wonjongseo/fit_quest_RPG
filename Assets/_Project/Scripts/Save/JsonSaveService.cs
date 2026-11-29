using System;
using System.IO;
using UnityEngine;
namespace FitQuest {
 public class JsonSaveService {
  private readonly string path; public string LastError {get;private set;}
#if UNITY_IOS && !UNITY_EDITOR
  [System.Runtime.InteropServices.DllImport("__Internal")] [return:System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.I1)] private static extern bool FQExcludeFromBackup(string directory);
#endif
  public JsonSaveService(string directory){Directory.CreateDirectory(directory);path=Path.Combine(directory,"save.json");
#if UNITY_IOS && !UNITY_EDITOR
   if(!FQExcludeFromBackup(directory))throw new IOException("건강 데이터 백업 제외 설정에 실패했습니다.");
#endif
  }
  public GameData Load() {
   foreach(var candidate in new[]{path,path+".bak"}) {
    if(!File.Exists(candidate))continue;
    try { var data=JsonUtility.FromJson<GameData>(File.ReadAllText(candidate));Validate(data);return data; }
    catch(NotSupportedException){throw;}
    catch(Exception e){LastError=e.Message;}
   }
   if(File.Exists(path)||File.Exists(path+".bak"))throw new InvalidDataException("저장 파일과 백업을 복구하지 못했습니다. 기존 파일은 보존됩니다.");
   return new GameData();
  }
  private static void Validate(GameData data) {
   if(data==null || data.Character==null || data.Character.Level<1 || data.Stage<1 || data.HealthHistory==null || data.Settings==null)throw new InvalidDataException("저장 데이터가 유효하지 않습니다.");
   if(data.Character.Gold<0||data.Character.Gems<0||data.Character.GrowthPoints<0||data.Character.Experience<0)throw new InvalidDataException("저장 재화가 유효하지 않습니다.");
   if(data.Version>5)throw new NotSupportedException("더 최신 버전의 저장 파일입니다. 덮어쓰지 않습니다.");
   // 기존 재화·레벨·운동 지급 기록은 보존하고 새 필드만 채운다.
   if(data.ClaimedJourneyStages==null)data.ClaimedJourneyStages=new System.Collections.Generic.List<int>();
   if(data.Inventory==null)data.Inventory=new System.Collections.Generic.List<ItemData>();
   if(data.Days==null)data.Days=new System.Collections.Generic.List<DailyProgress>();
   if(data.Journal==null)data.Journal=new System.Collections.Generic.List<RewardEntry>();
   if(data.Equipment==null)data.Equipment=new System.Collections.Generic.List<EquipmentData>();
   foreach(var day in data.Days)if(day.Claimed==null)day.Claimed=new System.Collections.Generic.List<string>();
   if(data.Version<2){data.Version=2;data.HealthUtcOffsetMinutes=9999;}
   if(data.Version<4){data.JobId="adventurer";data.SkillLevel=1;data.AutoSkill=true;data.SkillCooldownRemaining=0;}
   if(data.Version<5){data.WalkGoal=1000;data.WalkAura="none";data.WalkStartDay=null;data.ClaimedWalkDays=new System.Collections.Generic.List<string>();data.RecentWalkClaims=new string[0];}
   data.Version=5;
   if(data.ClaimedWalkDays==null||!WalkingJourney.SetGoal(data,data.WalkGoal))throw new InvalidDataException("산책 기록이 유효하지 않습니다.");
   if(data.RecentWalkClaims==null)data.RecentWalkClaims=System.Array.Empty<string>();
   if(data.RecentWalkClaims.Length>7)throw new InvalidDataException("최근 산책 보상 기록이 유효하지 않습니다.");
   var walkDays=new System.Collections.Generic.HashSet<string>();
   foreach(string day in data.ClaimedWalkDays)if(!HealthResults.ValidDay(day)||!walkDays.Add(day))throw new InvalidDataException("중복되거나 잘못된 산책 날짜입니다.");
   if(!string.IsNullOrEmpty(data.WalkStartDay)&&!HealthResults.ValidDay(data.WalkStartDay))throw new InvalidDataException("산책 시작일이 유효하지 않습니다.");
   if(!WalkingJourney.SelectAura(data,data.WalkAura))throw new InvalidDataException("산책 장식이 유효하지 않습니다.");
   if(data.JobId!="adventurer"&&data.JobId!="warrior"&&data.JobId!="ranger"&&data.JobId!="guardian")throw new InvalidDataException("저장 직업이 유효하지 않습니다.");
   if(data.SkillLevel<1||float.IsNaN(data.SkillCooldownRemaining)||float.IsInfinity(data.SkillCooldownRemaining)||data.SkillCooldownRemaining<0)throw new InvalidDataException("저장 스킬이 유효하지 않습니다.");
   if(data.AttackUpgrade<0||data.HealthUpgrade<0||data.GrowthAttack<0||data.GrowthHealth<0||data.Character.MaxHealth<1||data.Character.Attack<0||data.Character.Defense<0||data.Kills<0)throw new InvalidDataException("저장 능력치가 유효하지 않습니다.");
   if(float.IsNaN(data.Character.Agility)||float.IsInfinity(data.Character.Agility)||data.Character.Agility<=0||float.IsNaN(data.Character.CriticalRate)||data.Character.CriticalRate<0||data.Character.CriticalRate>1)throw new InvalidDataException("저장 전투 수치가 유효하지 않습니다.");
   if(double.IsNaN(data.PendingOfflineSeconds)||double.IsInfinity(data.PendingOfflineSeconds))throw new InvalidDataException("저장 시간이 유효하지 않습니다.");
   if(data.HealthUtcOffsetMinutes!=9999&&(data.HealthUtcOffsetMinutes < -840||data.HealthUtcOffsetMinutes>840))throw new InvalidDataException("저장 시간대가 유효하지 않습니다.");
   foreach(var item in data.Inventory)if(item==null||string.IsNullOrEmpty(item.Id)||(item.Kind!="weapon"&&item.Kind!="armor")||item.Tier<1||item.Enhancement<0)throw new InvalidDataException("저장 장비가 유효하지 않습니다.");
   foreach(var record in data.HealthHistory)if(record==null||string.IsNullOrEmpty(record.Day)||record.RewardedSteps<0)throw new InvalidDataException("저장 운동 기록이 유효하지 않습니다.");
   if(data.Character.Health<0)throw new InvalidDataException("저장 체력이 유효하지 않습니다.");
   if(data.PendingOfflineGold<0||data.PendingOfflineSeconds<0)throw new InvalidDataException("오프라인 기록이 유효하지 않습니다.");
  }
  public bool Save(GameData data) {
   try {
    Validate(data);string temporary=path+".tmp";
    using(var stream=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None))
    using(var writer=new StreamWriter(stream)){writer.Write(JsonUtility.ToJson(data,true));writer.Flush();stream.Flush(true);}
    // 손상된 본파일로 정상 백업을 덮어쓰지 않는다.
    bool valid=false;if(File.Exists(path)){try{Validate(JsonUtility.FromJson<GameData>(File.ReadAllText(path)));valid=true;}catch(NotSupportedException){throw;}catch{}}
    if(File.Exists(path))File.Replace(temporary,path,valid?path+".bak":null);else File.Move(temporary,path);
    LastError=null;return true;
   }catch(Exception e){LastError=e.Message;return false;}
  }
 }
}
