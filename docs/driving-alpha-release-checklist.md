# Softbody Driving Alpha 배포 전 점검표

이 문서는 알파의 합격 기준이며 아직 실제 Windows 플레이 테스트를 완료했다는 기록이 아니다. .NET math shim CI와 Unity 실행 검증을 구분한다.

## 자동 검증

- [ ] 배포할 정확한 main 커밋의 Node 및 C# 연구 CI 통과
- [ ] Unity 6000.3.24f1 및 Windows 빌드 모듈 설치
- [ ] Unity 종료 후 `powershell -ExecutionPolicy Bypass -File .\scripts\verify-driving-player.ps1` 실행, DRIVING PLAYER PASS 확인
- [ ] `powershell -ExecutionPolicy Bypass -File .\scripts\build-driving-windows.ps1` 실행, RELEASE BUILD / RELEASE STARTUP / RELEASE PACKAGE PASS 확인
- [ ] ZIP과 SHA256 확인 파일의 일치 확인

## 실제 Windows 플레이 (배포 ZIP 전체 압축 해제 후)

- [ ] 에디터 없이 VectorLab.exe 실행, 차체/네 바퀴/노면/표식 렌더링
- [ ] 1~5 모드 전환 시 차량, 파손, 트랙, 카메라 상태 초기화
- [ ] WASD/방향키 가속 및 조향, Space 제동, S 후진, 기어/속도/RPM 변화
- [ ] 정면 및 오프셋 충돌에서 차체 변형과 충돌 결과 표시, R 복구
- [ ] C 카메라 3종 전환, B 빔 표시, H HUD, M 음소거
- [ ] Alt+Tab 시 정지, P 재개, Esc 종료
- [ ] F9 로컬 진단 보고서 생성 및 내용 확인
- [ ] 1280x720 및 1920x1080 화면에서 HUD 가독성, 메시 색상 및 카메라 가림 확인
- [ ] 각 시나리오에서 최소 30초 주행, 개발용 화면(메뉴 없는 실행의 F3)의 물리 ms/frame / mesh ms / realtime / dropped 기록
- [ ] 크래시·예외·오디오 이상·차량 멈춤 여부 확인, Player.log 및 진단 보고서 보존

## 기록

커밋 / 빌드 ID / Unity 버전 / Windows 환경 / 그래픽 설정 / 각 항목 PASS·FAIL·미실행 / 재현 절차 / 로그 경로를 기록한다. 실패 항목은 해결하거나 명시적 알려진 제한으로 분류한다. 실제 그래픽과 키보드, 오디오를 검사하지 않은 상태를 최종 검증 완료로 표기하지 않는다.

## 알려진 한계

평지 기반 실험용 저속 모델. 수평 휠 질량, 3차원 접촉, 차체-노면 충돌 및 전복, 완전한 구동계, 복잡한 지형, 실제 차량 사운드, 일정한 실시간 FPS는 아직 보장하지 않는다. 무그래픽 시작 검사는 실제 그래픽/오디오/입력 품질을 보증하지 않는다.
