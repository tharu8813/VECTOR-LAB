# 축 방향 힘 최적화 실험: 미변형 빔 변형률 재사용

Phase 1 성능 실험. 기존 실제 IL2CPP 플레이어 계측에서 축 방향 힘은 틱 평균 약 0.80 ms였다.

- rest length가 original length와 정확히 같을 때만 이미 계산된 total strain을 elastic strain으로 재사용한다.
- 소성 변형으로 길이가 달라지면 기존 나눗셈을 그대로 사용한다. 파손 판정, 힘 누적 순서, 감쇠, 에너지 장부, 서브스텝은 변경하지 않는다.
- `NodeBeamSolver.ReusePristineAxialStrain` 및 `RefinedSpatialDrivingSession(reusePristineAxialStrain:true)`는 기본값 false인 실험 옵션이다.
- .NET 하네스 `--check pristine-axial-strain-parity`에서 탄성, 소성, 파손, 느슨한 케이블, 초기화, 96틱 주행의 정확 일치를 검사한다.
- Unity Burst 이식이 아니며 실제 IL2CPP 성능 측정 전 기본 활성화하지 않는다. 다음 검증에서는 같은 주행 입력, 같은 백엔드에서 옵션 on/off 평균 및 p95를 비교한다.

## CI #480 실패 수정

장력 전용 빔은 감쇠·소성률·최대 소성변형률이 모두 0이어야 한다. 이전 테스트는 일반 빔 재료를 케이블에도 적용하여 생성자에서 거부되었다. 케이블과 일반 빔의 재료 및 검증을 분리한다. 케이블은 느슨함·인장·소성/감쇠 손실 0·파손을 확인하고 일반 빔은 실제 소성 완화도 확인한다. 전체 회귀 검사를 유지하며 집중 검증에도 같은 테스트를 추가한다. 솔버 검증 조건은 수정하지 않는다. 수정 후 CI 결과는 별도 확인한다.
