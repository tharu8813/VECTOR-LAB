# VECTOR LAB — 성능 개선 전후 측정 기록 (Performance Before & After)

> **문서 상태:** 세션 1 (P0 — 서울 로딩 및 프레임 정지 해결) 완료 기준 실측치 기록.  
> 후속 세션(P0-2 시민 에이전트화, P1 도심 10개 시나리오 성능 최적화 등)에서 이 문서에 섹션을 누적한다.

---

## 1. 측정 환경 (기준 PC)

- **엔진 / 렌더 파이프라인:** Unity `6000.3.24f1`, HDRP `17.3.0`, Windows x64 IL2CPP (D3D12)
- **GPU:** NVIDIA GeForce RTX 5060 (VRAM 7,895 MB, App VRAM Budget 7,127 MB, Driver `32.0.16.2101`)
- **CPU:** 20 Logical Processors (x64)
- **해상도 / 모드:** `1920 × 1080` 창 모드 (`-screen-width 1920 -screen-height 1080 -screen-fullscreen 0`)
- **비교 대상 빌드:**
  - **Before (v4):** `Builds/VectorLab-Windows-x64-v4/VectorLab.exe`
  - **After (v5):** `Builds/VectorLab-Windows-x64-v5/VectorLab.exe`

---

## 2. P0-1 — 서울 로딩 및 프레임 정지 개선 결과

### 2.1 최초 실행(프로세스 부팅 → 서울 진입) 3회 실측 비교

| 측정 항목 | v4 Run 1 | v4 Run 2 | v4 Run 3 | **v4 평균** | v5 Run 1 | v5 Run 2 | v5 Run 3 | **v5 평균** | 변화율 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| **서울 총 진입 시간 (`VECTOR LAB LOAD`)** | 17.48 s | 17.79 s | 17.28 s | **17.52 s** | 12.23 s | 12.50 s | 11.76 s | **12.16 s** | **-30.6%** |
| **`Ground 0.00` 메인 스레드 점유** | 286 ms | 287 ms | 298 ms | **290 ms** | 11 ms (`2+9`) | 6 ms (`2+4`) | 7 ms (`2+5`) | **8 ms** | **-97.2%** |
| **`Life 0.76` (`CityView`) 최장 단일 조각** | 1,225 ms | 1,290 ms | 1,202 ms | **1,239 ms** | < 120 ms | < 120 ms | < 120 ms | **< 120 ms** | **-90%+** |
| **로딩 중 최장 단일 조각 (`longest piece`)** | 1,225 ms | 1,290 ms | 1,202 ms | **1,239 ms** | 414 ms | 581 ms | 660 ms | **552 ms** | **-55.4%** |
| **로딩 중 최장 UI 프레임 (`building True`)** | 1,290 ms | 1,347 ms | 1,253 ms | **1,297 ms** | 417 ms | 620 ms | 670 ms | **569 ms** | **-56.1%** |
| **로딩 직후 첫 프레임 (`building False`)** | 1,653 ms | 1,670 ms | 1,613 ms | **1,645 ms** | 897 ms | 877 ms | 857 ms | **877 ms** | **-46.7%** |
| **첫 프레임 `CityView.Draw` Jump 비용** | 미계측 (v4) | 미계측 (v4) | 미계측 (v4) | (v5r2 초기 867 ms) | 25 ms | 26 ms | 27 ms | **26 ms** | **-97.0%** (vs v5r2) |
| **1초 이상 메인 스레드 정지 (워밍된 셰이더 캐시)** | 2건 | 2건 | 2건 | **2건/실행** | **0건** | **0건** | **0건** | **0건** | **완전 제거** |

> **참고 (UiFilm 별도 4회차 최초 진입 및 반복 재진입 실측):**
> - `-vector-menu-check ... -vector-ui-film` 최초 진입: **11.78 s** (최장 조각 343 ms, `01-title` 653 frames / 3.3 s / longest 63 ms).
>   - 단, `UiFilm`은 매 실행 새 임시 설정 폴더(`settings-<guid>`, `Dlss=Off`)를 사용하여 드라이버/HDRP D3D12 PSO 셰이더 최초 컴파일 프레임(`8,659 ms`)이 1회 발생함. 이는 CPU 씬 초기화 정지가 아닌 신규 그래픽 프리셋 최초 GPU 파이프라인 컴파일 비용이며, 일반 실행(동일 설정·캐시) 3회에서는 857~897 ms로 재발하지 않음.
> - **반복 실행(세션 내 서울 재진입, `townPieces` 캐시 유지):**
>   - `AskReset` (`Again`): **3.21 s**, 최장 조각 **151 ms**, `13-reset` 2,228 frames / 2.4 s (longest 190 ms), `CITYVIEW JUMP` **9 ms**, 첫 프레임 **713 ms**
>   - `Main Menu` 복귀 (`Travel`): **3.35 s**, 최장 조각 **154 ms**, `14-main` 1,963 frames / 3.6 s (longest 141 ms), `CITYVIEW JUMP` **8 ms**, 첫 프레임 **762 ms**

