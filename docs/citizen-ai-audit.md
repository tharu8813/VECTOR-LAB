# VECTOR LAB — Citizen AI & Living Staff Audit (`docs/citizen-ai-audit.md`)

### Street behavior regression checks

Overpass contact removes only the blocked component of a step. Optional stops depend on trip purpose and individual preference. Chat partners share a pair-specific rhythm with pauses; the speaker occasionally looks away. Run `dotnet run --project .\tools\ResearchHarness -- --check citizens-town citizens-seoul day-night day-noon day-same day-slow citizens-commute citizens-player citizens-rain`. These checks cover simulation, not rendered movement or frame time.

> Last updated: Session 2 (P0-2 — Persistent Staff & Guard Agents)
> Baseline build: `Builds/VectorLab-Windows-x64-v4` → Current verified build: `Builds/VectorLab-Windows-x64-v6/VectorLab.exe`
> Rules enforced: `AGENTS.md` & `.agents/rules/living-citizens.md` (**Living Citizens Rule**)

---

## 1. 발견한 문제와 심각도 (P0-2)

| 심각도 | 영역 | 문제 요약 |
|---|---|---|
| **P0** | `CityViewGuests.cs` / `CityViewStroll.cs` | 상점·식당·주유소 정비소·드라이브스루·지하철 매표소·남산타워·시설 안내 직원이 `CityLife.People`에 등록되지 않고, `CityView`가 시야 40m 이내에서만 `SpatialCityScenery.Guests`를 바탕으로 일회성 렌더링용 `DrawnPerson`을 생성·파기하고 있었음. |
| **P0** | `CityViewVisitors.cs` | 경복궁 수문장 및 장교(`Dress.Guard` / `Dress.Officer`)가 `CityLife` 시뮬레이션 외부의 렌더링 전용 `Sight` 객체로만 존재하여, 시야 밖에서 신원·근무 상태가 소멸됨. |
| **P0** | `CityLifeStaff.cs` (구현 중 발견 및 즉시 해결) | 초기 구현에서 5,156명 직원 분류 시 `HauntAt(pos)` 선형 탐색($O(N \times M)$) 및 `CityView.InitStaged`에서 5,166개 `GameObject`+`Embody()` 일괄 생성으로 인해 서울 로딩이 지연되는 병목 발생 → 64m 공간 해시(`BuildHauntGrid`) 및 시야 진입 시 지연 리그 생성(`EnsureRig`/`DropRig`)으로 해결. |
| **P1 (예정: Session 3)** | 보행자·교통 행동 품질 | 보행자 겹침, 경로 실패 복구, 정류장 장기 대기, 교차로 교착, 시민 디버그 인스펙터는 Section 6(P1)에서 전수 조사 및 개선 예정. |

---

## 2. 근본 원인

1. **시뮬레이션과 렌더링의 분리 불일치**: 일반 시민은 `CityLife.People`에서 40 Hz로 시뮬레이션되고 `CityView`가 이를 그리는 구조였으나, 건물 내부 직원(`SpatialCityScenery.Guests`의 `Staff=true`)과 궁궐 수문장(`SpatialCityScenery.Visitors`의 `Guard`/`Officer`)은 `CityView`가 직접 별도의 `CityLife.Person` 더미를 즉석 생성하여 렌더링하는 우회 경로를 사용하고 있었음.
2. **근무 일정 및 생활 상태 부재**: 시야 밖(40m/85m 초과)으로 벗어나면 `DrawnPerson`이 파괴되면서 직원의 신원, 근무 상태, 교대·휴식 상태가 모두 초기화됨.

---

## 3. 구현 및 수정 내용

### 신규 파일
- [`Assets/VectorLab/Game/City/CityLifeStaff.cs`](../Assets/VectorLab/Game/City/CityLifeStaff.cs)
  - `StaffRole` 9종 정의: `ShopClerk`, `RestaurantStaff`, `Mechanic`, `DriveThruClerk`, `TicketClerk`, `TowerStaff`, `FacilityGuide`, `PalaceGuard`, `PalaceOfficer`.
  - `StaffState` 10종 상태 머신: `OffDuty`, `CommutingIn`, `MovingToPost`, `Working`, `ServingCustomer`, `Resting`, `MealBreak`, `EvadingDanger`, `ShiftChange`, `CommutingOut`.
  - `PopulateStaff()` (멱등): `SpatialCityScenery.Guests`(`g.Staff == true`) 및 `SpatialCityScenery.Visitors`(`Guard`/`Officer`) 블루프린트로부터 고유 `StaffProfile.Id`를 가진 영속 `CityLife.Person`을 `CityLife.People`에 1:1 등록 (중복 0건). 64m 공간 해시(`BuildHauntGrid`)로 5,156명 역할 분류를 $O(1)$ 처리.
  - `StepStaff()`: 플레이어 반경 85m 이내는 40 Hz 전체 시뮬레이션(고객 감지 `crowd.Query`, 플레이어 접근·시선 반응, 차량 위험 회피 `EvadeVehicle`), 85m 초과는 1/32 분산 저빈도 시뮬레이션(~1.25 Hz)으로 도시 전역에서 신원·일정·목적지·상태 유지.
  - `BeginStaffScript` / `EndStaffScript`: 기존 식당 테이블 서빙 및 드라이브스루 창구 결제·음식 전달 스크립트를 실제 `CityLife.Person` 에이전트에 연결.

