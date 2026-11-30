# 공통 체력·보호막·적 밟기 구현

## 부스트 회전 추적 — 2026-11-30

- `PlayerBoostEffects.thrustOrientation`을 실제 캐릭터의 `LeanPivot`에 연결했다. 불꽃은 카메라를 바라보면서도 LeanPivot.up을 화면에 투영한 각도로 기울어진다. 발밑 시작점/불꽃 중심/불티·연기·점화 분사 방향도 같은 축을 사용한다. 깜빡임으로 길이가 달라져도 불꽃의 윗부분은 발밑에 고정한다.
- 입자의 고정 월드 Y 속도 모듈을 끄고, 회전된 발사기의 로컬 +Z 방향에 초기 속도를 부여한다. 월드 공간 시뮬레이션을 유지하므로 이미 방출된 입자의 위치·속도는 캐릭터가 기울어져도 돌아가지 않고, 새 입자만 새 방향으로 분사된다. 영구 제작 소스도 동일하게 수정했다.
- 컴파일 통과. Play Mode에서 카메라 0/90/180/270도 × 캐릭터 -14/0/+14도, 총 12가지 자세에서 불꽃 방향·카메라 정렬·발밑 고정·발사기 방향을 검사했다. 기존 입자의 위치/속도 유지, 새 입자의 방향, 입력 해제 시 불꽃 종료까지 총 147개 검사를 통과했다. 미리보기: `Documentation/Player-PixelBoost-Rotation-Preview.png`. 임시 검증 코드는 삭제했다.
- 변경: `Player/PlayerBoostEffects.cs`, `_Scenes/_GameScene.unity`, `ArtSource/Effects/ConfigurePixelBoostEffects.cs`, 이 문서, 신규 미리보기 PNG. 이동·연료·히트박스 수치는 유지한다.

## 픽셀 부스팅 연출 — 2026-11-30

- 양발의 실제 `Foot.L`/`Foot.R` 본을 따라 크림색 코어, 노란 중간층, 주황색 외곽의 짧은 분사 불꽃을 표시한다. `PixelBoost.shader`는 14×28 픽셀 격자와 12fps의 계단형 실루엣 변화를 사용한다. 이미지 텍스처나 부드러운 원형 글로우 없이 게임의 블록 캐릭터와 맞춘다.
- 부스트 시작에는 네모 점화 파편 14개를 방출하고, 부스팅 중에는 두 발에서 네모 불티와 옅은 갈색 블록 연기를 남긴다. 월드 공간 입자이므로 플레이어가 상승한 뒤 아래에 궤적이 남고 0.3~0.48초 안에 사라진다. 최대 입자는 192개로 제한한다. 런타임 머티리얼 복제를 하지 않고 MaterialPropertyBlock 하나를 재사용한다.
- 신규 독립 모듈 `PlayerBoostEffects`가 `IMovement`의 실제 부스트 상태를 구독한다. 캐릭터/카메라 정렬 후 LateUpdate에서 발 위치를 추적한다. 입력 해제·연료 종료 등으로 Active가 끝나면 분사와 새 입자 생성을 멈춘다. 일시정지·메뉴·사망·컴포넌트 비활성화에는 잔여 입자까지 지운다. 이동/연료/피격 수치는 변경하지 않았고 이펙트 Collider는 0개다.
- `_GameScene`의 Player에 모듈과 `PixelBoostEffects` 자식을 연결했다. 영구 제작 소스는 `ArtSource/Effects/ConfigurePixelBoostEffects.cs`이며 Edit Mode에서 Unity CLI의 script run으로 재구성할 수 있다.
- 검증: 에디터 컴파일 통과, 두 셰이더 오류·경고 없음. 실제 상승 화면에서 두 발의 불꽃과 입자 표시 확인. Play Mode 15개 검사에서 실제 BoostState, 생성 입자, 콜라이더 없음, 입력 해제/잔여 입자 만료, 재점화, 일시정지/재개, 비활성화, 사망, 메뉴 복귀 정리를 확인했다. 미리보기: `Documentation/Player-PixelBoost-Preview.png`. 임시 검증 코드/캡처 파일은 삭제했다. 전체 빌드와 모바일 실기기 성능은 미검증이다.
- 변경 파일: 신규 `Player/PlayerBoostEffects.cs`, `_Shaders/PixelBoost.shader`, `_Shaders/PixelBoostParticle.shader`, `_Mat/Player_PixelBoost.mat`, `_Mat/Player_PixelBoostParticles.mat` 및 메타데이터, `_Scenes/_GameScene.unity`, 영구 제작 소스, 미리보기 PNG, 이 문서.

