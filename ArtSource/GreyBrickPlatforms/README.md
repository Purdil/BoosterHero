# GreyBrick Platforms

기존 Cube World 회색 벽돌 타워와 같은 Atlas 재질을 사용하는 Blender 제작 발판입니다.

| Unity 프리팹 | 길이 | 높이 | 깊이 |
| --- | --- | --- | --- |
| GreyBrick_Platform_Short | 1.8m | 0.55m | 1.1m |
| GreyBrick_Platform_Medium | 2.7m | 0.55m | 1.1m |
| GreyBrick_Platform_Long | 3.6m | 0.55m | 1.1m |

- 프리팹: `Assets/_Project/_Prefabs/Platforms/`
- FBX: `Assets/_Project/_Graphics/GreyBrickPlatforms/`
- Blender 원본: `GreyBrick_Platforms.blend` (비교하기 쉽게 세 모델을 나란히 배치)
- 생성 소스: `create_platforms.py` (Blender background 모드에서 실행)
- 원점: 발판 중앙, 로컬 Y가 위쪽. 상판 높이는 Y=0.275m.
- 루트 스케일: (1,1,1). 길이 변경 시 해당 길이의 프리팹을 선택합니다.
- Box Collider: 루트에 1개. 기존 Ground 레이어(3) 및 `Non Friction` 공유 물리 재질 사용.
- 외형: 벽돌 두 단과 분할 상판, 모서리 2단 bevel. 상판 틈새는 시각 표현이며 충돌면은 연속적입니다.
- `GreyBrick_4FaceStage`의 기존 발판 24개를 위치/회전 그대로 중첩 프리팹으로 교체했습니다. Short 4개, Medium 14개, Long 6개입니다.
- 프리팹/모델 연결, 재질, 크기와 Unity 렌더링을 확인했습니다. 플레이 모드의 착지 및 이동 체감은 별도 확인이 필요합니다.
