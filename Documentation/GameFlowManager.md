# GameFlowManager

`_GameScene`의 GameFlowManager가 한 판의 시작, 일시정지, 재개, 사망을 관리합니다.
Inspector에서 Player, ScoreManager, MapStreamingController를 연결합니다.
씬의 Start 초기화가 끝난 첫 LateUpdate에서 자동으로 시작합니다.

| 호출 | 허용 전환 |
|---|---|
| StartGame() | Ready → Playing |
| PauseGame() | Playing → Paused |
| ResumeGame() | Paused → Playing |
| Player.Died 수신 | Ready/Playing/Paused → GameOver |

- 각 호출은 성공 시 true, 초기화 전·비활성·잘못된 상태·이벤트 처리 중에는 false를 반환합니다.
- State와 IsPlaying으로 현재 흐름을 조회하고 StateChanged(previous, current)를 구독합니다.
- GameOver(DamageContext)는 최종 점수 반영, 상태 변경, 입력 잠금, 월드 정지 이후 한 번 발행합니다.
- 비활성 중 사망하여 재활성화 시 감지된 경우 DamageContext는 default입니다.
- Paused와 GameOver는 Time.timeScale을 0으로 설정합니다. 재개 및 매니저 비활성화·파괴 시 보관한 배율을 복원합니다.
- 다른 시스템에서 timeScale을 직접 변경하는 대신 이 매니저의 API를 사용합니다.
- 일시정지는 플레이어 FSM·입력·이동 갱신, 점수 갱신과 맵 스트리밍을 차단합니다. 속도, 연료, 공중 부스트 자원과 맵 오브젝트는 유지합니다.
- 재개 후에는 새 누름부터 조작을 받습니다. 누른 채 재개하거나 정지 중 누른 입력은 이어받지 않습니다.
- Player.SetGameplayEnabled는 매니저 연결용이며 일시정지에는 PauseGame/ResumeGame을 사용합니다.
- GameOver에서 ResumeGame/StartGame 및 체력 초기화만으로 플레이를 재개할 수 없습니다.
- 플레이어·맵을 제거하지 않으므로 후속 부활 기능에서 체력, 위치, 무적 규칙과 전용 상태 전환을 추가할 수 있습니다.
- 결과 UI, 버튼·단축키, 재시작 및 실제 부활 API는 포함하지 않습니다.

검증: Unity 컴파일 및 실제 Play Mode에서 상태 전환, 반복 호출, 정지 중 물리·연료·이동 자원 보존, 입력 재개 조건, 점수·맵 갱신 차단, 사망 이벤트 순서·중복 방지, 체력 초기화 잠금과 시간 배율 복원을 검사합니다. 임시 검증 코드는 검증 후 삭제합니다.