## 둥근 사각 보호막 — 2026-11-30

- 플레이어 보호막을 넓은 직선 면과 작은 둥근 모서리를 가진 사각 실루엣으로 변경했다. 청록색 반투명 채움, 밝은 이중 테두리와 반사광을 유지한다. `ShieldBubble.shader`에 `_BlockShape`를 추가하고 `Player_ShieldBubble.mat`에 1을 지정했다. 기본값은 0이므로 월드의 획득 아이템은 기존 원형을 유지한다.
- `PlayerShieldEffect.cs`는 원의 대각선 기준 대신 둥근 사각형 내부의 안전 영역(정규화 반폭 0.88)에 캐릭터의 투영 폭/높이와 여백을 맞춘다. 기존 전면 배치, 애니메이션 추적과 피격 판정은 유지한다. 보호막 Collider는 0개다.
- Unity 에디터 컴파일과 셰이더 메시지 오류 없음. Play Mode에서 장착 모양과 캐릭터 덮기를 화면 확인했다. 미리보기는 `Documentation/Shield-RoundedBlock-Preview.png`다. 임시 캡처 파일은 삭제하고 에디터를 원래 Edit Mode로 복구했다.
- 변경 파일: `_Shaders/ShieldBubble.shader`, `_Mat/Player_ShieldBubble.mat`, `Player/PlayerShieldEffect.cs`, 이 문서, 신규 `Documentation/Shield-RoundedBlock-Preview.png`.

## 보호막 전면 덮기와 피격 영역 확인 — 2026-11-17

- 보호막 평면이 캐릭터 중심을 통과하던 배치를 수정했다. `PlayerShieldEffect`는 카메라 방향으로 투영한 캐릭터 Renderer의 폭/높이를 원 안에 넣고 여백을 더한다. 캐릭터의 카메라 쪽 최전방보다 0.08m 앞에 원형 막을 배치하므로 애니메이션 중 머리카락이나 다른 파츠가 막 앞뒤를 오가며 틴트가 달라지지 않는다. 일반 깊이 검사는 유지하므로 월드 지형은 보호막을 가릴 수 있다.
- LateUpdate 순서를 1100으로 지정해 캐릭터 연출과 카메라/기존 ShieldVisual 정렬 후 중심·크기·앞쪽 깊이를 갱신한다. `_GameScene.unity`의 PlayerShieldEffect.characterRenderer에 실제 Character를 연결했다. 아이템 시각 효과와 보호막 셰이더는 변경하지 않았다.
- 장착 보호막에는 원래도 Collider가 없었으며 별도 히트박스를 추가하지 않았다. 기존 플레이어 이동 CapsuleCollider와 DamageHitbox BoxCollider 2개를 유지하고, 보호막 획득 전후 컴포넌트와 크기가 같음을 검증했다. 월드의 보호막 아이템에 있는 획득용 트리거는 별개다.
- Play Mode에서 Idle/Move/Fall 3개 클립을 24시점씩 검사해 총 72개 시점/190,224개 스킨 메시 정점이 보호막 원 안과 막 뒤에 있는 것을 확인했다. 보호막 Collider 0개, 기존 Collider 2개 유지, 유효한 피격 시 체력 1과 이펙트 비활성화를 확인했다. 실제 게임 화면 미리보기는 `Documentation/Shield-Fit-Preview.png`다. 임시 검증 코드와 캡처용 Assets 폴더는 삭제했다.
- 변경 파일: `Player/PlayerShieldEffect.cs`, `_GameScene.unity`, 이 문서, 신규 `Documentation/Shield-Fit-Preview.png`.

## 높이 난이도와 보호막 연동 — 2026-11-17

