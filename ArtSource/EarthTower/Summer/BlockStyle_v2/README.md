# 여름 블록 스타일 v2 — 발판 소품 3종 컨펌

상태: 사용자 컨펌 후 Unity 적용 완료. 기존 v1 Blender는 보존합니다.
이번 작업은 소품 종류와 배치의 바리에이션이며, 개별 FBX/프랍 및 여름 50m 맵 4종에 반영했습니다.

- A: 크기가 다른 크림색 부채 조개 3개.
- B: 큰 붉은 불가사리 2개와 작은 불가사리 1개.
- C: 높이가 다른 청록색 가지 산호 2무더기.
- 같은 조개/불가사리/산호를 모두 넣던 구성을 세트별로 한 종류만 쓰도록 변경했습니다.
- 면·행마다 A/B/C 순서를 엇갈리게 배치, 30m 원본에서 각각 8개씩 총 24세트.
- 기존 야자수 3종, 모래빛 흙색, 모래 발판, 작은 돌/풀 구성은 유지합니다.
- 1024² 공용 알베도/노멀과 불투명 재질 1개, 텍스처 추가 없음.
- 조개312 / 불가사리120 / 산호184트라이. 30m 환경 16,652트라이, 기존 대비160개 감소.
- 발판 위 소품은 가장자리 위주이며, 중앙 동선을 넓게 유지합니다.
- 나무와 발판/상부1.8m 공간의 겹침0. 넓은 바닥판 없음.
- 모델 수치는 ModelReport, 저장 파일 재열기 결과는 ReopenAudit JSON을 참조합니다.

원본: `Summer_EarthTower_BlockStyle_v2.blend`.
재생성/렌더: `create_summer_blockstyle.py`.
전체 배치: `Previews/SummerBlockStyle_Full.png`.
소품 비교: `Previews/SummerBlockStyle_PropSets_ABC.png`.
Blender 별도 씬: `REVIEW | Summer prop sets A B C`.

공용 메시/재질을 유지한 제작 수치이며 모바일 실기기 성능 측정은 포함하지 않습니다.

## Unity 적용

- 개별 FBX 24종 + 조립 참조 1개, 프랍 프리팹25개(50m 본체 포함).
- 기존 혼합 소품 FBX/프리팹2개를 외부 참조 검사 후 삭제.
- Easy A/B는 조개14·불가사리13·산호13세트. Normal A/B는 각각12세트.
- 50m 환경 Easy23,400 / Normal21,848트라이(배경 포함, 적 제외).
- 공용 재질1개와1024 알베도/노멀 유지, Android/iPhone ASTC6x6 및 instancing 유지.
- 맵 GUID·발판 위치/회전·적 위치/직렬화 설정 보존, 누락 스크립트0·넓은 바닥판0.
- Play Mode 125/175/525/575m 로딩 및125m 재진입 검증. 여름 후보 비반복·캐시 보존·3종 소품/공용 재질 확인.
- 여름 발판76개 Collider.Raycast, 100/150/200m 경계4방향 SphereCast12개 통과.
- 다른 계절·맵 로직·게임 씬 등475개 보호 파일 해시 동일.
- 적용/검증 기록은 `Replacement_*.json`. 검증 코드 파일/컴포넌트는 추가하지 않았습니다.
- 실제 Unity 렌더: `Previews/Unity_Summer_50m.png`.
- 루트 exporter/build와 SeasonalSoil 팔레트 갱신 레시피도 v2를 참조합니다.
