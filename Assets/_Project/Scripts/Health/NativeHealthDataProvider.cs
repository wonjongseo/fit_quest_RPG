using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
namespace FitQuest
{
    /// <summary>플랫폼 조회는 비동기 콜백으로 받는다. 자동 동기화에서는 권한 팝업을 열지 않는다.</summary>
    public sealed class NativeHealthDataProvider : MonoBehaviour,IHealthDataProvider
    {
        private TaskCompletionSource<HealthSyncResult> pending;private int offset;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void FQReadSteps(string receiver,int offsetMinutes,[MarshalAs(UnmanagedType.I1)] bool requestPermission);
#endif
        public static IHealthDataProvider Create(GameObject owner,int offset)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            var go=new GameObject("FitQuestHealthBridge");go.transform.SetParent(owner.transform);var bridge=go.AddComponent<NativeHealthDataProvider>();bridge.offset=offset;return bridge;
#else
            return new UnavailableHealthDataProvider();
#endif
        }
        public async Task<HealthSyncResult> ReadAsync(bool requestPermission)
        {
            if(pending!=null)return new HealthSyncResult{State="error",Days=new HealthSnapshot[0]};
            var completion=new TaskCompletionSource<HealthSyncResult>();pending=completion;
            // 타임아웃된 이전 조회의 늦은 콜백이 새 요청을 완료하지 않도록 수신 이름을 분리한다.
            gameObject.name="FitQuestHealthBridge_"+Guid.NewGuid().ToString("N");
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var bridge=new AndroidJavaClass("com.fitquest.health.HealthBridge"))
                    bridge.CallStatic("read",activity,gameObject.name,requestPermission,offset);
#elif UNITY_IOS && !UNITY_EDITOR
                FQReadSteps(gameObject.name,offset,requestPermission);
#else
                completion.TrySetResult(new HealthSyncResult{State="unavailable",Days=new HealthSnapshot[0]});
#endif
                if(await Task.WhenAny(completion.Task,Task.Delay(60000))!=completion.Task)return new HealthSyncResult{State="error",Days=new HealthSnapshot[0]};
                return await completion.Task;
            }
            catch(Exception e){Debug.LogWarning("건강 데이터 조회 실패: "+e.GetType().Name);return new HealthSyncResult{State="error",Days=new HealthSnapshot[0]};}
            finally{pending=null;}
        }
        // 네이티브 UnitySendMessage에서 호출하므로 이름을 변경하지 않는다.
        [UnityEngine.Scripting.Preserve]
        public void OnHealthResult(string json)
        {
            try{var result=JsonUtility.FromJson<HealthSyncResult>(json);pending?.TrySetResult(result??new HealthSyncResult{State="error"});}
            catch{pending?.TrySetResult(new HealthSyncResult{State="error",Days=new HealthSnapshot[0]});}
        }
        private void OnDestroy(){pending?.TrySetResult(new HealthSyncResult{State="error",Days=new HealthSnapshot[0]});pending=null;}
    }
}