- 계절마다 Easy/Normal로 돌아가는 이전 규칙을 대체했다. 생성될 50m 맵의 시작 높이를 기준으로 0/200/400/600/800/1000m에서 난이도 0~5를 적용한다. 1000m 이후 최고 단계를 유지한다. 보호막은 같은 높이 난이도를 받아 플랫폼당 6/12/18/24/30/36%, 맵당 최대 2/4/6/8/10/12개로 추첨한다.
- 맵은 72개, 플랫폼별 출현 지점은 총 2,592개다. 기존 24개 맵도 새 난이도 프로필에 맞춰 재구성했다. 슬롯 선택/수집 상태 캐시와 기본 체력/보호막 규칙은 유지한다.
- 최신 구성·변경 파일·검증 내역은 `ArtSource/EarthTower/HeightDifficultyMaps.md`를 참고한다. 아래 Easy/Normal 24개 및 상한 10개 설명은 이전 작업 이력이다.

## 난이도별 플랫폼 보호막 추첨 — 2026-11-17

- 이전의 시작 지점 위 고정 보호막 1개를 제거했다. 24개 50m 맵의 모든 플랫폼에 `ShieldSpawnPoint`를 하나씩 할당했다(Easy 40개 × 12맵, Normal 36개 × 12맵, 총 912개). 마커는 플랫폼 바닥 윗면보다 1.1m 위에 있으며 발판을 옮기면 따라간다. 플랫폼 폭 스케일과 관계없이 아이템 크기를 유지한다.
- `Assets/_Project/_Data/_SO/Items/ShieldSpawnPolicy.asset`에서 난이도별 출현 정책을 조정한다. Easy(mapLevel 0)는 플랫폼당 6%, 맵당 최대 2개. Normal(mapLevel 1)은 플랫폼당 12%, 맵당 최대 4개다. 최대치는 최소 보장 수가 아니며 0개도 가능하다. 상한 도달 뒤에는 추가로 생성하지 않으므로 실제 플랫폼별 최종 출현율은 추첨 확률보다 낮을 수 있다.
- 기본 확률은 `Base Chance`, 난이도당 증가량은 `Chance Per Difficulty`, 확률 상한은 `Maximum Chance`다. 기본 최대 수는 `Base Maximum`, 난이도당 최대 수 증가량은 `Maximum Per Difficulty`, 개수 상한은 `Maximum Limit`다. 향후 난이도 2 이상 추가 시에도 같은 정책을 사용하며 기본 설정의 안전 상한은 60%/10개다. 현재 실제 난이도는 0과 1뿐이며, 테마 순환 후에도 선택된 MapData.mapLevel을 사용한다.
- `StageItemSpawner`는 `Item` 프리팹과 추상 `ItemSpawnPolicySO`에 의존한다. `DifficultyItemSpawnPolicySO`가 난이도별 확률/최대 수를 계산하고 `StageItemLayout`이 플랫폼 순서를 무작위로 섞어 상한까지 추첨한다. 위/아래 또는 특정 면이 계층 순서 때문에 우선되는 것을 방지한다. 실제 선택된 위치만 아이템을 생성하고, 같은 플랫폼의 인스턴스는 재사용한다.
- `MapManager`는 청크별 추첨 결과와 수집 상태를 보관한다. 스트리밍으로 나갔다 돌아와도 재추첨하거나 수집한 보호막을 복구하지 않는다. 새 게임의 ResetMap에서는 캐시를 지워 새로 추첨한다. `MapStage.ResetItem`은 풀 재사용 시 이전 아이템을 숨기고 이후 청크 설정에서 선택된 배치만 복구한다. `Item.IsCollected`로 수집과 단순 비활성화를 구분한다.
- 변경 파일: 신규 `Items/ItemSpawnPolicySO.cs`, `DifficultyItemSpawnPolicySO.cs`, `StageItemLayout.cs`, `StageItemSpawner.cs`, 신규 `ShieldSpawnPolicy.asset`, 해당 메타데이터, 기존 `Items/Item.cs`, `MapSystem/MapStage.cs`, `MapManager.cs`, `EarthTower/*/Stages50m`의 24개 맵 프리팹, 이 문서. 기존 캐릭터 보호막 표현과 아이템 획득 규칙은 유지한다.
- 검증: 에디터 컴파일 통과. 24개 맵의 마커 참조/중복/플랫폼 연결 912개 확인. 난이도별 20,000회 추첨에서 상한 초과 없음(Easy 평균 1.60975개, 최대 2개 / Normal 평균 3.39925개, 최대 4개). 확률 0%/100%, 음수/매우 큰 난이도 검증 통과. Play Mode 12개 검사에서 실제 맵의 아이템 획득, 체력 증가, 스트리밍 재진입 시 위치/수집 상태 유지, 풀 재사용, 새 게임 재추첨을 확인했다. 임시 검증 코드는 삭제했다. 모바일 실기기와 전체 빌드는 미검증이다.

