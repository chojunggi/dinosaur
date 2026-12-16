01 티라노사우루스 · Unity 2022.3 Built-in

기본 전시홀을 생성할 때 RampagingTRex.fbx와 수정된 텍스처 4개를 자동으로 연결합니다. 첫 씬 생성 시점에 12m 길이로 맞추고 발 위치를 전시대 높이에 맞춥니다. 재질과 Animator Controller는 생성된 씬 옆에 저장됩니다. 원본 FBX는 유지합니다.

기존 사용자는 Tools → Hanbit Museum → Open or create hall을 선택합니다. 첫 번째 전시대가 골격이라면 Tools → Hanbit Museum → Install T-Rex를 실행하고 Ctrl+S로 저장합니다. 현재 다른 모델을 사용 중이면 기존 모델이 유지됩니다. 교체를 원하면 Place dinosaur에서 01 전시대의 기본 골격으로 복원하고 Install T-Rex를 다시 실행합니다.

대기 중에는 idle이 반복됩니다. 시작 약 2초 뒤 roar를 한 번 재생하고 대기로 돌아옵니다. 대기 상태에서 스페이스바 또는 모델 영역을 짧게 클릭하거나 터치하면 다시 포효합니다. 원본에 오디오는 없습니다. 포효 시 왼발이 전시대 아래로 파고드는 현상을 줄이기 위해 씬 생성 시 클립을 샘플링합니다.

모델에는 idle, roar, run, bite, attack_tail 클립이 있습니다. 전시관에서는 idle과 roar만 사용합니다. 재질은 Standard (Specular setup) 셰이더로 Diffuse, Normal, SpecGloss, Occlusion을 연결합니다. 텍스처를 상하 반전할 필요가 없습니다.

원본 출처와 변경 내역은 Credits.txt에 있습니다. 배포 시 크레딧을 포함하세요.
