using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Automated verification for realistic footsteps, continuous place ambience, and living citizen SFX.
    public static class LivingAudioChecks
    {
        private const int Rate = 48000;

        private static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Living audio check failed: " + message);
        }

        private static double Rms(float[] pcm)
        {
            double sum = 0;
            for (int i = 0; i < pcm.Length; i++)
            {
                float v = pcm[i];
                Require(!float.IsNaN(v) && !float.IsInfinity(v) && Math.Abs(v) <= 1.0f, "Sample out of range: " + v);
                sum += (double)v * v;
            }
            return Math.Sqrt(sum / Math.Max(1, pcm.Length));
        }

        private static double PlayAmbience(CityAmbienceSynth.State state, double seconds = 0.8)
        {
            var synth = new CityAmbienceSynth(Rate);
            synth.Set(state);
            var block = new float[512 * 2];
            int settleBlocks = (int)(0.45 * Rate / 512);
            for (int i = 0; i < settleBlocks; i++) synth.Fill(block, 2);

            double sum = 0;
            int totalSamples = 0;
            int measureBlocks = (int)(seconds * Rate / 512);
            for (int b = 0; b < measureBlocks; b++)
            {
                synth.Fill(block, 2);
                for (int i = 0; i < block.Length; i++)
                {
                    float v = block[i];
                    Require(!float.IsNaN(v) && !float.IsInfinity(v) && Math.Abs(v) <= 1.0f, "Ambience sample out of range");
                    sum += (double)v * v;
                    totalSamples++;
                }
            }
            return Math.Sqrt(sum / Math.Max(1, totalSamples));
        }

        [MenuItem("VectorLab/Checks/Living Audio Checks")]
        public static void Run()
        {
            // 1. Realistic player footsteps across all surfaces, gaits, wetness, and resonance
            foreach (FootSound.Surface surf in Enum.GetValues(typeof(FootSound.Surface)))
            {
                double walkRms = Rms(FootSound.CreateStep(surf, FootSound.Gait.Walk, 0, true, 0f, false));
                double runRms = Rms(FootSound.CreateStep(surf, FootSound.Gait.Run, 0, false, 0f, false));
                double landRms = Rms(FootSound.CreateStep(surf, FootSound.Gait.Land, 1, true, 0f, false));
                double scuffRms = Rms(FootSound.CreateStep(surf, FootSound.Gait.Scuff, 2, false, 0f, false));
                double wetRms = Rms(FootSound.CreateStep(surf, FootSound.Gait.Walk, 0, true, 1f, false));
                var resClip = FootSound.CreateStep(surf, FootSound.Gait.Walk, 0, true, 0f, true);
                double resRms = Rms(resClip);

                Require(walkRms > 0.01, surf + " walk silent");
                Require(runRms > 0.015, surf + " run silent");
                Require(landRms > 0.02, surf + " land silent");
                Require(scuffRms > 0.008, surf + " scuff silent");
                Require(wetRms > 0.012, surf + " wet walk silent");
                Require(resRms > 0.01 && resClip.Length > FootSound.Rate * 0.42, surf + " resonant clip invalid");
            }
            Require(Rms(FootSound.CreateBreath(0, false)) > 0.005, "Light breath silent");
            Require(Rms(FootSound.CreateBreath(1, true)) > 0.008, "Heavy breath silent");

            // 2. Continuous place ambience across all Seoul zones
            var zones = new (string Name, CityAmbienceSynth.State State)[]
            {
                ("MetroTrain", new CityAmbienceSynth.State { Active = true, Gain = 1, MetroTrain = 1, Crowd = .7 }),
                ("MetroStation", new CityAmbienceSynth.State { Active = true, Gain = 1, MetroStation = 1, Crowd = .8 }),
                ("Restaurant", new CityAmbienceSynth.State { Active = true, Gain = 1, Restaurant = 1, Crowd = .7 }),
                ("Cafe", new CityAmbienceSynth.State { Active = true, Gain = 1, Cafe = 1, Crowd = .5 }),
                ("Shop", new CityAmbienceSynth.State { Active = true, Gain = 1, Shop = 1, Crowd = .5 }),
                ("Tourist", new CityAmbienceSynth.State { Active = true, Gain = 1, Tourist = 1, Fountain = .7, Crowd = .8 }),
                ("Sidewalk", new CityAmbienceSynth.State { Active = true, Gain = 1, Sidewalk = 1, Crowd = .6 }),
                ("ParkDay", new CityAmbienceSynth.State { Active = true, Gain = 1, Park = 1, Night = 0, Rain = 0 }),
                ("ParkNight", new CityAmbienceSynth.State { Active = true, Gain = 1, Park = 1, Night = 1, Rain = 0 }),
                ("HighWind", new CityAmbienceSynth.State { Active = true, Gain = 1, Tourist = .7, HighWind = .85 })
            };
            foreach (var z in zones)
            {
                double rms = PlayAmbience(z.State);
                Require(rms > 0.002 && rms < 0.55, FormattableString.Invariant($"{z.Name} RMS {rms:F4} out of expected range"));
            }

            // Silence when deactivated
            var silentSynth = new CityAmbienceSynth(Rate);
            silentSynth.Set(new CityAmbienceSynth.State { Active = true, Gain = 1, Restaurant = 1, Crowd = 1 });
            var buf = new float[512 * 2];
            for (int i = 0; i < 30; i++) silentSynth.Fill(buf, 2);
            silentSynth.Set(default);
            for (int i = 0; i < 120; i++) silentSynth.Fill(buf, 2);
            Require(Rms(buf) < 1e-4, "Ambience did not fade cleanly to silence");

            // 3. Living citizen voices, footsteps, jogger breaths, and everyday location details
            foreach (bool woman in new[] { false, true })
            {
                Require(Rms(LivingAudioClips.CreateVoicePhrase(woman, 0, phoneCall: true)) > 0.02, "Phone phrase silent");
                Require(Rms(LivingAudioClips.CreateVoicePhrase(woman, 1, phoneCall: false)) > 0.02, "Chat phrase silent");
                Require(Rms(LivingAudioClips.CreateVoicePhrase(woman, 2, phoneCall: false, laugh: true)) > 0.02, "Laugh phrase silent");
                Require(Rms(LivingAudioClips.CreateJoggerBreath(woman, 0)) > 0.004, "Jogger breath silent");
            }
            Require(Rms(LivingAudioClips.CreateCitizenStep(FootSound.Surface.Asphalt, false, true, 0, 0f)) > 0.01, "Citizen dress step silent");
            Require(Rms(LivingAudioClips.CreateCitizenStep(FootSound.Surface.Grass, true, false, 1, 0f)) > 0.01, "Park runner step silent");

            foreach (LivingAudioClips.DetailKind kind in Enum.GetValues(typeof(LivingAudioClips.DetailKind)))
            {
                double rms = Rms(LivingAudioClips.CreateDetail(kind, 0));
                Require(rms > 0.005, "Detail clip silent: " + kind);
            }

            // 4. Verify real recorded CC0/PD OGG ambience, steps, and diverse Korean TTS voice resources load cleanly
            foreach (string amb in new[] { "metro_train", "metro_station", "metro_station_quiet", "restaurant", "cafe", "shop", "indoor_quiet", "tourist", "fountain", "sidewalk", "outdoor_quiet", "park_day", "park_night" })
                Require(Resources.Load<AudioClip>("LivingAudio/Ambience/" + amb) != null, "Missing real ambience clip: " + amb);
            foreach (string step in new[] { "asphalt_walk_0", "asphalt_run_0", "tile_walk_0", "wood_walk_0", "grass_walk_0", "grass_run_0", "metal_walk_0", "wet_walk_0", "heels_walk_0", "breath_0" })
                Require(Resources.Load<AudioClip>("LivingAudio/Steps/" + step) != null, "Missing real step clip: " + step);
            foreach (string v in new[] { "phone_m_0", "phone_m_5", "phone_w_0", "phone_w_5", "street_m_0", "street_w_1", "dining_m_0", "dining_w_1", "park_m_0", "park_w_1", "spot_m_0", "spot_w_1", "laugh_0" })
                Require(Resources.Load<AudioClip>("LivingAudio/Voices/" + v) != null, "Missing Korean voice clip: " + v);

            Debug.Log("VECTOR LAB LIVING AUDIO CHECKS | ALL PASSED");
        }
    }
}