## 원형 보호막 아이템 — 2026-11-17

- `PlayerData.asset`의 기본 체력을 3에서 1로 변경했다. 보호막 획득 시 `HealthModule`이 임시 체력 1을 더하여 현재/최대 체력이 2가 된다. 중복 부여는 거절하며, 유효한 피해를 받으면 임시 체력이 제거된다. 1보다 작은 피해에도 보호막은 한 번에 사라지고, 1보다 큰 피해는 남은 양이 기본 체력에 적용된다. 무적으로 거절된 피해에는 보호막이 유지된다. 체력 초기화/부활 시 임시 체력은 제거된다.
- 확장은 `Item`을 상속하고 `ApplyTo(IItemCollector)`를 구현한다. 공통 기반 클래스는 접촉·중복 콜백·소비·재생성을 담당하고, `ShieldItem`은 `IShieldReceiver` 능력에만 의존한다. `PlayerItemCollector`는 플레이 중인 생존 플레이어만 수집하도록 제한한다. 중복 보호막 아이템은 소비하지 않으며, 계속 접촉 중이라면 기존 보호막이 깨진 뒤 획득할 수 있다.
- `PlayerShieldModule`은 부여/상태 알림, `PlayerShieldEffect`는 표시 전환, `ShieldVisual`은 카메라 정렬과 아이템 부유만 담당한다. MonoBehaviour 파생 클래스는 각각 별도 파일이다.
- 청록색 원형 막, 옅은 내부 채움, 밝은 이중 테두리와 반사광으로 캐릭터를 가리지 않고 보호 상태를 표현한다. `_Shaders/ShieldBubble.shader`, `_Mat/Player_ShieldBubble.mat`, `_Mat/ShieldItem.mat`를 추가했다. 아이템에는 흰색 마름모 표식을 표시한다. 미리보기: `Documentation/Shield-Preview.png`.
- `_Prefabs/Items/ShieldItem.prefab`를 추가하고 계절별 `EarthTower/*/Stages50m` 24개 프리팹마다 플레이어 시작 지점보다 3.5m 위에 하나씩 배치했다. `MapStage`는 비활성 수집 아이템도 캐시하여 스테이지 풀 재사용 시 복구한다. `_GameScene.unity`의 Player에 수집/보호막/이펙트 모듈과 비활성 `ShieldBubble` 자식을 연결했다.
- 코드 변경: `Combat/HealthModule.cs`, `MapSystem/MapStage.cs`, 신규 `Items/ItemContracts.cs`, `Item.cs`, `ShieldItem.cs`, `ShieldVisual.cs`, `Player/PlayerItemCollector.cs`, `PlayerShieldModule.cs`, `PlayerShieldEffect.cs`. 신규 Unity 에셋과 폴더의 메타데이터도 생성했다. 기존 작업 중 변경은 유지했다.
- 검증: 에디터 컴파일 및 보호막 셰이더 오류 없음. Play Mode 12개 검사(기본 체력, 메뉴 차단, 시작, 획득, 중복 거절, 무적 유지, 피격 해제, 재획득, 초기화, 아이템 재사용, 소수 피해, 치명타) 통과. 추가로 실제 물리 접촉 획득, `DamageReceiver` 경유 피해 후 체력 1과 이펙트 비활성화를 확인했다. 24개 프리팹에 아이템이 정확히 1개씩 존재함을 확인했다. 임시 검증 코드와 오브젝트는 삭제했다. 전체 빌드와 모바일 실기기 검증은 수행하지 않았다.

## 피격 섬광과 무적 깜빡임 — 2026-11-16

