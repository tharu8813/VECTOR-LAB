# VECTOR LAB — 게임 전체 품질 감사 및 최종 결과 보고 (`docs/game-quality-audit.md`)

> 최종 검증 빌드: [`Builds/VectorLab-Windows-x64-v8/VectorLab.exe`](../Builds/VectorLab-Windows-x64-v8/VectorLab.exe) (Windows x64 IL2CPP, Unity `6000.3.24f1`, HDRP `17.3.0`)
> 기준 PC: `Intel Core i5-14600KF (20 threads)` · `NVIDIA GeForce RTX 5060 (7,895 MB VRAM)` · `RAM 48,918 MB` · `1920×1080 Direct3D12` · `Preset=High`
> 동반 보고서: [`docs/performance-before-after.md`](performance-before-after.md), [`docs/citizen-ai-audit.md`](citizen-ai-audit.md)

---

## 1. 발견한 문제와 심각도

| ID | 심각도 | 영역 | 발견한 문제 | 상태 |
|---|---|---|---|---|
| Q-01 | **P0** | 서울 로딩 및 부팅 프레임 정지 | `v4` 기준 서울 진입 평균 `17.52 s`, `Life 0.76` `1,239 ms` 블로킹, 부팅 첫 프레임 `1,645 ms`, 로딩 중 최대 UI 정지 `1,297 ms`, `CITYVIEW JUMP 867 ms`. | **해결 및 검증 완료** |
| Q-02 | **P0** | 정적 더미 직원·수문장 (`Living Citizens Rule`) | 상점·식당·정비소·드라이브스루·매표소·남산타워·시설 안내 직원(5,156명)과 경복궁 수문장/장교(10명)가 `CityLife.People` 외부의 렌더링 전용 일회성 더미(`CityViewGuests`/`CityViewVisitors`/`CityViewStroll`)로 구현되어 시야 밖에서 신원·상태 소멸. | **해결 및 검증 완료** |
| Q-03 | **P0** | 비동기 초기화 레이스 (세션 중 발견) | `CityLife` 생성자가 비동기 `CreateMeshes()` 완료 전에 `PopulateStaff()`를 조기 호출하여 `-vector-ahead-check 960`의 `City` 맵에서 인원 수 불일치(`2058` vs `2172`) 및 결정론 깨짐 발생. | **해결 및 검증 완료** |
| Q-04 | **P1** | 도심 주행 시 1% Low FPS 저하 및 GC 스파이크 | `v6` 기준 평균 FPS는 75~153 FPS였으나, 프레임당 GC 할당 `179~218 KB/f` 및 원거리·후방 차량/야간 가로등 과부하로 `1% Low FPS`가 `34.6~48.6 FPS`까지 하락. | **해결 및 검증 완료** |
| Q-05 | **P1** | 비동기 지도 생성 실패 복구 부재 (`RefinedSkinPreviewMap.cs`) | `townPaint.IsFaulted` 시 자동 재시도·안내 없이 빈 텍스처로 대체, `PrepareTownCleanup`에서 `townPaint.Wait()` 메인 스레드 블로킹, 씬 전환 시 취소 및 stale 결과 차단 부재. | **해결 및 검증 완료** |
| Q-06 | **P1** | 시민 정지 원인 진단 및 경로 실패 복구 | 보행자가 정상 대기(`NormalWait`)인지 경로 탐색 오류(`PathError`)인지 구분할 수 없었고, 원인 불명 장기 정지 시 자동 재탐색 및 실시간 개발자 인스펙터 부재. | **해결 및 검증 완료** |
| Q-07 | **P2** | 백그라운드 `CityLifeDays.Prepare()` 수명 관리 | 도시 전환(`Seoul` ↔ `Town`) 또는 `Release()` 시 백그라운드 `Prepare()` 태스크가 계속 실행되며 `VECTOR LAB CITY PREPARE | IndexOutOfRangeException` 경고 발생. | **해결 및 검증 완료** |
| Q-08 | **P1 (기존 수정 확인)** | `RefinedSkinPreviewUi.cs` `graphicsDeviceType` 정적 초기화 예외 | 기존 코드에 지연 초기화(`uiVulkanCached`, L104–105)가 이미 반영되어 있으며 `v5`~`v8` 런타임 전체에서 재발 0건 확인 (중복 수정 없음). | **검증 완료** |

