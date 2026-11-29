# Phase 2 건강 연동 — 2026-11-22

## 구현 범위

- iOS HealthKit 및 Android Health Connect에서 최근 7일을 조회한다. 앱 시작·복귀와 실행 중 날짜 변경 시 자동 동기화한다.
- 권한 팝업은 목적 설명 후 사용자가 연결 버튼을 누를 때만 연다. 자동 조회 중 누른 연결 요청은 대기시켜 처리한다.
- 일부 항목만 허용해도 허용된 데이터는 사용할 수 있다. 데이터가 없거나 조회할 수 없는 추가 항목은 `—`로 표시한다. iOS는 읽기 권한 거절 여부를 공개하지 않으므로 빈 결과로 허용/거절을 단정하지 않는다.
- 한국어·영어·일본어 활동 화면 및 권한 설명을 갱신했다.
- 건강 데이터는 기기 밖으로 보내지 않는다. 기존 걸음 수 지급 최고값과 보상 기록만 저장하며, 추가 항목은 메모리에서 화면에 표시한다. 저장 구조 버전은 변경하지 않았다.

| 항목 | iOS | Android | 사용 목적 |
|---|---|---|---|
| 걸음 수 | StepCount 통계 합계 | StepsRecord.COUNT_TOTAL | 기존 경험치·성장 포인트 |
| 거리 | DistanceWalkingRunning 통계 합계 | DistanceRecord.DISTANCE_TOTAL | 활동 표시 |
| 운동 시간 | AppleExerciseTime 통계 합계 | ExerciseSessionRecord.EXERCISE_DURATION_TOTAL | 활동 표시 |
| 활동 칼로리 | ActiveEnergyBurned 통계 합계 | ActiveCaloriesBurnedRecord.ACTIVE_CALORIES_TOTAL | 활동 표시 |
| 수면 | SleepAnalysis 수면 단계 구간 합집합 | SleepSessionRecord.SLEEP_DURATION_TOTAL | 활동 표시 |

플랫폼별 기록의 정의가 같지는 않다. iOS 거리는 걷기·달리기 거리이며 운동 시간은 Apple의 운동 시간이다. Android 운동 시간은 운동 세션 집계다. 수면도 iOS는 실제 수면 단계, Android는 플랫폼의 수면 세션 집계를 사용한다. 플랫폼 간 숫자가 반드시 같다고 설명하지 않는다.

## 중복 및 날짜 처리

- 가입 시 저장한 UTC 오프셋을 유지해 시간대 이동으로 보상 구간이 겹치지 않게 한다. 현지 시간대 자동 추종 방식은 아니다.
- 걸음 수는 플랫폼 집계 API를 사용하고 날짜별 지급 최고값을 저장한다. 감소·반복 조회·권한 철회 후 재허용 시 이미 지급한 분량은 다시 지급하지 않는다.
- 추가 항목을 합산해 경험치로 바꾸지 않는다. 걸음 수와 같은 활동을 중복 보상하는 것을 피한다.
- iOS 수면은 잠든 상태만 집계한다. 침대/깨어 있음은 제외하며, 공급자·단계가 겹치는 구간은 합집합으로 계산한다. 날짜 경계에서 잘라 해당 날짜에 배분한다.
- 활동 화면의 걸음 수와 과거 기록은 기존 지급 최고값 기준이다. 건강 앱에서 기록을 삭제해도 이미 받은 보상을 회수하지 않는다.

## 실행한 검증

- Unity 6000.6.9f1 EditMode 38/38 통과: TestResults/EditMode-Phase2.xml.
- Unity PlayMode 4/4 통과: TestResults/PlayMode-Phase2.xml.
- Kotlin Release AAR 빌드 성공: Tools/Build-Health-Plugin.command.
- iOS 15 배포 대상 SDK 네이티브 문법 검사 통과(-Werror).
- 네이티브 수면 합성 샘플 테스트 5개 통과: Tools/Tests/SleepAggregationTests.mm. 실제 건강 저장소에 접근하지 않는다.