- `PlayerHitFeedback.cs`를 별도 MonoBehaviour 모듈 파일로 추가하고 `_GameScene`의 Player에 연결했다. HealthModule의 실제 체력 감소를 구독하므로 무적으로 거절된 공격, 회복, 초기화에는 섬광이 발생하지 않는다.
- 피격 시 0.14초 동안 붉은 색상과 발광을 한 번 적용한다. 텍스처의 어두운 부분에서도 피격이 드러나도록 발광을 함께 사용한다. 치명타로 게임 시간이 멈춰도 섬광은 실시간으로 끝나며, 사망 모션은 원래 외형으로 표시된다.
- 생존 시에는 실제 DamageReceiver.IsInvulnerable이 참인 동안 알파가 0.22~1.0 사이에서 0.16초 주기로 변화한다. 일시정지 중에는 무적 시간과 깜빡임 위상이 함께 정지한다. 피격 없이 부여되는 부활 무적에는 이 피격 연출을 시작하지 않는다.
- 원본 머티리얼이 불투명 URP/Lit이므로 알파가 적용되는 `Assets/_Project/_Mat/Player_HitFeedback.mat`를 추가했다. 캐릭터별 런타임 복제본과 MaterialPropertyBlock을 사용하고, 효과 종료·체력 초기화·컴포넌트 비활성화 시 원래 머티리얼과 프로퍼티 블록을 복원한다. 공유 CubeWorld_Atlas 머티리얼은 변경하지 않았다.
- Inspector의 PlayerHitFeedback에서 Hit Color, Flash Duration, Blink Period, Minimum Alpha를 조정할 수 있다. 체력, 데미지, 무적 시간 자체는 변경하지 않았다.
- Play Mode 검증 14개 통과: 시작, 실제 피해, 즉시 적색 섬광, 전용 투명 머티리얼, 무적 공격 재섬광 방지, 알파 변화, 일시정지/재개, 만료 복원, 초기화 복원, 부활 무적 구분, 비활성화 복원, 치명타 섬광 및 게임 시간 정지 후 복원. 실제 게임 화면에서도 적색과 반투명 표시를 확인했다. 검증용 코드는 삭제했다.
- 변경 파일: `PlayerHitFeedback.cs`와 메타데이터, `Player_HitFeedback.mat`와 메타데이터, `_GameScene.unity`, 이 문서, `Documentation/HitFeedback-Red.png`, `Documentation/HitFeedback-Alpha.png`. 캡처는 효과를 확인하기 위해 재생 시간/위상을 일시 고정한 미리보기이며 실제 섬광 길이는 0.14초다. 기기 빌드는 수행하지 않았다.

## 플레이어 외형과 접촉 범위 보정 — 2026-11-16

플레이어의 기존 CapsuleCollider는 반지름 약 0.993m, 높이 약 1.985m로 거의 구형이다. 탑 표면에서 플레이어와 적의 깊이도 약 0.56m 차이가 있어, 캐릭터 외형 가장자리가 겹쳐 보여도 캡슐과 적 몸통이 닿지 않는 배치를 재현했다.

- `_GameScene`의 `Player/VisualFacingRoot/LeanPivot/DamageHitbox`에 별도 Trigger BoxCollider와 `PlayerDamageHitbox`를 추가했다. 크기는 `(2.35, 2.10, 1.20)`, 중심은 `(0, 0.98, -0.10)`이며 외형의 방향 전환과 기울기를 따른다. 지면/이동용 캡슐의 크기는 유지했다.
- `PlayerStompModule`에서 전용 피격 영역을 찾고, `EnemyContactDamage`가 자식 피격 영역을 통해 접촉을 전달하도록 변경했다. 전용 영역이 있는 플레이어는 이동용 캡슐의 접촉 이벤트를 무시하므로, 캡슐의 Exit가 계속 겹쳐 있는 피격 영역의 접촉을 지우지 않는다. 전용 영역이 없는 기존 플레이어는 루트 충돌체 경로를 유지한다.
- Play Mode에서 20개 검사(초기 시작, 이동용 캡슐 보존, 네 방향의 기존 캡슐 밖 접촉/실제 Trigger 피해/루트 Exit 처리/분리 후 무피해, 하강 밟기 우선순위, 반동)가 통과했다. 체력 2인 적의 비치명타 밟기에서도 적 체력은 1로 감소하고 플레이어 체력은 3으로 유지되며, 이후 접촉에도 보호되는 것을 추가 확인했다.
- 새 MonoBehaviour는 별도 파일로 작성했다. 임시 검증 코드는 삭제했다. 변경 파일은 `PlayerDamageHitbox.cs`, `PlayerStompModule.cs`, `EnemyContactDamage.cs`, `_GameScene.unity`, 이 문서와 새 스크립트 메타데이터다. 실기기 테스트는 수행하지 않았다.