---

## 2. 문제별 근본 원인

1. **Q-01 (서울 로딩/정지)**: `SpatialCityScenery.CreateMeshes()` 및 `CloseFronts`/`ChooseWalls`/`Rubbish`/`Enrich.Open`의 $O(N^2)$ 스캔, 메인 스레드 메시 패킹(`MapMesh`), `CityView` 일괄 생성, `Work.Wait()` 블로킹 호출, 그리고 `StepBuilding`의 단일 틱 과다 작업이 겹쳐 1초 이상 메인 스레드 정지가 발생함.
2. **Q-02 (정적 더미 직원/수문장)**: 건물 내부/궁궐 인원을 `CityLife` 시뮬레이션이 아닌 `CityView` 렌더링 레이어에서 시야 거리 기준으로 즉석 생성·파기하도록 분리되어 있었음.
3. **Q-03 (비동기 직원 등록 레이스)**: `SpatialCityScenery.CreateMeshes()`가 백그라운드에서 `Guests` 리스트를 채우는 도중 메인 스레드의 `new CityLife()`가 `PopulateStaff()`를 조기 실행함.
4. **Q-04 (도심 1% Low / GC)**: `CityView.Draw`가 정차 완료 차량에 매 프레임 `Pose`/`Height`/`Rise`를 재계산하고, 카메라 후방 원거리 차량까지 360° 활성화하며, `Dress()`에서 `new Material[]`을 반복 할당하고, 야간 매 프레임 전체 가로등을 `Array.Sort`하고 있었음.
5. **Q-05 (비동기 지도 실패)**: `Task<byte[]>` 단일 필드에 `CancellationToken`·세대 번호(`Generation`)·재시도 상태 머신이 없어 실패 시 빈 배열을 즉시 반환함.
6. **Q-07 (`Prepare` 수명 관리)**: `Task.Run` 내부가 `SpatialCity.Current` 변경이나 `CityLife` 폐기 여부를 확인하지 않고 정적 도시 배열에 접근함.

---

## 3. 수정한 파일 및 변경 내용

### P0-1: 서울 로딩 및 프레임 정지 해결 (Session 1)
- `Assets/VectorLab/Research/SpatialCityScenery.cs`, `SpatialCityShops.cs`, `SpatialCityVenues.cs`, `SpatialCityPlaces.cs`, `SpatialCityRebuilt.cs`, `SpatialCityClutter.cs`, `SpatialCityEnrich.cs`, `OuterScenery.cs`: 6 P-core 제한 병렬 `CreateMeshes`, `StreetThings.Preload()`, `lock(rooms)`/`lock(guests)` 스레드 안전화, 64m 공간 해시로 $O(N^2)$ 제거.
- `Assets/VectorLab/Research/MapMesh.cs`: 순수 C# 백그라운드 버텍스 패킹(`MapMesh.Pack`)과 고속 메인 스레드 업로드(`MapMesh.ApplyPacked`) 분리.
- `Assets/VectorLab/Research/RefinedSkinPreview.cs`, `Assets/VectorLab/Game/Menu/RefinedSkinPreviewScenes.cs`, `Assets/VectorLab/Game/Cars/CarView.cs`, `Assets/VectorLab/Game/City/CityView.cs`, `CityViewModels.cs`, `CityViewBuses.cs`, `CityViewStands.cs`, `CityViewShops.cs`, `CityViewDoors.cs`: 20ms 슬라이스 기반 `CreateStaged` 초기화, 백그라운드 `CarModel.Parse`, 블로킹 `Work.Wait()` 및 강제 `GC.Collect()` 제거, `ProfilerMarker` 계측 추가.

