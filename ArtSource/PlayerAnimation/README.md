# Player 상승 / 낙하 / 착지 애니메이션 검토본

Cube World `Character_Female_2`의 기존 FBX 뼈대를 활용했습니다. `_GameScene`의 외형을 제작한 FBX로 교체하고 Player FSM과 Animator를 연결했습니다. 원본 공급 에셋은 유지합니다.

| 클립 | 자세 | 머리카락 |
| --- | --- | --- |
| Idle | 원본 캐릭터의 기본 대기 애니메이션 | 추가 머리카락 뼈대는 기본 자세 유지 |
| Move | 양팔을 아래로 길게 뻗고 다리를 모은 상승 자세 | 양쪽 묶은 머리가 아래로 처지고 작은 위상 차이로 흔들림 |
| Fall | 팔을 옆으로 들어 벌리고 무릎을 굽힌 낙하 자세 | 양쪽 묶은 머리와 앞머리 끝이 위로 살짝 뜸 |
| Landing | 접지 직후 무릎을 굽혀 충격을 흡수하고 기존 Idle 시작 자세로 복귀 | 충격보다 조금 늦게 아래로 따라왔다가 가라앉음 |

- Move/Fall: 30 fps, 1~41 프레임, 약 1.33초 반복. 마지막 프레임은 첫 프레임과 동일합니다.
- Landing: 30 fps, 1~10 프레임, **0.3초 단발**. 1프레임 접지 → 3프레임 충격 흡수 → 6프레임 회복 → 10프레임 기존 모델 Idle의 첫 자세. 루트 이동 없이 Body 높이와 관절로 충격을 표현하며 양발 발목 위치를 유지합니다.
- 위치 이동 없는 in-place 클립입니다. Player의 실제 위치는 기존 이동 시스템에서 관리합니다.
- `Character_Female_2_Flight.blend`: 텍스처를 포함한 수정 가능한 Blender 원본. 현재 기본 선택은 Idle, 재생 범위는 1~51입니다. Dope Sheet를 Action Editor로 전환해 클립을 선택하고 Move/Fall은 1~41, Landing은 1~10 범위에서 확인합니다.
- `Assets/_Project/_Graphics/PlayerAnimation/Character_Female_2_Flight.fbx`: Idle/Move/Fall/Landing 네 클립을 포함한 스킨드 메시와 뼈대. Generic 리그용이며 Unity 임포트 클립 이름은 접두사 없는 상태 이름으로 설정했습니다.
- `Hair.L`, `Hair.R`, `Hair.Fringe`: 기존 Head에 연결된 보조 뼈대. 얼굴, 눈, 눈썹은 기존 Head 웨이트를 유지합니다.
- `Comparison.gif`: 동일한 고정 카메라로 본 두 동작. 수직 위치를 움직이지 않아 포즈와 머리카락을 비교할 수 있습니다.
- `Landing.gif`: 착지 동작 0.3초 + 마지막 자세를 보기 위한 0.7초 정지 후 반복합니다. 실제 Landing 클립에 정지 시간은 없습니다. `Landing.png`는 접지/충격/Idle 자세 비교입니다.
- `LandingToIdle.gif`: 수정된 착지부터 실제 Idle 움직임까지 이어지는 프리뷰입니다. 회복 중간 정지를 없앤 단일 곡선, 0.055m의 완만한 압축, 작은 머리카락 반동과 점진적인 다리 IK 해제를 사용합니다. 마지막 정지는 검토용입니다.
- `create_animation.py`: Blender 제작 소스. `create_preview.py`: 렌더 결과를 GIF로 조합하는 제작 도구(Pillow 필요).
- `create_landing.py`: 기존 원본에 Landing을 추가하는 Blender 제작 소스. 처음부터 재생성할 때는 `create_animation.py` → `create_landing.py` → `create_idle.py` → `create_preview.py` 순서로 실행합니다.
- `create_idle.py`: 원본 Idle을 같은 뼈대로 옮기고 추가 머리카락 뼈대에 기본 자세 트랙을 넣습니다.
- `AnimationReport.json`, `ExportValidation.json`: 제작 정보와 FBX 재임포트 검증 결과. 두 클립의 첫/끝 뼈대 행렬 일치, 보조 뼈대 존재와 웨이트 합을 확인했습니다.
- `LandingValidation.json`: 세 클립의 FBX 왕복 뼈대 행렬 비교, Landing 0.3초 길이와 원본 Idle 시작 자세와의 일치 검증 결과입니다.

