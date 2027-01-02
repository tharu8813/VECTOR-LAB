using System;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#endif

namespace VectorLab.Research
{
    // Continuous procedural stereo ambience synthesizer for Seoul's everyday places:
    // subway trains, subway stations, restaurants, cafes, shops/marts, tourist landmarks/plazas,
    // sidewalks, and parks (foliage wind, birds, crickets, fountains).
    // Zero per-frame heap allocations; runs safely on the audio thread.
    public sealed class CityAmbienceSynth
    {
        public struct State
        {
            public bool Active;
            public double Gain;
            public double MetroTrain;
            public double MetroStation;
            public double Restaurant;
            public double Cafe;
            public double Shop;
            public double Tourist;
            public double Fountain;
            public double Sidewalk;
            public double Park;
            public double HighWind;
            public double Night;
            public double Rain;
            public double Crowd;
        }

        private readonly double rate;
        private readonly object gate = new object();
        private State target;
        private uint seed = 0x5c3a19u;

        // Smoothed parameters
        private double level, gain, metroTrain, metroStation, restaurant, cafe, shop, tourist, fountain, sidewalk, park, highWind, night, rain, crowd;

        // Shared noise & LFO filters
        private double gust, gustTo, sway, swayTo;
        private double lpL, lpR, midL, midR, hiL, hiR;
        private double leafL, leafR, waterL, waterR, sizzleL, sizzleR;
        private double hvacPhase, escPhase, windL, windR, windB_L, windB_R;

        // 8-voice stereo formant murmur bank (distant human chatter without intelligible words)
        private const int Voices = 8;
        private readonly double[] vPhase = new double[Voices];
        private readonly double[] vPitch = { 116, 204, 134, 224, 148, 192, 126, 214 };
        private readonly double[] vGoal = new double[Voices];
        private readonly double[] vAmp = new double[Voices];
        private readonly double[] vNext = new double[Voices];
        private readonly double[] vPan = { -0.78, -0.52, -0.28, -0.08, 0.12, 0.34, 0.58, 0.80 };
        private double mLowL, mBandL, mLow2L, mBand2L, mLowR, mBandR, mLow2R, mBand2R;

        // Short stereo cavern delay lines for subway station / hall ambience
        private readonly float[] hallL, hallR;
        private int hallAtL, hallAtR;
        private double hallLpL, hallLpR;

        // Park birds & night crickets
        private double birdTimer = 1.4, birdAge = 9, birdDur = .35, birdPitch = 2800, birdPan;
        private int birdKind;
        private double cricketTimer = .8, cricketPhase, cricketLfo, cricketPan = .4;

        private int slow;

        public CityAmbienceSynth(int sampleRate)
        {
            if (sampleRate < 8000) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            rate = sampleRate;
            hallL = new float[Math.Max(64, (int)(rate * .043))];
            hallR = new float[Math.Max(64, (int)(rate * .057))];
            for (int i = 0; i < Voices; i++) vNext[i] = .05 + i * .07;
        }

        private static double Unit(double x) => double.IsNaN(x) ? 0 : x < 0 ? 0 : x > 1 ? 1 : x;

        public void Set(State state)
        {
            state.Gain = Unit(state.Gain);
            state.MetroTrain = Unit(state.MetroTrain);
            state.MetroStation = Unit(state.MetroStation);
            state.Restaurant = Unit(state.Restaurant);
            state.Cafe = Unit(state.Cafe);
            state.Shop = Unit(state.Shop);
            state.Tourist = Unit(state.Tourist);
            state.Fountain = Unit(state.Fountain);
            state.Sidewalk = Unit(state.Sidewalk);
            state.Park = Unit(state.Park);
            state.HighWind = Unit(state.HighWind);
            state.Night = Unit(state.Night);
            state.Rain = Unit(state.Rain);
            state.Crowd = Unit(state.Crowd);
            lock (gate) target = state;
        }

