# 사망 모션 및 부활 팝업

승인한 시안의 배치를 UI Toolkit으로 적용했습니다. 기존 Common_MenuTile, Title_BestPlate의 크림색·갈색 프레임과 시작 버튼 계열의 올리브색 배경을 사용합니다. 제목, 점수, 안내, 10초 원형 타이머, 돌아가기/광고 보고 부활 선택으로 구성합니다.

## 번역과 글꼴

텍스트는 이미지에 굽지 않고 런타임 Label로 표시합니다. `Assets/_Project/_UI/Toolkit/GameOverLocalization.asset`에서 한국어, 영어, 일본어, 중국어 간체/번체 문구와 각 언어의 폰트 에셋을 수정할 수 있습니다. 기본 언어는 Application.systemLanguage이며, 언어 설정 메뉴에서는 GameOverUI.SetLanguage(SystemLanguage)를 호출합니다. 미등록 언어는 영어, 일반 Chinese 값은 간체로 연결합니다.

기존 Noto 가변 폰트에서 wght=800, 나머지 축은 기본값으로 고정해 실제 ExtraBold TTF와 UI Toolkit용 TextCore FontAsset을 만들었습니다. 문자별 이미지를 만들지 않아 번역 수정, 숫자 변경, 새 언어 추가에 대응할 수 있습니다. 폰트는 동적 SDF 및 다중 아틀라스를 사용합니다. 영어 폰트에는 CJK 폴백을 연결했고, CJK 폰트에는 해당 지역 글꼴을 직접 지정해 한자 모양을 구분합니다. 언어별 신규 문구를 추가하면 실제 기기에서도 표시를 확인해야 합니다.

## 동작

- PlayerRenderer가 게임 정지 중에도 0.85초의 기울어짐/낙하 모션을 재생하고 마지막 자세를 유지합니다.
- 사망 약 1초 뒤 팝업이 표시되고, 게임 시간과 별개인 10초 선택 시간이 시작됩니다.
- 돌아가기 또는 시간 만료 시 맵과 현재 점수를 초기화하고 시작 메뉴로 복귀합니다. 최고 기록은 현재 ScoreManager의 저장 범위에서 유지합니다.
- 보상 완료 후 체력과 연료를 회복하고, 3초 무적 및 위쪽 반동을 적용해 플레이를 재개합니다.
- 광고 재생 중에는 카운트와 중복 입력을 막습니다. 취소/실패에는 부활을 주지 않고 남은 선택 시간을 이어갑니다. 오래 응답이 없으면 120초 뒤 대기를 해제합니다.

## 광고 연결 상태

**실제 광고 SDK는 연결되지 않았습니다.** RewardedReviveAdProvider를 상속한 SDK 어댑터를 별도 파일로 구현하고 씬 GameOverUI의 Rewarded Ad 필드에 연결해야 합니다. IsAvailable은 광고 준비 여부를 반환하고, Show의 콜백은 SDK의 보상 확정 시에만 true로 한 번 호출해야 합니다. 완료 콜백은 UI의 큐를 통해 메인 스레드에서 처리합니다. 현재는 버튼을 비활성화하고 광고가 없다는 안내를 표시합니다. 광고 구매/과금 기능은 없습니다.

## 변경 파일