## 게임 연결

- 현재 구조: `Player → DevLib StateMachine → AbstractState → AgentState → AbstractPlayerState → Idle/Move/Fall`. Blade2026_2의 FSM 소유와 State 이벤트 구독/해제, 렌더러 호출 구조를 따릅니다.
- Landing 상태·런타임 클립·종료 이벤트 릴레이·전용 SO를 제거했습니다. Blender/FBX에 남은 Landing과 기존 프리뷰는 제작 원본이며 게임에서는 사용하지 않습니다.
- `IRenderer.PlayClip`으로 고정 시간 CrossFade를 호출합니다. 기본 0.05초, 접지 후 Fall→Idle은 0.1초입니다. 블렌딩 중에도 입력을 즉시 받아 다른 상태로 전환합니다.
- 상태/해시 SO: `Assets/_Project/_Data/_SO/PlayerStates/`. Animator와 세 클립: `Assets/_Project/_Animations/Player/`.
- 실제 부스트 활성 시 Move, 터치 해제 또는 연료 소진 시 Fall입니다. 기존 공중 재점화 제한을 유지합니다.
- Fall의 유효 접지 이벤트에서 바로 Idle로 전환합니다. 접지 시 입력 차단이나 애니메이션 종료 대기는 없습니다.
- 터치를 유지 중이면 접지와 연료 충전 후 같은 물리 스텝에서 부스트를 재시작합니다. Idle 블렌딩을 마칠 때까지 기다리지 않습니다. 입력 활성화 시의 다음 프레임 대기도 제거했습니다.
- 상태 선택은 코드 FSM이 담당합니다. Animator 자동 전환과 Root Motion을 사용하지 않습니다. 실제 이동은 PlayerMovementModule이 계속 담당합니다.
- FBX를 다시 제작한 경우 사용 중인 Idle/Move/Fall 런타임 `.anim`만 갱신합니다. Landing을 Animator나 FSM에 다시 연결하지 않습니다.

## 실행 검증

- `DirectIdleValidation.json`: Landing 제거 후의 최신 Play Mode 결과입니다. 접지 즉시 Idle, Idle 블렌딩 중 새 입력의 즉각적인 Move 전환, 터치 유지 접지 시 같은 물리 스텝 재상승을 확인합니다. 아래 Landing 관련 보고서는 이전 구현의 기록입니다.

- `RuntimeValidation.json`: 실제 Rigidbody/충돌, Input System 가상 마우스로 31개 Play Mode 항목 통과. 착지 재생은 약 0.31초로 관측했습니다. 연료 소진, 재터치, 착지 입력 차단과 재출발, 비활성화/재활성화, 바닥 소실, 실제 벽 접촉, 코너 도중 해제와 90도 회전 완료, 회전 후 수평 정지, 렌더러 방향 및 Hedgehog 두 상태 전환을 포함합니다.
- `TouchValidation.json`: Input System 가상 Touchscreen의 Began/Ended 경로에서 부스트 시작과 해제를 확인했습니다. 실제 모바일 기기 테스트는 수행하지 않았습니다.
- `LandingContinuityValidation.json`: 회복 수정 후 런타임 `.anim`의 끝 자세와 Idle 시작 자세, 실제 Animator의 0.08초 블렌딩을 검증했습니다. 기존의 31개 검증 보고서는 최초 FSM 연동 시점의 결과입니다.
- `LandingTransitionRuntime.json`: 수정 후 원래 게임 씬의 실제 접지에서 Landing 재생과 Idle 전환을 확인한 결과입니다.
- 검증에 사용한 임시 MonoBehaviour와 셋업 스크립트는 검증 후 삭제합니다.
