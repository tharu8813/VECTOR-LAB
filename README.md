# VECTOR LAB

Unity 기반 자동차 주행 시뮬레이션 프로젝트. 후륜구동 세단으로 자유 주행, 제동, 슬라럼, 정면 및 오프셋 충돌을 시험할 수 있다.

## Unity에서 실행

Unity Hub에서 이 저장소 루트를 추가하고 Unity **6000.3.24f1**로 연다. `Assets/VectorLab/ProvingGround.unity` 씬을 열고 Play를 누른다. Windows 플레이어는 Unity의 Windows 빌드 프로필 또는 아래 배치 진입점으로 만들 수 있다.

| 조작 | 키 |
| --- | --- |
| 가속, 제동, 조향 | W/S/A/D 또는 방향키 |
| 후진 | 정차 후 S를 다시 누르기. 제동 시험에서는 S가 제동 전용 |
| 핸드브레이크 | Space |
| 자유 주행, 제동, 슬라럼, 정면 충돌, 오프셋 충돌, 좌우 그립 차이 제동, 측면 충돌, 후면 충돌 | 1–8 |
| 초기화, 80 km/h 시작 | R, L |
| 노면, ABS, 카메라 변경 | T, B, C |
| 카메라 회전·높이, 줌, 초기 시점 | 마우스 왼쪽 또는 오른쪽 버튼을 누른 채 드래그, 휠, V |
| 주행 데이터 CSV 기록 시작·종료 | F8 |

제동 시험은 **2 → L → S 유지**로 재현한다. 브레이크를 놓거나 시험 중 노면 또는 ABS를 바꾸면 측정이 취소된다. 결과는 속도가 0.35 m/s 미만이 된 시점까지의 수평 이동 거리다.

좌우 그립 차이 시험은 **6 → L → S 유지**로 시작한다. 차선 중앙을 기준으로 왼쪽은 젖은 노면, 오른쪽은 건조 노면이다. `B`는 ABS, `Y`는 제동 방향 보조를 전환한다. 보조 기능은 ABS를 켠 상태에서 직진 제동할 때 작동한다. 시험 중 설정을 바꾸면 측정이 취소된다. CSV에 바퀴별 그립, 차량 위치, 진행 방향, 요 각속도, 토크 보정량이 기록된다.

CSV는 `%USERPROFILE%\AppData\LocalLow\Vector Lab\Vector Lab\Telemetry`에 저장된다. 캡처가 켜진 동안 120Hz로 속도, 페달 입력, 제동 거리, 바퀴별 접촉력·슬립·회전수·토크를 기록한다. 초기화하거나 시험을 바꾸면 CSV의 `run` 번호가 바뀐다.

충돌 시험은 **4, 5, 7, 8 중 하나 → L**로 시작한다. 큰 충돌은 차체와 접촉점 가까이 있는 바퀴를 손상시킨다. 화면의 `FL SUSP`는 왼쪽 앞 서스펜션 손상, `FL 36%`는 정상 대비 공기압이다. `ENG`는 정상 대비 엔진 토크, `DRIVE`는 구동계의 토크 전달 비율이다. 후면 충돌로 구동계가 손상되면 변속 시간도 길어진다. CSV에는 이 수치와 바퀴별 손상·공기압·그립·유효 반경·스프링 강성이 기록된다. `R`로 차량을 복구한다.

강한 정면·오프셋·후면 충돌에서는 해당 범퍼가 떨어져 노면과 충돌한다. HUD에는 `F-BUMPER OFF` 또는 `R-BUMPER OFF`가 표시되며, CSV에도 이탈 상태가 남는다. `R`을 누르면 떨어진 부품이 사라지고 차체가 복구된다.

휠 이탈은 **7 → L**로 재현할 수 있다. 강한 측면 충돌 후 `FL OFF`와 `RL OFF`가 표시되면 해당 휠은 차량을 지지하거나 제동·구동 토크를 전달하지 않는다. 떨어진 휠은 별도로 굴러간다. `R`로 휠과 서스펜션을 복구한다.

측면 충돌이 도어 위치에 충분한 충격을 주면 해당 도어 외판도 떨어진다. `FL DOOR OFF`와 `RL DOOR OFF` 같은 표시는 범퍼·휠 이탈과 별도로 기록된다. 창과 차체 프레임은 유지되며, `R`을 누르면 외판이 복구된다.