- `Assets/_Project/_Scripts/GameManager/GameOverUI.cs`, `GameOverLocalization.cs`, `ReviveCountdownRing.cs`, `RewardedReviveAdProvider.cs`: 팝업, 번역, 타이머, 광고 연결 계약.
- `Assets/_Project/_UI/Toolkit/GameOver.uxml`, `_Uss/GameOver.uss`, `GameOverPanel.asset`, `GameOverLocalization.asset`: 화면과 스타일, 최상단 패널, 5개 언어 문구. 처음 생성할 때 붙었던 긴 카탈로그 파일명을 정상 이름으로 변경했습니다.
- `Assets/_Project/_Scenes/_GameScene.unity`: GameOverUI 문서와 모델/번역 참조를 연결했습니다.
- `Assets/_Project/_Scripts/Player/Player.cs`, `PlayerRenderer.cs`: 사망 모션 및 부활 후 상태 복원.
- `Assets/_Project/_Scripts/GameManager/GameFlowManager.cs`, `ScoreManager.cs`, `Assets/_Project/_Scripts/MapSystem/MapStreamingController.cs`: 메뉴 복귀, 재시작 및 보상 부활. 기존 MapManager.ResetMap을 재사용합니다.
- `Assets/_Project/_Scripts/Combat/DamageReceiver.cs`: 부활 무적 부여.
- `Assets/_Project/_Graphics/Font/UI Noto {Sans,KR,JP,SC,TC} ExtraBold.ttf` 및 대응 `.asset`/메타: 실제 굵은 폰트 5종. 작업 초기에 만든 가는 UI Noto 폰트 에셋은 제거했습니다. 기존 원본 폰트는 보존했습니다.
- `Assets/_Project/_Graphics/UI/Common_OliveButton.png` 및 메타: 글자 없는 공용 버튼 배경. 원래 Title_StartButton은 보존했습니다.

## 검증

Unity 6000.3.21f1 컴파일을 확인했습니다. Play Mode에서 11개 검사(사망 후 표시, 자세 유지, 정지 중 카운트, 광고 요청, 광고 중 타이머 정지, 취소 시 부활 방지, 보상 부활, 체력/무적/애니메이터 복원, 돌아가기, 재시작, 만료 후 메뉴 복귀)가 통과했습니다. 광고 검사는 임시 광고 공급자로 수행했으며 실제 네트워크 광고 검증은 아닙니다.

5개 언어의 모든 팝업 문구와 숫자에 대해 글리프 누락이 없고 ExtraBold가 사용되는 것을 확인했으며, 각 언어의 실제 화면에서 제목/설명/버튼 줄바꿈을 확인했습니다. 임시 MonoBehaviour 2종, 에셋 생성 코드, 폰트 변환 코드와 임시 설치한 fontTools는 삭제했습니다. 기기 빌드 및 실기기 검증은 수행하지 않았습니다.

## 이미지 생성 기록

내장 image_gen 도구로 기존 버튼 이미지의 글자와 아이콘을 제거했습니다. 최종 프로젝트 파일: `Assets/_Project/_Graphics/UI/Common_OliveButton.png`. 최종 프롬프트:

> Edit target: existing game start button image. Remove ONLY the cream Korean text '시작' and cream play triangle and their letter/icon shadows from the center. Fill these removed areas seamlessly with the existing plain matte olive-green face. Keep the entire original button silhouette, exact width to height aspect ratio, angular chamfered corners, pale lime top edge, original flat polygon bevels and hard dark brown bottom shadow unchanged. No new text, no icons, no new ornament, no altered style or proportions. This is a production UI BACKGROUND ONLY sprite for runtime localized text overlays. Preserve genuine alpha transparency outside the original button. Render the full button, uncropped, on transparent background.

## 레이아웃 정리 — 2026-11-16

- 제목을 카드 안으로 통합하고 제목·점수·설명·카운트·상태·버튼을 세로 흐름으로 배치했다. 고정 절대 좌표 간의 불균형을 없애고 공통 좌우 여백을 적용했다.
- 두 버튼에 같은 배경 에셋과 9-slice 규격을 적용해 크기·테두리 두께·기준선을 통일했다. 광고 버튼은 올리브색 틴트로 구분한다. 원형 카운트는 단순한 연속 링으로 정리했다.
- 실제 ExtraBold 폰트와 번역 텍스트를 유지하며, 한국어·영어·일본어·중국어 간체/번체의 텍스트 측정과 버튼 정렬 검사를 통과했다.
- 변경: `_Uss/GameOver.uss`, `GameOverUI.cs`, `ReviveCountdownRing.cs`, 이 문서. 최종 화면: `Documentation/ReviveUI-Refined.png` (카운트 미리보기 고정).

