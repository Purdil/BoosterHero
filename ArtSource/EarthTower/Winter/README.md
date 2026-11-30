현재 적용본: `BlockStyle_v1/README.md`의 컨펌된 겨울 블록 스타일 키트입니다. 아래는 이전 제작 이력입니다.

# 겨울 흙 타워

눈 덮인 4단 상록수, 흰 발판, 솔방울·붉은 열매·얼음 결정·눈더미를 기존 로우폴리 스타일로 제작했습니다.
중앙 몸통과 최상단은 계절 연결을 위한 단일 흙 기둥입니다.

## 원본 및 제작 순서

1. `create_winter_mobile.py`: Blender 30m 조립 원본, 공유 메시, 1024 아틀라스 생성 및 렌더.
2. `export_unity_winter.py`: 개별 FBX 29종과 배치 참조 출력. 스튜디오·캐릭터 제외.
3. `BuildUnityWinter.cs`: Unity Editor에서 프랍, 재질, 30m 조립 원본 생성.
4. `../Build50mMaps.cs`: 누락된 50m 변형 생성 및 맵 목록 연결. 기존 봄·여름·가을 12종 보존.
5. `RefineWinterStages.cs`: 50m당 나무 14그루를 엇갈리게 배치. 발판 간격 및 컨펌 구도의 수관 간격 검사.
6. `RenderUnityWinter.cs`: 실제 Unity 프리팹의 전체/나무 확대 리뷰 이미지 생성.

제작 원본: `Winter_EarthTower_Mobile.blend`. 재제작 레시피는 영구 제작 자료이며 테스트 스크립트가 아닙니다.

## Unity 구성

- 그래픽: `Assets/_Project/_Graphics/EarthTower/Winter/`
- 프랍: `Assets/_Project/_Prefabs/EarthTower/Winter/Props/`
- 실제 맵: `Assets/_Project/_Prefabs/EarthTower/Winter/Stages50m/Winter_50m_{Easy,Normal}_{A,B}.prefab`
- 같은 이름의 MapData/PoolItem을 기존 SO 폴더에 등록. 풀 예열은 각 1개.
- `_GameScene` 계절 순환: Spring → Summer → Fall → Winter, 100m마다 전환.
- 겨울은 [300,400)m에서 처음 등장하며, 400m부터 다시 봄.
- 50m마다 기존 난이도 및 비중복 랜덤 규칙을 사용. 총 등록 맵은 16종.

## 모바일 구성

겨울 환경은 재질 1개, 1024² 알베도 1장과 동일 UV의 노멀 1장을 공유합니다.
나무 336트라이, 소품 묶음 120트라이, 벽면 눈 장식 30트라이. 나무 14그루를 포함한 50m 환경은 Easy 17,460 / Normal 16,340트라이(적 제외).
불투명 재질, 밉맵, Android/iPhone ASTC 6×6, GPU instancing 설정. 단일 재질이 단일 드로콜을 뜻하지는 않습니다.
몸통/발판만 Ground 콜라이더를 가지며 기존 마찰 재질과 적의 이동 로직을 유지합니다.

## 검증

- FBX 91개 배치의 최대 바운드 오차 약 0.0000008m.
- 50m 맵 4종 모두 나무/발판 바운드 겹침 0, 컨펌 카메라 구도 수관 투영 겹침 0.
- Play Mode 0~1,575m에서 4계절 로딩, 100m 전환, 50m 난이도, 비중복 선택, 재진입 캐시 유지 확인.
- 겨울 발판 76/76 레이캐스트 적중, 50m 몸통 사이 간격 0.
- `Winter_RuntimeValidation.json`, `Winter_AssetValidation.json`, `WinterPlacement_Validation.json` 참조.
- 검증용 코드를 파일로 남기지 않았으며, 임시 오브젝트 없이 Edit Mode로 복귀했습니다.
- 모바일 실기기 성능은 미검증입니다.

전체 컨펌: `Previews/Unity_Winter_50m.png`. Blender 원본 리뷰: `Previews/Winter_Kit.png`.

설경 보강: 수관을 더 넓은 4단 형태로 변경하고, 발판마다 눈더미·열매 묶음·초록 잎·고드름을 보강했습니다. 50m당 벽면 눈/얼음 장식 16개를 추가했습니다. 기존 나무 14그루를 유지하며, 4종 모두 나무/발판 및 눈 장식/발판 겹침 0, 컨펌 구도 수관 투영 겹침 0을 재확인했습니다. 공유 1024 아틀라스와 재질 1개는 유지합니다. Winter_EnrichmentValidation.json 참조.

