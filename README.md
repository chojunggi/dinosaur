# 한빛 자연사박물관 · 공룡 전시홀

어린이 눈높이에서 공룡의 크기를 체험하는 Unity 3D 프로토타입입니다. Unity 2022.3.62f1과 Built-in Render Pipeline을 기준으로 구성했습니다.

## 실행

1. 이 저장소를 복제하고 Unity Hub에서 `Assets`, `Packages`, `ProjectSettings`가 있는 최상위 폴더를 엽니다.
2. 에디터의 첫 임포트가 끝날 때까지 기다립니다. 전시홀이 자동으로 열리지 않으면 **Tools → Hanbit Museum → Open or create hall**을 선택합니다.
3. 생성된 `Assets/HanbitMuseum/Generated/MuseumHall.unity`를 열고 Play를 누릅니다. 최초 생성 상태에는 전시대마다 골격 모형이 배치됩니다.

PC에서는 WASD 또는 방향키로 이동하고 마우스 왼쪽 버튼을 누른 채 드래그해 둘러봅니다. 1 또는 R로 입구에 복귀하고 2, 3, 4로 각 전시대에 이동합니다. 터치 화면에서는 왼쪽으로 이동하고 오른쪽으로 시선을 돌립니다.

## 티라노사우루스 모델

[모델 설정 안내](Assets/TrexUnity/README_KO.txt)에 따라 재질과 Animator Controller를 설정한 프리팹을 만들고 **Tools → Hanbit Museum → Place dinosaur**에서 01 전시대에 넣습니다. [전시관 안내](README_KO.md)에 배치, 복원, 그림자 갱신 방법이 있습니다.

[Animated Tyrannosaurus Rex Dinosaur Running Loop](https://sketchfab.com/3d-models/animated-tyrannosaurus-rex-dinosaur-running-loop-38007d947ae74dea83988cb0b08ee053)는 LasquetiSpice의 작품이며 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)을 따릅니다. GLB를 FBX로 변환하고 애니메이션을 30fps로 베이크했으며 재질과 텍스처를 분리했습니다. 배포 시 [크레딧과 변경 내역](Assets/TrexUnity/Credits.txt)을 포함하세요.