## 프로토타입 사망 연출 및 타이틀 복원 — 2026-11-17

참조: `Build GLASS ASCENT prototype` 채팅, 원본 `C:/SoloProject/src/glass-ascent/player/PlayerView.ts`의 deathAnimationProgress 분기와 `game/GameController.ts`의 hitDuration.

- `PlayerRenderer.cs`: 사망 시간을 1.45초로 맞추고 원본의 launch/pop/slide/impact/shrink 수식을 적용했다. 화면 앞쪽으로 1.9 이동한 뒤 5.4만큼 가속 낙하하며 회전하고, 마지막 구간에서 35%로 축소한다. Unity의 카메라 방향에 맞춰 Z와 회전 부호를 변환했다. 그림자는 사망 중 끄고 종료 시 원래 모드로 복원한다. 위치·회전·스케일·애니메이터 속도를 메뉴/부활에서 복구한다.
- `PlayerDeathEffects.cs`와 메타: 별도 일반 C# 클래스에 확장 충격 링과 12개 파편을 구현했다. 원본의 퍼짐·회전·축소·알파 수식을 사용하며 색상은 현재 게임의 올리브/갈색 계열에 맞췄다. 생성된 파편은 충돌하지 않고 종료 시 숨겨지며, 오너 파괴 시 정리된다.
- `Player_DeathEffects.mat`와 메타 및 `_GameScene.unity`: URP Unlit 투명 이펙트 머티리얼을 생성하고 PlayerRenderer에 연결했다.
- `MapManager.cs`: 최초 타이틀의 시작 맵을 기억해 사망 후 복귀 때 같은 맵과 스폰 지점을 재생성한다. 나머지 구간은 기존 선택 흐름을 따른다.
- `FacingCam.cs`, `GameFlowManager.cs`: 복귀 시 이전 높이의 평활 상태와 Cinemachine 상태를 초기화하고 시작 구도로 즉시 맞춘다. 시간 정지 상태에서도 메뉴가 시작 구도로 보인다.
- 부활 팝업은 기존처럼 사망 연출이 끝난 뒤 0.15초 후 표시되며, 10초 선택 시간을 유지한다.

검증: Play Mode에서 3회 반복 사망/복귀 시 최초 스폰·카메라·자세·애니메이터·체력 복원 통과. 프로토타입 진행률 0/0.22/0.5/1의 자세, 최종 35% 스케일, 복귀 시 크기 복원, 파편 12개를 확인했다. 최종 컴파일 오류·경고 0. 임시 검증 코드는 삭제했다. 실기기 빌드는 수행하지 않았다.

## 사망 후 맵 재선택 — 2026-11-17

사용자 요청에 따라 위의 최초 시작 맵 고정 정책을 제거했다. `MapManager.ResetMap()`은 이전 시작 맵만 선택기에 전달하고 모든 구간 배정을 초기화한다. `MapSelector.ResetSelection(previousStart)`은 후보 목록을 초기화하면서 직전 시작 프리팹을 기억하므로 후보가 여럿일 때 같은 시작 맵의 연속 선택을 피한다. 후보가 하나면 기존 fallback으로 정상 시작한다. 캐릭터는 새 맵의 authored 스폰 지점으로, 카메라는 새 시작 구도로 복원된다. 광고 보상 부활은 현재 판을 이어가므로 재추첨하지 않는다.

변경 파일: `MapManager.cs`, `MapSelector.cs`, 이 문서. Play Mode에서 사망/복귀 6회 검증: 시작 맵 C → A → B → C → B → A → C, 매번 정상 스폰 확인. 컴파일 오류·경고 0. 임시 검증 코드 삭제.