        private double Noise()
        {
            unchecked { seed = 1664525u * seed + 1013904223u; }
            return (seed >> 8) / 8388607.5 - 1.0;
        }

        private double Band(ref double low, ref double band, double input, double hz, double damp)
        {
            double f = 2.0 * Math.Sin(Math.PI * Math.Min(.24, hz / rate));
            low += f * band;
            band += f * (input - low - damp * band);
            return band;
        }

        public void Fill(float[] data, int channels)
        {
            State to;
            lock (gate) to = target;
            if (channels < 1) return;
            if (!to.Active && level < 1e-4)
            {
                level = 0;
                Array.Clear(data, 0, data.Length);
                return;
            }

            int frames = data.Length / channels;
            double smooth = 1.0 - Math.Exp(-1.0 / (.22 * rate));
            double fast = 1.0 - Math.Exp(-1.0 / (.06 * rate));
            double invRate = 1.0 / rate;
            double cLow = 1.0 - Math.Exp(-2.0 * Math.PI * 190.0 * invRate);
            double cMid = 1.0 - Math.Exp(-2.0 * Math.PI * 950.0 * invRate);
            double cHi = 1.0 - Math.Exp(-2.0 * Math.PI * 3600.0 * invRate);
            double cLeaf = 1.0 - Math.Exp(-2.0 * Math.PI * 2400.0 * invRate);
            double cWater = 1.0 - Math.Exp(-2.0 * Math.PI * 1700.0 * invRate);
            double cSizzle = 1.0 - Math.Exp(-2.0 * Math.PI * 5200.0 * invRate);

            for (int i = 0; i < frames; i++)
            {
                level += ((to.Active ? 1.0 : 0.0) - level) * fast;
                gain += (to.Gain - gain) * fast;
                metroTrain += (to.MetroTrain - metroTrain) * smooth;
                metroStation += (to.MetroStation - metroStation) * smooth;
                restaurant += (to.Restaurant - restaurant) * smooth;
                cafe += (to.Cafe - cafe) * smooth;
                shop += (to.Shop - shop) * smooth;
                tourist += (to.Tourist - tourist) * smooth;
                fountain += (to.Fountain - fountain) * smooth;
                sidewalk += (to.Sidewalk - sidewalk) * smooth;
                park += (to.Park - park) * smooth;
                highWind += (to.HighWind - highWind) * smooth;
                night += (to.Night - night) * smooth;
                rain += (to.Rain - rain) * smooth;
                crowd += (to.Crowd - crowd) * smooth;

                if (slow-- <= 0)
                {
                    slow = 31;
                    if (Noise() > .985) gustTo = Noise();
                    gust += (gustTo - gust) * .012;
                    if (Noise() > .99) swayTo = Noise();
                    sway += (swayTo - sway) * .008;
                }

                double nL = Noise(), nR = Noise();
                lpL += (nL - lpL) * cLow; lpR += (nR - lpR) * cLow;
                midL += (nL - midL) * cMid; midR += (nR - midR) * cMid;
                hiL += (nL - hiL) * cHi; hiR += (nR - hiR) * cHi;

                double outL = 0, outR = 0;
                double day = 1.0 - .52 * night;
                double crowdLift = .45 + .55 * crowd;

                // ---- 1. Multi-voice human chatter murmur (restaurants, cafes, metro, tourist plazas, shops, sidewalks) ----
                double murmurLevel =
                    restaurant * .42 * crowdLift +
                    cafe * .24 * crowdLift +
                    metroStation * .30 * (.55 + .45 * crowd) +
                    metroTrain * .18 * (.6 + .4 * crowd) +
                    tourist * .34 * day * crowdLift +
                    shop * .14 * crowdLift +
                    sidewalk * .15 * day * crowd;

                if (murmurLevel > .003)
                {
                    double rawL = 0, rawR = 0;
                    for (int v = 0; v < Voices; v++)
                    {
                        vNext[v] -= invRate;
                        if (vNext[v] <= 0)
                        {
                            double r = Math.Abs(Noise());
                            bool pause = Noise() < -.28;
                            vNext[v] = pause ? .25 + .65 * r : .09 + .18 * r;
                            vGoal[v] = pause ? 0 : .32 + .68 * r;
                            double baseHz = (v & 1) == 0 ? 124.0 : 206.0;
                            vPitch[v] += (baseHz * (1.0 + .18 * Noise()) - vPitch[v]) * .42;
                        }
                        vAmp[v] += (vGoal[v] - vAmp[v]) * (18.0 * invRate);
                        vPhase[v] += vPitch[v] * invRate;
                        if (vPhase[v] >= 1.0) vPhase[v] -= 1.0;
                        // Soft glottal pulse + breathiness
                        double p = vPhase[v];
                        double glottal = (p < .35 ? Math.Sin(Math.PI * p / .35) : -.25 * Math.Sin(Math.PI * (p - .35) / .65)) + nL * .18;
                        double sig = glottal * vAmp[v];
                        double pan = vPan[v];
                        rawL += sig * (.5 - .42 * pan);
                        rawR += sig * (.5 + .42 * pan);
                    }
                    double f1 = 520.0 + 90.0 * sway;
                    double f2 = 1420.0 + 180.0 * gust;
                    double mL = Band(ref mLowL, ref mBandL, rawL, f1, .48) * .62 + Band(ref mLow2L, ref mBand2L, rawL, f2, .55) * .32;
                    double mR = Band(ref mLowR, ref mBandR, rawR, f1, .48) * .62 + Band(ref mLow2R, ref mBand2R, rawR, f2, .55) * .32;
                    outL += mL * murmurLevel * .13;
                    outR += mR * murmurLevel * .13;
                }

                // ---- 2. Restaurants & Cafes (warm room tone, kitchen hood & gentle cooking sizzle) ----
                if (restaurant + cafe > .003)
                {
                    double warm = restaurant * .85 + cafe * .65;
                    // Cozy low-mid indoor room presence
                    outL += (lpL * .055 + (midL - lpL) * .028) * warm;
                    outR += (lpR * .055 + (midR - lpR) * .028) * warm;
                    if (restaurant > .003)
                    {
                        sizzleL += (nL - sizzleL) * cSizzle;
                        sizzleR += (nR - sizzleR) * cSizzle;
                        double crackL = (nL - sizzleL) * (.65 + .35 * Math.Sin(sway * 5.0 + gust * 3.0));
                        double crackR = (nR - sizzleR) * (.65 + .35 * Math.Cos(sway * 4.5 - gust * 3.0));
                        outL += crackL * restaurant * .022;
                        outR += crackR * restaurant * .022;
                    }
                }

                // ---- 3. Shops / Convenience Stores / Marts (cooler/fridge compressor hum + indoor AC) ----
                if (shop > .003 || cafe > .003 || metroStation > .003 || metroTrain > .003)
                {
                    hvacPhase += 60.0 * invRate;
                    if (hvacPhase >= 1.0) hvacPhase -= 1.0;
                    double hum60 = Math.Sin(2.0 * Math.PI * hvacPhase) * .45 + Math.Sin(4.0 * Math.PI * hvacPhase) * .38 + Math.Sin(6.0 * Math.PI * hvacPhase) * .12;

                    if (shop > .003)
                    {
                        double airL = (midL - lpL) * .038 + lpL * .042;
                        double airR = (midR - lpR) * .038 + lpR * .042;
                        outL += (airL + hum60 * .014) * shop;
                        outR += (airR + hum60 * .014) * shop;
                    }
                    if (metroTrain > .003)
                    {
                        // Soft cabin ventilation diffuser & enclosed car room tone
                        double cabL = (midL - lpL) * .032 + (hiL - midL) * .012;
                        double cabR = (midR - lpR) * .032 + (hiR - midR) * .012;
                        outL += (cabL + hum60 * .006) * metroTrain;
                        outR += (cabR + hum60 * .006) * metroTrain;
                    }
                }

                // ---- 4. Subway Station Concourse (escalator mechanical whir + underground tunnel draft) ----
                if (metroStation > .003)
                {
                    escPhase += 48.0 * invRate;
                    if (escPhase >= 1.0) escPhase -= 1.0;
                    double esc = Math.Sin(2.0 * Math.PI * escPhase) * .30 + Math.Sin(4.0 * Math.PI * escPhase) * .22 + Math.Sin(12.0 * Math.PI * escPhase) * .06;
                    double draft = .78 + .22 * gust;
                    outL += (lpL * .085 * draft + (midL - lpL) * .030 + esc * .012) * metroStation;
                    outR += (lpR * .085 * draft + (midR - lpR) * .030 + esc * .012) * metroStation;
                }

                // ---- 5. Fountain / Park Pond Water ----
                if (fountain > .003)
                {
                    waterL += (nL - waterL) * cWater;
                    waterR += (nR - waterR) * cWater;
                    double swellW = .82 + .22 * sway;
                    double wL = ((midL - lpL) * .075 + (hiL - waterL) * .042) * swellW;
                    double wR = ((midR - lpR) * .075 + (hiR - waterR) * .042) * swellW;
                    outL += wL * fountain;
                    outR += wR * fountain;
                }

                // ---- 6. Sidewalk & Tourist Open-Air Street Life ----
                if (sidewalk + tourist > .003)
                {
                    double open = (sidewalk * .8 + tourist * .95) * (.75 + .25 * day);
                    double air = .80 + .24 * gust;
                    outL += (lpL * .055 + (midL - lpL) * .026) * open * air;
                    outR += (lpR * .055 + (midR - lpR) * .026) * open * air;
                }

                // ---- 7. Park Foliage Wind, Daytime Birds & Evening/Night Crickets ----
                if (park > .003)
                {
                    leafL += (nL - leafL) * cLeaf;
                    leafR += (nR - leafR) * cLeaf;
                    double breeze = .55 + .55 * (.5 + .5 * gust);
                    // Rustling leaves in stereo
                    outL += ((leafL - lpL) * .055 + (hiL - leafL) * .022) * park * breeze;
                    outR += ((leafR - lpR) * .055 + (hiR - leafR) * .022) * park * breeze;

                    double dry = Math.Max(0.0, 1.0 - rain * 2.2);
                    // Daytime park birds (sparrow chirps, magpie warble, pigeon coo)
                    double birdAmt = park * (1.0 - night) * dry;
                    if (birdAmt > .08)
                    {
                        birdTimer -= invRate;
                        if (birdTimer <= 0)
                        {
                            double r = Math.Abs(Noise());
                            birdTimer = 1.6 + r * 3.8;
                            birdAge = 0;
                            birdKind = (int)(Math.Abs(Noise()) * 3.0) % 3;
                            birdDur = birdKind == 2 ? .52 : .28 + .12 * r;
                            birdPitch = birdKind == 0 ? 2950 + r * 1100 : birdKind == 1 ? 2100 + r * 700 : 540 + r * 90;
                            birdPan = Noise() * .82;
                        }
                        if (birdAge < birdDur)
                        {
                            birdAge += invRate;
                            double u = birdAge / birdDur;
                            double bSig = 0;
                            if (birdKind == 0)
                            {
                                // Crisp sparrow double-chirp
                                double pulse = Math.Sin(Math.PI * ((u * 2.0) % 1.0));
                                double f = birdPitch * (1.0 + .22 * Math.Sin(Math.PI * u * 4.0));
                                bSig = Math.Sin(2.0 * Math.PI * f * birdAge) * pulse * Math.Sin(Math.PI * u) * .020;
                            }
                            else if (birdKind == 1)
                            {
                                // Melodic park bird warble
                                double f = birdPitch * (1.0 + .16 * Math.Sin(2.0 * Math.PI * 14.0 * birdAge));
                                bSig = (Math.Sin(2.0 * Math.PI * f * birdAge) + .25 * Math.Sin(4.0 * Math.PI * f * birdAge)) * Math.Sin(Math.PI * u) * .016;
                            }
                            else
                            {
                                // Soft pigeon coo
                                double f = birdPitch * (1.0 - .12 * u + .04 * Math.Sin(2.0 * Math.PI * 22.0 * birdAge));
                                bSig = Math.Sin(2.0 * Math.PI * f * birdAge) * Math.Sin(Math.PI * u) * .014;
                            }
                            outL += bSig * birdAmt * (.5 - .44 * birdPan);
                            outR += bSig * birdAmt * (.5 + .44 * birdPan);
                        }
                    }

                    // Evening / night crickets in parks
                    double cricketAmt = park * night * dry;
                    if (cricketAmt > .12)
                    {
                        cricketTimer -= invRate;
                        if (cricketTimer <= 0)
                        {
                            cricketTimer = 2.4 + Math.Abs(Noise()) * 4.0;
                            cricketPan = Noise() * .85;
                        }
                        cricketPhase += 4220.0 * invRate;
                        if (cricketPhase >= 1.0) cricketPhase -= 1.0;
                        cricketLfo += 24.0 * invRate;
                        if (cricketLfo >= 1.0) cricketLfo -= 1.0;
                        double gateC = Math.Sin(2.0 * Math.PI * (cricketTimer * .65)) > -.15 ? 1.0 : 0.0;
                        double trill = Math.Pow(.5 + .5 * Math.Sin(2.0 * Math.PI * cricketLfo), 2.0);
                        double cSig = Math.Sin(2.0 * Math.PI * cricketPhase) * trill * gateC * .009 * cricketAmt;
                        outL += cSig * (.5 - .45 * cricketPan);
                        outR += cSig * (.5 + .45 * cricketPan);
                    }
                }

                // ---- 8. High-Altitude Wind (Hansan Tower deck / bridges) ----
                if (highWind > .003)
                {
                    double wF = 340.0 + 210.0 * (.5 + .5 * gust);
                    double wL = Band(ref windL, ref windB_L, nL, wF, .28) * .048 + (midL - lpL) * .035;
                    double wR = Band(ref windR, ref windB_R, nR, wF * 1.04, .28) * .048 + (midR - lpR) * .035;
                    double push = highWind * (.72 + .38 * (.5 + .5 * gust));
                    outL += wL * push;
                    outR += wR * push;
                }

                // ---- 9. Subway Station / Large Hall Reverb Reflection ----
                if (metroStation > .01)
                {
                    double dL = hallL[hallAtL], dR = hallR[hallAtR];
                    hallLpL += (dL - hallLpL) * .32;
                    hallLpR += (dR - hallLpR) * .32;
                    hallL[hallAtL] = (float)(outL + hallLpR * .52);
                    hallR[hallAtR] = (float)(outR + hallLpL * .52);
                    if (++hallAtL >= hallL.Length) hallAtL = 0;
                    if (++hallAtR >= hallR.Length) hallAtR = 0;
                    outL += hallLpL * .32 * metroStation;
                    outR += hallLpR * .32 * metroStation;
                }

                double master = level * gain;
                double finalL = Math.Tanh(outL * master * 2.05) * .74;
                double finalR = Math.Tanh(outR * master * 2.05) * .74;

                if (channels == 1) data[i] = (float)((finalL + finalR) * .5);
                else
                {
                    data[i * channels] = (float)finalL;
                    data[i * channels + 1] = (float)finalR;
                    for (int c = 2; c < channels; c++) data[i * channels + c] = 0;
                }
            }
        }
    }

#if UNITY_5_3_OR_NEWER
    internal sealed class CityAmbienceVoice : MonoBehaviour
    {
        public CityAmbienceSynth Synth { get; private set; }
        private void Awake() => Synth = new CityAmbienceSynth(AudioSettings.outputSampleRate);
        private void OnAudioFilterRead(float[] data, int channels) => Synth?.Fill(data, channels);
    }
#endif
}
