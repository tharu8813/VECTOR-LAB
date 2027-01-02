using System;

namespace VectorLab.Research
{
    // Procedural everyday life audio clips:
    // - Citizen phone call & conversation prosodic voice phrases (male/female formant synthesis)
    // - Citizen walking, dress-shoe, and park jogger footsteps + rhythmic jogger breathing
    // - Everyday location details: restaurant dish clinks, cafe cups & espresso steam,
    //   shop barcode scanners, tourist camera shutters, cyclist freewheel coast, phone chimes, subway gates.
    public static class LivingAudioClips
    {
        public const int Rate = 24000;
        public const int VoiceVariants = 6;
        public const int StepVariants = 4;

        public enum DetailKind
        {
            DishClink,
            CupClink,
            EspressoSteam,
            ScannerBeep,
            CameraShutter,
            BikeCoast,
            PhoneChime,
            SubwayGate,
            BagRustle
        }

        // Formant-synthesized naturalistic speech-cadence phrase (no intelligible words, authentic human prosody).
        // phoneCall=true adds conversational listening pauses and slightly more focused pitch contour.
        public static float[] CreateVoicePhrase(bool woman, int variant, bool phoneCall, bool laugh = false)
        {
            uint seed = 0x3b81d5u + (woman ? 991u : 131u) + (uint)variant * 16381u + (phoneCall ? 4099u : 0u) + (laugh ? 7777u : 0u);
            double Next() { unchecked { seed = 1664525u * seed + 1013904223u; } return (seed >> 8) / 8388607.5 - 1.0; }
            double Rand01() => .5 + .5 * Next();

            double duration = laugh ? .95 + .35 * Rand01() : phoneCall ? 1.45 + .65 * Rand01() : 1.25 + .65 * Rand01();
            var data = new float[(int)(Rate * duration)];

            double baseF0 = woman ? (196.0 + 34.0 * Rand01()) : (112.0 + 28.0 * Rand01());
            // Vowel formant presets (F1, F2) approximating natural conversational vowels
            double[,] vowels =
            {
                { 660, 1220 }, // a
                { 480, 1850 }, // e
                { 340, 2150 }, // i
                { 490, 960 },  // o
                { 380, 1080 }  // u
            };
            double fScale = woman ? 1.14 : .96;

            int syllables = laugh ? 4 + (variant % 3) : (phoneCall ? 4 + (variant % 4) : 4 + (variant % 5));
            double cursor = .04;
            double phase = 0;
            double l1 = 0, b1 = 0, l2 = 0, b2 = 0, l3 = 0, b3 = 0, hp = 0;

            for (int s = 0; s < syllables && cursor < duration - .12; s++)
            {
                double sylDur = laugh ? .11 + .04 * Rand01() : .12 + .13 * Rand01();
                double gap = laugh ? .045 + .03 * Rand01() : (phoneCall && s == syllables / 2 ? .24 + .18 * Rand01() : .035 + .075 * Rand01());
                int vIdx = (int)(Rand01() * 5) % 5;
                double f1 = vowels[vIdx, 0] * fScale * (.94 + .12 * Rand01());
                double f2 = vowels[vIdx, 1] * fScale * (.94 + .12 * Rand01());
                double f3 = (woman ? 2780 : 2460) * (.95 + .10 * Rand01());

                // Phrase-level intonation: slight rise at start, gentle fall (or polite rising inflection on phone)
                double phrasePos = s / (double)Math.Max(1, syllables - 1);
                double contour = laugh ? (1.18 - .22 * phrasePos) :
                    (phoneCall && s == syllables - 1 && (variant & 1) == 0 ? 1.08 : 1.06 - .16 * phrasePos + .07 * Next());
                double sylF0 = baseF0 * contour;
                double amp = (.55 + .45 * Rand01()) * (laugh ? .75 : 1.0);
                bool hasFricative = !laugh && Rand01() < .38;

                int start = (int)(cursor * Rate);
                int count = Math.Min(data.Length - start, (int)(sylDur * Rate));
                double g1 = 2.0 * Math.Sin(Math.PI * Math.Min(.24, f1 / Rate));
                double g2 = 2.0 * Math.Sin(Math.PI * Math.Min(.24, f2 / Rate));
                double g3 = 2.0 * Math.Sin(Math.PI * Math.Min(.24, f3 / Rate));

                for (int i = 0; i < count; i++)
                {
                    double u = i / (double)Math.Max(1, count);
                    double env = Math.Pow(Math.Sin(Math.PI * u), .72);
                    double pitch = sylF0 * (1.0 + (laugh ? -.10 * u : .05 * Math.Sin(Math.PI * u)) + .008 * Next());
                    phase += pitch / Rate;
                    if (phase >= 1.0) phase -= 1.0;

                    // Soft Rosenberg-like glottal pulse
                    double glot = phase < .40 ? Math.Sin(Math.PI * phase / .40) : -.22 * Math.Sin(Math.PI * (phase - .40) / .60);
                    double breath = Next() * (laugh ? .28 : .10);
                    double exc = (glot + breath) * env;

                    // Consonant/fricative onset burst
                    if (hasFricative && u < .18)
                    {
                        double n = Next();
                        hp += (n - hp) * .45;
                        exc += (n - hp) * .32 * (1.0 - u / .18);
                    }

                    l1 += g1 * b1; b1 += g1 * (exc - l1 - .22 * b1);
                    l2 += g2 * b2; b2 += g2 * (exc - l2 - .26 * b2);
                    l3 += g3 * b3; b3 += g3 * (exc - l3 - .32 * b3);

                    double sample = (b1 * .62 + b2 * .34 + b3 * .14) * amp;
                    data[start + i] += (float)sample;
                }
                cursor += sylDur + gap;
            }

            // Normalize gently with soft saturation
            float peak = 1e-5f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (float)Math.Tanh(data[i] * 1.4);
                peak = Math.Max(peak, Math.Abs(data[i]));
            }
            float norm = .72f / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= norm;
            int tail = Math.Min(400, data.Length / 4);
            for (int i = 0; i < tail; i++) data[data.Length - 1 - i] *= i / (float)tail;
            return data;
        }