---

### 2.2 세부 구간별 병목 분석 (v5r6 프로파일 기준)

| 구간 | 측정치 (v5r6 평균) | 핵심 개선 내역 |
| --- | ---: | --- |
| `Ground` 메인 스레드 (`chooseTown + preloadThings`) | **8 ms** | `SpatialCity.Use(Seoul)` 및 `CarModel.Parse`를 `Beside` 백그라운드 스레드로 이관 |
| `LayAll` (`SpatialCityScenery.Lay`) | **1,450 ms** | `Nest`, `CloseFronts`, `ChooseWalls`, `Enrich.Open`의 $O(N^2)$ 탐색을 64m 공간 해시로 교체 (`nest=3ms`, `enrich=191ms`) |
| `CreateMeshes` (백그라운드) | **7,870 ms** | `CreateOuter`·`Visitors`·`Groves`·`Ground`·`Buildings`·`Extras`·`Stands`·`Gather+Pack`을 6 P-코어 워커로 병렬화 (GC/E-코어 경합 억제) 및 `EnsureLaid()` 직후 선행 시작 (`waitMesh` 6.1s → **2.2s**) |
| `uploadMesh` (19,282 메시) | **611 ms** | `MapMesh.Pack`으로 버텍스 바이트 패킹·`Bounds` 계산을 백그라운드 병렬 수행 후 메인 스레드는 `ApplyPacked`만 20ms 슬라이스로 업로드 (3,402 ms → **611 ms**, 5.6배 단축) |
| `inst` (19,282 `GameObject`) | **84 ms** | 20ms 슬라이스 분할 |
| `CityView` 초기화 (`CreateStaged`) | **1,165 ms** | 동기 생성자 1,239 ms 정지를 20ms 예산 코루틴으로 분할 (2,033대 차량·1,165명 시민·1,212개 신호·그로브·정류장·택시승강장) |
| `owned` 등록 | **4 ms** | 20ms 슬라이스 분할 |
| `CITYVIEW JUMP` (첫 프레임) | **26 ms** | `Visitors` 백그라운드 프리워밍(840 ms 제거), `ShowRooms` 동기 `Work.Wait()` 제거, `ShowModels`/`DrawGuests`/`DrawVisitors`/`ShowDoors` 점프 생성량 상한 적용 |

---

### 2.3 목표 달성 여부 체크

- [x] **동일 환경에서 서울 진입 시간 30% 이상 단축:** 17.52 s → **12.16 s (-30.6%)** (달성)
- [x] **로딩 중 지속적인 UI 갱신:** `StepBuilding(.018f)` + 20ms 슬라이스 분할, `01-title` 653 frames / 3.3s (달성)
- [x] **1초 이상 메인 스레드 정지 제거:** 일반 부팅 3회 및 재진입 모두 0건 (최장 로딩 414~660 ms, 첫 프레임 857~897 ms; 단 최초 신규 프리셋 GPU PSO 컴파일 8.6s는 별도 기록) (달성)
- [x] **로딩 작업 단위 16~33ms 분할:** 메시 업로드/인스턴스화/`CityView`/`owned` 등록 구간 20ms 단위 분할 완료 (`Car 0.25` `CarBodySkin` 바인딩 및 `Finish 0.95` 오디오/이펙트 초기화 일부 단발 호출만 130~660 ms 잔존)

---

## P1 — 도심 전체 성능 최적화 (10개 시나리오 실측 비교, Session 3)

### 측정 환경 및 설정
- **CPU**: Intel Core i5-14600KF (20 threads)
- **GPU**: NVIDIA GeForce RTX 5060 (7,895 MB VRAM)
- **RAM**: 48,918 MB
- **해상도 / API / 프리셋**: `1920×1080` (FHD Windowed), `Direct3D12`, `Preset=High`, `VSync=0`
- **활성 도시 규모**: 영속 시민 `6,507`명 (직원·수문장 5,166명 포함), 차량 `2,033`대
- **하네스**: `-vector-seoul-perf-bench` ([RefinedSkinPreviewPerfBench.cs](../Assets/VectorLab/Game/Menu/RefinedSkinPreviewPerfBench.cs))

### 적용한 최적화 (측정 근거 기반)
1. **정차 차량 fast-path (`CityView.cs`)**: 정차 완료 차량(`car.Parked && d.Placed`)의 `PlacedAt` 캐싱으로 매 프레임 `CityLife.Pose`·`UnderpassHeight`·`SpatialCityHill.Rise`·`Blink`·`Ride` 호출 제거.
2. **후방 원거리 차량 프러스텀 컬링 (`CityView.cs`)**: 반경 55m 초과(사이드/룸미러 및 근거리 그림자 보존) 카메라 후방 원거리 차량 비활성화로 불필요한 HDRP 드로우/컬링 부담 감소.
3. **차량 머티리얼 배열 캐싱 (`Body.MaterialSets`)**: LOD·브레이크등·전조등 전환 시 `new Material[]` 반복 할당 제거.
4. **야간 가로등 정렬 캐싱 (`CityView.cs`)**: 카메라 이동 < 4m 및 전봇대 파손 변화 없을 시 매 프레임 전체 가로등 `Array.Sort` 생략.
5. **비근무·원거리 직원 fast-skip (`CityView.cs`)**: 시야 밖 또는 `OffDuty` 직원의 불필요한 `See`/`ShowWorn`/`HideHeld` 호출 생략.

