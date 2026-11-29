#!/bin/bash
# 서명된 개발 앱을 지정한 본인 기기에 업데이트 설치한다. 기존 데이터는 삭제하지 않는다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
: "${FITQUEST_IOS_DEVICE:?FITQUEST_IOS_DEVICE에 설치할 기기 식별자를 지정하세요.}"
APP_PATH="$PROJECT_DIR/Builds/iOS/DerivedDevice/Build/Products/Debug-iphoneos/FitQuestRPG.app"
if [[ ! -d "$APP_PATH" ]]; then echo "먼저 iPhone용 빌드를 완료하세요."; exit 1; fi
xcrun devicectl device install app --device "$FITQUEST_IOS_DEVICE" "$APP_PATH"
xcrun devicectl device process launch --device "$FITQUEST_IOS_DEVICE" com.fitquest.rpg
