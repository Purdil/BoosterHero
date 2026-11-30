# 봄 블록 스타일 v4 — 균형 잡힌 수관과 착지 공간 확보

컨펌된 v4를 Unity에 반영했습니다. 최신 원본은 `Spring_EarthTower_BlockStyle_v4.blend`입니다.

## 수관 3종

- A: 중앙 덩어리를 채우고 앞뒤 블록을 겹친 균형형.
- B: 앞·뒤 깊이와 좌우 높이를 조금 달리한 볼륨형.
- C: 중앙 큰 덩어리 주위로 작은 블록을 감싼 조밀한 형태.

세 종류 모두 줄기를 짧게 하고 수관을 낮췄습니다. 가로로 길게 펼치거나 위로만 쌓지 않고 중앙에 무게를 모았습니다.
수관 설계 크기(가로×깊이×높이)는 A 약 1.66×1.52×1.45m, B 약 1.77×1.52×1.49m, C 약 1.69×1.56×1.47m입니다.
3종 모두 기존과 같은 852트라이이며, 전체 환경은 16,604트라이입니다.
공유 재질 1개와 1024 알베도·노멀 각 1장을 유지합니다.

## 배치

기존의 발판 위 작은 나무를 벽의 옆 모서리에 옮겼습니다.
큰 나무도 벽 모서리에 부착하고 발판에서 수관이 바깥으로 향하도록 회전했습니다.
발판의 기존 위치는 유지합니다. 몸통 상단은 흙 연결을 위해 비워 둡니다.

실제 메시 정점을 월드 좌표로 변환해 나무 바운드를 계산합니다.
발판 바운드 및 발판 전체 위 1.8m 높이의 착지·캐릭터 공간과의 나무 겹침이 모두 0인지 확인합니다.
상부 공간은 발판 가로·깊이에 각각 0.1m 여유를 더합니다.
`SpringBlockStyle_ModelReport.json`과 저장 후 검증 보고서를 참고하십시오.

## 리뷰

- `Previews/SpringBlockStyle_Variants_ABC.png`: 3종 비교.
- `Previews/SpringBlockStyle_Full.png`: 발판을 비운 전체 배치.
- `Previews/SpringBlockStyle_Detail.png`: 발판·캐릭터·나무 상세.
- Blender 내부 `REVIEW | Sakura A B C` 씬: 3종 비교 전용.

`create_spring_blockstyle.py`는 재제작 가능한 영구 모델링/렌더 레시피입니다.

## Unity 교체 완료

- `export_unity_spring_blockstyle.py`: 21종 프랍 FBX 및 108개 배치 참조를 출력합니다. 플레이어·스튜디오 제외.
- `BuildUnitySpringBlockStyle.cs`: 공용 재질·프랍·30m 조립 원본·별도 배경 프리팹을 생성합니다.
- `ReplaceSpringMaps.cs`: 기존 봄 50m 맵 4종의 GUID, 발판 배치, 적 설정, PoolItem/MapData를 유지해 그래픽을 교체합니다.
- `RemoveSupersededSpringAssets.cs`: 외부 참조를 확인한 뒤 대체된 이전 봄 에셋만 삭제합니다. 이번 교체에서 63개 삭제.
- `RenderUnitySpringBlockStyle.cs`: 실제 Unity 프리팹 리뷰 이미지를 생성합니다.

Unity 그래픽은 `Assets/_Project/_Graphics/EarthTower/Spring/Models/SpringBlock_*.fbx`, 프랍은 `Assets/_Project/_Prefabs/EarthTower/Spring/Props/SpringBlock_*.prefab`입니다.
기존 `SpringKit_Shared.mat` GUID를 유지하고 새 `SpringBlockKit` 알베도/노멀로 교체했습니다.
새 UV를 사용하는 봄 전용 50m 몸통 메시를 만들어 다른 계절의 공통 메시와 분리했습니다.
배경 언덕·구름은 카메라 궤도 밖으로 배치하고, 맵 프리팹과 함께 생성/회수합니다.
게임 환경 합계(배경 포함, 적 제외)는 Easy 21,976 / Normal 20,776트라이, 공용 재질 1개입니다.

4종 모두 발판/나무 및 상부 1.8m 공간 겹침 0, 누락 참조 0, 기존 프리팹 GUID 유지 확인.
Play Mode 0~1,575m의 4계절 전환·비중복 선택·캐시 복귀, 봄 발판 76/76 레이캐스트 적중, 몸통 경계 간격 0 확인.
여름·가을·겨울 422개 파일의 해시가 그대로 유지됐습니다.
`Replacement_AssetValidation.json`, `Replacement_RuntimeValidation.json`, `Replacement_DeletedAssets.json`이 실제 검증/삭제 기록입니다.
모바일 실기기 성능은 아직 미검증입니다.
