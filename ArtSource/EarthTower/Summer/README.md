현재 적용본: `BlockStyle_v2/README.md`의 컨펌된 소품3종 키트입니다. 아래는 이전 제작 이력입니다.

현재 적용본: `BlockStyle_v1/README.md`의 컨펌된 블록 스타일 키트입니다. 아래는 이전 제작 이력입니다.

# 여름 흙 탑 — 모바일용 Blender 컨펌 원본

현재 게임 씬은 50m 맵 / 100m 테마 진행으로 갱신했습니다. 최신 선택 규칙과 50m 프리팹은 `../Maps50m.md`를 참고하십시오. 아래 30m 적용/컨펌 내용은 제작 이력입니다.

## Unity 적용 및 봄/여름 선택 연결 (2026-11-02)

컨펌된 해변 수정본을 봄과 같은 파이프라인으로 프로젝트에 추가했습니다.

- 여름 맵: `Assets/_Project/_Prefabs/EarthTower/Summer/Summer_EarthTower_Stage.prefab`
- 개별 프랍 29종: 같은 Summer 폴더의 `Props/` (맵에는 95개 중첩 인스턴스).
- FBX와 공통 재질·텍스처: `Assets/_Project/_Graphics/EarthTower/Summer/`.
- 맵 데이터: `Assets/_Project/_Data/_SO/MapData/Summer_EarthTower_MapData.asset`.
- 풀 등록: `Assets/_Project/_Data/_SO/PoolItem/Summer_EarthTower_PoolItem.asset`.

여름 환경은 9,740 tris와 공통 불투명 재질 1개를 유지합니다. 컬러·노멀 아틀라스는 1024 크기이며 Android/iPhone ASTC 6×6 설정을 지정했습니다.
몸통/발판 Ground BoxCollider 25개, 기존 Non Friction 물리 재질, 기존 고슴도치 1개를 봄과 같은 방식으로 구성했습니다.
스튜디오 바다 배경과 흰 물결선, 참조 캐릭터는 FBX에 내보내지 않았습니다.

### 선택 규칙

MapSelector의 맵 목록에 Spring/level 0과 Summer/level 0을 모두 등록했습니다.
기존 `(mapLevel, mapType)` 검색과 같은 타입 내 랜덤 선택, repeatLevelCount=1 반복 규칙은 유지합니다.
MapManager는 선택 요청 시 `mapTypeCycle` 목록을 맵 레벨별로 순환합니다. 현재 씬은 `[Spring, Summer]`입니다.
`chunksPerMapLevel=1`, 청크 높이 30이므로 **0~30 봄, 30~60 여름, 60~90 봄, 90~120 여름** 순서입니다.
`chunksPerMapLevel`을 늘리면 계절 하나가 유지되는 구간 수를 늘릴 수 있습니다.
순환 목록이 비어 있으면 기존 CurrentMapType 고정 동작을 사용합니다.
진행/풀/로드 상태 소유권은 MapManager에 유지했고 ChunkSystem은 변경하지 않았습니다.

### 검증

- FBX 95개 요소의 배치를 참조 모델과 비교: 최대 bounds 오차 약 0.0000012.
- 실제 Play Mode 최초 구간 0/1/2: 봄/여름/봄 자동 생성.
- 높이 105 조건의 구간 2/3/4/5: 봄/여름/봄/여름 생성, 구간 0 회수.
- 순환 목록이 비어 있는 고정 Summer 모드에서도 기존 동작 확인.
- 순환 모드 복귀 후 풀 인스턴스 3개 재사용, 초기 봄/여름/봄 복원.
- 봄/여름 몸통 경계 간격 0. 여름 발판 24개 모두 Ground 레이캐스트 적중.
- 플레이어 착지 확인. 검증 중 새 Console Error 없음 (기존 SRDebugger EventSystem 경고는 별도).
- `Unity_SeasonCycle_Validation.json`: 실제 런타임 결과.
- `Previews/Unity_Summer_Prefab.png`: Unity 여름 프리팹 렌더.
- `Previews/Unity_SpringSummer_Streaming.png`: 실제 로드된 봄/여름 구간의 런타임 리뷰 카메라 렌더.

테스트 코드는 Editor 메모리에서만 실행했고 임시 카메라는 즉시 제거했습니다.
실제 모바일 GPU/FPS와 입력 체감은 아직 검증하지 않았습니다.

재생성은 `export_unity_summer.py` → Editor `BuildUnitySummer.cs` → `ConnectUnitySummer.cs` 순서입니다.
세 파일은 Assets 밖의 영구 제작 원본입니다.

## 컨펌 제작 기록: 바다·모래 테마 수정본

`Summer_EarthTower_Beach_Approval.blend`가 최신 컨펌 대상입니다.
녹색 잔디 발판을 밝은 모래색으로, 해바라기 묶음을 조개·불가사리·청록색 산호로, 넓은 잎 식물을 간결한 해변 풀로 바꿨습니다.
몸통은 같은 흙 메시를 유지하며 밝은 해변 흙색으로 조정했고, 상단은 장식 없는 평평한 흙 단면을 유지했습니다.
야자수와 몸통/발판 배치는 이전과 같습니다.

