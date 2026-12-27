# 한빛 공룡박물관 · 동굴에서 전망대까지

[도면 A–01, A–02](Hanbit-Plans.pdf) · Unity 2022.3.62f3

## 시작과 편집

기본 Play와 빌드의 첫 씬은 `Assets/HanbitWalkthrough/HanbitCave.unity`입니다. 편집기에서 **Hanbit → Plans → Open editable museum**으로 해당 씬을 열 수 있습니다. 기존에 열려 있던 본관은 자동으로 닫히지 않습니다.

- 키보드 WASD 또는 터치 왼쪽으로 걷고 마우스 드래그 또는 터치 오른쪽으로 둘러봅니다. 긴목공룡 전시관 오른쪽에서 첫 계단 뒤로 돌아 본관 쪽으로 올라갑니다.
- 편집 모드에서 03_Dinosaurs와 04_Visitors 아래 프리팹의 위치를 조정하고 저장합니다. 카메라와 캐릭터는 07_Player에 있습니다. 구조를 이동할 때는 08_Collision의 보행 경계도 조절합니다.
- **Hanbit → Plans → Play the currently open scene**을 체크하면 현재 열어 둔 씬을 실행합니다. 해제하면 다시 동굴에서 시작합니다. 구 본관의 먹이주기, 아쿠아리움 등의 상호작용은 기존 MuseumHall 씬에 남아 있습니다. 이 전시는 정적인 관람용 모델을 사용합니다.
- **Hanbit → Plans → 2 Test saved placement and route**는 임시 복사본으로 공룡 3마리와 관람객 13명의 이동, 저장, 재로드, Play 진입과 종료, 두 전망대까지의 이동을 검사합니다. 결과는 Library/HanbitPlacementTest.txt에 기록합니다. 수정한 맵은 경유점이 달라질 수 있습니다.
- Legacy 메뉴는 이전 로컬 생성본을 위한 별도 기능입니다. 새 씬은 생성기나 외부 다운로드가 필요 없습니다. 이전 컴퓨터의 미커밋 편집 내용은 포함되지 않습니다.

## 모델 및 출처

티라노는 기존 프로젝트의 티라노 모델 포즈와 TrexUnity 텍스처를 사용합니다. 원작자 정보는 [프로젝트 크레딧](../../Assets/TrexUnity/Credits.txt)을 참고하세요. 건축과 식재는 도면과 StoneShell 데이터를 기반으로 다시 구성했습니다. 아래 Mint 모델은 CC0 1.0으로 제공됐으며 배치, 자세, 크기, 노멀과 표면 재질을 Unity용으로 변환했습니다.

- [diplodocus](https://mint.gg/free-3d-models/diplodocus)
- [argentinosaurus](https://mint.gg/free-3d-models/argentinosaurus)
- [woman-with-long-black-hair](https://mint.gg/free-3d-models/woman-with-long-black-hair)
- [realistic-man](https://mint.gg/free-3d-models/realistic-man)
- [realistic-person](https://mint.gg/free-3d-models/realistic-person)
- [realistic-boy](https://mint.gg/free-3d-models/realistic-boy)
- [young-girl-character](https://mint.gg/free-3d-models/young-girl-character)

## 자동 보행과 전후 촬영

1. Unity 컴파일이 끝난 뒤 편집 모드에서 **Hanbit → Plans → Walk and compare**를 선택합니다. 별도 패키지, 외부 서버, MCP 연결은 필요 없습니다.
2. 자동으로 Play 모드에 들어갑니다. 메뉴를 누른 뒤에는 조작하지 않고 종료까지 기다립니다. 일반 Play는 수동 관람용입니다.
3. 프로젝트의 `Captures/Walk-날짜-시간.zip`이 파일 탐색기에 표시됩니다. `Report.txt`에서 PASS, FAILED 또는 INCOMPLETE를 확인하세요.

`Compare-*.jpg` 8장은 왼쪽에 이전 촬영본의 개선 후 화면, 오른쪽에 현재 고정 카메라 화면을 담습니다. `*-now.png`는 이번 촬영 원본입니다. 고정 구도 촬영 뒤 실제 캐릭터 이동 코드로 15개 경유점을 통과하며, 두 전망대에 도착하면 각각 `Walk-Diplodocus-now.png`와 `Walk-Titan-now.png`를 저장합니다. 고정 구도 사진만으로 보행 통과를 판정하지 않습니다.