큰 변형이 생긴 뒤에는 차체 하부 충돌 판정도 줄어든 외곽에 맞춰 달라진다. `F8`로 기록하면 가장 많이 밀린 판정면의 거리가 `max_hull_retreat_m`에 남는다. `R`을 누르면 초기 충돌 판정으로 돌아간다.

### 직접 운전하는 소프트바디 알파 (실험)

Unity 상단 메뉴 **Vector Lab → Open Softbody Driving Alpha** 를 선택하면 별도 `Assets/VectorLab/SoftbodyDriving.unity` 씬을 생성하거나 연다. Play 후 Game 창을 클릭하고 W/S/A/D 또는 방향키로 운전한다. S는 전진 중 제동, 저속에서 후진이다. Space는 제동, R은 초기화, B는 구조 빔 표시 전환이다. 숫자키 1–5 또는 HUD 버튼으로 시험장을 바꾼다(차량은 시작점으로 초기화). 1 자유 주행, 2 제동 직선로(40m 제동 기준선), 3 슬라럼(교대로 배치된 비충돌 바닥 표식), 4 정면 충돌(38m 벽), 5 오프셋 충돌(38m 우측 절반 벽). 주황색 입체 벽은 실제 노드·빔 솔버와 동일한 충돌 상자이며, 외장 메시를 주행 중 갱신한다. 시험장은 폭 80m, 길이 160m의 평지이며 경계 도색은 충돌하지 않는다. 차량 기준점이 경계를 벗어나면 시뮬레이션을 일시정지하고 R로 복구한다. 실제 트랙 주행 검증과 자동 제동 거리 측정은 아직 미완료다. 기존 ProvingGround 및 Collision Lab은 그대로 유지한다.

이 알파는 평지 수직 서스펜션과 실제 구조 노드 마찰 충격량, 전륜 조향, 후륜 구동을 연결한 저속 시험이다. 6단 자동 변속 및 후진 기어, 변속 중 토크 차단, 기어비 기반 엔진 RPM 추정(850–6500 RPM), 후륜 구동 토크와 바퀴 RPM을 HUD에 표시한다. 엔진 토크는 속도 제한에 접근할 때 줄어든다(전진 18 m/s, 후진 3 m/s; 강제 속도 제한은 아님). 이는 독립 크랭크축 관성이나 실제 클러치/토크 컨버터를 구현한 것이 아닌 간이 구동계다. 수평 휠 질량, 접촉점 레버암, 완전한 전복 및 3차원 타이어 접촉, 복잡한 환경 및 실시간 성능은 미완성이다. 실제 Unity 플레이 검증이 필요하다. 계산량이 많을 때 시뮬레이션 시간은 실제 시간보다 느리다. 주행 모드에서는 프레임당 최대 4개의 120Hz 물리 틱을 처리하며, 약 12ms의 물리 연산 예산을 초과하면 추가 틱을 중단한다(이미 시작된 틱은 끝까지 실행). 물리 서브스텝은 변경하지 않는다. 연결 그래프와 메시 인덱스는 파손/초기화 시 갱신하고, 숨긴 빔 및 보이지 않는 보조 패널의 불필요한 메시 갱신을 피한다. HUD의 Physics ms/frame, mesh ms, Simulation realtime 비율 및 dropped 시간을 실제 Unity 성능 확인에 활용한다. 실제 FPS 개선 수치는 아직 측정하지 않았다.

주행 알파는 원본 Sedan.json의 앞뒤 휠 아치 중심(±1.24m)을 실제 서스펜션 축(±1.65m)에 맞춰 주행 전용 외형에서만 보정한다. 타이어 반지름 0.33m, 폭 0.24m, 40분할 둥근 타이어·5스포크 알로이 림·브레이크 로터를 하나의 공유 메시로 사용한다. 바퀴 외형은 양쪽으로 각각 0.10m 시각적 오프셋이 있으며 물리 접촉 위치나 질량은 바꾸지 않는다. 원본 충돌 실험실의 차체 형상은 그대로 유지한다. 실제 렌더링/휠 아치 간섭 및 조향 시 외형 검증은 Unity에서 필요하다.