## 적용 내용

- 적 HP와 플레이어 보호막은 `Combat/HealthModule`을 공유한다. 현재 체력은 인스턴스에 저장하고 최대 체력은 `HealthDataSO`에서 읽는다.
- `DamageReceiver`는 피격 허용과 무적 시간을 담당한다. 사망한 대상은 추가 피해를 거절하며 일반 회복으로 부활하지 않는다.
- 플레이어 밟기 판정은 이동 모듈의 물리 계산 안에서 실행한다. 머리의 상단을 하강하며 밟을 때만 피해·반동·재부스트 기회가 발생한다.
- 몸통 Trigger는 접촉 후보만 기록하며, 다음 물리 계산에서 밟기를 먼저 처리한 뒤 접촉 피해를 평가한다.
- 밟은 적의 접촉 피해는 해당 몸통과 접촉이 끝날 때까지 억제한다. 다른 적의 접촉 피해는 별도로 처리한다.
- 반동은 적 Data의 상승 속도로 수직 속도를 교체한다. 반동 상승 중에는 기존 일반 상승 속도 제한에 잘리지 않는다.
- 밟기 순간 누르고 있던 버튼은 해제 후 다시 눌러야 재부스트할 수 있다. 기회는 1회만 저장하며 연료가 필요하다.
- 플레이어가 적을 처치하면 연료를 완충한다. 환경 피해로 처치하면 플레이어에게 보상하지 않는다.
- 플레이어 보호막 소진 시 입력·이동·부스트·FSM을 중단하고 `Player.Died`를 전달한다.
- 적 사망은 FSM을 즉시 중단하고 보상 전달 이후 충돌과 외형을 비활성화한다. 밟기 외 공격은 LateUpdate에서 사망 정리를 완료한다.
- `MapStage.ResetItem()`은 자식 적의 체력·위치·충돌·외형·FSM을 복구한다. SpawnVersion으로 이전 생명주기의 접촉 잠금을 무효화한다.
- 고슴도치 순찰은 FixedUpdate에서 kinematic Rigidbody.MovePosition을 사용한다.

## 연결과 조정

- 플레이어 설정: `Assets/_Project/_Data/_SO/Combat/PlayerData.asset`
  - 최대 보호막 3, 피격 무적 시간 1초.
- 고슴도치 설정: `Assets/_Project/_Data/_SO/Combat/HedgehogData.asset`
  - 최대 HP 1, 반동 초기 속도 6.6m/s, 몸통 접촉 피해 1.
- 플레이어의 `PlayerStompModule.stompDamage` 기본값은 1이다.
- `_GameScene`의 플레이어 루트에 HealthModule, DamageReceiver, PlayerStompModule, PlayerKillRewardModule을 연결했다.
- `HedgehogEnemy.prefab`에 공유 체력과 Data, kinematic Rigidbody, HeadHitbox와 BodyHitbox를 연결했다.
- 전용 레이어: EnemyHead(8), EnemyBody(9). 밟기 검색은 Ground와 EnemyHead, 실제 착지 검색은 Ground만 사용한다.
- 새 적은 Enemy 상속 클래스, EnemyDataSO를 지정한 HealthModule, DamageReceiver, 머리·몸통 판정 영역을 구성한다.
- 새 MonoBehaviour 상속 클래스는 모두 개별 파일로 작성했다. DevLib의 기존 전투 구현은 변경하지 않았다.

## 외부 공격과 초기화 API

```csharp
var receiver = enemy.GetModule<IDamageReceiver>();
DamageResult result = receiver.TryReceiveDamage(new DamageContext(damage, player.gameObject));
```

