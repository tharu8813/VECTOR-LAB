#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // -vector-seoul-perf-bench: runs the 10 Seoul performance scenarios in the real HDRP player loop
    // and logs FPS, 1% Low, frame time p50/p95/p99/max, CPU Main Thread, Render Thread, GPU Frame Time,
    // GC Alloc/frame, Memory, Draw Calls, active citizens/vehicles, and car physics tick stats.
    public sealed partial class RefinedSkinPreview
    {
        private IEnumerator RunSeoulPerfBench()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            soundMuted = true;
            AudioListener.volume = 0;
            showDrivingHud = true;
            menuCheck = true;

            // Wait for initial boot, then explicitly enter Seoul and start simulation.
            float bootLimit = Time.unscaledTime + 60f;
            while ((Travelling || building != null) && Time.unscaledTime < bootLimit) yield return null;
            if (menu != null)
            {
                if (menu.Open)
                {
                    MenuCheckChoose("Map", "Seoul");
                    MenuCheckGo("Start");
                    MenuSubmit();
                }
                else if (spatialMap != SpatialMap.Seoul)
                {
                    spatialMap = SpatialMap.Seoul;
                    ResetPreview();
                }
            }
            else if (spatialMap != SpatialMap.Seoul)
            {
                spatialMap = SpatialMap.Seoul;
                ResetPreview();
            }
            bootLimit = Time.unscaledTime + 60f;
            while ((Travelling || building != null || cityLife == null || cityView == null) && Time.unscaledTime < bootLimit) yield return null;
            if (Travelling || building != null || cityLife == null || cityView == null || spatialMap != SpatialMap.Seoul)
            {
                Debug.LogError("VECTOR LAB PERF FAIL | Seoul boot timed out");
                Application.Quit(2);
                yield break;
            }
            if (!running) RunPreview();
            gameSettings.VSync=false;
            // Applying the saved graphics preset during boot can restore VSync.
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            yield return WaitSeconds(2.0f);

            QualitySettings.vSyncCount=0;
            Debug.Log(FormattableString.Invariant(
                $"VECTOR LAB PERF ENV | GPU={SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize}MB) | CPU={SystemInfo.processorType} ({SystemInfo.processorCount} threads) | RAM={SystemInfo.systemMemorySize}MB | Res={Screen.width}x{Screen.height} | API={SystemInfo.graphicsDeviceType} | Preset={gameSettings.Graphics} | VSync={QualitySettings.vSyncCount}"));

            var mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            var renderRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 15);
            var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 15);
            var drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 15);
            var timings = new FrameTiming[1];

            var allScenarioFps = new List<double>();
            double worstCarP95 = 0;
            bool complete = false;
            bool soak = Array.IndexOf(Environment.GetCommandLineArgs(), "-vector-soak") >= 0;
            var failures = new List<string>();
            var targets = new List<CityLife.Car>();
            bool shopPlaced = false;
            void Check(bool ok,string message)
            {
                if (!ok) failures.Add(message);
            }

            IEnumerator MeasureScenario(string name, float warmupSec, float sampleSec, Action setup, Action cleanup = null)
            {
                setup?.Invoke();
                var stages=(NodeBeamSolver.ProfileStage[])Enum.GetValues(typeof(NodeBeamSolver.ProfileStage));
                var before=new long[stages.Length];
                bool profile=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-stages")>=0;
                solver.StageProfilingEnabled=profile;
                if(profile){cityLife.ProfileStep=new CityLife.StepCosts();cityLife.World.MeasureStage=cityLife.ProfileStep.Mark;}
                long hits = DrivingBoxHits;
                double peakSpeed = 0;
                var struck = new HashSet<CityLife.Car>();
                if (soak) sampleSec = 180;
                else sampleSec = Math.Max(sampleSec, 6f);
                cameraSnap = true;
                yield return WaitSeconds(warmupSec);

                using var frameMarkers=FrameMarkers.FromCommandLine();
                int capacity=soak?24000:1024;
                int measuredTicks=0,lateCount=0;
                var frameMs = new List<double>(capacity);
                var mainMs = new List<double>(capacity);
                var renderMs = new List<double>(capacity);
                var gpuMs = new List<double>(capacity);
                var gcBytes = new List<double>(capacity);
                var drawCalls = new List<double>(capacity);
                var tickDeltas = new List<double>(capacity);

                int started=completed;
                for(int i=0;i<stages.Length;i++)before[i]=solver.ProfileTicks(stages[i]);
                double prevCarTicksMs = carTicksMs;
                int prevTicks = completed;
                long prevManagedBytes = GC.GetTotalMemory(false);
                int visPeopleSum = 0, visCarsSum = 0, samples = 0;
                float endAt = Time.unscaledTime + sampleSec;

                while (Time.unscaledTime < endAt || samples < 90)
                {
                    yield return null;
                    double dtMs = Time.unscaledDeltaTime * 1000.0;
                    if (dtMs <= 0) continue;
                    if(dtMs>1000.0/60)lateCount++;
                    frameMs.Add(dtMs);
                    frameMarkers?.Frame();

                    if (mainRec.Valid && mainRec.LastValue > 0) mainMs.Add(mainRec.LastValue * 1e-6);
                    if (renderRec.Valid && renderRec.LastValue > 0) renderMs.Add(renderRec.LastValue * 1e-6);
                    long curManaged = GC.GetTotalMemory(false);
                    long gcDelta = curManaged > prevManagedBytes ? curManaged - prevManagedBytes : 0;
                    prevManagedBytes = curManaged;
                    if (gcRec.Valid && gcRec.LastValue > 0) gcBytes.Add(gcRec.LastValue);
                    else gcBytes.Add(gcDelta);
                    if (drawRec.Valid) drawCalls.Add(drawRec.LastValue);

                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0 && timings[0].gpuFrameTime < 5000)
                        gpuMs.Add(timings[0].gpuFrameTime);

                    int dTicks = completed - prevTicks;
                    measuredTicks+=Math.Max(0,dTicks);
                    double dCarMs = carTicksMs - prevCarTicksMs;
                    if (dTicks > 0 && dCarMs > 0) tickDeltas.Add(dCarMs / dTicks);
                    else if (framePhysicsMs > 0) tickDeltas.Add(framePhysicsMs / Math.Max(1, dTicks));
                    prevTicks = completed;
                    prevCarTicksMs = carTicksMs;

                    if (cityView != null) { visPeopleSum += cityView.VisiblePeople; visCarsSum += cityView.VisibleCars; }
                    peakSpeed = Math.Max(peakSpeed, Math.Abs(DrivingForwardSpeed));
                    if (name == "08-MultiCarCrash")
                        foreach (var car in targets)
                            if (car.Crumpled || car.Loose && car.Velocity.Length > .5) struck.Add(car);
                    samples++;
                    if (soak && samples % 1800 == 0)
                        Debug.Log($"VECTOR LAB SOAK | {name} frame={samples} allocated={Profiler.GetTotalAllocatedMemoryLong()} managed={GC.GetTotalMemory(false)}");
                }

                if(profile)
                {
                    Debug.Log("VECTOR LAB CITY STEP | "+name+cityLife.ProfileStep.Report());
                    cityLife.World.MeasureStage=null;cityLife.ProfileStep=null;
                    var line=new System.Text.StringBuilder("VECTOR LAB COST | "+name);
                    double factor=1000.0/System.Diagnostics.Stopwatch.Frequency/Math.Max(1,completed-started);
                    for(int i=0;i<stages.Length;i++)line.AppendFormat(CultureInfo.InvariantCulture," {0}={1:F3}",stages[i],(solver.ProfileTicks(stages[i])-before[i])*factor);
                    Debug.Log(line.ToString()+" contacts="+(DrivingBoxHits-hits)+" near="+spatialSession.NearObstacleCount+" speed="+peakSpeed);
                }
                cleanup?.Invoke();

                if(frameMarkers!=null)Debug.Log(name+" "+frameMarkers.Report());
                if(soak)Debug.Log("VECTOR LAB GC | "+name+" "+MemoryPace.Report());
                frameMs.Sort();
                double totalMs = 0;
                for (int i = 0; i < frameMs.Count; i++) totalMs += frameMs[i];
                Debug.Log(FormattableString.Invariant($"VECTOR LAB CONTINUITY | {name} seconds={totalMs/1000:F2} frames={samples} late={lateCount} ticks={measuredTicks} Hz={1000.0*measuredTicks/totalMs:F2}"));
                double avgMs = totalMs / Math.Max(1, frameMs.Count);
                double avgFps = 1000.0 / Math.Max(0.01, avgMs);
                // 1% Low FPS: mean of the slowest 1% of frames
                int slowCount = Math.Max(1, frameMs.Count / 100);
                double slowSum = 0;
                for (int i = frameMs.Count - slowCount; i < frameMs.Count; i++) slowSum += frameMs[i];
                double onePctLowFps = 1000.0 / Math.Max(0.01, slowSum / slowCount);

                double P(List<double> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * q))];
                double Mean(List<double> list) { if (list.Count == 0) return 0; double s = 0; for (int i = 0; i < list.Count; i++) s += list[i]; return s / list.Count; }

                tickDeltas.Sort();
                double carTickMean = Mean(tickDeltas);
                double carTickP95 = P(tickDeltas, 0.95);
                double carTickMax = P(tickDeltas, 1.0);
                worstCarP95 = Math.Max(worstCarP95, carTickP95);
                allScenarioFps.Add(avgFps);
                Check(!failed && measuredTicks>=totalMs*.12*.99, name+" simulation stopped or fell behind 120 Hz");
                Check(avgFps >= 60, name+" mean FPS below 60");
                Check(P(frameMs, .95) <= 1000.0/60, name+" p95 exceeds 16.67 ms");
                Check(Mean(drawCalls)>0 && Mean(gpuMs)>0, name+" missing GPU or draw telemetry");
                Check(tickDeltas.Count>0 && carTickP95<=3, name+" car budget or missing ticks");
                if (name=="08-MultiCarCrash" || name=="09-HighSpeedStreaming") Debug.Log($"VECTOR LAB DRIVE CHECK | {name} contacts={DrivingBoxHits-hits} struck={struck.Count} peak={peakSpeed:F1} m/s");
                if (name=="08-MultiCarCrash")
                    Check(DrivingBoxHits>hits && struck.Count>=2, name+" insufficient confirmed impacts: "+struck.Count);
                if (name=="09-HighSpeedStreaming")
                    Check(peakSpeed>=22.22, name+" under 80 km/h: "+peakSpeed+" m/s");
                if (name=="10-OnFootShop")
                    Check(shopPlaced && OnFoot && boardWay==0 && indoor!=null, name+" missing dismount or interior");

                double memMb = Profiler.GetTotalAllocatedMemoryLong() / (1024.0 * 1024.0);
                int totalPeople = cityLife != null ? cityLife.People.Count : 0;
                int totalCars = cityLife != null ? cityLife.Cars.Count : 0;
                int avgVisPeople = samples > 0 ? visPeopleSum / samples : 0;
                int avgVisCars = samples > 0 ? visCarsSum / samples : 0;

                Debug.Log(FormattableString.Invariant(
                    $"VECTOR LAB PERF SCENARIO | {name} | FPS avg={avgFps:F1} 1%low={onePctLowFps:F1} | frameMs p50={P(frameMs, 0.50):F2} p95={P(frameMs, 0.95):F2} p99={P(frameMs, 0.99):F2} max={P(frameMs, 1.0):F2} | main={Mean(mainMs):F2}ms render={Mean(renderMs):F2}ms gpu={Mean(gpuMs):F2}ms | gc={Mean(gcBytes) / 1024.0:F1}KB/f mem={memMb:F0}MB draws={Mean(drawCalls):F0} | citizens={avgVisPeople}/{totalPeople} cars={avgVisCars}/{totalCars} | carTick mean={carTickMean:F3}ms p95={carTickP95:F3}ms max={carTickMax:F3}ms"));
            }

            void PlaceCar(double x, double z, bool drive = false, float throttle = 0f, double speed = 0, double heading = Math.PI/2)
            {
                if (OnFoot) { AskFoot(); }
                SettleAhead();
                spatialSession.Reset();
                spatialSession.Put(new Vector3((float)x,(float)SpatialCityHill.Rise(x,z),(float)z),heading,speed);
                spatialSnapshots?.Invalidate();
                driveHeading = spatialSession.Heading;
                scriptedDrive = true;
                scriptedSteer = 0;
                scriptedReverse = 0;
                scriptedThrottle = drive ? throttle : 0f;
                scriptedBrake = drive ? 0f : 1f;
                cameraMode = RefinedDrivingHandling.CameraMode.Chase;
                cameraSnap = true;
            }

            // Locate key Seoul landmarks cleanly from the active city layout.
            double axis = SpatialCity.RoadX[Math.Min(25, SpatialCity.RoadX.Length - 1)];
            TrafficVector palaceAt = new TrafficVector(axis, 260);
            TrafficVector stationAt = new TrafficVector(axis, -340);
            TrafficVector airportAt = new TrafficVector(-4860, 420);
            if (TownGoal("Palace", out var pGoal)) palaceAt = pGoal;
            if (TownGoal("Terminal", out var sGoal)) stationAt = sGoal;
            if (TownGoal("Airport", out var aGoal)) airportAt = aGoal;
            TrafficVector busStopAt = BusStops.All.Length > 0 ? BusStops.All[0].At(-10,-2.5) : new TrafficVector(axis, 0);
            SpatialCity.Crossing bigCross = null;
            foreach (var c in SpatialCity.Crossings) if (c.Signalled && c.Arrows) { bigCross = c; break; }
            TrafficVector crossAt = bigCross != null ? new TrafficVector(bigCross.X, bigCross.Z - 18) : new TrafficVector(axis, 0);

            try
            {
                // 1. 광화문 혼잡 구간 (Gwanghwamun congested district)
                yield return MeasureScenario("01-Gwanghwamun", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 13.0; ShowSky();
                    PlaceCar(axis, palaceAt.Z - 40, drive: true, throttle: 0.25f);
                });

                // 2. 서울역 주변 (Seoul Station area)
                yield return MeasureScenario("02-SeoulStation", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 13.5; ShowSky();
                    PlaceCar(stationAt.X, stationAt.Z, drive: true, throttle: 0.22f);
                });

                // 3. 공항 주변 (Airport area)
                yield return MeasureScenario("03-Airport", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 14.0; ShowSky();
                    PlaceCar(airportAt.X, airportAt.Z, drive: true, throttle: 0.35f);
                });

                // 4. 시민 밀집 상업 지역 (Dense commercial district)
                yield return MeasureScenario("04-Commercial", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 15.0; ShowSky();
                    PlaceCar(1820, -20, drive: true, throttle: 0.2f);
                });

                // 5. 버스 정류장 (Bus stop)
                yield return MeasureScenario("05-BusStop", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 16.0; ShowSky();
                    PlaceCar(busStopAt.X,busStopAt.Z,drive:false,heading:BusStops.All.Length>0?BusStops.All[0].Way.Angle:0);
                });

                // 6. 대형 교차로 (Large intersection)
                yield return MeasureScenario("06-LargeIntersection", 1.8f, 3.0f, () =>
                {
                    SetRain(false); hour = 17.0; ShowSky();
                    bool stress=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-overlap-stress")>=0;
                    bool clear=SpawnFits(crossAt.X,crossAt.Z,Math.PI/2);
                    var point=crossAt;
                    double heading=Math.PI/2, best=double.PositiveInfinity;
                    if(!stress && bigCross!=null)
                    {
                        var center=new TrafficVector(bigCross.X,bigCross.Z);
                        foreach(var lane in cityLife.World.Network.Lanes)
                        {
                            if(lane.IsConnector || lane.Length<10)continue;
                            var end=lane.PointAt(lane.Length);
                            var toCenter=center-end;
                            if(toCenter.Length>40)continue;
                            var at=lane.PointAt(lane.Length-5);
                            var way=end-at;
                            double score=toCenter.Length+(at-crossAt).Length*.1;
                            if(score>=best || way.X*toCenter.X+way.Z*toCenter.Z<=0 || !SpawnFits(at.X,at.Z,way.Angle))continue;
                            bool occupied=false;
                            foreach(var car in cityLife.Cars)
                                if(!car.Hidden && (car.Body.Position-at).Length<6){occupied=true;break;}
                            if(occupied)continue;
                            point=at;heading=way.Angle;best=score;
                        }
                    }
                    Debug.Log($"VECTOR LAB SPAWN CHECK | originalFree={clear} shift={(point-crossAt).Length:F2} stress={stress}");
                    Check(stress||!double.IsInfinity(best),"06-LargeIntersection missing clear inbound lane");
                    PlaceCar(point.X,point.Z,heading:heading);
                });

                // 7. 야간 우천 주행 (Night rain driving)
                yield return MeasureScenario("07-NightRain", 1.8f, 3.0f, () =>
                {
                    hour = 22.0; ShowSky(); SetRain(true);
                    PlaceCar(axis, -80, drive: true, throttle: 0.38f);
                }, () => { SetRain(false); hour = 13.0; ShowSky(); });

                // 8. 다중 차량 충돌 (Multi-vehicle collision)
                yield return MeasureScenario("08-MultiCarCrash", 0f, 3.0f, () =>
                {
                    SetRain(false); hour = 13.0; ShowSky();
                    PlaceCar(axis, 0, drive: true, throttle: 0.75f, speed: 20);
                    if (cityLife != null)
                    {
                        var ahead = DriveForward(); ahead.y = 0; ahead.Normalize();
                        int placed = 0;
                        for (int ci = 0; ci < cityLife.Cars.Count && placed < 3; ci++)
                        {
                            if (cityLife.Cars[ci].Kind != CityLife.Kind.Saloon || cityLife.Cars[ci].Crumpled || cityLife.Cars[ci].Loose || cityLife.Cars[ci].Parked || cityLife.Cars[ci].Hidden || cityLife.Cars[ci].Owned) continue;
                            var at = DrivingCenter + ahead * (14f + placed * 5.5f) + new Vector3((placed - 1) * 1.4f, 0, 0);
                            cityLife.Stand(ci, at.x, at.z, Math.Atan2(ahead.z, ahead.x) + 0.25 * (placed - 1));
                            targets.Add(cityLife.Cars[ci]);
                            placed++;
                        }
                    }
                });

                // 9. 고속 이동 및 도시 스트리밍 (High-speed driving & city streaming)
                yield return MeasureScenario("09-HighSpeedStreaming", 0f, 10f, () =>
                {
                    SetRain(false); hour = 14.5; ShowSky();
                    PlaceCar(axis, -260, drive: true, throttle: 0.92f, speed: 27);
                });

                // 10. 차량 하차 및 상점 진입 (Exit car & enter shop)
                SetRain(false); hour = 14.0; ShowSky();
                SpatialCityPlaces.Place cafe = null;
                foreach (var place in SpatialCityPlaces.All)
                    if (place.Kind==SpatialCityPlaces.Kind.Shop && place.Room!=null &&
                        place.Room.Fit==ShopRooms.Fit.Cafe && place.Block>=0) { cafe=place; break; }
                if (cafe != null)
                {
                    var door=new TrafficVector(cafe.Door.x,cafe.Door.z);
                    var into=new TrafficVector(cafe.Way.x,cafe.Way.z).Normalized;
                    var park=door-into*7;
                    PlaceCar(park.X,park.Z,drive:false,heading:Math.Atan2(-into.X,into.Z));
                    yield return WaitSeconds(1);
                    if (!OnFoot) AskFoot();
                    float footWait=Time.unscaledTime+12;
                    while ((!OnFoot || boardWay!=0) && Time.unscaledTime<footWait) yield return null;
                    if (OnFoot && boardWay==0 && inRoom<0)
                    {
                        // Move through the actual doorway with walking input; never warp inside.
                        var legs=new List<TrafficVector>();
                        var vehicle=footWorld.Car;
                        if (TrafficVector.Dot(foot.Position-vehicle.At,into)<0)
                        {
                            // The driver may have exited on the traffic side. Clear the bonnet first.
                            var front=vehicle.At+vehicle.Forward*(vehicle.HalfLength+1);
                            legs.Add(front-into*2);
                            legs.Add(front+into*2);
                        }
                        legs.Add(door-into*2);
                        legs.Add(door+into*1.6);
                        foreach (var target in legs)
                        {
                            float until=Time.unscaledTime+10;
                            while (Time.unscaledTime<until && (target-foot.Position).Length>.25)
                            {
                                footScript=((target-foot.Position).Normalized,false);
                                yield return null;
                            }
                            footScript=(default,false);
                        }
                        shopPlaced=inRoom>=0 && indoor?.Shop==cafe;
                        Debug.Log($"VECTOR LAB SHOP CHECK | onFoot={OnFoot} board={boardWay} room={inRoom} distance={(foot.Position-door).Length:F2} correct={shopPlaced}");
                    }
                }
                yield return MeasureScenario("10-OnFootShop", 1.5f, 3.0f, null);
                foreach (var failure in failures) Debug.LogError("VECTOR LAB PERF FAIL | "+failure);
                complete = allScenarioFps.Count == 10 && failures.Count == 0;
                double sumFps = 0;
                for (int i = 0; i < allScenarioFps.Count; i++) sumFps += allScenarioFps[i];
                Debug.Log(FormattableString.Invariant(
                    $"VECTOR LAB PERF BENCH DONE | scenarios={allScenarioFps.Count} meanFps={sumFps / Math.Max(1, allScenarioFps.Count):F1} worstCarTickP95={worstCarP95:F3}ms"));
            }
            finally
            {
                mainRec.Dispose();
                renderRec.Dispose();
                gcRec.Dispose();
                drawRec.Dispose();
                Application.Quit(complete ? 0 : 2);
            }
        }

        private static IEnumerator WaitSeconds(float s)
        {
            float until = Time.unscaledTime + s;
            while (Time.unscaledTime < until) yield return null;
        }
    }
}
#endif