### P0-2: 모든 직원·수문장 영속 에이전트화 (Session 2)
- `Assets/VectorLab/Game/City/CityLifeStaff.cs` *(신규)*: 9종 `StaffRole`, 10종 `StaffState`, 64m `BuildHauntGrid` 기반 `PopulateStaff()`, 85m 이내 40Hz / 85m 초과 1/32 분산 저빈도 시뮬레이션, 고객/플레이어 반응, 차량 위험 회피, 스크립트 서빙 연동.
- `Assets/VectorLab/Game/City/CityLife.cs`, `CityView.cs`, `CityViewGuests.cs`, `CityViewVisitors.cs`, `CityViewStroll.cs`, `CityViewVenues.cs`, `RefinedSkinPreviewVenues.cs`: 렌더링 전용 더미 경로 제거, 원거리 직원 지연 리그(`EnsureRig`/`DropRig`) 적용, 기존 서빙·드라이브스루 기능 연동 유지.
- `Assets/VectorLab/Editor/VenueChecks.cs`, `TowerChecks.cs`: `VenueChecks.StaffAgents()` 신규 추가 및 `Lanes()`/`TowerChecks.Run()`을 실제 `CityLife.Person` 직원 에이전트 기반으로 갱신.

### P1: 도심 성능 · 비동기 지도 복구 · 시민 진단/디버그 (Session 3)
- `Assets/VectorLab/Game/Menu/RefinedSkinPreviewPerfBench.cs` *(신규)*: 서울 10개 시나리오 자동 프로파일링 하네스 (`-vector-seoul-perf-bench`).
- `Assets/VectorLab/Game/City/CityView.cs`: 정차 차량 `PlacedAt` fast-path, 반경 55m 초과 후방 차량 컬링, `Body.MaterialSets` 머티리얼 배열 캐싱, 야간 가로등 정렬 캐싱, 비근무·원거리 직원 fast-skip, `VisiblePeople`/`VisibleCars` 카운터.
- `Assets/VectorLab/Game/Menu/TownMapRecovery.cs` *(신규)*, `RefinedSkinPreviewMap.cs`, `Assets/VectorLab/Editor/MapRecoveryChecks.cs` *(신규)*: 최대 3회 지수 백오프 재시도, 마지막 정상 지도 보존, 씬 전환 취소 및 stale 결과 거부, 실패 토스트 안내, 최소 경로 안내 유지, 강제 실패 테스트.
- `Assets/VectorLab/Game/City/CityLifeDiagnostics.cs` *(신규)*, `Assets/VectorLab/Game/Menu/RefinedSkinPreviewCitizenDebug.cs` *(신규)*, `CityLife.cs`, `RefinedSkinPreview.cs`: `NormalWait` vs `PathError` 진단, 12초 정지 자동 재탐색 복구, `F9` 개발용 시민 디버그 오버레이.

### P2: 비동기 수명 관리 및 최종 정리 (Session 4)
- `Assets/VectorLab/Game/City/CityLifeDays.cs`, `RefinedSkinPreview.cs`: `StopBackgroundWork()` 및 `SpatialCity.Current != plan` 취소 가드 추가로 도메인 전환 시 `Prepare()` 경고 완전 제거.
- `Assets/VectorLab/Game/Menu/RefinedSkinPreviewCitizenDebug.cs`: 메뉴 오픈 시 디버그 오버레이 숨김 처리.

---

## 4. 실제 실행한 테스트