공격 주체에서 IKillRewardReceiver를 찾거나 DamageContext에 명시적으로 보상 수신자를 전달할 수 있다. 플레이어 공격의 Source는 플레이어 루트 또는 그 자식을 사용한다. 공격 주체가 없는 피해는 보상하지 않는다.

```csharp
player.GetModule<IHealth>().Restore(amount); // 생존 중 회복만 허용
player.GetModule<IHealth>().ResetHealth();   // 보호막·무적·접촉 상태와 플레이어 행동 복구
stage.ResetItem();                         // 적들의 새 생명주기 시작
```

플레이어 위치 복구, 게임오버 화면, 재시작 UI, 보호막 UI, 자동 회복, 피격 연출은 포함하지 않는다.

## 검증 결과 — 2026-11-10

- Unity Editor 스크립트 컴파일 통과.
- Android Development용 플레이어 C# 68개 어셈블리 컴파일 통과.
- 실제 플레이어와 적 프리팹을 이용한 Play Mode 검증 44개 항목 통과.
  - 잘못된 피해량 거절, 체력 상한, 무적, 중복·재진입 사망 방지.
  - HP 2인 적의 두 번 밟기, 치명타 반동, 비치명타 연료 유지, 처치 시 완충.
  - 머리·몸통 동시 접촉 우선순위, 실제 Trigger 콜백, 무적 만료 후 지속 접촉 재피격.
  - 버튼 유지/해제/재입력, 공중 부스트 1회 소비, 연료 0.
  - 최대 낙하 속도 13m/s, 반동 15m/s 유지, 상승 중 머리 접촉 거절, 지면 아래 머리 차폐.
  - 플레이어 사망 후 입력·이동 정지, 일반 회복 부활 방지, 명시적 초기화.
  - 맵 스테이지 재사용 시 HP·FSM·충돌 복구, 이전 밟기 잠금 제거.
  - 밟기 외 공격의 처치 보상과 환경 처치의 보상 제외.
- 예열 후 밟기 물리 검색 1,000회: Editor 메인 스레드 추가 GC 할당 0B. 모바일 실기기와 전체 UI/연출 경로의 무할당을 보증하는 측정은 아니다.
- Android Development APK 빌드는 기존 `Assets/Plugins/Android/mainTemplate.gradle`의 오래된/누락된 `androidResources.noCompress` 및 `unityStreamingAssets` 정의 오류로 실패했다. 이 템플릿은 수정하지 않았다.
- APK 실행, 모바일 실기기 성능, 이동하는 적과 탑 모서리의 실제 입력 플레이, 검색 버퍼 포화 배치는 미검증이다. 고정 검색/접촉 버퍼는 32개이며 포화 시 개발 빌드에서 경고한다.
- 빌드 검증이 자동 변경한 렌더링·서비스·플레이어 설정은 정확한 변경값 대조 후 원복했다.
- 임시 검증 스크립트·오브젝트·빌드 보조 에셋은 삭제했다.

## 파츠 겹침 없는 블링크 — 2026-11-16

- 일반 알파 블렌딩에서 캐릭터 내부 파츠가 서로 비쳐 보이는 문제를 수정했다. `PlayerHitFeedback.shader`와 `PlayerCoverage.hlsl`은 모든 파츠에 같은 화면 픽셀 패턴을 적용하고 불투명 깊이를 기록한다. 앞면이 비워지는 픽셀에서는 뒤쪽 파츠도 동일하게 제거되므로 전체 실루엣이 함께 페이드한다.
- 주기 0.24초, 최소 커버리지 32%로 조정했다. 0.14초 적색 섬광 종료 시 완전 표시에서 페이드를 시작한다. 기존 섹션의 투명 머티리얼/0.16초/22% 설명을 대체한다.
- 변경: `PlayerHitFeedback.cs`, `Player_HitFeedback.mat`, `_GameScene.unity`, 신규 `_Shaders/PlayerHitFeedback.shader`, `_Shaders/PlayerCoverage.hlsl`과 메타, 이 문서. 미리보기: `Documentation/HitFeedback-Dither.png`.
- 실제 겹친 두 메시 렌더링 검사에서 뒤쪽 메시 추가 전후의 픽셀 차이가 0이었다. Play Mode의 피격·무적 거절·커버리지 변화·종료/초기화/비활성화 복원·치명타 실시간 종료 등 11개 검사를 통과했고 셰이더 오류도 없었다. 최종 C# 컴파일 오류·경고 0. 임시 검증 코드는 삭제했다. 실기기 빌드는 수행하지 않았다.

