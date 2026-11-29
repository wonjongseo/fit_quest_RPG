#!/bin/bash
# Unity에서 Export iOS Health Simulator를 먼저 실행한다. 개발 인증서 없이 임시 서명으로 HealthKit entitlement를 포함한다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
EXPORT_DIR="$PROJECT_DIR/Builds/iOS/Simulator"
if [[ ! -d "$EXPORT_DIR/Unity-iPhone.xcodeproj" ]]; then
  echo "Unity에서 Tools > FitQuest > Export iOS Health Simulator를 먼저 실행하세요."
  exit 1
fi
mkdir -p "$PROJECT_DIR/TestResults"
xcodebuild -project "$EXPORT_DIR/Unity-iPhone.xcodeproj" -scheme Unity-iPhone \
  -configuration Debug -sdk iphonesimulator -destination 'generic/platform=iOS Simulator' \
  -derivedDataPath "$PROJECT_DIR/Builds/iOS/DerivedSimulator" \
  CODE_SIGNING_ALLOWED=YES CODE_SIGN_IDENTITY=- ARCHS=arm64 ONLY_ACTIVE_ARCH=YES build \
  > "$PROJECT_DIR/TestResults/IOSSimulatorBuild.log" 2>&1
python3 "$PROJECT_DIR/Tools/Verify-iOS-Simulator.py" "$PROJECT_DIR/Builds/iOS/DerivedSimulator/Build/Products/Debug-iphonesimulator/FitQuestRPG.app/FitQuestRPG"
printf '빌드 완료: %s\n' "$PROJECT_DIR/Builds/iOS/DerivedSimulator/Build/Products/Debug-iphonesimulator"
