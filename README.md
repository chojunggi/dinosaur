# 한빛 자연사박물관 · 공룡 전시홀

어린이 눈높이에서 공룡의 크기를 체험하는 Unity 3D 프로토타입입니다. Unity 2022.3.62f1과 Built-in Render Pipeline을 기준으로 구성했습니다.

## 실행

1. 이 저장소를 복제하고 Unity Hub에서 `Assets`, `Packages`, `ProjectSettings`가 있는 최상위 폴더를 엽니다.
2. 에디터의 첫 임포트가 끝날 때까지 기다립니다. 전시홀이 자동으로 열리지 않으면 **Tools → Hanbit Museum → Open or create hall**을 선택합니다.
3. 생성된 `Assets/HanbitMuseum/Generated/MuseumHall.unity`를 열고 Play를 누릅니다. 01 전시대에는 티라노사우루스가, 02와 03 전시대에는 골격 모형이 배치됩니다.

PC에서는 WASD 또는 방향키로 이동하고 마우스 왼쪽 버튼을 누른 채 드래그해 둘러봅니다. 1 또는 R로 입구에 복귀하고 2, 3, 4로 각 전시대에 이동합니다. 터치 화면에서는 왼쪽을 드래그해 이동하고 오른쪽을 드래그해 시선을 돌립니다.

## 티라노사우루스 모델

시작 약 2초 후 티라노가 처음 포효하고 다시 대기합니다. 대기 중에 **스페이스바**를 누르거나 **티라노를 짧게 클릭 또는 터치**하면 다시 볼 수 있습니다. 소리는 포함하지 않습니다.

기존 기본 씬을 열면 비어 있는 01 전시대에 모델을 연결하고 기본 골격을 숨깁니다. 적용된 씬은 **Ctrl+S**로 저장하세요. 골격이 계속 보이면 **Tools → Hanbit Museum → Install T-Rex**를 선택하세요. 이전에 별도 배치한 모델은 유지됩니다.

[모델 설정과 복원](Assets/TrexUnity/README_KO.txt) · [전시관 안내](README_KO.md)

[Animated Tyrannosaurus Rex Dinosaur Running Loop](https://sketchfab.com/3d-models/animated-tyrannosaurus-rex-dinosaur-running-loop-38007d947ae74dea83988cb0b08ee053)는 LasquetiSpice의 작품이며 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)을 따릅니다. GLB를 FBX로 변환하고 애니메이션을 30fps로 베이크했으며 재질과 텍스처를 분리했습니다. 배포 시 [크레딧과 변경 내역](Assets/TrexUnity/Credits.txt)을 포함하세요.
