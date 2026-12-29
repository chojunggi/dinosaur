# 절벽 발굴 동작 자료

[CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/)의 공개 모션을 사용했다. 원본 수집 지원은 NSF Grant #0196217이다. 원본 및 변환한 데이터 자체의 재판매는 허용되지 않는다.

- [62_07 망치질](https://github.com/mingfeisun/GAIL-UR10/blob/master/mocap/62/62_07.bvh)에서 0부터 센 559~581 프레임을 사용했다.
- [15_11 창문 닦기와 페인팅 등](https://github.com/una-dinosauria/cmu-mocap/blob/master/data/015/15_11.bvh)에서 176~252 프레임을 두 프레임 간격으로 사용했다.

원본 BVH를 각각 `Logs/62_07.bvh`, `Logs/15_11.bvh`로 저장한 뒤 프로젝트 루트에서 `node Tools/FieldCapture.cjs`를 실행하면 FieldCapture.cs를 다시 생성한다. 게임 실행에는 원본이 필요 없다.

척추 기준 오른팔 순방향 운동학으로 손목 위치, 팔꿈치 높이, 손목과 검지 기부의 높이 차를 추출했다. 각 채널을 정규화하고 처음과 끝 사이의 이동을 보정했다. 게임에서는 타격 시점과 도구의 길이에 맞춰 속도와 진폭을 바꾼다. 어깨와 팔꿈치의 위치는 역운동학으로 풀고 충격 반동은 감쇠 스프링으로 계산한다. 손가락의 세부 굽힘은 도구의 압력과 방향에 맞춰 계산한다.
