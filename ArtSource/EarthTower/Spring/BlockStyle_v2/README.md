# 봄 블록 스타일 v2 — 벚꽃 수관 3종

Blender 컨펌 대기 버전입니다. v1 및 기존 Spring/Unity 에셋은 보존합니다.
FBX 출력·Unity 반영은 컨펌 이후에 진행합니다.

원본: `Spring_EarthTower_BlockStyle_v2.blend`.
제작 레시피: `create_spring_blockstyle.py`.

- A: 균형 잡힌 5개 블록 수관. 중앙 덩어리와 낮은 좌우 블록.
- B: 가로로 더 넓고 낮은 덩어리 구성. 좌우로 퍼진 3개 블록과 얕은 상단 2개.
- C: 더 좁고 높낮이가 엇갈리는 계단형 수관. 우측 상단으로 상승하는 실루엣.

꽃 위치도 각 수관의 외곽 면에 맞췄습니다. 뿌리 기준과 몸통 스타일은 공통이며, 단순 회전·비율 변경 대신 실제 메시 배치를 다르게 구성했습니다.
현재 맵에는 A 4그루, B 3그루, C 3그루를 교차 배치합니다.
각 메시의 공유 이름은 `SpringBlock_SakuraTree_A/B/C`, 인스턴스의 `tree_variant` 속성에 종류를 기록했습니다.
별도 `REVIEW | Sakura A B C` 씬에서 3종을 나란히 확인할 수 있습니다.

## 컨펌 이미지

- `Previews/SpringBlockStyle_Variants_ABC.png`: 좌측부터 A, B, C 비교.
- `Previews/SpringBlockStyle_Full.png`: 변형을 섞어 배치한 전체 맵.
- `Previews/SpringBlockStyle_Detail.png`: 중간 구간 상세.

3종 모두 852트라이. 맵 환경 합계는 v1과 같은 16,604트라이입니다.
공유 재질 1개, 1024 알베도·노멀 각 1장 유지. 메시 종류는 전체 6→8개입니다.
기존 연속 흙 몸통·상단 흙 연결·발판 위치를 유지하고, 나무/발판 바운드 겹침 0을 확인했습니다.
`SpringBlockStyle_ModelReport.json`에 종류별 배치 수와 인스턴스별 종류를 기록했습니다.

이 버전의 가로 확장형 방향은 폐기되었습니다. 최신 컨펌 대상은 ../BlockStyle_v3/이며 v2는 제작 이력으로만 보존합니다.