- 전체 환경 **9,740 tris**, 야자수 312 tris/그루.
- 조개·불가사리·산호 묶음 78 tris, 해변 풀 묶음 6 tris.
- 95개 환경 요소 전체가 같은 불투명 재질 하나를 사용합니다.
- `SummerBeachKit_Albedo_1024.png` 한 장과 같은 UV의 `SummerBeachKit_Normal_1024.png` 한 장을 공유합니다.
- 조개 무늬와 모래 잔물결은 노멀 아틀라스로 표현합니다.
- 전체 렌더: `Previews/SummerBeach_Approval.png`.
- 발판/프랍 근접 렌더: `Previews/SummerBeach_Detail.png`.
- 실제 수치 및 검사: `SummerBeach_ModelReport.json`, `SummerBeach_Validation.json`.
- 영구 제작 원본: `refine_summer_beach.py` (이전 여름 .blend를 읽어 해변 수정본을 별도로 저장).

주변 청록색 바다와 흰 물결선은 컨펌용 스튜디오 배경입니다. 게임용 수면이나 배경 에셋을 추가한 것은 아닙니다.
컨펌 제작 시 원본 재열기와 UV·재질·노멀 연결을 확인했습니다. 이후 진행한 Unity 임포트/맵 등록/FBX 출력은 위 적용 기록을 참고하십시오. 실기기 성능은 아직 미검증입니다.

## 이전: 열대 식물 중심 수정 전 버전

`Summer_EarthTower_Mobile_Approval.blend`가 검토 대상입니다.
봄 v4의 몸통과 발판 배치를 읽어 여름 프랍을 제작했습니다. 아직 FBX·Unity 에셋·씬·맵 데이터에는 추가하지 않았습니다.

## 외형과 구성

- 몸통은 기존과 같은 8 × 8 × 30m, Blender XY 수평 / Z 위쪽입니다.
- 최상단은 평평한 맨흙으로 유지해 다음 계절 구간과 연결할 수 있습니다.
- 같은 벽면/발판 위치에 비스듬히 자라는 야자수 10그루를 배치했습니다.
- 발판 24개에 해바라기 묶음, 그중 12개 가장자리에 넓은 잎 열대 식물을 추가했습니다.
- 야자수 잎은 기하로 실루엣과 중앙 능선만 표현합니다. 잎맥·줄기 마디·씨앗 표면은 공통 노멀 아틀라스에서 표현합니다.
- 얇은 잎과 꽃은 불투명 메시이며 알파 블렌딩/알파 클립을 사용하지 않습니다. 잎은 양면으로 보이는 재질을 기준으로 검토합니다.
- 캐릭터와 스튜디오는 크기 확인용 참조이며 환경 내보내기 대상에서 제외합니다.

## 모바일 에셋 수치

| 항목 | 측정값 |
| --- | ---: |
| 배치된 전체 환경 | 10,436 tris |
| 야자수 1그루 | 312 tris |
| 발판 1개 | 88 tris |
| 해바라기 2송이 묶음 | 80 tris |
| 열대 잎 3개 묶음 | 60 tris |
| 배치된 환경 요소 | 95 |
| 고유 환경 메시 | 29 |
| 공유 환경 재질 | 1 |

야자수·발판·해바라기·열대 잎은 각각 공유 메시를 반복 배치합니다.
95개 환경 요소 모두 같은 `SummerKit | Shared opaque Albedo + Normal` 재질을 사용합니다.
컬러는 `SummerKit_Albedo_1024.png` 한 장, 같은 UV의 노멀은 `SummerKit_Normal_1024.png` 한 장입니다.
두 맵은 1024×1024이고 .blend에도 포함합니다. 노멀은 탄젠트 +Y, Non-Color입니다.
몸통/발판/기존 풀과 돌의 공통 아틀라스 영역을 보존하고, 사용하지 않는 벚꽃 영역에 여름 잎·줄기·씨앗 영역을 배정했습니다.
봄 프리팹 및 공통 이미지 원본을 수정하지 않고 여름 디렉터리에 별도로 저장합니다.

## 요소 분리 및 컨펌 후 단계

전체 조작은 `SummerTower_ASSEMBLY | Select to move all` 루트를 사용합니다.
몸통·발판·야자수·해바라기·잔디/돌·열대 잎 컬렉션을 분리했습니다.
개별 메시와 원점, 배치, `export_unit`, `future_fbx` 속성을 유지해 컨펌 후 프랍별 FBX로 내보낼 수 있습니다.
컨펌 전에는 FBX 출력, Unity 임포트, MapData/PoolItem 및 실제 생성 목록을 변경하지 않습니다.

## 검토 자료와 재생성

- `Previews/Summer_Approval.png`: 전체 실제 Blender 렌더
- `Previews/Summer_Palm_Detail.png`: 야자수·잎맥·줄기 근접 렌더
- `Previews/Summer_Platform_Detail.png`: 해바라기·발판 근접 렌더
- `Summer_ModelReport.json`: 실제 삼각형 및 요소 목록, 재질/UV 구성 검증
- `Summer_Validation.json`: 저장된 .blend 재열기 검증 (95개 재질 슬롯이 같은 재질을 참조, UV·노멀·상단 여백 확인)
- `create_summer_mobile.py`: 영구 보관용 제작 원본 (테스트 스크립트 아님)

재생성은 Blender에서 `--background --factory-startup --python create_summer_mobile.py`로 실행합니다.
동일 파일을 다시 생성하므로 컨펌 후 수정할 때는 원본을 먼저 별도로 보관하십시오.

몸통 메시·발판 배치 보존, 공유 재질과 UV, .blend 재열기 및 이미지 연결을 검증합니다.
삼각형/재질 수를 줄인 에셋 설계이며 실제 Unity 드로콜, 모바일 입력과 성능은 임포트 후 기기에서 확인할 대상입니다.
