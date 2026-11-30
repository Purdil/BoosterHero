현재 적용본: `BlockStyle_v5/README.md`의 컨펌된 벚꽃 발판/소품 키트입니다. 아래는 이전 제작 이력입니다.

# 현재 봄 에셋: BlockStyle v4

컨펌된 새 모델로 Unity 봄 맵 4종을 교체했습니다. 최신 제작·삭제·검증 기록은 BlockStyle_v4/README.md를 참고하십시오. 아래 내용은 이전 제작 이력이며 이전 Unity 그래픽과 프랍 63개는 삭제되었습니다.

# 봄 흙 탑 — Blender 컨펌 원본

현재 게임 씬은 50m 맵 / 100m 테마 진행으로 갱신했습니다. 최신 선택 규칙과 50m 프리팹은 `../Maps50m.md`를 참고하십시오. 아래 30m 적용 내용은 제작 이력입니다.

## Unity 실제 맵 적용 (2026-11-02)

컨펌된 v4를 아래 경로에 프랍별 FBX·중첩 프리팹으로 구성하고 게임 씬의 기존 스트리밍에 연결했습니다.

- 맵 프리팹: `Assets/_Project/_Prefabs/EarthTower/Spring/Spring_EarthTower_Stage.prefab`
- 분리 프랍 프리팹 28종: `Assets/_Project/_Prefabs/EarthTower/Spring/Props/`
- 모델 FBX 28종과 배치 참조 FBX: `Assets/_Project/_Graphics/EarthTower/Spring/Models/`
- 공통 재질: `Assets/_Project/_Graphics/EarthTower/Spring/SpringKit_Shared.mat`
- 공통 컬러·노멀: 위 Spring 폴더의 `Textures/`
- 맵 데이터: `Assets/_Project/_Data/_SO/MapData/Spring_EarthTower_MapData.asset`
- 풀 아이템: `Assets/_Project/_Data/_SO/PoolItem/Spring_EarthTower_PoolItem.asset`

83개 환경 요소를 28개 프랍 프리팹의 중첩 인스턴스로 구성합니다. 나무·발판·꽃은 공유 프랍을 반복 사용하고 잔디/돌 조합은 배치별로 분리했습니다.
환경 삼각형은 그대로 10,396이며 공통 불투명 URP Lit 재질 1개를 사용합니다. 캐릭터와 기존 고슴도치의 재질은 별도입니다.
모델은 애니메이션·내장 재질 없이 가져오고, 탄젠트를 계산합니다. 컬러는 sRGB, 노멀은 Normal Map으로 가져옵니다.
Android/iPhone 텍스처는 1024 크기 제한과 ASTC 6×6 오버라이드를 지정했습니다. 실기기 화질/성능은 아직 미측정입니다.

몸통과 발판은 Ground 레이어의 BoxCollider 25개를 사용하고 기존 Non Friction 물리 재질을 연결했습니다.
벚꽃·꽃·잔디·돌에는 장식 충돌체를 추가하지 않았습니다. 기존 고슴도치 프리팹 1개를 새 발판에 배치해 유지했습니다.

`_GameScene`의 MapSelector는 Spring/level 0 맵 데이터를 사용하고 기존 repeatLevelCount=1 설정으로 높은 구간에서도 재사용합니다.
PoolManager의 기존 회색 맵 등록을 봄 맵으로 바꿨습니다. 기존 회색 프리팹과 데이터 파일 자체는 보존했습니다.
새 스테이지는 중심이 0인 모델이므로 MapManager의 XZ를 기존 TowerSurface 중심에 맞췄습니다. 청크 높이는 기존 30을 유지했습니다.
런타임 C# 코드는 변경하지 않았습니다.

### 검증

- FBX 83개 배치의 렌더 bounds를 전체 참조와 비교: 최대 오차 약 0.0000011 Unity 단위.
- 실제 Play Mode에서 0/30/60 높이의 봄 맵 자동 생성, 플레이어 착지 확인.
- 105 높이 조건에서 청크 2~5 생성 및 청크 0 회수 확인.
- Reset/복귀 후 초기 구간 재생성과 풀 인스턴스 재사용 확인.
- 몸통 0/1 구간의 접합 간격 0.
- 한 구간의 24개 발판에서 Ground 레이캐스트가 각 해당 Collider를 적중.
- 측정 결과: `Unity_Runtime_Validation.json`.
- 실제 플레이 카메라 이미지: `Previews/Unity_Spring_Gameplay.png` (월드 렌더, Overlay UI 제외).
- Unity 맵 프리팹 이미지: `Previews/Unity_Spring_Prefab.png`.

모바일 입력 조작·모서리 전환 체감 및 실기기 FPS는 이번 검증에 포함하지 않았습니다.
검증용 코드는 Editor eval로만 실행했으며 프로젝트에 테스트 컴포넌트를 남기지 않았습니다.

### 재생성 순서

