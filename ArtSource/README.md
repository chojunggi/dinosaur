# 한강 월드와 티라노사우루스

Unity용 한강 월드 실행 방법은 [HanbitCity.md](../HanbitCity.md)에 있습니다. Unity 2022.3.62f3에서 **Tools → Hanbit Museum → Explore Han River**를 선택하면 됩니다.

이 폴더에는 Blender 4.3.2에서 만든 원본과 렌더링 비교 자료가 있습니다. 메인 씬의 공룡관에서 티라노사우루스 옆 **실제크기**를 누르면 올리브색 티렉스와 한강공원이 나옵니다. [Unity 적용 내역](RiverVisit.md)을 참고하세요. 이 폴더는 게임 빌드에 포함되지 않습니다.

## 티라노사우루스

- [TRex-Study.blend](TRex/TRex-Study.blend)에서 비늘, 홍채, 치아, 입안의 재질을 보정했습니다. 원본 메시와 보정한 메시가 함께 들어 있습니다.
- [TRex-Olive.blend](TRex/TRex-Olive.blend)에서 줄무늬를 제거했습니다. 피부색은 01 / Olive hide 재질의 Skin Color 노드에서 바꿀 수 있습니다.
- 두 파일에 포효, 대기, 달리기, 물기, 꼬리 공격 애니메이션이 있습니다. 포효 113프레임에서 F12를 누르면 렌더링됩니다.
- [보정 전후 사진](TRex/TRex-Before-After.png) · [올리브색 전신](TRex/TRex-Olive.png) · [올리브색 얼굴](TRex/TRex-Olive-Face.png)

## 한강공원

- [Hanbit100.blend](Hanbit/Hanbit100.blend)는 한강변 100m × 100m 구역의 시각화 작업입니다. 01은 보정 후, 02는 기존 구역입니다. 두 컬렉션 중 하나만 보이도록 설정하면 같은 시점에서 비교할 수 있습니다.
- [눈높이에서 보기](Hanbit/After-Eye.png) · [상공에서 보기](Hanbit/After-Overview.png)

## 파일을 여는 방법

저장소 전체를 체크아웃해 주세요. 블렌더 파일이 기존 Assets/TrexUnity/Textures 및 Assets/HanbitCity/Resources/HanbitBank 폴더를 참조합니다. 한강 파일은 같은 폴더의 `HanbitTrees.blend`에서 느티나무 메시를 불러옵니다. 이 파일과 텍스처 폴더의 위치를 유지해 주세요.

비교 화면은 체크아웃한 폴더에서 TRex/TRex-Compare.html 또는 Hanbit/Hanbit-Compare.html을 브라우저로 열면 됩니다. 같은 폴더의 PNG 파일이 필요합니다.

## 모델 출처

[Animated Tyrannosaurus Rex Dinosaur Running Loop](https://sketchfab.com/3d-models/animated-tyrannosaurus-rex-dinosaur-running-loop-38007d947ae74dea83988cb0b08ee053) by LasquetiSpice · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [기존 변환 이력](TRex/Credits.txt)에 이어 메시 이음새와 윤곽, 재질, 색상, 조명, 카메라를 수정했습니다.
