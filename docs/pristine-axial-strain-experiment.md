# 축 방향 힘 최적화 실험: 미변형 빔 변형률 재사용

Phase 1 성능 실험. 기존 실제 IL2CPP 플레이어 계측에서 축 방향 힘은 틱 평균 약 0.80 ms였다.

- rest length가 original length와 정확히 같을 때만 이미 계산된 total strain을 elastic strain으로 재사용한다.
- 소성 변형으로 길이가 달라지면 기존 나눗셈을 그대로 사용한다. 파손 판정, 힘 누적 순서, 감쇠, 에너지 장부, 서브스텝은 변경하지 않는다.
- `NodeBeamSolver.ReusePristineAxialStrain` 및 `RefinedSpatialDrivingSession(reusePristineAxialStrain:true)`는 기본값 false인 실험 옵션이다.
- .NET 하네스 `--check pristine-axial-strain-parity`에서 탄성, 소성, 파손, 느슨한 케이블, 초기화, 96틱 주행의 정확 일치를 검사한다.
- Unity Burst 이식이 아니며 실제 IL2CPP 성능 측정 전 기본 활성화하지 않는다. 다음 검증에서는 같은 주행 입력, 같은 백엔드에서 옵션 on/off 평균 및 p95를 비교한다.

## CI #480 실패 수정

장력 전용 빔은 감쇠·소성률·최대 소성변형률이 모두 0이어야 한다. 이전 테스트는 일반 빔 재료를 케이블에도 적용하여 생성자에서 거부되었다. 케이블과 일반 빔의 재료 및 검증을 분리한다. 케이블은 느슨함·인장·소성/감쇠 손실 0·파손을 확인하고 일반 빔은 실제 소성 완화도 확인한다. 전체 회귀 검사를 유지하며 집중 검증에도 같은 테스트를 추가한다. 솔버 검증 조건은 수정하지 않는다. 수정 후 CI 결과는 별도 확인한다.

## CI #481 실패 수정

워크플로 파일 편집 중 정규식의 달러 기호와 따옴표가 문자열 치환 메타문자로 처리되어 YAML 뒷부분이 반복 삽입되었다. CI 작업이 0개로 시작되지 않았다. #480에서 실행된 정상 워크플로를 기반으로 집중 테스트 이름과 PASS 확인 한 줄만 추가하여 복구한다. 이전 케이블 재료 수정 및 전체 회귀 조건은 유지한다. 새 CI에서 실제 검증 필요.

## 실제 Unity A/B 비교

기존 벤치마크 플래그에 `-vector-spatial-axial-ab`를 추가한다.

```powershell
.\\VectorLab.exe -batchmode -nographics -vector-spatial-benchmark Logs/axial.csv -vector-spatial-axial-ab -logFile Logs/axial-player.log
```

동일한 백엔드와 런타임 face prefilter 설정으로 120틱 예열 후 960틱의 정확 일치 검증을 먼저 수행한다. 별도 타이밍 실행은 OFF → ON → ON → OFF 순서이며 각 실행마다 새 세션과 동일 예열을 사용한다. 각 960틱 CSV 및 `axial-axial-summary.csv`에 평균, p50, p95, 최대, p95 3 ms 충족 여부를 기록한다. 비교와 계측은 타이밍 구간 밖에 둔다. 순서 균형은 온도/백그라운드 부하 편향을 완전히 제거하지 않으므로 반복 측정이 필요하다. 성능 미달은 진단으로 남기고 물리 불일치는 실패로 종료한다. 기본 옵션은 계속 false이며 실제 Unity 측정 후 활성화 여부를 판단한다. 기존 일반 벤치마크는 변경하지 않는다.

## Burst 축 방향 기하학 실험

별도 opt-in 배치 커널로 위치 차이, 길이, 방향 벡터 계산만 이식한다. 파손, 소성, 감쇠, 힘 누적은 기존 코드에 남긴다. 기본 비활성화, 병렬 managed worker와 동시 사용 금지, solver별 버퍼 재사용. Unity Editor 메뉴 Verify Burst Axial Geometry 또는 -executeMethod VectorLab.BurstAxialGeometryVerification.Run으로 확인한다. 플레이어는 기존 -vector-spatial-benchmark 경로에 -vector-spatial-burst-axial-ab를 추가하면 기존 pristine 실험과 별개로 OFF/ON/ON/OFF 960틱 비교를 수행한다. 두 옵션을 동시에 지정하면 오류. .NET CI는 managed 대체 커널만 검증하며 Burst 컴파일 및 실제 Unity 플레이어 측정은 별도 필요하다. Strict 부동소수점 모드만으로 동등성을 보장하지 않는다.

## Windows 검증 자동화

```powershell
.\\scripts\\verify-spatial-player.ps1 -AxialBenchmarks
```

Node.js 및 Unity Windows IL2CPP 빌드 도구가 설치된 환경에서 실행한다. 에디터 Burst 검사, IL2CPP Release 빌드, 기존 플레이어 전체 검사, 두 개의 ABBA 실험을 순서대로 수행한다. BurstDiscard 기반 실행 증명으로 managed fallback을 거부한다. CSV 검증은 4개 실행, 각 960틱, 단계 순서, IL2CPP, 주행 속도/기어 일치, 요약 통계 및 예산 표시를 검증한다. 3 ms 미달은 진단 결과로 남기며 물리 불일치/파일 누락은 오류로 종료한다. 보고서는 Logs/Verification의 고유 디렉터리에 보존한다. 실제 Unity 실행은 별도로 필요하다.