1. Blender에서 `export_unity_spring.py` 실행 (컨펌 원본을 읽기만 함).
2. 게임 씬이 열린 Editor의 Edit Mode에서 Pipeline `eval_file`로 `BuildUnitySpring.cs` 실행.
3. 같은 방식으로 `ConnectUnitySpring.cs` 실행해 기존 고슴도치와 실제 맵 등록을 연결.

위 스크립트들은 Assets 밖의 영구 에셋 제작 원본입니다. Unity 런타임에 포함되지 않습니다.

## 각진 수관 + 전체 공통 아틀라스 (v4, 최신)

최신 검토 원본은 `Spring_EarthTower_Mobile_Atlas_v4.blend`입니다.
둥근 구형 수관을 크기와 각도가 다른 모서리 깎인 사각 군집으로 교체했습니다.
꽃잎 개별 입체를 늘리는 대신 상세 원본에서 컬러와 탄젠트 노멀을 베이크했습니다.
발판도 336 → 88 tris로 단순화하고 모서리·잔디 경계 디테일을 베이크했습니다.

| 측정 항목 | v3 | v4 |
| --- | ---: | ---: |
| 배치된 전체 환경 삼각형 | 22,148 | 10,396 |
| 나무 한 그루 | 984 | 404 |
| 발판 한 개 | 336 | 88 |

타워·발판·나무·꽃·잔디·돌 **환경 요소 83개 전체가 동일한 불투명 재질 하나**를 사용합니다.
컬러는 `SpringKit_Albedo_1024.png` 한 장에 통합했습니다.
동일 UV 구성의 `SpringKit_Normal_1024.png` 한 장으로 꽃잎·발판 디테일의 조명 반응을 보강했습니다.
노멀은 탄젠트 공간 +Y, Non-Color이며 두 이미지 모두 1024×1024이고 .blend에 포함했습니다.
나무와 발판은 각각 하나의 메시를 공유합니다. 요소별 원점·배치·내보내기 이름과 흙 몸통의 메시를 보존했습니다.
캐릭터·스튜디오는 환경 에셋에 포함하지 않는 기존 참고 자료이며 통합 재질 대상에서 제외했습니다.
재질 하나를 공유하는 것만으로 실제 Unity 드로콜 하나가 되는 것은 아니며, 배칭·가시성은 적용 후 검증 대상입니다.

- 전체 렌더: `Previews/Spring_Mobile_Atlas_v4.png`
- 노멀을 적용한 근접 렌더: `Previews/Spring_Mobile_Atlas_Closeup_v4.png`
- 측정 및 구성 검증: `Mobile_Atlas_v4_Report.json`
- 제작 원본: `build_mobile_atlas_v4.py`

실제 기기 성능 및 Unity 임포트/텍스처 압축은 아직 검증하지 않았습니다. FBX 출력과 Unity 씬 변경은 하지 않았습니다.

## 모바일 경량 원본 (v3, 이전)

`Spring_EarthTower_Mobile_v3.blend`는 이전 모바일 경량 검토본입니다.
v2는 꽃 디테일 베이크 원본으로 보관하며 게임용 메시로 사용하지 않습니다.

| 측정 항목 | 상세 원본 v2 | 경량 v3 |
| --- | ---: | ---: |
| 배치된 전체 모델 삼각형 (캐릭터·스튜디오 제외) | 553,588 | 22,148 |
| 벚꽃나무 한 그루 | 52,568 | 984 |
| 벚꽃나무 공유 메시 수 | 10 | 1 |
| 나무의 재질 슬롯 | 10 | 1 |

전체 삼각형은 실제 배치 인스턴스 10그루를 모두 포함한 수치입니다.
메시는 Blender의 실제 삼각분할 결과로 집계합니다. 개별 나무 위치·회전·크기 및 요소별 내보내기 원점을 보존했습니다.
벚꽃 색과 음영을 1024×1024 아틀라스 한 장에 베이크하고 모든 나무가 하나의 불투명 재질을 공유합니다.
꽃잎별 입체와 미세한 수술은 텍스처로 옮겼으므로 극근접 실루엣은 v2와 다릅니다.
투명 카드 대신 닫힌 저폴리 수관을 사용했습니다. 별도 노멀맵은 없습니다.

- 텍스처: `Sakura_Mobile_Atlas_1024.png` (.blend에도 포함)
- 전체 렌더: `Previews/Spring_Mobile_v3.png`
- 근접 렌더: `Previews/Spring_Mobile_Closeup_v3.png`
- 실제 측정: `Mobile_v3_Report.json`
- 영구 제작 원본: `optimize_spring_mobile.py`

이는 에셋 경량화 결과이며 실제 기기의 FPS, GPU 시간, Unity 드로콜, 텍스처 압축 및 메모리는 아직 측정하지 않았습니다.
청크 스트리밍·가시성·동시 표시량과 조명/그림자 조건을 포함해 Unity 적용 후 검증해야 합니다.
FBX 출력과 Unity 씬 변경은 진행하지 않았습니다.

## 벚꽃 디테일 원본 (v2)

