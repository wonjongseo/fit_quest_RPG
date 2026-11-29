#!/bin/bash
# Unity가 이미 실행 중이면 프로젝트 메뉴를 이용하여 중복 실행을 피한다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity"
if pgrep -f "Unity.app/Contents/MacOS/Unity.*${PROJECT_DIR}" >/dev/null; then
  echo "이 프로젝트의 Unity가 실행 중입니다. Tools > FitQuest > Play in Device Simulator를 누르세요."
  exit 0
fi
exec "$UNITY" -projectPath "$PROJECT_DIR" -buildTarget StandaloneOSX -executeMethod FitQuest.Editor.SimulatorLauncher.Play -logFile /tmp/fitquest-simulator.log
