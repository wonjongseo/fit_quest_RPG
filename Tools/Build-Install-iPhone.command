#!/bin/bash
# 연결된 iPhone을 자동으로 찾아 개발 서명 빌드·업데이트 설치·실행한다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
EXPORT_DIR="$PROJECT_DIR/Builds/iOS/Device"
: "${FITQUEST_APPLE_TEAM:?Xcode에 개발 팀이 설정되어 있지 않습니다. Unity 메뉴 안내를 참고하세요.}"
if [[ ! -d "$EXPORT_DIR/Unity-iPhone.xcodeproj" ]]; then
  echo "Unity에서 먼저 Tools > FitQuest > Export iOS Device를 실행하세요."
  exit 1
fi
DEVICE_ID="${FITQUEST_IOS_DEVICE:-}"
if [[ -z "$DEVICE_ID" ]]; then
  DEVICE_JSON="$PROJECT_DIR/Temp/fitquest-connected-devices.json"
  mkdir -p "$PROJECT_DIR/Temp"
  if ! xcrun devicectl list devices --json-output "$DEVICE_JSON"; then
    echo "Apple 기기 목록을 불러오지 못했습니다. iPhone을 케이블로 연결하고 잠금을 풀어 주세요."
    exit 2
  fi
  DEVICE_ID="$(python3 -c 'import json,sys; d=json.load(open(sys.argv[1])); rows=d.get("result",{}).get("devices",[]); matches=[x for x in rows if x.get("hardwareProperties",{}).get("platform")=="iOS" and x.get("connectionProperties",{}).get("tunnelState")!="unavailable"]; print(matches[0].get("identifier","") if len(matches)==1 else "")' "$DEVICE_JSON")"
fi
if [[ -z "$DEVICE_ID" ]]; then
  echo "연결된 iPhone을 하나 찾지 못했습니다. 케이블로 연결하고 잠금 해제 후 다시 실행하세요."
  echo "기기가 여러 대면 FITQUEST_IOS_DEVICE 환경 변수에 기기 UDID를 설정할 수 있습니다."
  exit 2
fi
mkdir -p "$PROJECT_DIR/TestResults"
xcodebuild -project "$EXPORT_DIR/Unity-iPhone.xcodeproj" -scheme Unity-iPhone \
  -configuration Debug -sdk iphoneos -destination "generic/platform=iOS" \
  -derivedDataPath "$PROJECT_DIR/Builds/iOS/DerivedDevice" \
  -allowProvisioningUpdates -allowProvisioningDeviceRegistration \
  DEVELOPMENT_TEAM="$FITQUEST_APPLE_TEAM" CODE_SIGN_STYLE=Automatic \
  CODE_SIGN_IDENTITY='Apple Development' ARCHS=arm64 ONLY_ACTIVE_ARCH=YES build \
  > "$PROJECT_DIR/TestResults/IOSDeviceBuild.log" 2>&1
APP_PATH="$PROJECT_DIR/Builds/iOS/DerivedDevice/Build/Products/Debug-iphoneos/FitQuestRPG.app"
codesign --verify --deep --strict "$APP_PATH"
xcrun devicectl device install app --device "$DEVICE_ID" "$APP_PATH"
if ! LAUNCH_OUTPUT="$(xcrun devicectl device process launch --device "$DEVICE_ID" com.fitquest.rpg 2>&1)"; then
  if [[ "$LAUNCH_OUTPUT" == *"Locked"* || "$LAUNCH_OUTPUT" == *"not, or could not, be unlocked"* ]]; then
    echo "앱 설치 완료. iPhone이 잠겨 자동 실행을 건너뛰었습니다. 잠금을 푼 뒤 FitQuestRPG를 직접 열어 주세요."
  else
    printf '%s\n' "$LAUNCH_OUTPUT" >&2
    exit 1
  fi
else
  printf '%s\n' "$LAUNCH_OUTPUT"
fi
