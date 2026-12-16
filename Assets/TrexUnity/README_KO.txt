v2 · 텍스처 방향 수정본
기존 FBX와 뼈대 및 클립은 동일합니다. 이전 버전을 이미 설치했다면 Textures 폴더 속 PNG 4개만 기존 경로에 덮어쓰고 본인이 만든 .meta 파일과 재질 설정은 유지하세요. 원본 GLB의 이미지 방향에 맞췄으니 타일링 Y는 1, 오프셋 Y는 0을 사용하세요.

티라노사우루스 모델 테스트 · Unity 2022.3 Built-in 기준

1. 폴더 전체를 프로젝트의 Assets 아래로 복사합니다. FBX의 Rig에서 Animation Type을 Generic으로 설정하고 Apply를 누릅니다.
2. Animation 탭에서 Import Animation을 확인합니다. 클립 이름 앞에 뼈대 이름이 붙을 수 있습니다. idle과 run에는 Loop Time을 권장합니다. roar, bite, attack_tail은 단발 동작입니다. 걷기와 소리는 포함하지 않습니다.
3. 재질 예시로 Standard (Specular setup)을 사용합니다. TRex_Diffuse를 Albedo에, TRex_SpecGloss를 Specular에 연결합니다. Smoothness는 Specular Alpha를 사용합니다. TRex_Normal은 Texture Type을 Normal map으로 바꿔 Normal Map에 넣습니다. TRex_Occlusion은 sRGB를 끄고 Occlusion에 넣습니다. 이 재질을 모델의 Skinned Mesh Renderer에 할당합니다. FBX에 연결한 기본 색상만으로는 원래의 광택과 표면 질감이 완전히 재현되지 않습니다.
4. Animator Controller를 생성해 idle을 기본 상태로 지정하고 모델의 Animator에 연결한 다음 프리팹으로 저장합니다. 기존 한빛 박물관을 사용할 경우 Tools → Hanbit Museum → Place dinosaur에서 01 티라노사우루스에 프리팹을 배치합니다. 처음에는 수평 길이 12m로 확인하고 필요하면 방향과 높이를 조정합니다. 박물관 및 Animator Controller는 이 ZIP에 들어 있지 않습니다.

검증 범위
Blender 4.3.2로 원본 GLB와 변환된 FBX를 각각 읽어 5개 동작을 확인했습니다. 동작당 5개 시점에서 변형된 메시의 경계가 원본과 일치하는지 대조했습니다. Unity 에디터와 실기기 재생은 확인하지 못했습니다.

배포
Credits.txt 내용을 앱 내 크레딧에 포함하세요. 이후 추가로 수정했다면 변경 사항도 적어 주세요. 다른 공룡을 함께 쓴다면 해당 모델의 출처와 이용 조건을 별도로 표시하세요.