### 수정 파일
- [`Assets/VectorLab/Game/City/CityLife.cs`](../Assets/VectorLab/Game/City/CityLife.cs): 생성자에서 `LayStaff(seed)` 호출, `Step()`에서 `StepStaff()` 실행, `Move(Person)`에서 `p.Staff != null` 분기 처리.
- [`Assets/VectorLab/Game/City/CityView.cs`](../Assets/VectorLab/Game/City/CityView.cs): `InitStaged`에서 `life.PopulateStaff()` 호출 및 `staffDrawnByGuest` 인덱싱. 원거리/비근무 직원은 `GameObject`·`Embody()`·머티리얼 복제를 지연(`EnsureRig`)하고 원거리 이탈 시 `DropRig`로 해제하여 로딩·메모리 회귀 방지.
- [`Assets/VectorLab/Game/City/CityViewGuests.cs`](../Assets/VectorLab/Game/City/CityViewGuests.cs): `Doing(Person)`이 `q.Staff.PoseKind`를 반환하도록 연결. 정적 더미 생성 경로(`DrawGuests`, `guests` 딕셔너리) 제거.
- [`Assets/VectorLab/Game/City/CityViewVisitors.cs`](../Assets/VectorLab/Game/City/CityViewVisitors.cs): 정적 더미 생성 경로(`DrawVisitors`, `Sight`, `Come`, `Clothe`, `Draw(Sight)`) 제거. `EnsureGuardDress`를 통해 실제 `PalaceGuard`/`PalaceOfficer` 에이전트에 의복·창 렌더링 적용.
- [`Assets/VectorLab/Game/City/CityViewStroll.cs`](../Assets/VectorLab/Game/City/CityViewStroll.cs): 렌더링 전용 실내 더미 산책 코드 제거.
- [`Assets/VectorLab/Game/City/CityViewVenues.cs`](../Assets/VectorLab/Game/City/CityViewVenues.cs): `SendGuest`, `FreeGuest`, `GuestPalm`을 `life.FindStaffByGuest` 및 `staffDrawnByGuest` 기반으로 전환.
- [`Assets/VectorLab/Game/City/RefinedSkinPreviewVenues.cs`](../Assets/VectorLab/Game/City/RefinedSkinPreviewVenues.cs): `FindClerk`가 실시간 `cityLife.FindStaffByGuest` 에이전트 상태와 연동되도록 보강.
- [`Assets/VectorLab/Editor/VenueChecks.cs`](../Assets/VectorLab/Editor/VenueChecks.cs): `VenueChecks.StaffAgents()` 신규 추가 (서울 5,166명 전수 등록·9개 역할·야간 퇴근/24시간 교대·원거리 저빈도 전환·플레이어 접근 응대·수문장 차량 회피 검증) 및 `VenueChecks.Lanes()`에 드라이브스루 에이전트 검증 추가.
- [`Assets/VectorLab/Editor/TowerChecks.cs`](../Assets/VectorLab/Editor/TowerChecks.cs): `Reach()`가 정적 `Guests` 카운트 대신 `CityLife.StaffAgents`의 `TowerStaff` 등록 여부를 검증하도록 개선.

---

## 4. 실제 실행한 검증 및 결과

