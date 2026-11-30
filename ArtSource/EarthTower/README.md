# 중앙 흙 탑 외형 컨펌 시안

8 × 8 × 30 Unity 단위. 원점은 몸통 밑면 중앙이며 Y축이 위입니다.
기존 GreyBrick 타워의 메시 크기를 참고했고, 게임 씬·청크·이동·카메라는 수정하지 않았습니다.

## 산출물

- `Assets/_Project/_Graphics/EarthTower/EarthTower_8x8x30.asset`: 302 정점, 600 삼각형의 닫힌 단일 연결 메시. 둥근 사각 단면, 갈색 지층 색 변화. 흙 몸통에는 타일 오브젝트가 없습니다.
- `Assets/_Project/_Prefabs/EarthTower/EarthTower_Core.prefab`: 중립 흙 몸통, Ground 레이어, 8×30×8 BoxCollider, 기존 Non Friction 물리 재질.
- 같은 폴더의 `EarthTower_{Spring,Summer,Autumn,Winter}_Approval.prefab`: 동일 몸통에 계절별 정상 덮개, Kenney 발판·나무·꽃·바위 장식을 배치한 외형 검토용 프리팹.
- `Previews/SeasonBoard.png`: 사계절 비교. 배경색은 외형 비교용이며 실제 게임 배경에 적용하지 않았습니다.
- `Previews/Detail.png`: 실제 캐릭터 모델을 함께 둔 근접 렌더. 캐릭터는 크기 비교용이며 프리팹에는 저장하지 않았습니다.

봄은 꽃과 잔디, 여름은 풀과 녹색 정상, 가을은 단풍 팔레트, 겨울은 눈 발판과 설목입니다.
가을은 Kenney 원본 팔레트를 복제해 녹색만 주황색으로 바꾸었습니다. 원본 에셋은 수정하지 않았습니다.
Kenney Platformer Kit 4.1 모델을 참조·사용하며 원본 폴더의 CC0 라이선스를 따릅니다.

## 재생성

프로젝트가 열린 Unity Editor에서 Pipeline `eval_file`로 `CreateEarthTower.cs`를 실행합니다.
이 파일은 런타임 C# 컴포넌트가 아닌 영구 보관용 에셋 제작 스크립트이며 Assets 밖에 있습니다.
이어서 `ComposeBoard.ps1`를 실행하면 비교 보드를 다시 조합합니다.
PreviewRenderUtility를 사용하므로 활성 게임 씬에 검토용 오브젝트를 추가하지 않습니다.

## 검증과 적용 범위

흙 메시의 정점 302개가 모두 연결되어 있고 모든 모서리가 정확히 두 삼각형에 공유됨을 확인했습니다.
5개 프리팹에서 재질 누락 및 MonoBehaviour가 없습니다. Unity의 실제 모델 렌더를 육안 확인했습니다.
계절 프리팹의 발판은 외형 배치 시안이며 게임용 Collider, 청크 및 이동 시스템에 연결하지 않았습니다.
실제 플레이 착지·충돌·모서리 이동 및 기기 성능 검증은 하지 않았습니다.
컨펌 후 기존 맵 크기·좌표와 플레이 동선에 맞춰 적용할 대상입니다.