재실행:

```sh
xcrun clang++ -fobjc-arc -framework Foundation -framework HealthKit Tools/Tests/SleepAggregationTests.mm -o /tmp/fitquest-sleep-tests
/tmp/fitquest-sleep-tests
```

## 기기 확인 절차

1. 최신 앱의 활동 → 건강 데이터 연결 → 설명 확인 후 연결을 누른다.
2. 원하는 읽기 항목을 허용한다. 실제 기록이 있는 항목만 수치가 표시되는지 확인한다.
3. 동기화를 반복하고 앱을 종료·재실행해 같은 걸음 수에 보상이 다시 지급되지 않는지 확인한다.
4. 일부 읽기 권한을 철회한 뒤 앱으로 복귀한다. 추가 항목이 조회되지 않고 전투·저장이 계속 동작하는지 확인한다.
5. 권한을 재허용해 기존 걸음 수에 중복 보상이 없는지 확인한다.

건강 숫자·원본 파일을 개발자에게 전달할 필요는 없다. 항목 표시 여부·중복 지급 여부·오류 여부만 확인한다. 실제 기기 확인 전에는 Phase 2 전체 검증 완료로 표시하지 않는다.

Android 실기기는 현재 연결하지 않았다. Tools → FitQuest → Build Android Health APK는 Mock 없는 별도 앱 ID(com.fitquest.rpg.healthtest)와 APK(Builds/Android/FitQuest-Health.apk)를 사용한다. 이 APK 전체 빌드·실행은 아직 수행하지 않았다.

## API 근거

- Android 집계 API: https://developer.android.com/health-and-fitness/health-connect/aggregate-data
- Android 지원 데이터 종류: https://developer.android.com/health-and-fitness/health-connect/data-types
- Apple 수면 단계와 중첩 기록: https://developer.apple.com/documentation/healthkit/hkcategoryvaluesleepanalysis
- 설치된 Xcode HealthKit 헤더와 Health Connect 1.1.0으로 실제 컴파일했다.

## iPhone 설치 및 사용자 확인

- 2026-11-22: 최신 Unity iOS 내보내기 및 Xcode 전체 빌드 성공. 개발 서명 검증 통과.
- 연결된 iPhone 15에 com.fitquest.rpg 업데이트 설치와 실행 성공. 이전 기능 수정도 이번 앱에 포함된다.
- 사용자가 새 읽기 권한을 허용한 뒤 추가 항목이 표시된다고 확인했다. 실제 건강 숫자나 파일은 읽거나 수집하지 않았다. 모든 종류에 실제 기록이 존재한다고 단정하지 않는다.
- 반복 조회/재실행 및 권한 철회 동작은 별도 사용자 확인을 진행 중이다.

## 기기 확인 중 발견한 동기화 오류 수정

사용자가 추가 항목 표시 후 ‘건강 데이터를 동기화하지 못했습니다’ 메시지를 보고했다. 코드를 점검한 결과 HealthKit의 HKErrorNoData까지 전체 실패로 처리하고 있었다. 조회 결과 없음·권한 없음/미결정은 해당 항목을 비워 두며, 데이터베이스 접근 실패 등의 실제 오류는 계속 오류로 처리하도록 수정했다. 읽기 권한 허용을 빈 결과에서 추정하지 않는다.

- 합성 네이티브 검증: 수면 5개 + 오류 분류 5개, 총 10개 통과. iOS SDK -Werror 검사 통과.
- C# 변경이 없는 네이티브 수정이므로 내보낸 Xcode 프로젝트의 해당 소스만 갱신하고 전체 Xcode 빌드를 다시 수행했다. 빌드·서명 검증 통과.
- 이 코드 결함의 수정과 사용자 기기 증상 해소는 별도 확인 사항이다. 수정본 재설치 후 사용자 재확인이 필요하다.
