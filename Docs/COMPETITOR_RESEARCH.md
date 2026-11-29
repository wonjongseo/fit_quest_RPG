# 걷기 연동 게임 조사와 FitQuest 적용

조사 기준: 2026년 11월 공개된 앱 스토어 페이지와 이용자 후기. 스토어 다운로드 구간과 별점은 사용 규모의 대략적인 신호이며 월간 활성 사용자 수와 같지 않다. 앱별 OS·출시 시기·국가 차이도 있어 직접 순위로 단정하지 않는다.

## 관찰한 게임

| 게임 | 공개 사용 신호 | 후기에서 반복되는 가치와 불편 |
|---|---|---|
| Pikmin Bloom | Google Play 500만+ 다운로드, 4.8점, 리뷰 26.1만 개. 확인한 비교작 중 가장 큰 공개 스토어 신호다. | 걸음으로 모종·과일을 모으고 수집 세트를 채우며, 주간 걸음 목표를 친구와 함께한다. 귀여운 수집과 산책 동기는 호평이다. 걸음 정확도, 느려짐, 인벤토리·코인 제한은 불만이다. |
| Walkr | Google Play 100만+ 다운로드, 제3자 집계 약 7.6만 평가, 평균 4.2점. | 걸음이 우주 탐험 에너지와 행성 수집으로 바뀌는 간단한 인과가 장점이다. 후기 요약에는 과도한 광고, 에너지 상한으로 걸음 보상이 사라지는 점, 복잡한 안내와 추적 부정확이 반복된다. |
| Walking RPG (과거 Fitness RPG) | 제3자 Google Play 추정치 약 150만 다운로드. 집계 시점·플랫폼이 스토어 공식 수치와 다르다. | 장비 성장과 걷기 동기의 결합이 긍정적으로 언급된다. 추적·동기화 문제, 초반 안내, 반복 성장 구간과 과도한 결제 유도는 개선점으로 보고된다. |
| Zombies, Run! | Google Play 100만+ 다운로드. 개발자 설명은 누적 1,000만 러너라고 표기한다. 서로 다른 측정치라 합산하거나 직접 비교하지 않는다. | 에피소드형 음성 스토리와 추격 연출이 운동 시간을 늘리는 동기로 꼽힌다. GPS 정확도와 구독·구매 구조가 일부 후기의 불만이다. |

## FitQuest에 적용한 판단

1. **걷기 데이터를 즉시 이해되는 세계 보상으로 바꾼다.** 이미 구현한 일일 산책 여정·보상 요약을 유지하고 걸음 추가분은 상한 때문에 소멸하지 않게 한다. 반복적인 수집 퀘스트를 더 쌓기보다 걸음이 보스·장비·지역 해금에 어떻게 연결되는지 보여준다.
2. **정적인 자동 전투를 2D 추격 조작으로 보완한다.** 플레이어는 화면을 탭해 이동 목표를 정하고, 드래그를 따라 X/Y로 움직인다. 적은 화면 내 다른 위치를 차지하며 천천히 이동한다. 사거리 밖에서는 플레이어의 일반 공격과 자동 스킬이 발동하지 않으므로 적에게 다가가는 동작 자체가 플레이가 된다. 짧은 방향 스와이프는 재사용 대기시간이 있는 대시다.
3. **수동 조작을 강제하지 않는다.** 전투는 기존 자동 진행과 오프라인 보상을 유지한다. 이용자가 직접 화면을 조작할 때만 위치 추격과 대시가 개입한다. 실제 운동을 하지 않아도 기본 RPG 진행이 막히지 않도록 한다.
4. **후기에서 반복된 마찰을 피한다.** 첫 전투 힌트는 현재 사거리 상태에 맞춰 바뀐다. 강제 광고나 잃어버리는 걸음 상한을 이번 변경에 추가하지 않는다. 건강 데이터 정확도와 권한 상태를 정직하게 보여주는 일은 별도 출시 검증 과제로 유지한다.

## 출처

- [Pikmin Bloom Google Play 스토어 및 최근 후기](https://play.google.com/store/apps/details?hl=en&id=com.nianticlabs.pikmin)
- [Pikmin Bloom 설치 추정치와 평가 집계 (AppMetis)](https://appmetis.com/apps/google-play/pikmin-bloom--com.nianticlabs.pikmin)
- [Walkr Google Play 스토어](https://play.google.com/store/apps/details?id=com.fourdesire.spacewalk)
- [Walkr 이용자 후기 요약 (Chrome Stats)](https://chrome-stats.com/d/com.fourdesire.spacewalk/reviews)
- [Walking RPG 개발사 소개](https://www.shikudo.com/walkingr/)
- [Walking RPG 평가·후기 집계 (Chrome Stats)](https://chrome-stats.com/d/com.shikudo.fitrpg.google)
- [Zombies, Run! Google Play 스토어 및 후기](https://play.google.com/store/apps/details?hl=en-US&id=com.sixtostart.zombiesrunclient)

스토어 수치는 열람 시점에 보이는 Google Play 표기이며, 제3자 설치 수는 추정치다. 공개된 MAU/DAU가 아니므로 '가장 많이 쓰는 앱'의 정확한 순위로 표현하지 않는다. 후기는 모집단 전체의 의견이 아니라 공개된 사례와 집계 서비스의 요약이다.