주행 HUD는 화면 크기에 맞춰 스케일링되는 속도계(km/h), 엔진 RPM 막대, 기어 및 변속 표시, 파손 빔 개수/전체 빔 개수, 분리 노드 수, 조향각, 시험 모드 선택 버튼으로 구성된다. 빔 파손 비율은 실제 구조 통계이며 차량 체력 점수가 아니다. P는 일시정지/재개(실패 또는 영역 이탈 시 R 필요), F3은 물리 진단 패널 표시 전환, H는 HUD 표시 전환이다. 기존 연구용 UI와 씬은 유지한다. HUD 값은 자동 검증 대상이지만 실제 Unity 화면 배치와 상호작용은 플레이 테스트가 필요하다.

조향은 4 m/s 이하에서 최대 26도, 18 m/s 이상에서 최대 11도로 부드럽게 제한되며 키를 놓으면 빠르게 중앙으로 복귀한다. C 키로 Chase(기본 추적), Near(근접 추적), Overhead(상단 추적)를 순환한다. 기본 추적은 속도에 따라 거리 7–9m, FOV 48–58도, 전방 주시점을 조절한다. 카메라 위치와 주시점은 별도로 시간 기반 보간하며 차량 초기화 시 즉시 재배치한다. 카메라와 벽의 가림/관통 방지, 실제 조작감 및 렌더링은 아직 검증하지 않았다.

주행 사운드는 외부 녹음 없이 24kHz 모노 PCM으로 생성된다. 4기통 4행정 기반 엔진음은 RPM으로 피치, 후륜 토크 및 변속 상태로 볼륨을 조절한다. 타이어 마찰음은 타이어 접촉 에너지 손실과 주행 속도에, 충돌음은 실제 고정 상자 충돌 충격량 변화에 연동된다. 기어 변경 시 짧은 변속음을 재생한다. M 키로 음소거하며 일시정지/초기화 시 재생을 정리한다. 배치 모드에서는 오디오 장치를 사용하지 않으며 오디오 재생 초기화 실패는 주행을 중단하지 않는다. 실제 청감, 믹싱 및 Unity 오디오 장치 재생 검증은 미완료다.

추가 물리 최적화는 고정된 바퀴 마운트 인덱스/역질량, 반복 조향각의 삼각함수, 동일한 물리 틱 길이의 재료 안전 하한 계산을 재사용한다. 변형된 마운트 위치·속도와 타이어 접촉은 매 결합 슬라이스에서 다시 계산하며 120Hz, 4개 결합 슬라이스, 최소 112 서브스텝 및 에너지 추적을 유지한다. 연구 하네스의 `Logs/ResearchHarness/refined-tire-drive-timing.csv`에는 전진/제동/후진/무마찰/공중/횡미끄럼별 실제 결합 틱 평균, p95, 최대 시간과 120Hz(8.333ms) 예산 충족 여부를 기록한다. 시간은 진단 지표이며 CI 합격 조건을 완화하거나 실제 Unity FPS를 보장하지 않는다.

주행 전용 차체 노드-노면 접촉을 추가했다. y=0의 무한 평면에 차체 노드의 반지름을 반영하고, 반발계수 0.05, 정지/운동 마찰계수 0.55/0.4를 적용한다. 바퀴의 기존 수직 서스펜션/타이어 접촉은 별도로 유지한다. 지면과 벽이 함께 있을 때는 기존 다중 장애물 이산 접촉 해법을 사용하며 단일 마찰 없는 장애물 전용 정지력 제약은 활성화하지 않는다. 차체 지면 접촉 및 벽 충격량을 분리 기록하고 큰 지면 충격에만 효과음을 추가한다. 지면 평면은 화면에 보이는 시험장 경계 밖에서도 이어지지만 차량 기준점 이탈 시 정지한다. 완전한 전복이나 바퀴의 3차원 접촉은 아직 구현하지 않았다. 차체 낙하/마찰/비관통/초기화 및 벽 공존 회귀 검사를 추가했으며 실제 Unity 충돌 검증은 별도로 필요하다.

3차원 서스펜션 연구 1단계: `RefinedSpatialSuspension`은 동일한 질량 중립 차체(총 1500kg)에 40kg 독립 허브 4개의 XYZ 위치와 속도를 연결한다. 스프링과 댐퍼는 실제 마운트 중심과 허브를 잇는 중심축을 따라 작용하며 허브/차체에 같은 크기의 반대 방향 충격량을 적용한다. 수직 노면 반력은 허브에 작용한다. 4개 결합 슬라이스와 재료 안전 검사를 유지한다. 연구 하네스에서 정적 프리로드, 수평 허브 충격에 따른 3차원 힘, 선운동량 균형, 중심력 모멘트 및 초기화를 검사한다. 압축 중심력만으로는 허브의 횡방향 안정성을 보장할 수 없다.

