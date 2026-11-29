#!/bin/bash
# Android Studio 또는 Gradle 8.9와 Android SDK 35가 필요하다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
GRADLE_BIN="${FITQUEST_GRADLE:-$HOME/.gradle/wrapper/dists/gradle-8.9-bin/90cnw93cvbtalezasaz0blq0a/gradle-8.9/bin/gradle}"
export JAVA_HOME="${JAVA_HOME:-/Applications/Unity/Hub/Editor/6000.6.9f1/PlaybackEngines/AndroidPlayer/OpenJDK}"
SDK_DIR="${ANDROID_SDK_ROOT:-$HOME/Library/Android/sdk}"
printf 'sdk.dir=%s\n' "$SDK_DIR" > "$PROJECT_DIR/Native/Android/local.properties"
"$GRADLE_BIN" -p "$PROJECT_DIR/Native/Android" --no-daemon :health:assembleRelease
cp "$PROJECT_DIR/Native/Android/health/build/outputs/aar/health-release.aar" "$PROJECT_DIR/Assets/Plugins/Android/FitQuestHealth.aar"
