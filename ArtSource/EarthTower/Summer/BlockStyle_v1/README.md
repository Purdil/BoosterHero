# 여름 블록 스타일 v1 — Blender 컨펌 원본

상태: 사용자 컨펌 후 Unity 적용 완료. 개별 FBX/프랍 프리팹과 50m 맵 4종으로 반영했습니다.
기존 여름 원본은 보존합니다. 기준 시안은 `ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png`입니다.

원본: `Summer_EarthTower_BlockStyle_v1.blend`.
제작/렌더 레시피: `create_summer_blockstyle.py`.

## 형태

- 야자수: 굵은 직사각 줄기, 두 번 꺾인 두꺼운 직육면체 잎, 네모 코코넛.
- A: 5장 잎의 균형형, B: 6장 잎의 조밀한 형태, C: 잎의 각도와 길이가 조금씩 다른 비대칭형.
- 발판: 봄과 같은 흙 받침, 황금색 모래의 2단 블록.
- 소품: 네모 리브로 만든 부채꼴 조개, 입체 불가사리, 청록색 가지 산호, 블록 모래 덩어리·돌·해초.
- 흙 벽면: 얕은 사각 지층 장식. 몸통 최상단은 계절 연결용 흙으로 유지.
- 배경: 별도 컬렉션의 사각 모래섬·모래 절벽·흰 구름·산호 블록. 스튜디오 물색 바닥은 리뷰 전용.

10그루를 A 4 / B 3 / C 3으로 배치합니다. 작은 나무도 벽 옆에 부착해 발판을 비웠습니다.
발판 전체에 가로·깊이 각각 0.1m 여유, 높이 1.8m의 착지/캐릭터 공간을 잡고 나무와의 겹침 0을 검증합니다.

## 모바일 구성

107개 환경 요소가 메시 9종, 불투명 재질 1개를 공유합니다.
1024² 알베도 1장과 같은 UV의 노멀 1장으로 구성합니다.
30m 환경 합계 16,812트라이(별도 배경·참고 캐릭터·스튜디오 제외).
야자수는 A/C 640트라이, B 728트라이. 장식에 투명 잎 카드를 사용하지 않습니다.
`SummerBlockStyle_ModelReport.json`에 실제 모델 수치와 검사 결과를 기록했습니다.
Unity 임포트와 Editor Play Mode 검증을 완료했습니다. 모바일 실기기 성능은 미측정입니다.

## 컨펌 이미지

- `Previews/SummerBlockStyle_Full.png`: 전체 타워.
- `Previews/SummerBlockStyle_Detail.png`: 발판과 나무의 배치 상세.
- `Previews/SummerBlockStyle_Props.png`: 조개·불가사리·산호 상세.
- `Previews/SummerBlockStyle_Palms_ABC.png`: 3종 야자수 비교.

Blender 별도 `REVIEW | Palm A B C` 씬에서도 야자수 3종을 확인할 수 있습니다.

## Unity 반영 결과

- 모델 22종 + 조립 참조 FBX 1개, 재사용 프랍 프리팹 23개(50m 본체 포함).
- `SummerKit_Shared.mat` GUID 유지. 1024 알베도/노멀 공유, Android/iPhone ASTC 6x6.
- `Summer_EarthTower_Stage.prefab` 및 Easy/Normal A/B 50m 맵 4종 교체.
- 50m 맵 GUID·발판 위치/회전·적 위치와 직렬화 설정 보존.
- 50m 환경 트라이: Easy 23,560 / Normal 22,088(배경 포함, 적 제외).
- 야자수 10개(A 4 / B 3 / C 3), 발판 및 상부 1.8m 간섭 0.
- 외부 참조 검사 후 구형 여름 Unity 에셋 67개 제거. 이전 Blender 원본은 보존.
- Play Mode: 0~1575m 계절 100m, 난이도 50m, 비중복 선택·재진입 캐시·본체 연결·공용 재질 검증 통과.
- 여름 Easy/Normal 발판 76개에 대한 아래 방향 Collider.Raycast 모두 통과.
- 비교 대상인 다른 계절·맵 로직·게임 씬 파일은 이번 작업 전후 해시 동일.
- 생성/교체 레시피는 이 폴더의 exporter/build/replace/remove 파일이며, 루트 Build50mMaps도 새 여름 키트를 사용합니다.
- `Replacement_*.json`은 적용 및 검증 결과입니다. 검증용 런타임/Editor 컴포넌트는 추가하지 않았습니다.

리뷰용 21x18m `BG_Sandbar`는 실제 맵에서 제거하고 FBX 출력에서도 제외했습니다. Blender 컨펌 씬에만 남습니다. Play Mode에서 100/150/200m 경계의 4면(총 12개) Ground SphereCast를 검사해 통과 방해 0건을 확인했습니다.
