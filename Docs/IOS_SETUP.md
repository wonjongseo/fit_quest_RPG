# iOS 빌드와 기기 테스트

Unity 6000.6.9f1의 iOS 지원 모듈과 Xcode가 필요하다. 동일 프로젝트 Editor가 켜져 있으면 별도 batchmode를 실행하지 않는다.

## 시뮬레이터

1. Unity **Tools → FitQuest → Export iOS Health Simulator**로 `Builds/iOS/Simulator`에 내보낸다.
2. `Tools/Build-iOS-Simulator.command`를 실행한다. ARM64 iOS Simulator 앱을 임시(ad hoc) 서명으로 컴파일한다. HealthKit entitlement를 포함하기 위해 서명을 생략하지 않는다. 개발 인증서는 필요 없다.
3. 결과는 `Builds/iOS/DerivedSimulator/Build/Products/Debug-iphonesimulator/FitQuestRPG.app`이다.

시뮬레이터 앱 ID는 `com.fitquest.rpg.ioshealthtest`다. Mock 심벌을 넣지 않으므로 HealthKit 공급자를 사용한다. 건강 데이터가 없을 때 가짜 경험치를 지급하지 않는다. 시뮬레이터 데이터는 실제 운동 검증 자료가 아니다.

## 실제 iPhone에 설치하기 — 터미널 명령 없이

이 프로젝트에는 Unity 메뉴 **Tools → FitQuest → Build and Install on Connected iPhone**이 있다. 이 메뉴는 프로젝트를 iPhone용으로 내보내고, 개발 서명으로 빌드한 뒤, 연결된 iPhone에 업데이트 설치하고 앱을 실행한다.

처음 한 번만 준비한다.

1. Mac에 Xcode와 Unity 6000.6.9f1의 **iOS Build Support**가 설치되어 있어야 한다.
2. Xcode를 한 번 실행해 라이선스 안내를 마치고 **Xcode → Settings → Accounts**에서 Apple 계정으로 로그인한다. 무료 Apple 계정도 개인 기기 개발 테스트에 쓸 수 있다.
3. iPhone을 케이블로 연결하고 잠금을 푼다. “이 컴퓨터를 신뢰하겠습니까?”가 뜨면 **신뢰**를 누른다.
4. iPhone **설정 → 개인정보 보호 및 보안 → 개발자 모드**를 켜고 안내에 따라 재시동한다. 처음 개발 앱을 실행하면 **설정 → 일반 → VPN 및 기기 관리**에서 개발자 앱을 신뢰해야 할 수 있다.
5. Unity에서 프로젝트를 열고 **Tools → FitQuest → Build and Install on Connected iPhone**을 누른다. 첫 빌드는 시간이 걸린다. Xcode가 팀을 묻는 경우 Xcode 계정에서 본인 팀을 선택한다.

Unity 메뉴에서 자동 설치가 실패하면 수동 경로를 쓴다.

1. **Tools → FitQuest → Export iOS Device**를 누른다.
2. Finder에서 프로젝트 폴더의 `Builds/iOS/Device/Unity-iPhone.xcodeproj`를 연다.
3. Xcode 왼쪽 프로젝트 아이콘을 누르고 **TARGETS → Unity-iPhone → Signing & Capabilities**에서 **Automatically manage signing**을 켠 뒤 Team에서 본인 팀을 선택한다.
4. 상단 실행 대상에서 연결한 iPhone을 선택하고 ▶ **Run**을 누른다. Xcode가 앱을 빌드·설치·실행한다.

Unity 메뉴 자동 설치는 연결된 iPhone이 한 대일 때 자동으로 찾는다. Xcode 계정과 iPhone을 먼저 준비해 두고, USB 연결·잠금 해제 상태에서 실행하면 된다. 앱 업데이트는 기존 설치 데이터를 유지한다. 앱을 삭제하지 않는다.

현재 앱 ID는 `com.fitquest.rpg`다. 이 개발 빌드는 개인 기기 테스트용이며 App Store 제출물이 아니다. 개발 팀 선택이나 설치가 막히면 Unity 메뉴를 다시 누르기 전에 Console의 오류 문구를 확인한다. 빌드 오류는 `TestResults/IOSDeviceBuild.log`에도 저장된다.

## 권한과 확인 순서

앱의 설명을 읽은 뒤 연결을 누르고 iOS 건강 권한 창에서 걸음 수 읽기를 허용한다. 허용하지 않아도 전투가 동작해야 한다. HealthKit은 읽기 거부와 데이터 부재를 구별해 주지 않으므로 빈 결과를 권한 허용 성공으로 보고하지 않는다.

- 첫 실행·연결하지 않음·권한 허용·거부·철회·앱 복귀를 각각 확인한다.
- 데이터가 있다면 동기화 반복/앱 재실행에도 같은 기록 보상이 다시 지급되지 않아야 한다.
- 실제 건강 원본/저장 JSON은 개발 로그나 외부 분석 서버로 내보내지 않는다. 검증 보고에는 성공 여부만 기록한다.
- 테스트를 위해 기존 앱을 삭제하면 진행 기록이 사라지므로 삭제하지 않고 업데이트 설치한다.

HealthKit 프레임워크, entitlement, 읽기 목적 설명은 Editor 후처리에서 설정한다. 실행한 결과와 미완료 항목은 TestResults의 iOS 로그 및 CHANGELOG.md에 기록한다.

시뮬레이터 실행은 `Tools/Run-iOS-Simulator.command`로 자동화했다. 최신 사용 가능한 iPhone을 선택하며 `FITQUEST_IOS_SIMULATOR`로 특정 UUID를 지정할 수 있다. 서명된 실기기 앱은 `FITQUEST_IOS_DEVICE=기기식별자 Tools/Install-iOS-Device.command`로 설치·실행한다. 건강 권한은 기기에서 사용자가 직접 승인한다.

최근 변경: Unity 메뉴 **Build and Install on Connected iPhone**이 위의 내보내기·개발 빌드·설치·실행을 자동화한다. 컴퓨터 명령을 직접 입력하지 않아도 된다.
