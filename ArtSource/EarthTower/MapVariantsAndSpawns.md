# 테마별 맵 후보와 시작 위치

> 2026-11-17: 아래 24개/2단계 내용은 이전 구성이다. 현재는 높이 기반 6단계, 총 72개 맵을 사용한다. [HeightDifficultyMaps.md](HeightDifficultyMaps.md)와 `ConfigureHeightDifficultyMaps.cs`가 현행 기준이다.

## 구성

| 테마 | Easy (mapLevel 0) | Normal (mapLevel 1) |
|---|---|---|
| Spring | A / B / C | A / B / C |
| Summer | A / B / C | A / B / C |
| Fall | A / B / C | A / B / C |
| Winter | A / B / C | A / B / C |

4개 테마 × 2개 난이도 × 각 3개 맵 = 24개 맵입니다. 기존 A/B 프리팹과 GUID는 보존하고 시작 지점만 추가했습니다. 새 C 8종은 각 테마의 현재 승인된 A 아트를 바탕으로 발판의 좌우 위치와 일부 중간 높이를 바꾼 실제 배치 변형입니다. 메시·재질·장식 프리팹은 공유합니다.

맵 프리팹: `Assets/_Project/_Prefabs/EarthTower/{테마}/Stages50m/`

MapData / PoolItem: `Assets/_Project/_Data/_SO/MapData/`, `Assets/_Project/_Data/_SO/PoolItem/`

신규 C의 풀 초기 개수는 0으로 설정해 실제 선택될 때 생성합니다. 기존 풀 초기 개수는 유지했습니다. 24개 후보 모두 선택 목록과 풀에 등록했습니다.

## 유지한 선택 규칙

- 개별 맵 50m, 테마 100m. 0~50m Spring Easy, 50~100m Spring Normal, 이후 Summer/Fall/Winter 순환.
- 각 (테마, 난이도)의 A/B/C를 한 번씩 뽑은 뒤 다시 섞습니다. 재섞기 경계에서도 가능하면 직전 맵을 피합니다.
- 같은 테마 블록의 이미 사용한 프리팹은 제외합니다.
- 청크별 선택은 캐시하므로 되돌아가거나 다시 로드해도 해당 청크의 맵은 바뀌지 않습니다.
- 동일 프리팹을 다른 이름의 MapData로 중복 등록해 후보 수를 부풀리지 않습니다.

## 시작 위치

24개 프리팹 모두 실제 정면의 가장 낮은 발판에 `PlayerSpawnPoint`를 추가했습니다. 해당 오브젝트에는 `MapSpawnPoint` 컴포넌트가 있으며, MapStage의 playerSpawnPoint와 연결돼 있습니다.

- 위치는 **발이 닿을 바닥 점**입니다. 플레이어 루트/몸 중심 위치가 아닙니다.
- Support에는 해당 발판의 BoxCollider가 연결돼 있습니다.
- Face Index는 TowerSurface의 면 번호이며 이번 시작 지점은 정면(0)입니다. 아트 오브젝트 이름의 F0/F2와 런타임 면 번호가 반드시 같지는 않습니다.
- 마커는 발판의 자식이므로 발판을 옮기면 함께 따라갑니다. 사용자 지정 맵은 마커를 추가하고 Support와 MapStage 참조를 지정하면 됩니다.

GameFlowManager는 모든 Start 초기화 이후 첫 청크의 랜덤 선택을 유지한 채 로드를 확인합니다. 그 스테이지의 마커로 SurfaceAgent와 Rigidbody를 배치하고, 콜라이더 최하단을 발판 위 0.002m에 맞춥니다. 지정된 Support를 실제 발 프로브가 감지하는지 확인한 뒤 접지 상태를 준비합니다. 물리가 한 번 돌 때까지 기다리거나 공중에서 떨어뜨려 정렬하지 않습니다.

위치와 Idle 준비가 끝나야 IsInitialized를 알리고 시작 버튼을 활성화합니다. 준비에 실패하면 명시적인 오류를 내고 시작을 허용하지 않습니다. 점수의 시작 기준도 새 위치로 맞춰 초기 이동이 점수/기록으로 계산되지 않습니다.

## 메인 Idle와 게임 시작

메인의 게임 시간, 조작, 물리 및 맵 진행 정지는 유지합니다. 캐릭터의 표시용 Animator만 UnscaledTime으로 Idle 클립을 재생합니다. 플레이어 FSM의 Update는 실행하지 않습니다.

시작 버튼의 LitMotion 퇴장 연출 동안에도 Idle을 유지합니다. 실제 Playing 진입 시 Animator의 원래 updateMode를 복구하고 0.1초 블렌드로 접지된 Idle FSM에 연결합니다. 따라서 시작 직후 Fall로 들어가거나 발판으로 낙하하지 않습니다. 일시정지 시에는 일반 애니메이션도 함께 정지합니다.

## 제작 소스

`ConfigureMapVariants.cs`는 영구 에셋 제작 소스입니다. Unity CLI의 script run으로 Edit Mode에서 실행합니다. 기존 맵을 보존하면서 누락된 C 후보와 시작 마커를 구성하고 선택/풀 목록을 연결합니다.

기존 `Build50mMaps.cs`는 A/B 기본형 제작용입니다. 이를 실행한 경우 이 ConfigureMapVariants 소스를 이어서 실행하여 24개 후보 등록과 시작 마커 구성을 적용하세요.

구성 보고서: MapVariantsAndSpawns.json.
실행 검증 보고서: MapSpawnValidation.json.

## 검증 범위

- 24개 후보의 고유 프리팹 및 난이도별 3종의 서로 다른 발판 배치.
- 24개 맵 전부에서 지정 발판 배치 성공, 발-바닥 간격 0.01m 이내, 접지 판정.
- 각 테마/난이도의 3회 셔플 동안 후보 소진 전 비반복 및 재섞기 경계 비반복.
- 25개 청크(0~1,200m 위치 조회)의 50m/100m 진행과 캐시 재진입 동일성.
- Time.timeScale=0에서 월드 위치/게임 시간은 고정되며 Idle normalizedTime과 실제 뼈대 회전은 변화.
- 초기 점수 0 및 거짓 최고 기록 표시 방지.
- 시작 전환 후 일반 애니메이션 모드 복구, Idle/접지 유지 및 발판과 0.04m 이내 간격 유지.

총 312개 확인을 통과했습니다. 실제 모바일 기기의 성능 및 모든 발판 구간의 플레이 난이도/완주 가능성을 검증한 결과는 아닙니다. 검증용 임시 C# 코드는 삭제했습니다.