| 테스트 | 실행 환경 | 결과 | 주요 수치 |
|---|---|---|---|
| `VectorLab.VenueChecks.StaffAgents` | Unity 6000.3.24f1 batchmode | **PASS** (`ExitCode=0`) | `total=5166` (`guests=5156`, `guards=10`): `ShopClerk=3317`, `RestaurantStaff=1295`, `FacilityGuide=447`, `TicketClerk=72`, `DriveThruClerk=12`, `Mechanic=10`, `PalaceGuard=8`, `TowerStaff=3`, `PalaceOfficer=2` |
| `VectorLab.TowerChecks.Run` | Unity batchmode | **PASS** (`ExitCode=0`) | `tower staff agents 3`, lift carry max `0.0 mm` over `82 m` |
| `VectorLab.VenueChecks.Lanes` | Unity batchmode | **PASS** (`ExitCode=0`) | Town `4 live drive-thru agents`, Seoul `12 live drive-thru agents`, `774/774 seats served` |
| `VectorLab.DayChecks.Same` | Unity batchmode | **PASS** (`ExitCode=0`) | 동일 시드 결정론 유지 (`17 errands`) |
| `VectorLab.DayChecks.Noon` | Unity batchmode | **PASS** (`ExitCode=0`) | `0 jumps`, `0/2125 in walls`, `still 0 s`, `0 fell`, `0 touches`, `0 jams`, `1.47 ms/step` |
| Windows x64 IL2CPP 빌드 (`v6`) | Unity batchmode | **PASS** (`ExitCode=0`) | `Builds/VectorLab-Windows-x64-v6/VectorLab.exe` (61.6s) |
| `-vector-spatial-full-check` (`v6`) | Standalone IL2CPP | **PASS** (`ExitCode=0`) | 차량 물리·충돌·타이어·커널 전항목 통과 |
| `-vector-menu-check ... -vector-ui-film` (`v6`) | Standalone IL2CPP (1920×1080) | **PASS** (`ExitCode=0`) | 예외 0건, 초기 서울 진입 `12.76 s`, 재진입 `3.31 s` / `3.42 s`, `CITYVIEW JUMP 24ms / 8ms / 24ms` (`guests=0, visitors=0`) |
| 서울 부팅 회귀 측정 (`v6`, 1920×1080) | Standalone IL2CPP | **PASS** | Run1 `12.79 s` (`people=145ms`, 첫 프레임 `827ms`), Run2 `12.05 s` (`people=169ms`, 첫 프레임 `883ms`), UI Film 초기 `12.76 s` — 6,507명 영속 시민 상태에서도 1초 이상 프레임 정지 0건 유지 |

---

## 5. 미검증 항목 및 다음 세션(P1) 과제

- **미검증**: 실제 게임플레이 중 식당 테이블 주문/서빙, 드라이브스루 결제/수령, 주유소 정비를 수동 조작으로 1:1 육안 확인하는 항목은 Section 7(P2) 게임플레이 루프 검증에서 수행 예정 (`-vector-render-city-venues` 포함).
- **미검증 (P1 예정)**: 도심 10개 시나리오별 FPS / 1% Low / 프레임 타임 / CPU·GPU / Draw Calls 측정 (Section 4), 보행자 겹침·벽 통과·신호 위반·정류장 장기 대기·교차로 교착 진단 및 개발용 시민 디버그 오버레이 추가 (Section 6).
- **참고 로그**: Unity batchmode 종료 시점에 백그라운드 `CityLifeDays.Prepare` 태스크가 `SpatialCity.Use(Town)` 전환과 맞물려 `VECTOR LAB CITY PREPARE | IndexOutOfRangeException` 경고를 남기는 기존 현상이 관찰됨(테스트 종료 시 도메인 전환 타이밍 이슈). P1/P2 비동기 수명 관리 단계(Section 8)에서 취소 토큰(CancellationToken)으로 정리 대상에 포함.

---

## 6. P1 추가 개선 (Session 3 — 시민 진단·경로 복구·디버그 오버레이 및 결정론 수정)

- **정상 대기 vs 경로 오류 구분 및 자동 복구** ([CityLifeDiagnostics.cs](../Assets/VectorLab/Game/City/CityLifeDiagnostics.cs), [CityLife.cs](../Assets/VectorLab/Game/City/CityLife.cs)):
  - 모든 시민(`CityLife.Person`)에 `PathFailures`, `DiagStateSince`, `CitizenStopKind`(`Moving` / `NormalWait` / `PathError`) 진단 정보를 추가.
  - 신호 대기·버스 대기·택시 대기·상점 이용·직원 근무/휴식은 `NormalWait`로, 경로 없음(`EmptyPath`) 또는 3초 이상 원인 불명 정지는 `PathError`로 구분.
  - 비직원 보행자가 `PathError` 상태로 12초 이상 정지할 경우 `PathFailures`를 누적하고 자동으로 `Plan(p)` 재탐색 복구(`PathRecoveries`).
- **개발용 시민 디버그 오버레이 (`F9`)** ([RefinedSkinPreviewCitizenDebug.cs](../Assets/VectorLab/Game/Menu/RefinedSkinPreviewCitizenDebug.cs)):
  - 게임 중 `F9` 키로 토글하며 전체 시민 수, 이동/정상대기/경로오류 집계, 교차로 교착 수(`DeadlocksUnresolved`), 그리고 가장 가까운 시민 6명의 ID·역할·목표·상태·상태 유지 시간·경로 실패 횟수·목적지 좌표를 실시간 표시.
- **비동기 로딩 중 직원 등록 결정론 수정** ([CityLifeStaff.cs](../Assets/VectorLab/Game/City/CityLifeStaff.cs)):
  - `-vector-ahead-check 960`에서 `CreateMeshes()` 완료 전 `CityLife` 생성자가 `PopulateStaff()`를 조기 호출해 인원 수 불일치(`2058` vs `2172`)가 발생하던 레이스를 수정하여 `Meadow`/`CrashArea`/`City` 3개 맵 모두 비트 단위 결정론 **PASS** 확인.
