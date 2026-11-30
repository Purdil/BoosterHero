# 높이 기반 맵 난이도 — 현재 구성

2026-11-17 수정. 기존 계절별 Easy/Normal 반복 규칙을 대체한다.

50m 맵을 생성할 때 해당 청크의 시작 높이로 난이도를 결정한다. 플레이어가 현재 서 있는 높이를 그대로 사용하지 않으므로 200m 경계 너머 미리 로드된 맵도 정확한 난이도를 가진다. 계절은 난이도와 독립적으로 100m마다 Spring → Summer → Fall → Winter 순환한다.

| 생성 높이 | 난이도 인덱스 | 후보 이름 | 플랫폼 수/50m | 발판 폭 배율 | 적 수/50m | 보호막 추첨/플랫폼 | 보호막 최대/50m |
|---|---:|---|---:|---:|---:|---:|---:|
| 0~199m | 0 | Easy | 40 | 1.10 | 1 | 6% | 2 |
| 200~399m | 1 | Normal | 40 | 1.00 | 2 | 12% | 4 |
| 400~599m | 2 | Advanced | 36 | 0.90 | 3 | 18% | 6 |
| 600~799m | 3 | Hard | 36 | 0.82 | 4 | 24% | 8 |
| 800~999m | 4 | Expert | 32 | 0.74 | 5 | 30% | 10 |
| 1000m 이상 | 5 | Master | 32 | 0.66 | 6 | 36% | 12 |

높이 구간은 경계 포함/끝 제외다. 199.999m는 0단계, 200m는 1단계다. 1000m 이후 난이도는 5단계에 고정되며 테마와 배치 랜덤 선택은 계속된다. 첫 플레이어 시작 발판은 맵 바닥보다 약 3m 높으므로 HUD의 시작 위치 기준 점수와 맵 원점 기준 높이에는 그만큼 차이가 있을 수 있다.

## 맵 구성

4개 계절 × 6개 난이도 × A/B/C = 72개 프리팹을 등록했다. 기존 24개 프리팹/GUID를 보존하면서 새 프로필로 재구성하고, 상위 난이도 48개를 추가했다. 테마 순서와 높이의 조합으로 실제 등장 가능한 계절/난이도 후보를 선택하며, 최고 난이도 이후에는 모든 계절이 계속 순환한다.

- A는 좌우 교대, B는 두 발판 단위의 좌우 이동, C는 곡선 형태의 수평 이동 패턴이다. 계절·난이도·패턴별 고정 시드로 작은 위치 차이도 구성한다.
- 난이도가 높을수록 발판 폭은 감소하고 수평 이동 폭, 적 수와 순찰 속도는 증가한다. 발판 줄 수 감소로 수직 간격도 단계적으로 증가한다.
- 각 면의 첫/마지막 발판은 동일한 기준 높이에 두어 서로 다른 맵 사이의 경계 간격이 갑자기 커지지 않게 한다. 시작/마지막 발판에는 적을 배치하지 않는다. 승인된 계절 메시·재질·장식을 재사용한다.
- 플랫폼별 보호막 지점은 총 2,592개다. 아이템 크기는 발판 폭과 관계없이 일정하다. 확률과 최대 수를 함께 적용하며, 최대 수는 최소 보장 수가 아니다.

## 런타임 책임

- `HeightMapProgressionSO`: 높이 → 난이도/계절 구간 계산. 설정은 `Assets/_Project/_Data/_SO/MapData/HeightMapProgression.asset`이다. Difficulty Step Height=200, Maximum Difficulty Height=1000, Theme Step Height=100.
- `MapManager`: 생성 청크 높이로 난이도와 계절을 조회하고 해당 후보를 선택한다. 보호막도 같은 높이 난이도를 사용한다. 선택된 프리팹의 메타데이터가 진행 난이도를 정하지 않는다.
- `MapSelector`: 해당 계절/난이도의 A/B/C 후보를 소진하기 전에는 반복하지 않는다. 후보가 없는 난이도를 Easy/Normal로 나머지 연산해 되돌리는 기능은 제거했다. 같은 100m 블록 내 중복과 재셔플 직후 직전 후보 반복을 가능한 범위에서 피한다.
- `MapData.mapLevel`: 높이 규칙으로 요청된 난이도에 맞는 후보를 분류하는 콘텐츠 메타데이터다.
- `MapStage.Difficulty`: 현재 배치 높이에 의해 런타임에 지정된 난이도다.
- 맵/아이템 배치/수집 상태는 청크별로 캐시한다. 되돌아와도 재추첨하거나 수집 아이템을 복원하지 않는다. 새 게임에는 이력을 초기화한다.
- `ShieldSpawnPolicy.asset`: 기본 확률 6%, 단계당 +6%, 기본 최대 2개, 단계당 +2개, 개수 상한 12개다.

## 제작과 검증

현행 제작 소스는 `ArtSource/EarthTower/ConfigureHeightDifficultyMaps.cs`다. `_GameScene`을 연 Edit Mode에서 다음을 실행한다.

```powershell
unity command script run --file ArtSource/EarthTower/ConfigureHeightDifficultyMaps.cs --entry ConfigureHeightDifficultyMaps.Main --project-path C:\_UnityProject\BoosterHero
```

`Build50mMaps.cs`와 `ConfigureMapVariants.cs`는 이전 2단계 구성의 제작 이력이다. 현행 구성을 다시 만들 때는 위 소스를 사용한다.

- 구성 보고서: `HeightDifficultyMaps.json`.
- 정적 검증: `HeightMapValidation.json`. 72개 맵, 2,592개 플랫폼, 시작 지점·풀 참조·마커·아이템 크기·A/B/C 배치 차이·폭/높이 간격·난이도 경계를 확인했다(11,438개 검사).
- Play Mode: `HeightRuntimeValidation.json`. 0~1600m의 33개 청크와 앞뒤 선로딩에서 정확한 높이 난이도/계절/보호막 상한, 캐시 재진입, 24개 계절/난이도 조합의 A/B/C 비반복, 72개 맵에서 실제 플레이어 시작 접지를 확인했다(777개 검사).
- 전체 경로 완주와 모든 적 조합의 실제 조작 난이도, 모바일 실기기 성능, 전체 빌드는 미검증이다. 발판 간격 검사는 완주 가능성 보증이 아니다. 임시 검증 코드는 삭제했다.

## 변경 파일

신규 `HeightMapProgressionSO.cs`와 설정 에셋, 기존 `MapManager.cs`·`MapSelector.cs`·`MapStage.cs`·`MapData.cs`, `DifficultyItemSpawnPolicySO.cs`와 `ShieldSpawnPolicy.asset`, `_GameScene.unity`, 풀 매니저 에셋을 변경했다. 기존 24개 맵 프리팹과 관련 풀/맵 데이터를 갱신하고 신규 48개 맵 프리팹·PoolItem·MapData 및 메타데이터를 추가했다. 영구 제작 소스와 구성/검증 보고서, 이 문서 및 이전 문서의 현행 안내를 추가했다. 무관한 기존 작업은 유지했다.