        // Citizen footstep (sneaker, dress shoe/heel, or park jogger).
        public static float[] CreateCitizenStep(FootSound.Surface surface, bool running, bool dressShoe, int variant, float wetness)
        {
            // Reuse physical footstep generator with citizen shoe character shaping
            var raw = FootSound.CreateStep(surface, running ? FootSound.Gait.Run : FootSound.Gait.Walk, variant, (variant & 1) == 0, wetness, false);
            // Downsample 48k -> 24k (2:1) and add crisp dress-shoe heel click if appropriate
            int n = raw.Length / 2;
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = (raw[i * 2] + raw[i * 2 + 1]) * .5f;
            if (dressShoe && surface != FootSound.Surface.Grass)
            {
                double f = 1480 + (variant % 4) * 140;
                for (int i = 0; i < Math.Min(n, (int)(.055 * Rate)); i++)
                {
                    double t = i / (double)Rate;
                    data[i] += (float)(.24 * Math.Sin(2.0 * Math.PI * f * t) * Math.Exp(-t * 95.0) * Math.Min(1.0, t * 2200.0));
                }
            }
            return data;
        }

        // Rhythmic jogger exhale breath for park runners.
        public static float[] CreateJoggerBreath(bool woman, int variant)
        {
            var raw = FootSound.CreateBreath(variant + (woman ? 10 : 0), !woman);
            int n = raw.Length / 2;
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = (raw[i * 2] + raw[i * 2 + 1]) * .5f;
            return data;
        }

