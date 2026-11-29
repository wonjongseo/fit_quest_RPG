#!/bin/bash
# 기존 시뮬레이터 데이터를 보존하며, 가장 최신의 사용 가능한 iPhone을 선택한다.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
APP_PATH="$PROJECT_DIR/Builds/iOS/DerivedSimulator/Build/Products/Debug-iphonesimulator/FitQuestRPG.app"
if [[ ! -d "$APP_PATH" ]]; then echo "먼저 Tools/Build-iOS-Simulator.command를 실행하세요."; exit 1; fi
SIM_ID="${FITQUEST_IOS_SIMULATOR:-}"
if [[ -z "$SIM_ID" ]]; then
  SIM_ID="$(xcrun simctl list devices available --json | python3 -c '
import json,sys,re
entries=[]
for runtime,devices in json.load(sys.stdin)["devices"].items():
 if "iOS" not in runtime: continue
 version=tuple(map(int,re.findall(r"\d+",runtime)))
 for d in devices:
  if d.get("isAvailable") and d["name"].startswith("iPhone"):
   entries.append(((d["state"]=="Booted",version,d["name"].endswith("Pro")),d["udid"]))
if not entries: sys.exit("사용 가능한 iPhone Simulator가 없습니다.")
print(max(entries)[1])')"
fi
SIM_STATE="$(xcrun simctl list devices --json | python3 -c 'import json,sys; key=sys.argv[1]; print(next((d["state"] for ds in json.load(sys.stdin)["devices"].values() for d in ds if d["udid"]==key),"Missing"))' "$SIM_ID")"
if [[ "$SIM_STATE" == Missing ]]; then echo "해당 시뮬레이터를 찾지 못했습니다."; exit 1; fi
if [[ "$SIM_STATE" != Booted ]]; then xcrun simctl boot "$SIM_ID"; fi
xcrun simctl bootstatus "$SIM_ID" -b
open -a Simulator
xcrun simctl install "$SIM_ID" "$APP_PATH"
xcrun simctl launch "$SIM_ID" com.fitquest.rpg.ioshealthtest
echo "HealthKit 코드가 포함된 테스트 앱입니다. 시뮬레이터 결과를 실제 운동 기록 검증으로 간주하지 마세요."
