# 모듈 3 | 전기 실습실

`Assets/Module3/Scenes/Module3_ElectricShock.unity`를 단독으로 열고 Play를 누릅니다. 현재 팀의 빌드 목록이나 다른 씬을 자동으로 수정하지 않습니다. 모듈 3은 약 30초 분량을 목표로 하며 제한 시간은 없습니다.

**가상 훈련 전용**입니다. 실제 고압 감전 사고에서는 작업자와 전선에 접근하지 말고 즉시 119에 신고하세요. 나무 막대로 전선을 옮기지 마세요. 게임 내 신고음은 합성 신호음이며 실제 전화를 걸지 않습니다.

## 시연 동선

| 시간 예시 | 행동 | 확인 사항 |
| --- | --- | --- |
| 0~6초 | 바닥의 작업자를 보고 손을 직접 접촉 | 전원이 켜진 경우에만 붉은 화면, 실패 원인, 정지된 시간 표시 |
| 6~9초 | 다시하기 선택 | 시작점, 장비, 경련과 전류음 복구 |
| 9~14초 | 왼쪽 노란 차단기 조작 | ON에서 OFF로 전환, 경련과 스파크 정지 |
| 14~19초 | 옆 거치대의 막대 획득 | 손 움직임을 따라오는지 확인 |
| 19~24초 | 작업자 쪽의 노출 전선에 막대를 대고 밀기 | 전선이 바닥으로 이동하고 막대가 거치대로 복귀 |
| 24~30초 | 오른쪽 빨간 전화기의 수화기 선택 | 통화음이 끝나면 성공 표시, 다음 재난으로 선택 |

## Quest 컨트롤러

- 왼쪽 스틱으로 이동하고 오른쪽 스틱 좌우로 회전합니다. 오른손 B로 가상 높이를 낮추거나 복원합니다. 실제 바닥까지 손을 뻗을 필요가 없습니다.
- 양손 모두 사용 가능합니다. 가까이 손을 대거나 광선을 맞추세요. 물체 선택 거리는 기본 2.8 m입니다. 전원이 켜진 동안 실패는 추적 중인 컨트롤러의 손 위치에서만 판정하며 광선은 실패를 유발하지 않습니다.
- 차단기는 트리거를 누르거나 그립을 누른 채 손을 약 14 cm 내립니다. 막대는 그립을 유지하면 잡고 놓으면 반납합니다. 트리거를 한 번 눌러 잡고 다시 눌러 반납할 수도 있습니다.
- 막대 끝의 청록색 표시를 전선에 대세요. 전화기는 트리거나 그립을 눌러 수화기를 듭니다. 결과 화면의 버튼은 조준점으로 가리킨 후 트리거를 누릅니다.

## 헤드셋 없는 에디터

- Game 뷰에 포커스를 두고 F로 가상 손 접촉, R로 다시하기를 시험합니다.
- 1 → 2 → 3 → 4 순서로 조작합니다. 3번 뒤 전선이 완전히 이동하고 4단계가 표시될 때까지 기다립니다. G는 막대 반납입니다.
- WASD로 이동하고 마우스 오른쪽 드래그로 시야를 조절합니다. 왼쪽 클릭으로 가까운 장비와 결과 버튼을 선택할 수 있습니다. 결과 화면의 R, N, L은 순서대로 재시도, 다음 재난, 로비입니다.
- Play를 시작한 뒤 XR 디스플레이가 활성화돼도 VR 입력으로 전환합니다. PC 입력을 강제하려면 Rescue director의 Training Player에서 Keyboard In Editor를 켜세요. Quest Link와 시뮬레이터를 테스트할 때는 꺼 두세요.
- 저장된 씬의 Edit Mode에서 Tools > Module 3 > Run desktop Play Mode check를 실행합니다. 리그와 UI 연결, 화면 5장의 명암 차이, 성공·실패·재시도·화면 전환을 검사하고 자동으로 정지합니다. Console에서 M3_TEST를 검색하세요. 캡처는 프로젝트의 Temp/Module3Review에 저장됩니다. 양안 출력과 실제 컨트롤러 입력은 별도로 확인해야 합니다.

## Quest 화면 점검

