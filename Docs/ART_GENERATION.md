# 아트 생성 기록

2026-11-21. 내장 imagegen 도구로 생성하고 실제 Unity Resources에 복사했다. 외부 게임 캐릭터나 상표를 참조하지 않았다. 생성 이미지는 독점성이나 법적 권리 검토 완료를 보증하는 자료가 아니다.

## 최종 자산과 프롬프트 내용

경로 기준: `Assets/_Project/Resources/AdventureArt/`.

- `Forest.png`: 16비트 픽셀 아트, 3:2 가로 숲 전투 공터. 청록색 고목·이끼 낀 석조 아치·따뜻한 햇빛. 하단 1/3은 캐릭터가 서는 풀길. 인물·UI·문자 없음.
- `Hero.png`: 투명 배경 전신 픽셀 모험가. 밤색 머리, 청록 망토, 황토 스카프, 크림 튜닉, 갈색 부츠와 배낭, 은색 검. 오른쪽을 향한 3/4 자세, 선명한 픽셀 덩어리.
- `Slime.png`: 투명 배경 숲 슬라임. 에메랄드 몸, 새싹, 짙은 눈, 금빛 잎 하이라이트. 왼쪽을 향한 자세.
- `Guardian.png`: 투명 배경 이끼 석상 골렘. 호박색 눈, 청록 룬, 나무 그루터기 왕관, 주먹. 왼쪽을 향한 3/4 자세.

위 내용은 사용한 프롬프트의 한국어 기록이다. 생성 모드는 built-in imagegen, 캐릭터 3종은 transparent_background=true, 배경은 false였다. Unity에서 Point 필터와 Sprite 형식으로 가져온다. 프레임별 애니메이션 시트는 아직 없다.

## 코드로 만든 UI

`Tools/Art/generate_icons.py`는 Pillow 도형으로 직접 그린 검·발걸음·동전·캐릭터·퀘스트·가방·방패 아이콘과 모서리 패널을 만든다. 결과는 같은 폴더의 `Icon-*.png`, `UiRounded.png`, `UiWhite.png`다. 외부 아이콘 팩을 복사하지 않았다.

Noto Sans CJK 폰트의 OFL 라이선스는 `Assets/_Project/Resources/Fonts/OFL.txt`에 보관한다.