| 테스트 | 실행 대상 | 결과 |
|---|---|---|
| `VectorLab.VenueChecks.StaffAgents` | Unity 6000.3.24f1 batchmode | **PASS** (`ExitCode=0`, 5,166명 전수·9종 역할·야간/주간/응대/회피 검증, 경고 0건) |
| `VectorLab.VenueChecks.Trade` | Unity batchmode | **PASS** (`ExitCode=0`, 주문·결제·커리어 저장/로드 라운드트립) |
| `VectorLab.VenueChecks.Lanes` | Unity batchmode | **PASS** (`ExitCode=0`, Town 4 / Seoul 12 드라이브스루 에이전트, 774/774 좌석 서빙) |
| `VectorLab.TowerChecks.Run` | Unity batchmode | **PASS** (`ExitCode=0`, 타워 리프트·접근성·타워 직원 3명 에이전트) |
| `VectorLab.ControlsChecks.Settings` | Unity batchmode | **PASS** (`ExitCode=0`, 키 바인딩·설정 호환성) |
| `VectorLab.MapRecoveryChecks.Run` | Unity batchmode | **PASS** (`ExitCode=0`, 강제 실패·재시도 상한·복구·취소·stale 거부) |
| `VectorLab.DayChecks.Same` / `Noon` | Unity batchmode | **PASS** (`ExitCode=0`, 동일 시드 결정론, `0 jumps`, `0/2125 in walls`, `0 fell`, `0 touches`, `0 jams`) |
| `VectorLab.CityChecks.SeoulMap` | Unity batchmode | **PASS** (`ExitCode=0`, 52.3 km road, 7,005 houses, 19,031 meshes) |
| `-vector-spatial-full-check` | IL2CPP `v8` Standalone | **PASS** (`ExitCode=0`, `BurstAxialForceKernel 780 ticks identical`, 충돌·타이어·스타트업 통과) |
| `-vector-ahead-check 960` | IL2CPP `v8` Standalone | **PASS** (`ExitCode=0`, `Meadow`/`CrashArea`/`City` 비트 단위 결정론 일치) |
| `-vector-menu-check ... -vector-ui-film` | IL2CPP `v8` Standalone (1920×1080) | **PASS** (`ExitCode=0`, 예외 0건, 서울 진입 `12.64 s`, 재진입 `3.39 s` / `3.39 s`) |
| `-vector-seoul-perf-bench` (10개 시나리오) | IL2CPP `v7` Standalone (1920×1080 High) | **PASS** (`ExitCode=0`, 전 시나리오 평균 `124.4 FPS`, 최저 `80.3 FPS`) |

---

## 5. 개선 전후 측정 결과 요약

- **서울 로딩 (`1920×1080`, RTX 5060)**:
  - `v4` 평균 `17.52 s` (최대 UI 정지 `1,297 ms`, 부팅 첫 프레임 `1,645 ms`, `CITYVIEW JUMP 867 ms`)
  - `v5` 평균 `12.16 s` (**-30.6%**, 1초 이상 정지 0건)
  - `v8` (영속 직원·수문장 5,166명 추가 후): 초기 `12.64 s`, 재진입 `3.39 s` / `3.39 s`, `CITYVIEW JUMP 8~33 ms`
- **도심 10개 시나리오 성능 (`v6` → `v7`, 1920×1080 High, VSync=0, 시민 6,507명 / 차량 2,033대)**:
  - 전 시나리오 평균 FPS: **`124.4 FPS`** (최저 시나리오 `09-HighSpeedStreaming` `80.3 FPS` — FHD 60 FPS 목표 달성)
  - 1% Low FPS: 광화문 `36.4 → 97.2` (+167%), 공항 `41.3 → 162.3` (+293%), 서울역 `48.6 → 87.0` (+79%)
  - 프레임당 GC 할당: `179~218 KB/f` → **`1.7~34.2 KB/f`** (**-82% ~ -99%** 감소)
  - 전체 시나리오 상세 표: [`docs/performance-before-after.md`](performance-before-after.md)

---

## 6. 빌드 실행 파일 위치

