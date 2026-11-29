#!/bin/bash
# 기존 데이터를 초기화하지 않고 전용 테스트 앱을 설치·실행한다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
SDK_DIR="${ANDROID_SDK_ROOT:-$HOME/Library/Android/sdk}"
ADB="$SDK_DIR/platform-tools/adb"
EMULATOR="$SDK_DIR/emulator/emulator"
APK="$PROJECT_DIR/Builds/Android/FitQuest-Simulation.apk"
AVD_NAME="${FITQUEST_AVD:-Pixel_9_SDK36}"
# macOS 호스트 GL의 ES 3.1 미지원으로 앱이 종료되는 경우를 피한다.
GPU_MODE="${FITQUEST_GPU:-swiftshader_indirect}"
if [[ ! -f "$APK" ]]; then
  echo "APK가 없습니다. Unity에서 Tools > FitQuest > Build Android Simulation APK를 실행하세요."
  exit 1
fi
SERIAL=""
while read -r candidate state; do
  if [[ "$candidate" == emulator-* && "$state" == device ]]; then
    current_avd="$($ADB -s "$candidate" emu avd name | tr -d '\r' | head -n 1)"
    if [[ "$current_avd" == "$AVD_NAME" ]]; then SERIAL="$candidate"; break; fi
  fi
done < <("$ADB" devices)
if [[ -z "$SERIAL" ]]; then
  SERIAL=emulator-5580
  if "$ADB" devices | awk '{print $1}' | grep -qx "$SERIAL"; then
    echo "5580 포트가 다른 에뮬레이터에서 사용 중입니다. 해당 에뮬레이터를 확인하세요."
    exit 1
  fi
  nohup "$EMULATOR" -avd "$AVD_NAME" -port 5580 -no-snapshot-save -no-snapshot-load -no-boot-anim -gpu "$GPU_MODE" > /tmp/fitquest-emulator.log 2>&1 &
fi
for ((attempt=0; attempt<120; attempt++)); do
  if [[ "$("$ADB" -s "$SERIAL" shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" == 1 ]]; then break; fi
  sleep 1
done
if [[ "$("$ADB" -s "$SERIAL" shell getprop sys.boot_completed | tr -d '\r')" != 1 ]]; then
  echo "에뮬레이터 부팅을 완료하지 못했습니다. /tmp/fitquest-emulator.log를 확인하세요."
  exit 1
fi
"$ADB" -s "$SERIAL" install -r "$APK"
"$ADB" -s "$SERIAL" shell monkey -p com.fitquest.rpg.simulation -c android.intent.category.LAUNCHER 1
printf '\nFitQuest Simulation 실행 완료. MOCK +1,000 STEPS로 성장 테스트를 진행하세요.\n'
