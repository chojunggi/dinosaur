# 한빛 공룡박물관 A–01 / A–02

[1층 평면도와 테라스 확대도](Hanbit-Plans.pdf) · Unity 2022.3.62f3

## 편집

에디터에서 프로젝트를 처음 열면 `Assets/HanbitPlans/Exhibition/HanbitEditable.unity`와 프리팹을 생성합니다. **Hanbit → Plans → Open editable museum**으로 엽니다. 기존 MuseumHall과 시작 씬 설정은 유지합니다. 자동 생성이 건너뛰어진 경우에도 이 메뉴를 사용할 수 있습니다.

- Edit 모드에서 **03_Dinosaurs**와 **04_Visitors** 아래 개체를 이동한 뒤 씬을 저장합니다. Play 모드에서 임시로 바꾼 값은 종료할 때 사라집니다.
- **01_Cave**는 동굴 바위, **05_Plants**는 식물, **06_Lights**는 조명입니다. 계단과 주변 구조를 옮길 때 **08_Collision**에 남은 보행용 콜라이더도 함께 확인합니다.
- 기존 로컬 `Assets/HanbitTerrace/MintGallery`의 프리팹이 있으면 생성 시 사용합니다. 없으면 프로젝트의 기본 모델을 사용합니다. 외부 모델 다운로드는 없습니다.
- 수정한 배치를 공유할 때는 생성된 Exhibition 폴더와 모든 .meta 파일을 함께 커밋합니다. 기존 출력 폴더를 덮어쓰지 않습니다.
- 이 씬은 도면의 보행 전시 공간입니다. 아쿠아리움과 먹이주기 등 기존 MuseumHall 전용 기능은 원래 씬에서 사용합니다.

## 확인

**Hanbit → Plans → Create and verify**를 선택합니다. 편집용 씬의 임시 사본에서 공룡 3마리와 관람객 13명을 옮긴 뒤 저장하고 다시 읽습니다. 플레이 중과 종료 후 위치 오차 허용치는 1 mm입니다. 최초 도면 기준 동굴 입구에서 두 전망대까지 CharacterController를 이동시키고 카메라 높이 6.52 m와 11.184 m를 검사합니다. 결과는 Console과 `Library/HanbitPlacementTest.txt`에서 확인합니다. 동선을 직접 바꾸면 테스트 경유점도 조정해야 합니다.

저장소 루트에서 `python Tools/check_hanbit_plan.py`로 벽과 전시대에 대한 평면상 간섭을 검사할 수 있습니다. Unity 물리 검사는 에디터에서 별도로 실행합니다.