## 공통 적 사망 연출 — 2026-11-17

- `Enemy.cs`: HP 소진 시 기존 보상 지급 시점과 중복 방지 흐름을 유지하고 모든 충돌 판정을 끈 후 공통 사망 연출을 시작한다. 기본 초기 상승 속도 5, 중력 16, 재생 시간 1.8초이며 Inspector의 Death Presentation에서 조절할 수 있다. 약 0.31초에 정점에 도달한 뒤 아래로 가속 낙하한다. 시간은 게임 시간 기준으로 일시정지와 함께 멈춘다.
- `EnemyDeathPresentation.cs`: 별도 일반 C# 클래스에서 모든 MeshRenderer/SkinnedMeshRenderer와 머티리얼 슬롯의 알파를 함께 조정한다. 20% 재생 시점부터 SmoothStep으로 0까지 감소하며, 사망 중 애니메이터와 그림자를 정지한다. 완료 후 외형만 숨기고 기존 맵/풀 수명주기에 반환을 맡긴다.
- `_Shaders/EnemyDeathDissolve.shader`, `EnemyDissolveCoverage.hlsl`: 같은 화면 좌표의 노이즈 패턴으로 파츠 전체를 함께 제거하고 깊이를 기록해 뒤쪽 파츠가 비쳐 보이지 않는다. URP 조명과 원본 텍스처·색상을 유지한다.
- `Assets/_Project/Resources/EnemyDeathDissolve.mat`: 공통 Resources 머티리얼을 모든 Enemy 파생형이 자동으로 사용한다. 개별 적 프리팹마다 연결할 필요가 없다. 관련 신규 소스/셰이더/머티리얼과 폴더 메타데이터가 포함된다.
- 풀 재생성, 비활성화, 중단 시 원본 머티리얼·프로퍼티 블록·애니메이터 속도·그림자 모드를 복구한다. ResetForSpawn에서 위치·체력·충돌·외형·AI를 복원한다.
- 검증: 실제 Play Mode에서 AI 정지, 충돌 해제, 사망 외형 유지, 위로 튀기, 아래로 낙하, 점진 알파, 정지 중 위상 유지, 완료 숨김, 원본 머티리얼 복원, 풀 재사용과 중단 후 재사용 등 12개 검사 통과. 셰이더 오류 없음. `Documentation/EnemyDeath-Dissolve.png`는 화면 확인을 위해 적 위치와 0.9초 진행 시점을 고정한 미리보기다. 임시 검증 코드는 삭제했다. 기기 빌드는 수행하지 않았다.

## 적 피격 적색 섬광 — 2026-11-17

- `Enemy.cs`: 공통 HealthChanged 구독으로 실제 체력 감소 시 전체 적 외형에 0.14초 적색 섬광을 적용한다. Hit Feedback의 Hit Color / Hit Flash Duration을 Inspector에서 조절할 수 있다. 회복·무효 피해에는 발생하지 않는다. Health.Reset과 비활성화, 풀 재사용 시 연출을 정리한다.
- `EnemyDeathPresentation.cs`: 기존 사망용 머티리얼 복제본과 프로퍼티 블록을 피격에도 공유한다. 적색 BaseColor와 발광을 함께 적용해 어두운 텍스처에도 표시한다. 치명타 때는 피격 상태를 보존한 채 사망 연출을 시작하고, 섬광이 사라진 뒤 원래 색상의 디졸브를 계속한다. 일반 피격에는 AI·애니메이터·그림자를 중단하지 않는다.
- Play Mode 검사 9개 통과: 일반 피격, 점진 복원, 원본 머티리얼 복구, 회복/무효 피해 구분, 치명타 섬광, 사망 디졸브 연결, 풀 초기화, 비활성화 정리. 검사용 체력 데이터는 런타임 복제본을 사용했고 원본은 수정하지 않았다. 컴파일 오류·경고 0. 임시 검증 코드 삭제.