- **최종 검증 빌드 (v8)**: [`Builds/VectorLab-Windows-x64-v8/VectorLab.exe`](../Builds/VectorLab-Windows-x64-v8/VectorLab.exe)
- 이전 단계 비교 빌드: `Builds/VectorLab-Windows-x64-v5`, `v6`, `v7` (기준 `v4` 보존)

---

## 7. 해결하지 못한 문제 및 미검증 항목

다음 항목은 이번 세션 범위에서 **미검증** 또는 **미해결**로 투명하게 기록합니다.
1. **30분 이상 연속 실행 내구 테스트 (미검증)**: 세션 시간 제약상 30분 연속 소크 테스트 및 장기 메모리 누수 추세는 미실행 (10개 시나리오 연속 주행 중 메모리는 `743 MB → 823 MB` 범위에서 안정화됨을 확인).
2. **실물 게임패드 핫플러그(연결/해제) 테스트 (미검증)**: 테스트 머신에 물리 게임패드가 연결되어 있지 않아(`VECTOR LAB GAMEPAD | none`), XInput 연결/해제 실기 동작은 미검증 (코드상 포커스 상실·게임패드 해제 시 자동 일시정지 경로 확인).
3. **Render Thread 전용 프로파일러 수치 (미검증)**: Release IL2CPP 빌드에서 `ProfilerRecorder("Render Thread")`가 0으로 보고됨 (Development Build로 별도 프로파일링 필요).
4. **대규모 코드 리팩터링 (부분 수행)**: Section 8의 `RefinedSkinPreview` 및 `CityLife` 대규모 분리는 기존 직렬화·GUID·외부 API 호환성 보존 원칙에 따라 수정 영역(`TownMapRecovery`, `CityLifeStaff`, `CityLifeDiagnostics`, `CityLifeDays.Prepare`) 중심으로 우선 분리 완료.
5. **수동 1:1 상점/드라이브스루/정비소 육안 플레이 검증 (미검증)**: 자동화 테스트(`VenueChecks.Trade`, `Lanes`, `StaffAgents`, `UiFilm`)로 로직 및 회귀는 검증했으나, 수동 키보드/마우스 1인칭 상점 결제→차량 복귀 육안 플레이는 미실행.

---

## 8. 남아 있는 위험 요소

- **고속 주행·야간 우천 구간의 Draw Calls (`8,056 ~ 10,782`)**: RTX 5060에서는 80~91 FPS로 여유가 있으나, 중저사양 GPU(예: GTX 1660 / RTX 3050급)에서는 `09-HighSpeedStreaming` 및 `07-NightRain`의 1% Low FPS(현재 `41.2~53.2 FPS`)가 60 FPS 아래로 내려갈 가능성이 있음.
- **최초 셰이더 PSO 컴파일 스파이크**: 신규 설정 폴더나 드라이버 갱신 직후 D3D12 HDRP PSO 최초 컴파일이 1회 발생할 수 있음 (Warm 실행에서는 재발하지 않음).

---

## 9. 다음 개발 우선순위

1. **Draw Calls 추가 절감 (GPU Instancing / 정적 건물·소품 배칭 및 HLOD)**: `06-LargeIntersection`(9,796 draws) 및 `09-HighSpeedStreaming`(10,782 draws)의 드로우콜을 3,000~4,000 이하로 낮추어 중급 GPU에서도 1% Low 60 FPS 이상 확보.
2. **30분 이상 연속 주행 자동 내구 테스트 (Soak Test)**: 메모리(Managed/Native/GPU VRAM), 시민 경로 실패 누적, 교통 교착 누적 모니터링 자동화.
3. **실물 게임패드(Xbox/DualSense) 및 수동 전체 플레이 루프 QA**: 연결/해제, 진동, 스마트폰·상점·드라이브스루·정비소 조작감 최종 점검.
4. **HDRP PSO 프리워밍(GraphicsStateCollection)**: 최초 실행 시 D3D12 PSO 컴파일 정지 완화.