### 10개 시나리오 개선 전(`v6`) vs 개선 후(`v7`) 실측 결과

| 시나리오 | Avg FPS (`v6` → `v7`) | 1% Low FPS (`v6` → `v7`) | p50 / p95 / p99 / max ms (`v7`) | Main / GPU ms (`v7`) | GC Alloc/f (`v6` → `v7`) | Mem / Draws (`v7`) | Visible Citizens / Cars (`v7`) |
|---|---|---|---|---|---|---|---|
| **01. 광화문 혼잡 구간** | 129.2 → **156.3** (+21%) | 36.4 → **97.2** (+167%) | 6.28 / 7.36 / 8.84 / 11.29 | 6.39 / 3.89 | 214.4 → **24.3 KB** (-89%) | 743 MB / 2,997 | 150 / 646 |
| **02. 서울역 주변** | 108.5 → **131.1** (+21%) | 48.6 → **87.0** (+79%) | 7.49 / 8.80 / 10.05 / 14.01 | 7.62 / 4.98 | 212.0 → **34.2 KB** (-84%) | 751 MB / 7,710 | 136 / 699 |
| **03. 공항 주변** | 153.7 → **211.6** (+38%) | 41.3 → **162.3** (+293%) | 4.66 / 5.48 / 5.94 / 6.49 | 4.72 / 2.83 | 180.7 → **30.8 KB** (-83%) | 745 MB / 1,677 | 2 / 443 |
| **04. 시민 밀집 상업 지역** | 129.5 → **148.0** (+14%) | 44.9 → **69.4** (+55%) | 6.55 / 8.06 / 10.16 / 22.88 | 6.75 / 4.06 | 203.0 → **16.9 KB** (-92%) | 753 MB / 4,712 | 136 / 679 |
| **05. 버스 정류장** | 99.0 → **123.6** (+25%) | 39.4 → **52.5** (+33%) | 7.83 / 9.60 / 11.02 / 23.98 | 8.09 / 4.04 | 198.9 → **17.5 KB** (-91%) | 761 MB / 9,025 | 108 / 527 |
| **06. 대형 교차로** | 103.0 → **121.8** (+18%) | 46.0 → **83.5** (+82%) | 8.04 / 10.24 / 11.42 / 12.06 | 8.20 / 4.57 | 179.2 → **28.9 KB** (-84%) | 783 MB / 9,796 | 71 / 389 |
| **07. 야간 우천 주행** | 80.5 → **91.8** (+14%) | 43.2 → **53.2** (+23%) | 10.34 / 15.47 / 17.50 / 19.51 | 10.89 / 10.61 | 217.9 → **1.7 KB** (-99%) | 812 MB / 8,056 | 91 / 636 |
| **08. 다중 차량 충돌** | 80.4 → **89.1** (+11%) | 34.6 → **52.2** (+51%) | 10.67 / 15.76 / 18.00 / 19.88 | 11.22 / 10.81 | 185.4 → **33.7 KB** (-82%) | 817 MB / 6,655 | 148 / 649 |
| **09. 고속 이동 및 스트리밍** | 75.4 → **80.3** (+6.5%) | 36.5 → **41.2** (+13%) | 11.92 / 17.95 / 23.56 / 24.28 | 12.46 / 12.20 | 194.4 → **28.6 KB** (-85%) | 823 MB / 10,782 | 128 / 605 |
| **10. 차량 하차 및 상점 진입** | *(v6 N/A)* → **90.6** | *(v6 N/A)* → **55.9** | 10.49 / 15.89 / 17.74 / 17.93 | 11.03 / 10.60 | *(v6 N/A)* → **29.5 KB** | 819 MB / 5,443 | 124 / 636 |

- **전 시나리오 평균 FPS**: **`124.4 FPS`** (목표 FHD 60 FPS 달성 — 최저 시나리오인 `09-HighSpeedStreaming`도 평균 `80.3 FPS`).
- **GC Alloc/frame**: `179~218 KB/f` → **`1.7~34.2 KB/f`** (**-82% ~ -99%** 감소).
- **Render Thread**: Release IL2CPP 빌드에서는 `ProfilerRecorder("Render Thread")`가 0으로 보고됨 (Development Build 전용 카운터, 미검증으로 명시).
- **차량 물리 정합성 및 결정론**: `-vector-spatial-full-check` (`BurstAxialForceKernel | 780 ticks identical`, **PASS**), `-vector-ahead-check 960` (`Meadow`/`CrashArea`/`City` 3개 맵 전부 **BIT-EXACT PASS**).