        // Everyday location detail sounds.
        public static float[] CreateDetail(DetailKind kind, int variant)
        {
            uint seed = 0x61a3f7u + (uint)kind * 8191u + (uint)variant * 31337u;
            double Next() { unchecked { seed = 1664525u * seed + 1013904223u; } return (seed >> 8) / 8388607.5 - 1.0; }
            double v = 1.0 + .08 * Next();

            double len = kind == DetailKind.EspressoSteam ? 1.35 :
                         kind == DetailKind.BikeCoast ? .95 :
                         kind == DetailKind.BagRustle ? .48 :
                         kind == DetailKind.PhoneChime ? .55 :
                         kind == DetailKind.SubwayGate ? .38 :
                         kind == DetailKind.CameraShutter ? .22 : .42;
            var data = new float[(int)(Rate * len)];

            void Ring(double at, double hz, double decay, double gain)
            {
                int start = Math.Max(0, (int)(at * Rate));
                for (int i = start; i < data.Length; i++)
                {
                    double t = i / (double)Rate - at;
                    data[i] += (float)(gain * Math.Sin(2.0 * Math.PI * hz * t) * Math.Exp(-decay * t) * Math.Min(1.0, t * 2800.0));
                }
            }
            void BandNoise(double at, double dur, double low, double high, double gain, double fade)
            {
                double a = 0, b = 0;
                double ka = 1.0 - Math.Exp(-2.0 * Math.PI * Math.Min(high, Rate * .42) / Rate);
                double kb = 1.0 - Math.Exp(-2.0 * Math.PI * Math.Min(low, Rate * .40) / Rate);
                int start = Math.Max(0, (int)(at * Rate));
                int end = Math.Min(data.Length, start + (int)(dur * Rate));
                for (int i = start; i < end; i++)
                {
                    double t = (i - start) / (double)Rate;
                    double env = Math.Min(1.0, t * 90.0) * Math.Exp(-fade * t);
                    a += (Next() - a) * ka; b += (a - b) * kb;
                    data[i] += (float)(gain * (a - b) * env);
                }
            }

            switch (kind)
            {
                case DetailKind.DishClink:
                    // Ceramic plate + stainless spoon/chopstick tap
                    Ring(.01, 2420 * v, 32, .34);
                    Ring(.01, 4180 * v, 46, .24);
                    Ring(.01, 6350 * v, 68, .12);
                    Ring(.09 + .03 * Math.Abs(Next()), 3150 * v, 42, .22);
                    Ring(.09 + .03 * Math.Abs(Next()), 5420 * v, 58, .14);
                    break;
                case DetailKind.CupClink:
                    // Porcelain coffee cup on saucer / gentle ice clink
                    Ring(.01, 3120 * v, 24, .30);
                    Ring(.01, 5680 * v, 36, .18);
                    Ring(.07, 2890 * v, 30, .18);
                    break;
                case DetailKind.EspressoSteam:
                    // Warm cafe milk steamer / espresso hiss
                    BandNoise(.02, 1.25, 2200, 7800, .42, 1.8);
                    BandNoise(.05, 1.15, 700, 2100, .24, 2.1);
                    break;
                case DetailKind.ScannerBeep:
                    // Crisp Korean convenience store / mart barcode scanner beep
                    for (int i = 0; i < (int)(.11 * Rate); i++)
                    {
                        double t = i / (double)Rate;
                        double env = Math.Min(1.0, t * 500.0) * Math.Min(1.0, (.11 - t) * 500.0);
                        data[i] += (float)(.46 * Math.Sin(2.0 * Math.PI * 2680 * v * t) * env);
                    }
                    break;
                case DetailKind.CameraShutter:
                    // Crisp mechanical mirror / smartphone shutter click
                    BandNoise(.005, .04, 1800, 8200, .75, 95);
                    Ring(.006, 1950 * v, 140, .25);
                    BandNoise(.055, .04, 2400, 9000, .55, 110);
                    break;
                case DetailKind.BikeCoast:
                    // Bicycle freewheel hub clicks + gentle tire roll
                    BandNoise(0, .92, 350, 1800, .18, .8);
                    for (int k = 0; k < 24; k++)
                    {
                        double at = .02 + k * .038;
                        if (at >= len - .02) break;
                        Ring(at, 3400 * v, 170, .22 * Math.Sin(Math.PI * at / len));
                        BandNoise(at, .012, 2600, 7500, .24 * Math.Sin(Math.PI * at / len), 180);
                    }
                    break;
                case DetailKind.PhoneChime:
                    // Soft two-note smartphone notification chime
                    Ring(.02, 1318.5 * v, 10, .30);
                    Ring(.14, 1760.0 * v, 8.5, .32);
                    break;
                case DetailKind.SubwayGate:
                    // T-money card tap beep + turnstile flap click
                    for (int i = 0; i < (int)(.10 * Rate); i++)
                    {
                        double t = i / (double)Rate;
                        double env = Math.Min(1.0, t * 450.0) * Math.Min(1.0, (.10 - t) * 450.0);
                        data[i] += (float)(.42 * Math.Sin(2.0 * Math.PI * 2093 * t) * env);
                    }
                    BandNoise(.15, .14, 400, 2600, .32, 28);
                    break;
                case DetailKind.BagRustle:
                    // Soft shopping bag / coat fabric rustle
                    BandNoise(.01, .20, 1100, 5600, .36, 12);
                    BandNoise(.16, .22, 1400, 6200, .28, 14);
                    break;
            }

            float peak = 1e-5f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (float)Math.Tanh(data[i] * 1.15);
                peak = Math.Max(peak, Math.Abs(data[i]));
            }
            if (peak > .88f)
            {
                float s = .88f / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= s;
            }
            int fadeOut = Math.Min(240, data.Length / 4);
            for (int i = 0; i < fadeOut; i++) data[data.Length - 1 - i] *= i / (float)fadeOut;
            return data;
        }
    }
}
