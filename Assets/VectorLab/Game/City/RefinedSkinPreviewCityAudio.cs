#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // 3D spatial everyday city & living citizen audio:
    // - Crowd-responsive dual-layer real-recorded place ambience:
    //     Layer 1 (Quiet Base): empty/quiet room tone, empty subway hall, quiet street air, park birds/crickets
    //     Layer 2 (Crowd/Bustle): scales volume & low-pass brightness smoothly with real nearby citizen count
    // - 3D spatialized Korean neural TTS citizen voices (4 distinct male + 4 distinct female personas,
    //   12 phone-call lines + 12 conversation lines each, plus real human laughter)
    // - 3D spatialized real studio foley citizen footsteps (sneakers, dress shoes/heels, park runners + breathing)
    // - Subtle electronic/mechanical location accents, Korean crosswalk signals, and Inman Airport jet flyovers
    public sealed partial class RefinedSkinPreview
    {
        private AudioSource crosswalkVoice, jetVoice;
        private AudioClip birdWalkClip, cricketWalkClip, jetFlyClip;
        private float crosswalkCooldown, jetTimer = 18f, jetAge = -1f, jetDir = 1f;
        private const float JetDuration = 13f;

        // Crowd-responsive dual-layer real-recording ambience crossfaders + dedicated fountain loop
        private AudioSource ambQuietA, ambQuietB;
        private AudioSource ambCrowdA, ambCrowdB;
        private AudioLowPassFilter ambCrowdLpA, ambCrowdLpB;
        private AudioSource ambFountain;
        private string ambQuietKey = "", ambCrowdKey = "";
        private bool ambQuietUseA = true, ambCrowdUseA = true;
        private float ambQuietFade = 1f, ambCrowdFade = 1f;
        private float smoothedCrowd;
        private readonly Dictionary<string, AudioClip> realAudioCache = new Dictionary<string, AudioClip>();

        // Pooled 3D spatial audio sources for nearby citizens and location details
        private const int LivingPoolSize = 12;
        private AudioSource[] livingPool;
        private int livingPoolCursor;

        // Cached procedural fallback / mechanical detail clips (owned & destroyed on release)
        private readonly Dictionary<int, AudioClip> livingClips = new Dictionary<int, AudioClip>();

        // Lightweight per-citizen audio tracking (keyed by CityLife.Person)
        private sealed class CitizenAudioState
        {
            public int LastTread;
            public int RunBreaths;
            public int LineCount;
            public float NextVoiceAt;
            public float NextBikeAt;
            public float NextShutterAt;
            public float LastSeenAt;
            public bool WasOnPhone;
        }
        private readonly Dictionary<CityLife.Person, CitizenAudioState> citizenAudio = new Dictionary<CityLife.Person, CitizenAudioState>();
        private readonly List<CityLife.Person> staleCitizens = new List<CityLife.Person>();
        private float citizenPruneTimer;
        private float detailTimer = 2.6f;
        private uint livingRng = 0x4e21a9u;

        private float LivingRand01()
        {
            unchecked { livingRng = 1664525u * livingRng + 1013904223u; }
            return (livingRng >> 8) / 16777216f;
        }

        private AudioClip LoadRealAudio(string resourcePath)
        {
            if (realAudioCache.TryGetValue(resourcePath, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("LivingAudio/" + resourcePath);
            realAudioCache[resourcePath] = clip;
            return clip;
        }

        private void UpdateCityAudio(float dt)
        {
            if (Application.isBatchMode || soundMuted || !running || !CityActive)
            {
                StopCityAudio();
                return;
            }

            var at = DrawnPlace;
            float exterior = OnFoot ? 1f : Mathf.Lerp(.20f, .85f, Mathf.Max(WindowDown(0), WindowDown(1)));
            float listenerY = OnFoot ? (float)footY : (drivingCamera != null ? drivingCamera.transform.position.y : 0f);

            int sameSpaceCount = StepLivingCitizenAudio(dt, at, listenerY, exterior);
            StepPlaceAmbience(dt, at, exterior, sameSpaceCount);
            StepPlaceDetailAudio(dt, at, listenerY, exterior);

            if (InTunnelNow || Below || Riding)
            {
                if (jetVoice != null && jetVoice.isPlaying) jetVoice.Stop();
                if (crosswalkVoice != null && crosswalkVoice.isPlaying) crosswalkVoice.Stop();
                jetAge = -1f;
                return;
            }
            StepCrosswalkAudio(dt, at, exterior);
            StepAirportJetAudio(dt, at, exterior);
        }

        private void StopCityAudio()
        {
            if (ambQuietA != null && ambQuietA.isPlaying) ambQuietA.Pause();
            if (ambQuietB != null && ambQuietB.isPlaying) ambQuietB.Pause();
            if (ambCrowdA != null && ambCrowdA.isPlaying) ambCrowdA.Pause();
            if (ambCrowdB != null && ambCrowdB.isPlaying) ambCrowdB.Pause();
            if (ambFountain != null && ambFountain.isPlaying) ambFountain.Pause();
            if (jetVoice != null && jetVoice.isPlaying) jetVoice.Stop();
            if (crosswalkVoice != null && crosswalkVoice.isPlaying) crosswalkVoice.Stop();
            if (livingPool != null)
            {
                for (int i = 0; i < livingPool.Length; i++)
                    if (livingPool[i] != null && livingPool[i].isPlaying) livingPool[i].Stop();
            }
            jetAge = -1f;
        }

        // ---- Crowd-Responsive Dual-Layer Place Ambience ----

        private enum PlaceZoneKind { Sidewalk, MetroTrain, MetroStation, Restaurant, Cafe, Shop, Tourist, Park }

        private PlaceZoneKind ClassifyPlaceZone(TrafficVector at, out float fountainAmt)
        {
            fountainAmt = 0f;

            if (Riding) return PlaceZoneKind.MetroTrain;
            if (Below) return PlaceZoneKind.MetroStation;

            var fit = OnFoot ? FitHere : null;
            if (fit.HasValue)
            {
                switch (fit.Value)
                {
                    case ShopRooms.Fit.Metro:
                    case ShopRooms.Fit.Platform:
                    case ShopRooms.Fit.MetroWay:
                        return PlaceZoneKind.MetroStation;
                    case ShopRooms.Fit.Carriage:
                        return PlaceZoneKind.MetroTrain;
                    case ShopRooms.Fit.Food:
                    case ShopRooms.Fit.Korean:
                    case ShopRooms.Fit.Burger:
                    case ShopRooms.Fit.BurgerUp:
                    case ShopRooms.Fit.Sushi:
                    case ShopRooms.Fit.FoodCourt:
                    case ShopRooms.Fit.Kitchen:
                    case ShopRooms.Fit.Pub:
                    case ShopRooms.Fit.Snacks:
                        return PlaceZoneKind.Restaurant;
                    case ShopRooms.Fit.Cafe:
                    case ShopRooms.Fit.Coffee:
                    case ShopRooms.Fit.CoffeeUp:
                    case ShopRooms.Fit.Bakery:
                    case ShopRooms.Fit.BookCafe:
                    case ShopRooms.Fit.BookUp:
                        return PlaceZoneKind.Cafe;
                    case ShopRooms.Fit.TowerDeck:
                    case ShopRooms.Fit.TowerLobby:
                        return PlaceZoneKind.Tourist;
                    case ShopRooms.Fit.Roof:
                        return PlaceZoneKind.Sidewalk;
                    default:
                        return PlaceZoneKind.Shop;
                }
            }

            if (InTunnelNow) return PlaceZoneKind.Sidewalk;
            if (at.X < -4600) return PlaceZoneKind.Tourist;

            var sight = SpatialCitySights.At(at.X, at.Z, 44);
            if (sight != null)
            {
                if (sight.Id == "Square" || sight.Id == "CityHall")
                {
                    double d = Math.Sqrt((at.X - sight.X) * (at.X - sight.X) + (at.Z - sight.Z) * (at.Z - sight.Z));
                    fountainAmt = Mathf.Clamp01(1f - (float)(d / 42.0)) * .80f;
                }
                return PlaceZoneKind.Tourist;
            }

            var block = SpatialCity.BlockAt(at.X, at.Z);
            if (block != null && (block.Use == SpatialCity.District.Park || block.Use == SpatialCity.District.Garden))
            {
                double cx = (block.X0 + block.X1) * .5, cz = (block.Z0 + block.Z1) * .5;
                double d = Math.Sqrt((at.X - cx) * (at.X - cx) + (at.Z - cz) * (at.Z - cz));
                if (block.Use == SpatialCity.District.Park && d < 28)
                    fountainAmt = Mathf.Clamp01(1f - (float)(d / 28.0)) * .60f;
                return PlaceZoneKind.Park;
            }
            if (SpatialCityHill.Here && SpatialCityHill.Rise(at.X, at.Z) > 6)
                return PlaceZoneKind.Park;

            return PlaceZoneKind.Sidewalk;
        }

        private AudioSource MakeLoopDeck(string name, out AudioLowPassFilter lp, bool withLowPass = false)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            var src = g.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.volume = 0f;
            if (withLowPass)
            {
                lp = g.AddComponent<AudioLowPassFilter>();
                lp.cutoffFrequency = 22000f;
                lp.lowpassResonanceQ = 1f;
            }
            else lp = null;
            return src;
        }

        private void SwitchDeck(string key, ref string activeKey, ref bool useA, ref float fade, AudioSource deckA, AudioSource deckB)
        {
            if (key == activeKey) return;
            activeKey = key;
            useA = !useA;
            fade = 0f;
            var incoming = useA ? deckA : deckB;
            var clip = string.IsNullOrEmpty(key) ? null : LoadRealAudio(key);
            incoming.clip = clip;
            incoming.volume = 0f;
            if (clip != null)
            {
                incoming.time = LivingRand01() * Mathf.Max(0.1f, clip.length - 0.5f);
                incoming.Play();
            }
        }

        private static void DriveDeckPair(float dt, bool useA, float fade, float targetVol, AudioSource deckA, AudioSource deckB)
        {
            var cur = useA ? deckA : deckB;
            var old = useA ? deckB : deckA;
            if (cur.clip != null && targetVol > .003f)
            {
                if (!cur.isPlaying) cur.UnPause();
                if (!cur.isPlaying) cur.Play();
                cur.volume = Mathf.MoveTowards(cur.volume, targetVol * fade, dt * .75f);
            }
            else if (cur.isPlaying)
            {
                cur.volume = Mathf.MoveTowards(cur.volume, 0f, dt * .85f);
                if (cur.volume <= .002f) cur.Pause();
            }
            if (old.isPlaying)
            {
                old.volume = Mathf.MoveTowards(old.volume, 0f, dt * .90f);
                if (old.volume <= .002f) old.Stop();
            }
        }

        private void StepPlaceAmbience(float dt, TrafficVector at, float exterior, int sameSpaceCount)
        {
            if (ambQuietA == null)
            {
                ambQuietA = MakeLoopDeck("CityAmbQuietA", out _);
                ambQuietB = MakeLoopDeck("CityAmbQuietB", out _);
                ambCrowdA = MakeLoopDeck("CityAmbCrowdA", out ambCrowdLpA, withLowPass: true);
                ambCrowdB = MakeLoopDeck("CityAmbCrowdB", out ambCrowdLpB, withLowPass: true);
                ambFountain = MakeLoopDeck("CityAmbFountain", out _);
            }

            var zone = ClassifyPlaceZone(at, out float fountainAmt);
            bool isNight = hour < 5.5 || hour > 20.5;
            bool isRush = (hour >= 7.5 && hour <= 9.5) || (hour >= 17.5 && hour <= 20.0);

            // Compute real crowd density (0 = empty/quiet, 0.4 = moderate, 1.0 = bustling crowd).
            // Inside subway trains/stations (where separate MetroLife passengers ride), blend real passenger count with Seoul rush-hour cadence.
            float targetCrowd;
            if (zone == PlaceZoneKind.MetroTrain || zone == PlaceZoneKind.MetroStation)
            {
                float metroBase = isRush ? .78f : isNight ? .14f : .44f;
                float counted = Mathf.Clamp01(sameSpaceCount / 10f);
                targetCrowd = Mathf.Max(metroBase, counted);
            }
            else
            {
                // Non-linear response: 0 people -> 0.0, 2 people -> ~0.18, 6 people -> ~0.50, 14+ people -> 1.0
                float raw = Mathf.Clamp01(sameSpaceCount / 14f);
                targetCrowd = sameSpaceCount <= 0 ? 0f : Mathf.Pow(raw, 0.85f);
            }
            smoothedCrowd = Mathf.MoveTowards(smoothedCrowd, targetCrowd, dt * .45f);

            // Layer 1: Quiet / Empty-space base loop
            string quietKey = zone == PlaceZoneKind.MetroTrain ? "Ambience/metro_train" :
                              zone == PlaceZoneKind.MetroStation ? "Ambience/metro_station_quiet" :
                              (zone == PlaceZoneKind.Restaurant || zone == PlaceZoneKind.Cafe || zone == PlaceZoneKind.Shop) ? "Ambience/indoor_quiet" :
                              zone == PlaceZoneKind.Park ? (isNight ? "Ambience/park_night" : "Ambience/park_day") :
                              "Ambience/outdoor_quiet";

            // Layer 2: Crowd / Bustle loop (emerges naturally as nearby people gather)
            string crowdKey = zone == PlaceZoneKind.MetroTrain ? "Ambience/metro_station" :
                              zone == PlaceZoneKind.MetroStation ? "Ambience/metro_station" :
                              zone == PlaceZoneKind.Restaurant ? "Ambience/restaurant" :
                              zone == PlaceZoneKind.Cafe ? "Ambience/cafe" :
                              zone == PlaceZoneKind.Shop ? "Ambience/shop" :
                              zone == PlaceZoneKind.Tourist ? "Ambience/tourist" :
                              zone == PlaceZoneKind.Park ? "Ambience/tourist" :
                              "Ambience/sidewalk";

            SwitchDeck(quietKey, ref ambQuietKey, ref ambQuietUseA, ref ambQuietFade, ambQuietA, ambQuietB);
            SwitchDeck(crowdKey, ref ambCrowdKey, ref ambCrowdUseA, ref ambCrowdFade, ambCrowdA, ambCrowdB);
            ambQuietFade = Mathf.MoveTowards(ambQuietFade, 1f, dt * .85f);
            ambCrowdFade = Mathf.MoveTowards(ambCrowdFade, 1f, dt * .85f);

            bool indoor = zone == PlaceZoneKind.Restaurant || zone == PlaceZoneKind.Cafe || zone == PlaceZoneKind.Shop ||
                          zone == PlaceZoneKind.MetroStation || zone == PlaceZoneKind.MetroTrain;
            float envGain = indoor ? 1f : (InTunnelNow ? .12f : exterior);

            // Quiet layer stays calm and audible when empty, tucking gently underneath when crowded
            float quietBase = zone == PlaceZoneKind.Park ? (weather.Rain > .3f ? .16f : .36f) :
                              zone == PlaceZoneKind.MetroTrain ? .24f :
                              zone == PlaceZoneKind.MetroStation ? .26f :
                              indoor ? .16f : .18f;
            float quietVol = quietBase * Mathf.Lerp(1.0f, .52f, smoothedCrowd) * envGain;

            // Crowd layer scales dramatically with real crowd size (nearly silent when empty, full and lively when crowded!)
            float crowdMax = zone == PlaceZoneKind.Restaurant ? .40f :
                             zone == PlaceZoneKind.MetroStation ? .38f :
                             zone == PlaceZoneKind.Tourist ? .38f :
                             zone == PlaceZoneKind.Cafe ? .32f :
                             zone == PlaceZoneKind.Shop ? .30f :
                             zone == PlaceZoneKind.Sidewalk ? .32f :
                             zone == PlaceZoneKind.Park ? .18f :
                             .14f; // MetroTrain subtle passenger murmur overlay
            float crowdCurve = zone == PlaceZoneKind.Park
                ? Mathf.Clamp01((smoothedCrowd - .25f) / .75f) // Parks stay peaceful unless genuinely busy
                : smoothedCrowd;
            float crowdVol = crowdMax * crowdCurve * envGain;

            // Open up low-pass filter on the crowd layer as the area becomes busier (muffled/distant when few, crisp when crowded)
            float cutoff = Mathf.Lerp(1600f, 22000f, Mathf.Pow(crowdCurve, .65f));
            if (ambCrowdLpA != null) ambCrowdLpA.cutoffFrequency = cutoff;
            if (ambCrowdLpB != null) ambCrowdLpB.cutoffFrequency = cutoff;

            DriveDeckPair(dt, ambQuietUseA, ambQuietFade, quietVol, ambQuietA, ambQuietB);
            DriveDeckPair(dt, ambCrowdUseA, ambCrowdFade, crowdVol, ambCrowdA, ambCrowdB);

            // Dedicated real fountain loop when near plaza fountains or park ponds
            float fVol = fountainAmt * (InTunnelNow ? 0f : exterior) * .36f;
            if (fVol > .005f)
            {
                if (ambFountain.clip == null) ambFountain.clip = LoadRealAudio("Ambience/fountain");
                if (ambFountain.clip != null)
                {
                    if (!ambFountain.isPlaying) ambFountain.Play();
                    ambFountain.volume = Mathf.MoveTowards(ambFountain.volume, fVol, dt * .7f);
                }
            }
            else if (ambFountain.isPlaying)
            {
                ambFountain.volume = Mathf.MoveTowards(ambFountain.volume, 0f, dt * .8f);
                if (ambFountain.volume <= .002f) ambFountain.Stop();
            }
        }

        // ---- 3D Spatial Audio Pool & Clip Loaders ----

        private AudioSource NextLivingSource(Vector3 worldPos, float minDist, float maxDist, float spatial = .93f)
        {
            if (livingPool == null)
            {
                livingPool = new AudioSource[LivingPoolSize];
                for (int i = 0; i < LivingPoolSize; i++)
                {
                    var g = new GameObject("LivingSfx_" + i);
                    g.transform.SetParent(transform, false);
                    var src = g.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.loop = false;
                    src.dopplerLevel = 0f;
                    src.rolloffMode = AudioRolloffMode.Logarithmic;
                    src.spread = 28f;
                    livingPool[i] = src;
                }
            }

            AudioSource picked = null;
            for (int i = 0; i < LivingPoolSize; i++)
            {
                int idx = (livingPoolCursor + i) % LivingPoolSize;
                if (!livingPool[idx].isPlaying)
                {
                    picked = livingPool[idx];
                    livingPoolCursor = (idx + 1) % LivingPoolSize;
                    break;
                }
            }
            if (picked == null)
            {
                picked = livingPool[livingPoolCursor];
                livingPoolCursor = (livingPoolCursor + 1) % LivingPoolSize;
            }

            picked.transform.position = transform.TransformPoint(worldPos);
            picked.spatialBlend = spatial;
            picked.minDistance = minDist;
            picked.maxDistance = maxDist;
            return picked;
        }

        // Picks a consistent Korean neural voice persona (6 male + 6 female) per citizen Look, matching the location topic.
        private AudioClip GetKoreanVoiceClip(bool woman, int look, int lineIndex, string topic, int topicCount, bool laugh)
        {
            if (laugh)
            {
                var laughClip = LoadRealAudio("Voices/laugh_" + (Math.Abs(look + lineIndex) % 3));
                if (laughClip != null) return laughClip;
            }

            int persona = Math.Abs(look) % 6;
            int lineSlot = Math.Abs(look / 6 + lineIndex) % 2;
            int clipNum = (persona + lineSlot * 6) % topicCount;
            string path = "Voices/" + topic + "_" + (woman ? "w_" : "m_") + clipNum;
            var real = LoadRealAudio(path);
            if (real != null) return real;

            int key = 0x100000 | ((woman ? 1 : 0) << 12) | ((topic == "phone" ? 1 : 0) << 11) | ((laugh ? 1 : 0) << 10) | (clipNum & 31);
            if (!livingClips.TryGetValue(key, out var clip) || clip == null)
            {
                var data = LivingAudioClips.CreateVoicePhrase(woman, clipNum, topic == "phone", laugh);
                clip = AudioClip.Create("CitizenVoice_" + key, data.Length, 1, LivingAudioClips.Rate, false);
                clip.SetData(data, 0);
                livingClips[key] = clip;
            }
            return clip;
        }

        private AudioClip GetCitizenStepClip(FootSound.Surface surface, bool running, bool dressShoe, int variant, int wetBucket)
        {
            string prefix = wetBucket > 0 ? "Steps/wet_walk_" :
                            dressShoe && surface != FootSound.Surface.Grass ? "Steps/heels_walk_" :
                            surface == FootSound.Surface.Tile ? (running ? "Steps/tile_run_" : "Steps/tile_walk_") :
                            surface == FootSound.Surface.Grass ? (running ? "Steps/grass_run_" : "Steps/grass_walk_") :
                            (running ? "Steps/asphalt_run_" : "Steps/asphalt_walk_");
            var real = LoadRealAudio(prefix + (variant % 6));
            if (real != null) return real;

            int key = 0x200000 | ((int)surface << 12) | ((running ? 1 : 0) << 11) | ((dressShoe ? 1 : 0) << 10) | (wetBucket << 7) | (variant & 31);
            if (!livingClips.TryGetValue(key, out var clip) || clip == null)
            {
                var data = LivingAudioClips.CreateCitizenStep(surface, running, dressShoe, variant, wetBucket * .5f);
                clip = AudioClip.Create("CitizenStep_" + key, data.Length, 1, LivingAudioClips.Rate, false);
                clip.SetData(data, 0);
                livingClips[key] = clip;
            }
            return clip;
        }

        private AudioClip GetJoggerBreathClip(bool woman, int variant)
        {
            var real = LoadRealAudio("Steps/breath_" + (variant % 4));
            if (real != null) return real;

            int key = 0x300000 | ((woman ? 1 : 0) << 8) | (variant & 15);
            if (!livingClips.TryGetValue(key, out var clip) || clip == null)
            {
                var data = LivingAudioClips.CreateJoggerBreath(woman, variant);
                clip = AudioClip.Create("JoggerBreath_" + key, data.Length, 1, LivingAudioClips.Rate, false);
                clip.SetData(data, 0);
                livingClips[key] = clip;
            }
            return clip;
        }

        private AudioClip GetDetailClip(LivingAudioClips.DetailKind kind, int variant)
        {
            int key = 0x400000 | ((int)kind << 8) | (variant & 15);
            if (!livingClips.TryGetValue(key, out var clip) || clip == null)
            {
                var data = LivingAudioClips.CreateDetail(kind, variant);
                clip = AudioClip.Create("CityDetail_" + kind + "_" + variant, data.Length, 1, LivingAudioClips.Rate, false);
                clip.SetData(data, 0);
                livingClips[key] = clip;
            }
            return clip;
        }

        // ---- 3D Living Citizen Audio (Korean Calls & Conversations, Walking, Park Runners, Cyclists, Tourists) ----

        private int StepLivingCitizenAudio(float dt, TrafficVector at, float listenerY, float exterior)
        {
            if (cityLife == null || cityView == null || Riding) return 0;

            float now = Time.unscaledTime;
            double simNow = cityLife.World.Time;
            int sameSpaceCount = 0;
            bool playerIndoors = OnFoot && UnderRoof && !Below;
            var currentZone = ClassifyPlaceZone(at, out _);
            const double VoiceRange2 = 16.5 * 16.5;
            const double StepRange2 = 13.5 * 13.5;
            const double RunRange2 = 18.5 * 18.5;
            const double CrowdRange2 = 28.0 * 28.0;
            int wetBucket = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(weather.Wetness, weather.Film) * 2f), 0, 2);

            var people = cityLife.People;
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                if (p.Doing == CityLife.Doing.Aboard || p.Doing == CityLife.Doing.Down || p.Act == CityLife.Act.Away) continue;

                double dx = p.Position.X - at.X, dz = p.Position.Z - at.Z;
                double d2 = dx * dx + dz * dz;
                if (d2 > CrowdRange2) continue;

                float py = p.Tours ? (float)p.High : p.Hub ? (float)p.Depth : (p.Within ? (float)cityLife.Floor(p, p.Position.X, p.Position.Z) : 0f);
                if (Mathf.Abs(py - listenerY) > 3.6f) continue;

                // Count citizens in the same acoustic space (indoor vs outdoor) for crowd-responsive ambience
                if (playerIndoors ? p.Within : !p.Within) sameSpaceCount++;
                if (d2 > RunRange2) continue;

                if (!citizenAudio.TryGetValue(p, out var st))
                {
                    st = new CitizenAudioState
                    {
                        LastTread = (int)Math.Floor(p.Stride * 2.0 + .04),
                        NextVoiceAt = now + 0.8f + LivingRand01() * 3.0f,
                        NextBikeAt = now + .5f + LivingRand01() * 1.5f,
                        NextShutterAt = now + 2.0f + LivingRand01() * 5.0f
                    };
                    citizenAudio[p] = st;
                }
                st.LastSeenAt = now;

                float hearScale = p.Within ? (playerIndoors ? 1f : .18f) : (playerIndoors ? .18f : exterior);
                if (hearScale < .06f) continue;

                bool woman = cityView.IsWoman(p.Look);
                var kind = cityView.KindOf(p);
                double speed = p.Velocity.Length;

                // 1) Citizen on a Korean phone call
                bool onPhone = kind == TownPeople.Kind.Phone || p.Duty == CityLife.Duty.Calls;
                if (onPhone && d2 < VoiceRange2)
                {
                    if (!st.WasOnPhone && LivingRand01() < .25f)
                    {
                        var chimeSrc = NextLivingSource(new Vector3((float)p.Position.X, py + 1.45f, (float)p.Position.Z), 1.5f, 11f);
                        chimeSrc.PlayOneShot(GetDetailClip(LivingAudioClips.DetailKind.PhoneChime, p.Look & 3), .14f * hearScale);
                    }
                    if (now >= st.NextVoiceAt)
                    {
                        var clip = GetKoreanVoiceClip(woman, p.Look, st.LineCount++, "phone", 12, laugh: false);
                        var src = NextLivingSource(new Vector3((float)p.Position.X, py + 1.62f, (float)p.Position.Z), 2.2f, 15f);
                        src.pitch = .99f + (p.Look % 3) * .01f;
                        src.PlayOneShot(clip, .44f * hearScale);
                        st.NextVoiceAt = now + clip.length + 2.2f + LivingRand01() * 3.8f;
                    }
                }
                st.WasOnPhone = onPhone;

                // 2) Citizens conversing in Korean with location-matched topics (dining, park, tourist/subway/shop, street)
                bool talking = !onPhone && d2 < VoiceRange2 && (
                    (p.Act == CityLife.Act.Chat && p.Partner != null && p.Settled && p.Speaks(simNow)) ||
                    (p.Act == CityLife.Act.Table && (p.Friend != null || p.With != null) && p.Seat >= .95 && p.Speaks(simNow)) ||
                    (p.Act == CityLife.Act.Serve && kind == TownPeople.Kind.Talk) ||
                    (p.SpeaksUntil > simNow) ||
                    ((p.Friend != null || p.With != null) && speed > .35 && p.Speaks(simNow))
                );
                if (talking && now >= st.NextVoiceAt)
                {
                    bool laugh = (p.Act == CityLife.Act.Chat || p.Act == CityLife.Act.Table) && LivingRand01() < .12f;
                    string topic = (p.Act == CityLife.Act.Table || currentZone == PlaceZoneKind.Restaurant || currentZone == PlaceZoneKind.Cafe) ? "dining" :
                                   currentZone == PlaceZoneKind.Park ? "park" :
                                   (currentZone == PlaceZoneKind.Tourist || currentZone == PlaceZoneKind.MetroStation || currentZone == PlaceZoneKind.Shop ||
                                    p.Act == CityLife.Act.View || p.Act == CityLife.Act.Shop || p.Act == CityLife.Act.Browse) ? "spot" :
                                   "street";
                    int topicCount = topic == "park" ? 10 : 12;
                    var clip = GetKoreanVoiceClip(woman, p.Look, st.LineCount++, topic, topicCount, laugh: laugh);
                    var src = NextLivingSource(new Vector3((float)p.Position.X, py + 1.62f, (float)p.Position.Z), 2.2f, 16f);
                    src.pitch = .99f + (p.Look % 3) * .01f;
                    src.PlayOneShot(clip, (laugh ? .32f : .44f) * hearScale);
                    st.NextVoiceAt = now + clip.length + 1.8f + LivingRand01() * 3.0f;
                }

                // 3) Tourists taking photos
                if (p.Act == CityLife.Act.View && kind == TownPeople.Kind.Text && d2 < StepRange2 && now >= st.NextShutterAt)
                {
                    var src = NextLivingSource(new Vector3((float)p.Position.X, py + 1.50f, (float)p.Position.Z), 1.5f, 12f);
                    src.pitch = .96f + LivingRand01() * .08f;
                    src.PlayOneShot(GetDetailClip(LivingAudioClips.DetailKind.CameraShutter, p.Look & 3), .18f * hearScale);
                    st.NextShutterAt = now + 5.5f + LivingRand01() * 8.0f;
                }

                // 4) Cyclists riding past
                if (p.Bike != null && p.Bike.On && speed > .9 && d2 < RunRange2 && now >= st.NextBikeAt)
                {
                    var src = NextLivingSource(new Vector3((float)p.Position.X, py + .45f, (float)p.Position.Z), 2.0f, 16f);
                    src.pitch = Mathf.Lerp(.85f, 1.22f, Mathf.Clamp01((float)(speed / 5.5)));
                    src.PlayOneShot(GetDetailClip(LivingAudioClips.DetailKind.BikeCoast, p.Look & 3), .20f * hearScale);
                    st.NextBikeAt = now + 1.15f + LivingRand01() * .9f;
                }

                // 5) Real recorded citizen walking footsteps & Park runners (steps + real breathing)
                if (p.Bike == null && speed > .35)
                {
                    bool running = p.Runner && speed > 1.75;
                    double range2 = running ? RunRange2 : StepRange2;
                    if (d2 < range2)
                    {
                        int tread = (int)Math.Floor(p.Stride * 2.0 + .04);
                        if (tread != st.LastTread)
                        {
                            st.LastTread = tread;
                            var surf = CitizenSurfaceAt(p);
                            bool dress = !running && CityLooks.Suit(p.Look);
                            int stepWet = p.Within ? 0 : wetBucket;
                            var stepClip = GetCitizenStepClip(surf, running, dress, Math.Abs(p.Look + tread) % 6, stepWet);
                            var src = NextLivingSource(new Vector3((float)p.Position.X, py + .08f, (float)p.Position.Z), 1.6f, running ? 17f : 12.5f);
                            src.pitch = .94f + (p.Look % 5) * .028f;
                            float gain = (running ? .36f : dress ? .24f : .20f) * hearScale;
                            src.PlayOneShot(stepClip, gain);

                            if (running && ++st.RunBreaths % 3 == 0)
                            {
                                var breathSrc = NextLivingSource(new Vector3((float)p.Position.X, py + 1.58f, (float)p.Position.Z), 1.5f, 13f);
                                breathSrc.pitch = woman ? 1.06f : .96f;
                                breathSrc.PlayOneShot(GetJoggerBreathClip(woman, Math.Abs(p.Look + st.RunBreaths) % 4), .24f * hearScale);
                            }
                        }
                    }
                }
            }

            citizenPruneTimer -= dt;
            if (citizenPruneTimer <= 0f)
            {
                citizenPruneTimer = 4.0f;
                staleCitizens.Clear();
                foreach (var kv in citizenAudio)
                    if (now - kv.Value.LastSeenAt > 6.0f) staleCitizens.Add(kv.Key);
                for (int i = 0; i < staleCitizens.Count; i++) citizenAudio.Remove(staleCitizens[i]);
            }

            return sameSpaceCount;
        }

        private FootSound.Surface CitizenSurfaceAt(CityLife.Person p)
        {
            if (p.Within) return FootSound.Surface.Tile;
            var block = SpatialCity.BlockAt(p.Position.X, p.Position.Z);
            if (block != null && (block.Use == SpatialCity.District.Park || block.Use == SpatialCity.District.Garden))
            {
                if (SpatialCity.Curb(p.Position.X, p.Position.Z, out _, out _) < -block.Walk)
                    return FootSound.Surface.Grass;
            }
            if (SpatialCityHill.Here && SpatialCityHill.Rise(p.Position.X, p.Position.Z) > 6)
                return FootSound.Surface.Grass;
            return FootSound.Surface.Asphalt;
        }

        // ---- Crowd-Aware Electronic / Mechanical Location Detail Accents ----

        private void StepPlaceDetailAudio(float dt, TrafficVector at, float listenerY, float exterior)
        {
            detailTimer -= dt;
            if (detailTimer > 0f) return;

            var zone = ClassifyPlaceZone(at, out _);
            // Quiet empty places trigger far fewer shop/gate/shutter accents
            if (smoothedCrowd < .08f) { detailTimer = 3.5f; return; }

            LivingAudioClips.DetailKind? pick = null;
            float gain = .15f;
            float crowdPace = Mathf.Lerp(1.6f, 0.75f, smoothedCrowd);
            float nextMin = 4.2f * crowdPace, nextMax = 9.0f * crowdPace;

            switch (zone)
            {
                case PlaceZoneKind.Shop:
                    pick = LivingAudioClips.DetailKind.ScannerBeep;
                    gain = .13f;
                    break;
                case PlaceZoneKind.MetroStation:
                    pick = LivingAudioClips.DetailKind.SubwayGate;
                    gain = .14f;
                    break;
                case PlaceZoneKind.Tourist:
                    if (OnFoot && LivingRand01() < .5f)
                    {
                        pick = LivingAudioClips.DetailKind.CameraShutter;
                        gain = .14f * exterior;
                    }
                    break;
            }

            detailTimer = nextMin + LivingRand01() * (nextMax - nextMin);
            if (!pick.HasValue) return;

            float angle = LivingRand01() * Mathf.PI * 2f;
            float dist = 3.5f + LivingRand01() * 5.5f;
            var pos = new Vector3((float)at.X + Mathf.Cos(angle) * dist, listenerY + 1.15f, (float)at.Z + Mathf.Sin(angle) * dist);
            var src = NextLivingSource(pos, 2.0f, 16f, .88f);
            src.pitch = .95f + LivingRand01() * .10f;
            src.PlayOneShot(GetDetailClip(pick.Value, (int)(LivingRand01() * 4f) & 3), gain);
        }

        // ---- Korean Crosswalk Acoustic Signals & Airport Jet Flyover ----

        private void StepCrosswalkAudio(float dt, TrafficVector at, float exterior)
        {
            if (cityLife == null) return;
            crosswalkCooldown -= dt;
            if (crosswalkCooldown > 0) return;
            SpatialCity.Crossing best = null; double bestD2 = 34 * 34;
            foreach (var c in SpatialCity.Crossings)
            {
                if (!c.Signalled) continue;
                double dx = c.X - at.X, dz = c.Z - at.Z, d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; best = c; }
            }
            if (best == null) { crosswalkCooldown = .35f; return; }
            var ns = cityLife.WalkSignal(best, true);
            var ew = cityLife.WalkSignal(best, false);
            bool nsActive = ns == CityLife.Walk.Go || ns == CityLife.Walk.Blink;
            bool ewActive = ew == CityLife.Walk.Go || ew == CityLife.Walk.Blink;
            if (!nsActive && !ewActive) { crosswalkCooldown = .25f; return; }
            bool useNs = nsActive;
            bool blink = useNs ? ns == CityLife.Walk.Blink : ew == CityLife.Walk.Blink;
            if (crosswalkVoice == null)
            {
                var g = new GameObject("CrosswalkSignal"); g.transform.SetParent(transform, false);
                crosswalkVoice = g.AddComponent<AudioSource>(); crosswalkVoice.playOnAwake = false;
                crosswalkVoice.spatialBlend = .92f; crosswalkVoice.dopplerLevel = 0; crosswalkVoice.minDistance = 3.5f; crosswalkVoice.maxDistance = 36f;
                crosswalkVoice.rolloffMode = AudioRolloffMode.Logarithmic; crosswalkVoice.spread = 22f;
            }
            float sx = (float)(best.X + (at.X >= best.X ? best.HalfX + 1.4 : -best.HalfX - 1.4));
            float sz = (float)(best.Z + (at.Z >= best.Z ? best.HalfZ + 1.4 : -best.HalfZ - 1.4));
            crosswalkVoice.transform.position = new Vector3(sx, 2.4f, sz);
            if (useNs)
            {
                if (birdWalkClip == null) birdWalkClip = MakeBirdWalkClip();
                crosswalkVoice.PlayOneShot(birdWalkClip, .26f * exterior);
            }
            else
            {
                if (cricketWalkClip == null) cricketWalkClip = MakeCricketWalkClip();
                crosswalkVoice.PlayOneShot(cricketWalkClip, .22f * exterior);
            }
            crosswalkCooldown = blink ? 1.05f : 1.85f;
        }

        private void StepAirportJetAudio(float dt, TrafficVector at, float exterior)
        {
            if (at.X > -3600)
            {
                if (jetVoice != null && jetVoice.isPlaying) jetVoice.Stop();
                jetAge = -1f; return;
            }
            if (jetAge >= 0)
            {
                jetAge += dt;
                if (jetAge >= JetDuration || jetVoice == null) { jetAge = -1f; jetTimer = 42f + ((int)(Time.unscaledTime * 13) % 32); return; }
                float u = jetAge / JetDuration;
                float z = (float)at.Z + jetDir * (u - .5f) * 900f;
                float x = (float)OuterLand.RunwayX;
                float y = 85f + Mathf.Abs(u - .5f) * 110f;
                jetVoice.transform.position = new Vector3(x, y, z);
                jetVoice.pitch = Mathf.Lerp(1.16f, .82f, u);
                jetVoice.volume = .46f * exterior * Mathf.Sin(Mathf.PI * u);
                return;
            }
            jetTimer -= dt;
            if (jetTimer > 0) return;
            if (jetVoice == null)
            {
                var g = new GameObject("AirportJet"); g.transform.SetParent(transform, false);
                jetVoice = g.AddComponent<AudioSource>(); jetVoice.playOnAwake = false; jetVoice.loop = false;
                jetVoice.spatialBlend = .86f; jetVoice.dopplerLevel = .25f; jetVoice.minDistance = 75f; jetVoice.maxDistance = 1200f;
                jetVoice.rolloffMode = AudioRolloffMode.Logarithmic; jetVoice.spread = 40f;
                jetFlyClip = MakeJetFlyClip(); jetVoice.clip = jetFlyClip;
            }
            jetDir = -jetDir; jetAge = 0f;
            jetVoice.transform.position = new Vector3((float)OuterLand.RunwayX, 140f, (float)at.Z - jetDir * 450f);
            jetVoice.volume = .01f; jetVoice.pitch = 1.16f; jetVoice.Play();
        }

        private void ReleaseCityAudio()
        {
            if (ambQuietA != null) Destroy(ambQuietA.gameObject);
            if (ambQuietB != null) Destroy(ambQuietB.gameObject);
            if (ambCrowdA != null) Destroy(ambCrowdA.gameObject);
            if (ambCrowdB != null) Destroy(ambCrowdB.gameObject);
            if (ambFountain != null) Destroy(ambFountain.gameObject);
            ambQuietA = ambQuietB = ambCrowdA = ambCrowdB = ambFountain = null;
            ambCrowdLpA = ambCrowdLpB = null;
            ambQuietKey = ambCrowdKey = "";
            smoothedCrowd = 0f;
            realAudioCache.Clear();

            if (livingPool != null)
            {
                for (int i = 0; i < livingPool.Length; i++)
                    if (livingPool[i] != null) Destroy(livingPool[i].gameObject);
                livingPool = null;
            }
            foreach (var clip in livingClips.Values)
                if (clip != null) Destroy(clip);
            livingClips.Clear();
            citizenAudio.Clear();
            staleCitizens.Clear();

            if (crosswalkVoice != null) Destroy(crosswalkVoice.gameObject);
            if (jetVoice != null) Destroy(jetVoice.gameObject);
            crosswalkVoice = jetVoice = null;
            if (birdWalkClip != null) Destroy(birdWalkClip);
            if (cricketWalkClip != null) Destroy(cricketWalkClip);
            if (jetFlyClip != null) Destroy(jetFlyClip);
            birdWalkClip = cricketWalkClip = jetFlyClip = null;
            jetAge = -1f;
        }

        // Korean N-S pedestrian signal: crisp two-note bird chirp ("ppi-ppippi").
        private static AudioClip MakeBirdWalkClip()
        {
            const int rate = 22050, len = (int)(rate * .42f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                double t = i / (double)rate, v = 0;
                if (t < .14) { double u = t / .14, f = 2650 + 700 * Math.Sin(Math.PI * u); v = Math.Sin(2 * Math.PI * f * t) * Math.Sin(Math.PI * u) * .55; }
                else if (t > .18 && t < .38) { double u = (t - .18) / .20, f = 2950 + 520 * Math.Sin(Math.PI * u * 2); v = Math.Sin(2 * Math.PI * f * (t - .18)) * Math.Sin(Math.PI * u) * .62; }
                data[i] = (float)v;
            }
            var clip = AudioClip.Create("CrosswalkBird", len, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        // Korean E-W pedestrian signal: bright cricket trill ("jjireureu").
        private static AudioClip MakeCricketWalkClip()
        {
            const int rate = 22050, len = (int)(rate * .46f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                double t = i / (double)rate, env = Math.Sin(Math.PI * Math.Min(1, t / .46));
                double pulse = .5 + .5 * Math.Sin(2 * Math.PI * 28 * t);
                double tone = Math.Sin(2 * Math.PI * 4150 * t) * .65 + Math.Sin(2 * Math.PI * 8300 * t) * .20;
                data[i] = (float)(tone * pulse * env * .45);
            }
            var clip = AudioClip.Create("CrosswalkCricket", len, 1, rate, false); clip.SetData(data, 0); return clip;
        }

        // Procedural jet airliner pass-by (broadband roar + turbine whine).
        private static AudioClip MakeJetFlyClip()
        {
            const int rate = 22050, len = (int)(rate * JetDuration);
            var data = new float[len];
            var rng = new System.Random(909);
            double lp1 = 0, lp2 = 0, phase = 0;
            for (int i = 0; i < len; i++)
            {
                double u = i / (double)len, n = rng.NextDouble() * 2 - 1;
                lp1 += (n - lp1) * .045; lp2 += (lp1 - lp2) * .035;
                double f = 1650 - 380 * u; phase += 2 * Math.PI * f / rate;
                double roar = lp2 * 2.6 + (lp1 - lp2) * 1.1 + Math.Sin(phase) * .035;
                double env = Math.Sin(Math.PI * u);
                data[i] = (float)Math.Tanh(roar * env * .9);
            }
            var clip = AudioClip.Create("AirportJetFly", len, 1, rate, false); clip.SetData(data, 0); return clip;
        }
    }
}
#endif
