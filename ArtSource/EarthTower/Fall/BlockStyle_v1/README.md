# 가을 블록 스타일 v1 — Blender 컨펌 원본

상태: 사용자 컨펌 후 Unity 적용 완료. FBX·프랍 프리팹 및 50m 맵 4종을 교체했습니다.
기준 시안: `ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png`.
기존 Blender 원본은 보존하고, 참조가 교체된 구형 Unity 에셋은 정리했습니다.

## 구성

- 원본: `Fall_EarthTower_BlockStyle_v1.blend`.
- 재생성/렌더: `create_fall_blockstyle.py`.
- 8×8×30m 연결형 흙 본체. 최상단은 장식 없는 흙.
- 가운데에 모인 수관 3종: A 균형형 5블록, B 조밀한 6블록, C 비대칭 5블록.
- 붉은 단풍·주황·황금색의 넓은 색면과 작은 베벨, 면 노멀로 캐릭터와 통일.
- 수관마다 각진 입체 단풍잎 4장을 앞·옆·뒤·윗면에 부착했습니다. 바탕과 대비되는 색, 서로 다른 회전각을 사용합니다.
- 잎은 큰 갈래 5개와 끝이 평평한 짧은 잎자루로 단순화했습니다. 바탕에 가려지는 뒷면을 생략해 1장 39트라이(기존 64 대비 약 39% 감소), 나무당 156트라이만 추가되며 기존 공용 재질·아틀라스를 그대로 사용합니다.
- 늘어난 단풍잎 이미지나 투명 잎 카드를 사용하지 않습니다.
- 소품 3종: 버섯 2개+단풍잎 / 도토리 2개+단풍잎 / 버섯+도토리+단풍잎.
- 단풍잎은 얇은 두께와 가운데 솟은 면을 가진 실제 실루엣 메시입니다.
- 황금색 발판, 마른 풀·돌, 사각 지층 장식, 별도 배경 블록/구름.
- 나무는 벽 측면·모서리에 배치. 발판 전체+가로/깊이 0.1m, 높이 1.8m의 공간을 확보합니다.
- 넓은 리뷰용 바닥은 스튜디오에만 존재하며 export_unit/background_asset 모두 아닙니다. 여름의 큰 바닥판 문제를 반복하지 않도록 맵용 넓은 바닥 에셋을 만들지 않았습니다.

## 모바일 구성 및 확인

- 환경 95개가 메시 10종과 불투명 재질 1개를 공유합니다.
- 1024² 알베도 아틀라스 1장과 같은 UV의 노멀 1장. 외부 파일 및 Blender 내 패킹.
- 나무 A/C 508트라이, B 552트라이. 10그루를 A4/B3/C3으로 배치합니다.
- 소품 묶음 A263 / B239 / C251트라이.
- 30m 환경 합계 15,864트라이. 참고 캐릭터·배경·스튜디오는 제외한 수치입니다.
- 실제 Blender 메시 기준 나무/발판 및 상부 여유 공간 겹침 0.
- 저장 파일 재열기 검사 결과는 `FallBlockStyle_ReopenAudit.json`에 기록합니다.
- 모델 수치와 배치 검사 결과는 `FallBlockStyle_ModelReport.json`입니다.
- 50m 게임 맵은 Unity Editor Play Mode에서 검증했습니다. 모바일 실기기 성능은 아직 측정하지 않았습니다.

## 컨펌 렌더

- `Previews/FallBlockStyle_Full.png`: 전체 배치.
- `Previews/FallBlockStyle_Detail.png`: 나무·발판 상세.
- `Previews/FallBlockStyle_Props.png`: 캐릭터 대비 소품 크기.
- `Previews/FallBlockStyle_Maples_ABC.png`: 나무 3종.
- `Previews/FallBlockStyle_PropSets_ABC.png`: 버섯·도토리·단풍잎 소품 3종을 가림 없이 비교.

Blender에 `REVIEW | Maple A B C`, `REVIEW | Autumn prop sets A B C` 씬이 별도로 있습니다.

## Unity 적용 결과

- 요소별 FBX 23종 + 조립 참조 FBX 1개, 프랍 프리팹 24개(50m 본체 포함).
- 단풍나무 A/C 508트라이, B 552트라이. 큰 5갈래 잎 39트라이, 한 나무당 4장.
- `FallKit_Shared.mat` GUID 유지, 공용 알베도/노멀 각 1024². Android/iPhone ASTC 6x6, GPU instancing.
- 30m 조립 원본 및 Easy/Normal A/B의 50m 맵 4종 교체.
- 실제 게임용 50m 환경: Easy 22,960 / Normal 21,320트라이(배경 포함, 적 제외).
- 맵 GUID, 발판의 위치/회전, 기존 적 인스턴스의 직렬화 설정·위치 보존.
- 나무 10개 A4/B3/C3. 발판 및 상부 1.8m 공간 간섭 0.
- 리뷰용 넓은 바닥판 없음. 몸통과 발판에만 Ground BoxCollider.
- 외부 소유자 참조 검사 후 구형 가을 Unity 에셋 60개 삭제.
- Play Mode 0~1575m 로딩, 100m 계절·50m 난이도·후보 비반복·캐시·본체 연결·공용 재질 검증 통과.
- 가을 발판 76개 Collider.Raycast 통과, 200/250/300m 경계 4방향 Ground SphereCast 12개 통과.
- 다른 계절·맵 로직·게임 씬 등 492개 보호 대상 파일의 작업 전후 해시 동일.
- `Replacement_*.json`에 적용/검증 기록. 검증 코드는 파일이나 컴포넌트로 추가하지 않았습니다.
- 실제 Unity 미리보기: `Previews/Unity_Fall_50m.png`, `Previews/Unity_Fall_Maple_Detail.png`.
- 루트 `export_unity_fall.py`, `BuildUnityFall.cs`, 공통 `Build50mMaps.cs`도 새 키트를 사용합니다.