3차원 서스펜션 연구 2단계: `RefinedSpatialSuspension(guided:true)`는 허브마다 두 개의 탄성 가이드 링크(총 8개)를 추가한다. 각 고정점은 같은 축의 두 실제 차체 노드를 75:25로 보간한 인보드 위치이며, 반작용도 같은 비율로 분배해 허브와 차체 사이의 선운동량을 보존한다. 링크는 초기 길이를 기준으로 인장/압축과 축방향 감쇠를 계산한다(120,000 N/m, 1,200 N·s/m, 힘 제한 20,000 N). 연결 노드가 주 차체에서 분리되면 해당 링크의 힘을 차단한다. 기존 자유 허브 모드와 동일한 횡/종방향 충격에서 상대 허브 변위 최대값을 비교하는 테스트를 추가했다. 이는 강체 컨트롤암이나 정확한 다중 링크 운동학이 아닌 합성 탄성 링크 모델이며, 타이어 회전·구동·접촉점, 링크 자체의 파손 및 실차 보정은 미완성이다. 기존 주행 알파의 수직 모델을 교체하지 않는다. 다음 단계는 3차원 허브에 타이어 접촉력과 회전 상태를 결합하는 것이다.

### 소프트바디 주행 알파 독립 실행형 Windows 배포

Unity 6000.3.24f1 및 Windows Standalone 빌드 모듈이 설치된 개발 PC에서 Unity를 종료하고 다음 명령을 실행한다.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-driving-windows.ps1
```

필요하면 `-UnityEditor` 인수로 설치 경로를 지정한다. `Builds/SoftbodyDriving/<고유 빌드 ID>/VectorLab.exe` 와 같은 상위 디렉터리의 `VectorLab-DrivingAlpha-Windows-x64-<ID>.zip`, SHA256 확인 파일이 생성된다. ZIP 전체를 풀고 EXE를 실행한다. 플레이하는 PC에는 Unity Editor가 필요하지 않지만 EXE만 따로 복사하면 안 된다. 빌드는 임시 주행 씬에서 일반 실행용(Development 플래그 없음)으로 진행되며 기존 연구 씬과 빌드 목록을 수정하지 않는다. Unity 메뉴 `Vector Lab → Build Windows Driving Alpha` 로도 실행 파일을 빌드할 수 있으며 ZIP 패키징은 PowerShell 스크립트에서 수행한다. 빌드 로그는 `Logs/Verification/driving-release-<ID>.log` 에 남는다. 독립 실행형에서는 Esc로 종료하고 포커스를 잃으면 일시정지한다(P로 재개). 기존 ProvingGround 빌드는 별도로 유지한다. 현재 GitHub CI는 Unity Windows 빌드 및 실제 플레이를 실행하지 않으므로 패키지 실물 검증은 별도 필요하다.

배포 스크립트는 ZIP을 별도 임시 폴더에 풀고 그 안의 일반 실행 파일을 `-batchmode -nographics -vector-driving-startup-check` 로 실행한다. 직렬화된 주행 씬/셰이더 참조, 차체와 네 바퀴, 실제 구동 12틱을 검사하고 정상 종료 및 `VECTOR LAB DRIVING RELEASE STARTUP PASS` 마커를 확인해야 SHA256 파일을 만든다. 시작 검사가 실패한 ZIP은 제거하며 빌드 원본과 로그는 유지한다. 시작 검사 제한은 `-StartupTimeoutSeconds` (기본 90초)로 변경할 수 있다. 로그는 `Logs/Verification/driving-release-startup-<ID>.log` 에 저장된다.

F9는 현재 주행 상태와 물리/메시 시간, 속도, 기어, RPM, 파손 수, 좌표를 로컬 진단 TXT로 저장한다. 주행 초기화/실행 오류 발생 시에도 예외와 상태를 가능한 범위에서 기록한다. 자동 업로드는 하지 않는다. Windows 기본 위치는 `%USERPROFILE%\AppData\LocalLow\Vector Lab\Vector Lab\DrivingDiagnostics` 이며 Unity Console/Player.log에도 저장 경로가 출력된다. [알파 배포 전 점검표](docs/driving-alpha-release-checklist.md)를 사용해 실제 그래픽/키보드/오디오/성능을 확인한다.

### 실제 소프트바디 주행 플레이어 검증 (Windows)

Unity를 종료한 뒤 프로젝트 루트에서 `powershell -ExecutionPolicy Bypass -File .\scripts\verify-driving-player.ps1` 을 실행한다. 필요한 경우 `-UnityEditor` 로 설치 경로, `-TimeoutSeconds 600` 으로 실행 제한을 지정할 수 있다. 임시 씬으로 Windows 플레이어를 빌드하여 5개 트랙 초기화, 메시 공유/정리, 가속·제동·후진, 좌우 실제 차체 방향 변화, 정상 출발 위치에서 정면/오프셋 벽 접촉, 접촉 후 복구를 검사한다. 벽 접촉은 실제 솔버 충격량 횟수로 판단하며 파손 개수는 진단 정보다. 결과는 `Logs/Verification/driving-player-build.log` 및 `driving-player.log` 에 남는다. 성공 마커는 `VECTOR LAB DRIVING PLAYER PASS` 이다. 이 검사는 입력 주입 방식의 무그래픽 실행이며 실제 키보드, 카메라 렌더링, UI 배치, FPS 검증을 대신하지 않는다. GitHub의 기존 .NET shim CI는 이 Unity 전용 검사를 실행하지 않는다.

### 배치 검증 및 빌드

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe'
& $editor -batchmode -nographics -quit -projectPath "$PWD" -executeMethod VectorLab.DrivingChecks.Run -logFile unity-driving.log
& $editor -batchmode -nographics -quit -projectPath "$PWD" -executeMethod VectorLab.CreateProvingGround.BuildWindows -logFile unity-build.log
```