1. Android 테스트용 Build Profile의 Scene List에서 `Module3_ElectricShock`을 활성화합니다. 단독 진입을 확인하려면 테스트 프로필에서 이 씬을 첫 번째로 둡니다. 팀 통합 시에는 기존 로비 진입 순서를 유지합니다.
2. Android의 XR Plug-in Management에서 시작 시 초기화, OpenXR, Meta XR 기능, Oculus Touch 프로필을 확인합니다. Player 설정에서 ARM64와 IL2CPP, 팀의 패키지 이름을 확인합니다.
3. `Prefabs/[BuildingBlock] Camera Rig.prefab`에 SDK의 OVRCameraRig와 OVRManager가 포함돼 있습니다. 씬에 리그를 하나만 유지합니다. Floor Level을 사용하며 CenterEyeAnchor 카메라 한 대가 양안 출력을 담당합니다. 이 카메라에 Audio Listener와 HUD, 결과창, 화면 효과가 연결됩니다.
4. 처음 실행할 때 실습실과 HUD가 양쪽 눈에 보이는지 확인합니다. 위치 추적 대기 안내가 계속되면 바닥 높이와 헤드셋 추적 상태를 확인하세요. 대기 중에는 임시 시점으로 표시되며 유효한 높이가 들어오면 입력이 시작됩니다.
5. 헤드셋을 움직여 시야가 따라오는지, 양손 조준선·트리거·그립·재시도·로비 복귀가 동작하는지 확인합니다. 단독 진입과 로비를 통한 진입을 각각 시험하세요. 검은 화면이 재현되면 실행 방식(APK 또는 Link), 기기 모델, 빌드 버전과 앱 시작부터의 Android Logcat 또는 에디터 로그를 함께 기록하세요.

## 팀 병합

1. `Assets/Module3.meta`와 `Assets/Module3` 전체를 내부 .meta 파일까지 포함해 병합합니다. 기존 VNB - Office Set 프리팹 및 Meta XR SDK, OpenXR, URP, Input System, uGUI 의존성을 유지합니다.
2. 통합 담당자가 빌드 프로필의 Scene List에 모듈 3과 모듈 2의 씬을 추가하고 활성화합니다. 모듈 1 종료 시 `Module3_ElectricShock`을 Single 모드로 로드하도록 연결합니다. 씬마다 별도의 리그가 있으므로 같은 리그를 중복 유지하지 않습니다.
3. 모듈 3의 `03   |   Rescue director`에서 Module 3 Game Manager의 Next Scene 기본값은 `Module2_Earthquake`, Lobby Scene은 `Lobby`입니다. 실제 씬 이름에 맞게 바꾸거나 Next Override, Exit Override에 공통 전환 함수를 Inspector로 연결합니다. 연결된 이벤트가 우선합니다.
4. 대상 씬이 없으면 결과 패널에 안내가 남고 다른 선택이 가능합니다. Retry는 현재 씬에서 상태를 직접 초기화합니다. 새로 추가한 모듈을 실행하기 위해 팀원의 기존 코드를 변경할 필요는 없습니다.

## 파일 안내

- Scripts에는 상태와 결과 처리, 플레이어 입력, 전기 및 음향 효과, 한글 패널 코드가 있습니다. 전용 네임스페이스는 VRTraining.Module3입니다.
- Scenes에 플레이 가능한 씬이 저장되어 있습니다. Editor의 생성 메뉴는 씬이 이미 있으면 아무것도 덮어쓰지 않습니다.
- Materials와 UI에는 URP 재질, 헤드셋 표시용 셰이더, 나눔고딕 Bold 및 OFL.txt가 있습니다. Audio에는 합성한 WAV 네 개가 있습니다. Inspector의 Incident Effects에서 교체 가능합니다.
- 한글 폰트 원본은 [Google Fonts 나눔고딕](https://github.com/google/fonts/tree/main/ofl/nanumgothic)입니다. 안전 안내는 [전남 소방 교육자료](https://ofsi.jeonnam.go.kr/bbs/ofsi/61/8604/download.do#page=35)와 [경기도교육청 실습실 안전 매뉴얼](https://www.goe.go.kr/resource/goe/na/bbs_2457/2025/05/b3465205-4710-4aba-85f2-4ab244aad3bc.pdf#page=223)을 참고했습니다.
