# 겨울 블록 스타일 v1 — Blender 컨펌 원본

상태: 사용자 컨펌 후 Unity 적용 완료. 요소별 FBX·프랍 프리팹 및 50m 맵 4종을 교체했습니다.
기준 시안: `ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png`.
기존 겨울 Blender 원본은 보존하고, 외부 참조가 교체된 구형 Unity 에셋은 정리했습니다.

## 구성

- `Winter_EarthTower_BlockStyle_v1.blend`: 8×8×30m 조립 원본. 요소는 메시 공유 오브젝트로 분리돼 있습니다.
- `create_winter_blockstyle.py`: 재생성/렌더 레시피.
- 최근 변경한 차가운 회갈색 흙 RGB (0.30, 0.34, 0.38) 유지, 최상단은 연결용 맨흙.
- 나무 A 3단 균형형 / B 2단의 넓고 낮은 형태 / C 4단의 촘촘한 형태로 실루엣부터 다른 사각 침엽수 3종.
- 사각 테이퍼 수관과 두꺼운 눈 덮개, 휘어진 각진 줄기. B는 눈이 한쪽으로 치우쳐 쌓여 녹색 면이 더 넓게 드러납니다. 작고 둥근 잎을 사용하지 않습니다.
- 발판은 흙 받침 + 눈 덮개 + 직사각 고드름 2개.
- 소품 A 얼음 군집 2묶음(총 5개) / B 붉은 열매 덤불 2개 / C 큰 솔방울 2개와 눈더미. 소품 종류와 실루엣/색상군을 분리해 중복되는 느낌을 줄였습니다.
- 눈 바위와 벽면 눈 선반·고드름, 얕은 사각 지층 장식.
- 별도 배경 컬렉션의 눈 언덕·구름·눈 덩어리. 넓은 바닥판은 스튜디오 전용이며 게임 요소로 만들지 않았습니다.
- 나무는 벽 옆/모서리 부착. 발판 전체+가로/깊이 0.1m, 상부 1.8m와 간섭 0.

## 모바일 구성

- 환경 103개, 공유 메시 11종, 불투명 재질 1개.
- 공용 1024² 알베도 1장과 같은 UV의 노멀 1장. Blender에 패킹, 외부 PNG 동시 저장.
- 나무 A 440 / B 352 / C 528트라이. A4/B3/C3으로 총 10그루.
- 소품 묶음 A220 / B400 / C308트라이.
- 30m 환경 18,052트라이. 배경·참고 캐릭터·스튜디오 제외.
- 투명도나 개별 얼음 재질 없이 공용 불투명 아틀라스를 사용합니다.
- 실제 메시/UV/공유 재질/발판 공간 검사는 ModelReport와 ReopenAudit JSON에 기록합니다.
- Unity 반영과 Editor Play Mode 검증을 완료했습니다. 모바일 실기기 성능은 미측정입니다.

## 컨펌 렌더

- `Previews/WinterBlockStyle_Full.png`: 전체 배치.
- `Previews/WinterBlockStyle_Detail.png`: 발판과 나무 배치.
- `Previews/WinterBlockStyle_Props.png`: 캐릭터 대비 크기.
- `Previews/WinterBlockStyle_SnowPines_ABC.png`: 나무 3종 비교.
- `Previews/WinterBlockStyle_PropSets_ABC.png`: 소품 3종 비교.

Blender의 `REVIEW | SnowPine A B C`, `REVIEW | Winter prop sets A B C` 씬에서도 확인할 수 있습니다.

## Unity 반영 결과

- 개별 FBX 24종 + 조립 참조 FBX 1개, 재사용 프랍 프리팹 25개(50m 본체 포함).
- 3단/2단/4단 눈 나무 A4/B3/C3. 모든 맵에 얼음/열매/솔방울 소품 3종 포함.
- 기존 `WinterKit_Shared.mat` GUID 유지. 불투명 재질 1개, 알베도/노멀 각1024², Android/iPhone ASTC 6x6, instancing.
- 30m 조립 원본 및 Easy/Normal A/B의 실제 50m 맵 4종 교체.
- 게임용 50m 환경 트라이: Easy 26,684 / Normal 24,736 (배경 포함, 적 제외).
- 맵 GUID·발판 위치/회전·적의 위치/직렬화 설정 보존.
- 나무와 발판/상부 1.8m 공간 간섭 0. 넓은 리뷰용 바닥판 없음.
- 이전 WallSnowDecor 16개는 새 벽 눈 장식 8개로 교체. 장식 콜라이더 없음.
- 외부 참조 검사 후 구형 Unity 에셋 65개 제거.
- Play Mode 0~1575m 계절 100m·난이도 50m·비반복 후보·재진입 캐시·본체 연결·공용 재질 검증 통과.
- 겨울 발판 76개 Collider.Raycast, 300/350/400m 경계 4방향 SphereCast 12개 통과.
- 다른 계절·맵 로직·게임 씬 등 467개 보호 파일의 작업 전후 해시 동일.
- 결과는 `Replacement_*.json`. 검증용 소스 파일/컴포넌트는 추가하지 않았습니다.
- 실제 Unity 렌더: `Previews/Unity_Winter_50m.png`, `Previews/Unity_Winter_SnowPine_Detail.png`.
- 루트 exporter/build와 Build50mMaps, SeasonalSoil 색상 갱신 레시피도 새 겨울 키트를 사용하도록 갱신했습니다.
