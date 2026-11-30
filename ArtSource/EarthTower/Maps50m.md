# 50m 맵 선택 / 100m 테마 전환

> 2026-11-17: 아래 내용은 이전 구성 이력이다. 현행은 200m마다 난이도가 상승하고 1000m에서 최고 단계가 되는 72개 맵 구성이다. [HeightDifficultyMaps.md](HeightDifficultyMaps.md)를 참고한다.

현재 구성은 테마별 Easy/Normal 각 A/B/C, 총 24개 후보와 프리팹별 시작 위치입니다. 아래 A/B 16개 내용은 최초 제작 이력이며, 최신 구성·시작점·검증 범위는 [MapVariantsAndSpawns.md](MapVariantsAndSpawns.md)를 참고하세요.

정정된 요청 기준: 개별 맵은 50m, 테마는 100m입니다.

| 높이 구간 | 테마 | 현재 등록된 난이도 후보 |
| --- | --- | --- |
| [0, 50) | Spring | Easy A/B 중 선택 |
| [50, 100) | Spring | Normal A/B 중 선택 |
| [100, 150) | Summer | Easy A/B 중 선택 |
| [150, 200) | Summer | Normal A/B 중 선택 |
| [200, 250) | Fall | Easy A/B 중 선택 |
| [250, 300) | Fall | Normal A/B 중 선택 |
| [300, 350) | Winter | Easy A/B 중 선택 |
| [350, 400) | Winter | Normal A/B 중 선택 |
| [400, 450) | Spring | Easy 후보의 남은 맵부터 선택 |

## 구조와 설정

ChunkSystem의 generateIntervalY=50, MapManager의 chunksPerMapLevel=1, mapLevelsPerTheme=2입니다.
MapTypeCycle은 Spring/Summer/Fall/Winter이며, (50m × 1레벨 × 2레벨) = 100m마다 다음 테마입니다.
ChunkSystem은 높이 조회만, MapManager는 진행·선택 캐시·풀 인스턴스 관리를 담당합니다.

MapSelector는 기존 (mapLevel, mapType) 조건을 유지합니다. 요청 mapLevel은 50m마다 증가합니다.
정확한 난이도 레벨이 없으면 기존 repeatLevelCount=2 규칙으로 0/1 후보를 반복 조회합니다.
따라서 현재 콘텐츠는 매 테마 안에서 Easy/Normal 순서이고, 추후 높은 mapLevel 데이터를 추가하면 정확한 레벨의 후보가 우선됩니다.

## 무중복 랜덤 정책

- 같은 (해석된 난이도 레벨, 테마)의 후보를 중복 없이 한 번씩 사용한 뒤 다시 섞습니다.
- 재섞는 경계에서도 다른 후보가 있으면 직전과 같은 맵을 피합니다.
- 같은 100m 테마 블록 안에서 이미 예약/선택된 프리팹은 제외합니다.
- 다른 MapData가 같은 프리팹을 가리키면 같은 맵으로 취급해 중복 후보를 제거합니다.
- 이미 선택된 맵은 청크 캐시에 남기므로 회수 후 재진입해도 바뀌지 않습니다. ResetMap은 선택 이력을 초기화합니다.
- 후보가 모두 제외되면 임의로 중복 맵을 반환하지 않고 실패/경고로 처리합니다.
- 유한한 후보를 소진한 뒤에는 다시 섞어 재사용합니다. 무한히 새로운 맵을 생성한다는 의미는 아닙니다.

## 콘텐츠

봄·여름·가을·겨울 각각 Easy A/B, Normal A/B, 총 16개 프리팹을 등록했습니다.
경로는 `Assets/_Project/_Prefabs/EarthTower/{Spring,Summer,Fall,Winter}/Stages50m/`입니다.
MapData/PoolItem은 각각 `Spring_50m_Easy_A` 등의 같은 이름으로 기존 SO 폴더에 있습니다.

기본형: 각 면 10줄(총 40개 발판), 높이 간격 5m, 발판 길이 배율 1.10.
상급형: 각 면 9줄(총 36개 발판), 높이 간격 5.5m, 발판 길이 배율 0.85.
A/B는 좌우 교차 순서와 결정된 위치 오프셋이 다르므로 동일 맵을 이름만 바꾼 것이 아닙니다.
경계의 마지막 발판→다음 첫 발판 간 높이는 5~6m로 구성했습니다.

흙 몸통만 8×8×50 메시로 확장했습니다. 나무/프랍은 원래 크기이며 위치만 새 높이에 맞췄습니다.
몸통/발판/장식의 공유 메시·재질·아틀라스는 유지하고, 계절별 환경 삼각형은 50m 구간당 약 12,884~22,436입니다.
기존 30m 프리팹과 Blender 원본은 보존했으며 실제 선택/풀 목록만 새 50m 맵으로 바꿨습니다.
고슴도치는 기존 EnemyGroundProbe/FSM을 유지합니다. 원본 Enemy 코드를 변경하지 않았습니다.

## 검증

- 49.99/50/99.99/100/199.99/200 경계에서 정확한 [StartY, EndY) 청크 조회.
- 실제 Play Mode로 0~750m 구간의 테마/난이도 선택, 회수·복귀 확인.
- 후보 바구니 소진 전 비반복, 재섞기 직후 비반복, 100m 내 중복 배제, 캐시 보존 확인.
- 동일 프리팹을 가리키는 임시 별칭 MapData를 넣어 중복 제거 및 제외 후보 처리 검증.
- 50m 몸통 사이 간격 0, 초기 세 맵 발판 116/116 레이캐스트 적중.
- 임시 테스트 오브젝트와 ScriptableObject는 즉시 삭제했으며 테스트 스크립트를 Assets에 남기지 않았습니다.
- `Maps50m_Runtime_Validation.json`, `MapSelector_Runtime_Validation.json`: 실제 검증 결과.
- `Maps50m_Runtime.png`: 런타임 리뷰 카메라 이미지 (Overlay UI 제외).
- 모바일 실기기 입력·성능은 아직 검증하지 않았습니다.

`Build50mMaps.cs`는 영구 에셋 제작 원본이며 테스트 스크립트가 아닙니다.
Edit Mode에서 실행하면 누락된 50m 변형을 생성하고 선택 목록을 연결합니다. 기존 변형은 보존합니다.
특정 변형을 재제작하려면 해당 Stages50m 프리팹을 Unity에서 삭제한 후 실행합니다.
가을 추가 검증은 `Fall/Unity_Fall_Validation.json`에 기록했습니다. Play Mode 0~1,150m 전환·캐시·후보 비반복 및 가을 발판 76/76 적중을 확인했습니다.




겨울 추가(2026-11-09): Winter/README.md 참조. Play Mode 0~1,575m에서 4계절 순환과 비중복 선택, 겨울 발판 76/76 적중을 확인했습니다. 겨울 환경은 50m당 13,292~14,220트라이이며 공용 재질 1개, 1024 알베도/노멀을 사용합니다.


봄 스타일 교체: 컨펌된 BlockStyle v4의 벚꽃 3종, 네모 발판·꽃·풀·지층 장식과 별도 블록 배경으로 4종을 교체했습니다. 기존 GUID·난이도·배치·선택 정책은 유지합니다. Spring/BlockStyle_v4/README.md 참조. 이전 봄 프로젝트 에셋 63개는 참조 검사 후 삭제했습니다.

