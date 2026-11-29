#!/bin/bash
# Unity에서 Export iOS Device를 실행한 뒤 개발 팀을 지정한다. 스토어 업로드는 수행하지 않는다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
EXPORT_DIR="$PROJECT_DIR/Builds/iOS/Device"
: "${FITQUEST_APPLE_TEAM:?FITQUEST_APPLE_TEAM에 Xcode 개발 팀 ID를 지정하세요.}"
if [[ ! -d "$EXPORT_DIR/Unity-iPhone.xcodeproj" ]]; then
  echo "Unity에서 Tools > FitQuest > Export iOS Device를 먼저 실행하세요."
  exit 1
fi
DESTINATION="generic/platform=iOS"
if [[ -n "${FITQUEST_IOS_DEVICE:-}" ]]; then DESTINATION="id=$FITQUEST_IOS_DEVICE"; fi
mkdir -p "$PROJECT_DIR/TestResults"
xcodebuild -project "$EXPORT_DIR/Unity-iPhone.xcodeproj" -scheme Unity-iPhone \
  -configuration Debug -sdk iphoneos -destination "$DESTINATION" \
  -derivedDataPath "$PROJECT_DIR/Builds/iOS/DerivedDevice" \
  -allowProvisioningUpdates -allowProvisioningDeviceRegistration \
  DEVELOPMENT_TEAM="$FITQUEST_APPLE_TEAM" CODE_SIGN_STYLE=Automatic \
  CODE_SIGN_IDENTITY='Apple Development' ARCHS=arm64 ONLY_ACTIVE_ARCH=YES build \
  > "$PROJECT_DIR/TestResults/IOSDeviceBuild.log" 2>&1
printf '빌드 완료: %s\n' "$PROJECT_DIR/Builds/iOS/DerivedDevice/Build/Products/Debug-iphoneos"
