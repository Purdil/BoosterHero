# 한국어 메인 UI / 게임 흐름 MVP 연결

시작 위치 / Idle 수정: 첫 랜덤 맵에 지정한 발판으로 플레이어를 배치한 뒤 메인을 표시합니다. 메인에서는 표시용 Idle 애니메이션만 UnscaledTime으로 진행하고, 게임 시작 때 원래 모드로 복구합니다. 자세한 구성은 `ArtSource/EarthTower/MapVariantsAndSpawns.md`를 참고하세요.

`Assets/_Project/_Scenes/_GameScene.unity` 실행 시 메인 화면에서 대기합니다. 시작을 누르면 상단 바와 로고는 위로, 하단 버튼 그룹은 아래로 빠져나간 뒤 같은 씬·플레이어로 게임이 시작됩니다.

## 게임 흐름

`Ready(메인) → Starting(메뉴 퇴장) → Playing`

- 자동 시작을 제거했습니다. 메인과 퇴장 연출 중에는 Time.timeScale = 0, 플레이어 입력/FSM·점수 갱신·연료 표시 보간·맵 스트리밍은 비활성입니다. 물리와 적의 FixedUpdate도 정지합니다.
- 씬의 초기화와 배경 맵 최초 구성은 실행하여 메인 배경을 표시합니다. UI 배치와 입력 처리 등 프레젠테이션은 계속 작동합니다.
- MainMenuUI는 LitMotion의 UpdateIgnoreTimeScale 스케줄러와 InCubic easing으로 0.42초 동안 퇴장합니다. 시간 정지 중에도 UI 연출은 작동합니다.
- 연출 완료 시 Presenter가 Playing 전환을 요청하고 게임 시간/입력/점수/맵/연료 갱신을 활성화합니다.
- 첫 클릭 직후 시작 버튼을 막습니다. 연출 중 View 비활성화나 Presenter 해제 시 모션을 취소하고 Ready로 돌아갑니다.
- 시작 버튼에 사용한 터치를 게임 부스트 입력으로 재사용하지 않습니다. 게임 시작 후 새 터치부터 조작합니다.
- 기존 Pause/Resume/GameOver의 시간 정지 동작을 유지합니다.
- 프로젝트 기본 Time Scale은 1이며, GameFlowManager가 정지/복구를 소유합니다. 기존 양수 배속은 복구하되 시작 시 배속이 0이었다면 1로 복구합니다.

## MVP 책임

| 역할 | 코드 | 책임 |
|---|---|---|
| Model | GameFlowManager / ScoreManager / FuelManager | 게임 상태·점수·연료 값과 변경 이벤트 |
| Presenter | GameUiPresenter | 버튼 이벤트를 모델 요청으로 전달, 모델 데이터를 표시 문자열로 변환, 메뉴/HUD 표시 전환, 연출 완료 후 게임 시작 |
| View | MainMenuUI | UI Toolkit 요소 조회·배치·표시, 시작 입력 이벤트, LitMotion 연출 |
| View | InGameUI / FuelUI | 점수·New·연료 표시, 플레이어 주변 연료 게이지 배치 |
| Composition | GameUiInstaller | 씬에서 Model/View 참조를 받아 Presenter 생성·해제 |

Presenter는 MonoBehaviour나 VisualElement를 참조하지 않고 인터페이스만 사용합니다. Model은 View나 UI Toolkit 스타일을 참조하지 않습니다. 기존 UXML의 DataBinding / data-source를 제거하여 실제 데이터 연결이 Presenter를 거치도록 변경했습니다. 기존 ScoreViewModel/FuelViewModel 파일과 SO는 보존했지만 이번 씬의 활성 연결에서는 사용하지 않습니다.

최고 기록과 현재 점수는 실제 ScoreManager 값을 표시합니다. New는 이번 플레이의 최고 도달 점수가 시작 전 최고 기록을 초과했을 때 표시하며, 작은 빨간 배지를 점수판 오른쪽 위에 겹쳐 붙였습니다. 기존 플레이어 주변 세로형 연료 게이지 동작은 유지했습니다.

재화는 GameUiInstaller의 currency 설정값을 Presenter가 표시합니다. 재화/최고 기록의 서버 저장, 캐릭터·랭킹·설정 화면 기능과 재시작 루프는 이번 범위에 추가하지 않았습니다.

## 세로 / UI 구조

- 모바일 방향은 Portrait 고정입니다. 가로 및 거꾸로 세로 자동 회전을 허용하지 않습니다.
- 노치 안전 영역을 UI Toolkit 패널 좌표로 변환하며, 넓은 화면에서도 같은 세로 구성의 콘텐츠 폭을 유지합니다.
- UXML은 구조, USS는 시각 스타일, MainMenuTokens.uss는 토큰, View C#은 안전 영역과 해상도 대응을 담당합니다.
- BEM은 class에 적용하고 name은 C# 조회 식별자로 사용합니다.
- 모든 MonoBehaviour 클래스는 각각 개별 파일입니다.

## 검증

Unity 6000.3.21f1 Play Mode에서 **게임 흐름/MVP 23개 확인**을 통과했습니다.

- 메인에서 게임 시간, 플레이어·적 위치, 점수·연료가 실제 시간 경과 후에도 유지됨.
- 실제 UI Toolkit Clickable 경로를 통해 Starting 진입, 중복 시작 무시, timeScale 0에서 메뉴 이동.
- View 비활성화/재활성화, Presenter 해제/재구성 후 취소된 콜백이 뒤늦게 게임을 시작하지 않음.
- 연출 완료 후 게임 시작 1회, HUD 전환, 조작 활성화, 기존 터치의 부스트 전이 방지.
- 점수/연료 모델 이벤트가 Presenter를 통해 View에 반영됨, 최고 기록 갱신 표시, Pause/Resume.
- Play Mode 종료 후 새 MissingReferenceException 없이 정리됨. 최종 콘솔 오류 0. 기존 SRDebugger EventSystem 경고와 Device Simulator의 그래픽 API 선택 경고는 별도로 관측됐습니다.

상세 결과: game-flow-validation.json.

추가로 소형 휴대폰(640×1136), 노치 휴대폰(1125×2436), 태블릿(1536×2048)의 메인/HUD **6개 배치 확인**을 통과했습니다. 결과: mvp-portrait-validation.json. 이전 디자인 단계의 6개 세로 기기 배치 결과는 layout-validation.json에 보존했습니다.

스크린샷: mvp-ready.png / mvp-playing.png. 촬영 중에만 기존 SRDebugger 트리거를 숨겼으며 원래 상태로 복구했습니다. 테스트에서 일시적으로 점수·연료를 변화시켰으므로 playing 스크린샷의 New는 검증 중 획득한 기록을 반영합니다.

실제 모바일 기기와 전체 빌드는 검증하지 않았습니다. 임시 설치/검증 C# 코드는 삭제했고, 에디터는 Play Mode 종료 상태 및 기존 iPhone XS 세로 프로필로 복구했습니다.
