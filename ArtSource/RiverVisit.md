# 한강공원에서 보는 티라노사우루스

1. Unity 2022.3.62f3에서 `Assets/HanbitMuseum/Generated_2/MuseumHall.unity`를 열고 재생합니다.
2. **공룡관 → 티라노사우루스 옆 실제크기**를 누릅니다. 처음에 전신과 한강이 보이고, 드래그하면 시선을 돌릴 수 있습니다.
3. **전체 보기**, **발밑 보기**, **한강 조망**으로 위치를 바꿉니다. **공룡관으로** 또는 Esc로 복귀합니다.

기존 MuseumExpansion이 같은 씬 안에 관람 구역을 처음 한 번 생성합니다. 기존 전시관을 잠시 비활성화하고 복귀 시 이전 선택을 유지합니다. 별도 씬이나 빌드 목록 변경은 필요 없습니다.

## 변환 내역

- Blender 4.3.2의 TRex-Olive에서 색상과 탄젠트 공간 노멀을 2048×2048로 구웠습니다. 대기 자세의 앞뒤 길이를 12 Unity 단위로 정규화했습니다. 1단위는 1m입니다. 24개 포즈를 보간해 대기 동작을 재생합니다. 다른 동작과 먹이 주기는 공룡관에서 이용합니다.
- Hanbit100의 산책로, 데크, 난간, 안내판, 벤치, 자전거, 도시와 다리를 가져왔습니다. 나무는 교차 평면으로 대체하고 잔풀과 화단 일부는 생략했습니다. 강과 하늘은 한빛시 셰이더를 사용합니다. 실시간 반사와 자유 이동은 이 관람 모드에서 사용하지 않습니다.
- .hbm은 에디터에서 HanbitMeshImporter가 Unity Mesh로 가져오는 압축 데이터입니다. 버전 1은 little-endian int32로 버전, 정점 수, 인덱스 수, 포즈 수를 저장한 후 정점별 위치와 노멀, UV(float32 8개), Color32, 삼각형 인덱스(int32), 각 포즈의 정점 변위(int16 3개, mm)를 기록하고 gzip으로 압축합니다.
- **Tools → Hanbit Museum → Validate River Visit**에서 임포트, 크기, 포즈, 재질과 텍스처를 검사합니다. 플레이 모드에서는 복귀와 재입장, 다른 동물 및 해양생물관 전환을 확인합니다.

원본 모델은 [LasquetiSpice의 티라노사우루스](https://sketchfab.com/3d-models/animated-tyrannosaurus-rex-dinosaur-running-loop-38007d947ae74dea83988cb0b08ee053)이며 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 조건으로 사용했습니다. [기존 변환 내역](TRex/Credits.txt)에 이어 메시, 재질과 동작을 위와 같이 변환했습니다.