`Spring_EarthTower_SakuraDetail_v2.blend`는 상세 베이크 원본입니다.
기존 조립본을 열어 벚꽃나무 10개의 메시만 교체했습니다. 흙 몸통·상단·발판·꽃·잔디와 모든 배치는 유지했습니다.
나무마다 다섯 장의 홈 있는 꽃잎으로 된 벚꽃 129송이, 꽃 중심과 작은 수술, 봉오리 및 잔가지를 구성했습니다.
로우폴리 재질과 색면을 유지하면서 큰 분홍 구체가 드러나던 수관을 겹겹의 꽃 군집으로 바꿨습니다.

- 전체 렌더: `Previews/Spring_SakuraDetail_v2.png`
- 꽃잎·가지 근접 렌더: `Previews/Spring_SakuraCloseup_v2.png`
- 수정 범위 및 메시 수치: `SakuraDetail_v2_Report.json`
- 제작 원본: `refine_sakura.py` (기존 원본을 읽어 v2를 생성)

요소별 내보내기 이름·원점·부모 구조를 유지했습니다. 현재 외형 컨펌용 상세 원본이며 FBX 출력과 Unity 적용은 진행하지 않았습니다.

`Spring_EarthTower_Approval.blend`에 전체 봄 타워를 조립했습니다.
확정 전 단계이므로 FBX와 Unity 프리팹/씬은 생성하거나 변경하지 않았습니다.

## 외형

- 전체 크기: 흙 몸통 8 × 8 × 30m. Blender XY가 수평, Z가 위쪽입니다.
- 흙 몸통은 닫힌 단일 연결 메시이며 상단 Z=30과 하단 Z=0의 단면이 일치합니다.
- 최상단에는 잔디, 나무, 테두리, 눈 등 장식이 없습니다. 다음 계절 구간을 바로 이어 붙일 수 있습니다.
- 둥근 사각 모서리, 따뜻한 갈색 지층, 잔디 발판, 벽에서 비스듬히 자라는 벚꽃나무와 작은 꽃을 제작했습니다.
- 네 면에 발판 각 6개, 벽 벚꽃나무 6개와 발판의 작은 벚꽃나무 4개를 배치했습니다.
- 캐릭터는 기존 프로젝트의 OBJ와 Atlas를 사용한 비율 확인용 참조이며 모델 내보내기 대상에서 제외합니다.

## 요소별 FBX 분리를 위한 구성

전체를 조작할 때는 `SpringTower_ASSEMBLY | Select to move all` 루트를 선택합니다.
하나의 .blend에서 전체를 볼 수 있도록 조립했으며 요소를 파괴적으로 합치지 않았습니다.

| 컬렉션 | 분리 단위 / 원점 |
| --- | --- |
| 01 Continuous earth body | 흙 몸통 단일 메시 / 밑면 중앙 |
| 02 Individual grass platforms | 발판마다 별도 메시 / 발판 윗면 중앙 |
| 03 Individual sakura trees | 나무마다 줄기와 수관을 한 메시로 묶음 / 뿌리 부착점 |
| 04 Flower clusters | 발판별 꽃 묶음 / 해당 발판 윗면 중앙 |
| 05 Grass and stones | 발판별 잔디·돌 묶음 / 해당 발판 윗면 중앙 |
| 90 Studio | 카메라·조명·바닥, FBX 제외 |
| 91 Character scale reference | 캐릭터 참조, FBX 제외 |

대상 메시에는 `export_unit=True`, `future_fbx` 사용자 속성이 있습니다.
같은 발판 메시를 연결 복제해 공유하며, 각 배치의 이름·위치·회전은 별도입니다.
컨펌 후 필요에 따라 재사용 원형만 내보내거나 각각 내보낼 수 있습니다.
향후 Unity FBX 축 설정은 Forward=-Z / Up=Y, 미터 단위 기준입니다.

## 검토 자료

- `Previews/Spring_Approval.png`: 실제 Blender 정면 사선 렌더
- `Previews/Spring_Detail.png`: 벚꽃·꽃·잔디 발판 근접 렌더
- `Previews/Spring_Reverse.png`: 반대쪽 두 면 렌더
- `ModelReport.json`: Blender 버전, 몸통 연결/매니폴드 검사 및 요소별 메시 목록
- `.blend` 내부 `README | Approval and export groups`: 내보내기 구분 안내

`create_spring_tower.py`는 결과 재생성을 위한 제작 원본입니다. 테스트용 스크립트가 아니며 Unity 런타임에 포함되지 않습니다.
실행: `blender --background --factory-startup --python create_spring_tower.py`.
현재 승인 원본을 재생성할 때는 먼저 별도 보관하십시오.

## 검증 범위

흙 메시의 연결과 모든 모서리의 매니폴드 여부, 각 요소의 재질 연결을 제작 시 검사합니다.
이미지 생성 시안과 동일한 재질·실루엣 방향을 기준으로 Blender에서 새로 모델링한 결과입니다.
플레이용 충돌체, 청크 연결 코드, 실제 착지·이동·성능은 이번 컨펌 범위에 포함하지 않았습니다.