검증 성공 시 로그에 `VECTOR LAB PASS`가 출력된다. 배치 주행 CSV는 `Logs/DrivingChecks`, Windows 빌드는 `Builds/Windows/VectorLab.exe`에 생성된다.

속도별 충돌 검사는 같은 배치 빌드 명령의 실행 메서드를 `VectorLab.CreateProvingGround.BuildImpactChecks`로 바꾼 뒤, 생성된 `Builds/ImpactChecks/VectorLab.exe`를 `-batchmode -nographics -vector-impact-checks -logFile unity-impact-player.log` 인수로 실행한다. 정면·오프셋·측면·후면 각 3건이 통과하면 `VECTOR LAB IMPACT PASS`가 출력된다.

### 연체 물리 연구 검증

`Assets/VectorLab/Research`에 기존 차량과 분리된 노드·빔 실험 모듈이 있다. Unity Editor를 닫고 `scripts/verify-unity.ps1`을 실행하면 연구 및 기존 주행 검사를 순서대로 실행한다. `-BuildImpact`를 추가하면 Windows 충돌 플레이어 검사도 실행한다. 현재 연구 모듈의 Unity 실행 결과는 아직 확인되지 않았다. [연구 구조와 한계](docs/node-beam-research.md)

## 웹 비교용 프로토타입

Node.js 24 LTS와 npm, 최신 Chromium 계열 브라우저를 사용한다. 현재 외부 npm 의존성은 없다.

```bash
npm ci
npm run dev
```

http://127.0.0.1:5173 에 접속한다. ES module 구조이므로 index.html을 직접 더블클릭하지 않는다.

```bash
npm run verify
npm run preview
```

verify는 구문 검사, 단위 테스트, 정적 빌드를 수행한다. 배포 파일은 dist/이며 preview는 4173 포트를 사용한다. PORT 환경 변수로 변경 가능하다. 정적 호스팅에 배포할 수 있지만 자동 공개 배포는 설정하지 않았다.

### 웹 구조

- src/main.js: 기존 시뮬레이션과 Canvas 렌더링/UI 연결부 (이전 단계)
- src/core/math.js: 벡터/쿼터니언
- src/vehicle/config.js: 기존 차량 파라미터
- src/assets/: GLB 파서 및 기본 모델
- scripts/: 개발 서버, 정적 빌드, 구문 검증
- test/: Node 내장 테스트
- legacy/v0.2/index.html: 변경 없는 원본
- docs/: 아키텍처, 개발 로드맵, 에셋 정책

기존 프로토타입은 legacy에서 독립 실행할 수 있다.

[Unity 기준값과 로드맵](docs/roadmap.md) · [웹 개발 구조](docs/architecture.md) · [에셋 정책](docs/assets.md)
