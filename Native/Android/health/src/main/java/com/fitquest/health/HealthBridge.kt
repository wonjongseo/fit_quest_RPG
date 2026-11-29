package com.fitquest.health

import android.app.Activity
import android.content.Intent
import android.os.Bundle
import android.widget.TextView
import android.widget.ScrollView
import androidx.activity.ComponentActivity
import androidx.health.connect.client.HealthConnectClient
import androidx.health.connect.client.PermissionController
import androidx.health.connect.client.permission.HealthPermission
import androidx.health.connect.client.records.*
import androidx.health.connect.client.aggregate.AggregateMetric
import androidx.health.connect.client.request.AggregateRequest
import androidx.health.connect.client.time.TimeRangeFilter
import kotlinx.coroutines.*
import org.json.JSONArray
import org.json.JSONObject
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneOffset
import java.util.Locale

object HealthBridge {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.Main)
    val permissions = setOf(StepsRecord::class, DistanceRecord::class, ExerciseSessionRecord::class,
        ActiveCaloriesBurnedRecord::class, SleepSessionRecord::class).map { HealthPermission.getReadPermission(it) }.toSet()

    // 집계 API를 사용해 여러 공급자의 같은 걸음을 직접 합산하지 않는다.
    @JvmStatic fun read(activity: Activity, receiver: String, requestPermission: Boolean, offsetMinutes: Int) {
        val context = activity.applicationContext
        if (HealthConnectClient.getSdkStatus(context) != HealthConnectClient.SDK_AVAILABLE) {
            reply(receiver, "unavailable"); return
        }
        scope.launch {
            try {
                val client = HealthConnectClient.getOrCreate(context)
                val granted = client.permissionController.getGrantedPermissions()
                if (requestPermission && !granted.containsAll(permissions)) {
                    activity.startActivity(Intent(activity, HealthPermissionActivity::class.java)
                        .putExtra("receiver", receiver).putExtra("offset", offsetMinutes))
                    return@launch
                }
                // 일부 항목만 허용해도 허용된 항목은 정상 조회한다.
                val metrics = mutableSetOf<AggregateMetric<*>>()
                if (HealthPermission.getReadPermission(StepsRecord::class) in granted) metrics.add(StepsRecord.COUNT_TOTAL)
                if (HealthPermission.getReadPermission(DistanceRecord::class) in granted) metrics.add(DistanceRecord.DISTANCE_TOTAL)
                if (HealthPermission.getReadPermission(ExerciseSessionRecord::class) in granted) metrics.add(ExerciseSessionRecord.EXERCISE_DURATION_TOTAL)
                if (HealthPermission.getReadPermission(ActiveCaloriesBurnedRecord::class) in granted) metrics.add(ActiveCaloriesBurnedRecord.ACTIVE_CALORIES_TOTAL)
                if (HealthPermission.getReadPermission(SleepSessionRecord::class) in granted) metrics.add(SleepSessionRecord.SLEEP_DURATION_TOTAL)
                if (metrics.isEmpty()) { reply(receiver, "denied"); return@launch }
                val offset = ZoneOffset.ofTotalSeconds(offsetMinutes * 60)
                val now = Instant.now()
                val today = LocalDate.now(offset)
                val days = JSONArray()
                for (ago in 6 downTo 0) {
                    val date = today.minusDays(ago.toLong())
                    val start = date.atStartOfDay().toInstant(offset)
                    val end = if (ago == 0) now else date.plusDays(1).atStartOfDay().toInstant(offset)
                    val aggregate = client.aggregate(AggregateRequest(metrics, TimeRangeFilter.between(start, end)))
                    val day = JSONObject().put("Day", date.toString())
                    aggregate[StepsRecord.COUNT_TOTAL]?.let {
                        day.put("Steps", it.coerceAtLeast(0)).put("Authorized", true).put("HasData", true)
                    }
                    aggregate[DistanceRecord.DISTANCE_TOTAL]?.let { day.put("DistanceMeters", it.inMeters).put("HasDistance", true) }
                    aggregate[ExerciseSessionRecord.EXERCISE_DURATION_TOTAL]?.let { day.put("ExerciseMinutes", it.toMillis()/60000.0).put("HasExercise", true) }
                    aggregate[ActiveCaloriesBurnedRecord.ACTIVE_CALORIES_TOTAL]?.let { day.put("ActiveCalories", it.inKilocalories).put("HasCalories", true) }
                    aggregate[SleepSessionRecord.SLEEP_DURATION_TOTAL]?.let { day.put("SleepMinutes", it.toMillis()/60000.0).put("HasSleep", true) }
                    if (day.length() > 1) days.put(day)
                }
                reply(receiver, if (days.length() > 0) "ready" else "empty", days)
            } catch (_: SecurityException) { reply(receiver, "denied") }
              catch (_: Exception) { reply(receiver, "error") }
        }
    }
    fun reply(receiver: String, state: String, days: JSONArray = JSONArray()) {
        val payload = JSONObject().put("State", state).put("Days", days).toString()
        // Unity 의존 JAR 없이 AAR을 독립적으로 검증할 수 있도록 런타임 브리지를 조회한다.
        try {
            Class.forName("com.unity3d.player.UnityPlayer")
                .getMethod("UnitySendMessage", String::class.java, String::class.java, String::class.java)
                .invoke(null, receiver, "OnHealthResult", payload)
        } catch (_: Exception) { /* Unity가 종료된 경우 원본 건강 정보는 로그에 남기지 않는다. */ }
    }
}

class HealthPermissionActivity : ComponentActivity() {
    private val launcher = registerForActivityResult(PermissionController.createRequestPermissionResultContract()) { granted ->
        val receiver = intent.getStringExtra("receiver") ?: "FitQuestHealthBridge"
        HealthBridge.read(this, receiver, false, intent.getIntExtra("offset", 0))
        finish()
    }
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        if (savedInstanceState == null) launcher.launch(HealthBridge.permissions)
    }
}

class HealthRationaleActivity : Activity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val language = Locale.getDefault().language
        val message = when(language) {
            "ko" -> "FitQuest 건강 데이터 이용 안내\n\n걸음 수로 운동 경험치와 성장 포인트를 지급하고 거리·운동 시간·활동 칼로리·수면 시간을 활동 화면에 표시합니다. 최근 7일의 집계를 조회하고 기록을 수정하지 않습니다.\n\n건강 데이터는 이 기기에만 저장하며 광고 타기팅이나 외부 서버 전송에 사용하지 않습니다. Health Connect 설정에서 언제든 권한을 철회할 수 있습니다.\n\n앱 데이터를 삭제하면 게임 진행과 보상 기록도 삭제됩니다. 의료·진단 서비스가 아닙니다."
            "ja" -> "FitQuest 健康データの利用\n\n歩数で経験値と成長ポイントを付与し、距離・運動時間・消費カロリー・睡眠時間を表示します。過去7日間の集計を使用し、記録は変更しません。\n\nデータは端末内に保存し、広告や外部サーバーに送信しません。Health Connectで権限を取り消せます。アプリのデータ削除で進行状況も削除されます。医療サービスではありません。"
            else -> "FitQuest health data use\n\nSteps provide activity XP and growth points. Distance, exercise duration, active calories and sleep duration are displayed in Activity. Only the last 7 days are queried. Records are never modified.\n\nData stays on this device and is never used for advertising or sent to external servers. Revoke access in Health Connect at any time. Deleting app data removes progress and reward records. This is not a medical service."
        }
        val text = TextView(this).apply { this.text = message; textSize = 18f; setPadding(32, 64, 32, 32) }
        setContentView(ScrollView(this).apply { addView(text) })
    }
}
