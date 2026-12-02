using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Flipora.EditorTools
{
    /// <summary>
    /// Procedurally synthesizes high-fidelity 16-bit PCM WAV audio clips for FLIPORA:
    /// - SFX_CardPlay: Authentic physical card slap on felt table (sharp paper snap + low body thud)
    /// - SFX_CardDraw: Smooth card sliding off deck + thumb flick release
    /// - SFX_CardDeal: Snappy card dealing flick whoosh
    /// - SFX_Shuffle: 36-card cascading deck riffle flutter + bridge snap
    /// - SFX_UnoCall: Signature upbeat brass/chime celebratory fanfare arpeggio
    /// - SFX_ButtonClick: Crisp tactile casino chip micro-click
    /// - BGM_CasinoLounge: Warm looping Fender Rhodes, upright walking bass & brushed jazz drums
    /// </summary>
    public static class AudioGenerator
    {
        private const string AudioDir = "Assets/Art/Audio";
        private const int SampleRate = 44100;

        [MenuItem("FLIPORA/Audio/Generate All Audio Assets")]
        public static void GenerateAllAudio()
        {
            if (!Directory.Exists(AudioDir))
            {
                Directory.CreateDirectory(AudioDir);
            }

            GenerateShuffleSFX();
            GenerateCardDealSFX();
            GenerateCardPlaySFX();
            GenerateCardDrawSFX();
            GenerateButtonClickSFX();
            GenerateUnoCallSFX();
            GenerateCasinoLoungeBGM();

            AssetDatabase.Refresh();
            Debug.Log("[AudioGenerator] All 7 authentic UNO audio assets successfully synthesized and imported to Assets/Art/Audio!");
        }

        public static void GenerateCardPlaySFX()
        {
            // Duration: 0.12s. True physical card slap on felt.
            // 1. Initial acoustic impact snap: fast burst of high-passed friction noise (2.5kHz - 6kHz) with 0.5ms rise, 12ms decay
            // 2. Paper flex resonance: 850Hz damped mechanical slap
            // 3. Table felt thud: 95Hz low body resonance with fast damping (30ms decay)
            float duration = 0.12f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(404);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;

                // Attack snap: instant transient within first 15ms
                float snapEnv = Mathf.Exp(-t * 180f);
                float snapNoise = ((float)rand.NextDouble() * 2f - 1f) * snapEnv;

                // Paper flick/whip: 920Hz rapidly damped
                float paperFlick = Mathf.Sin(2f * Mathf.PI * 920f * t) * Mathf.Exp(-t * 90f) * 0.45f;

                // Secondary edge slap 3.5ms later
                float t2 = t - 0.0035f;
                float edgeSlap = 0f;
                if (t2 > 0f)
                {
                    edgeSlap = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-t2 * 140f) * 0.5f
                             + Mathf.Sin(2f * Mathf.PI * 1400f * t2) * Mathf.Exp(-t2 * 110f) * 0.35f;
                }

                // Table felt thud: 110Hz dropping to 65Hz
                float thudFreq = Mathf.Lerp(110f, 65f, Mathf.Clamp01(t / 0.05f));
                float thudEnv = Mathf.Exp(-t * 45f);
                float feltThud = Mathf.Sin(2f * Mathf.PI * thudFreq * t) * thudEnv * 0.7f;

                samples[i] = Mathf.Clamp((snapNoise * 0.65f + paperFlick + edgeSlap + feltThud) * 0.95f, -1f, 1f);
            }

            ApplyLowPassFilter(samples, 6500f, SampleRate);
            WriteWavFile($"{AudioDir}/SFX_CardPlay.wav", samples, 1, SampleRate);
        }

        public static void GenerateCardDrawSFX()
        {
            // Duration: 0.18s. Card slide friction + thumb release flick.
            float duration = 0.18f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(505);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;

                // Slide friction (0 to 0.14s)
                float slideEnv = 0f;
                if (t < 0.14f)
                {
                    slideEnv = Mathf.Sin((t / 0.14f) * Mathf.PI);
                }

                // Micro-texture grain: irregular friction resistance
                float grain = 1f + 0.35f * Mathf.Sin(2f * Mathf.PI * 45f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * 115f * t);
                float paperFriction = ((float)rand.NextDouble() * 2f - 1f) * slideEnv * grain * 0.5f;

                // Slide resonance (bandpassed paper sound around 1800Hz - 2400Hz)
                float slideTone = Mathf.Sin(2f * Mathf.PI * (1600f + 600f * (t / 0.14f)) * t) * slideEnv * 0.15f;

                // Release flick at t = 0.125s (thumb snaps edge of card)
                float tRelease = t - 0.125f;
                float releaseFlick = 0f;
                if (tRelease > 0f)
                {
                    float flickEnv = Mathf.Exp(-tRelease * 160f);
                    float flickNoise = ((float)rand.NextDouble() * 2f - 1f) * flickEnv * 0.6f;
                    float flickSnap = Mathf.Sin(2f * Mathf.PI * 2200f * tRelease) * flickEnv * 0.4f;
                    releaseFlick = flickNoise + flickSnap;
                }

                samples[i] = Mathf.Clamp(paperFriction + slideTone + releaseFlick, -1f, 1f);
            }

            ApplyBandPassFilter(samples, 2000f, 1.2f, SampleRate);
            WriteWavFile($"{AudioDir}/SFX_CardDraw.wav", samples, 1, SampleRate);
        }

        public static void GenerateCardDealSFX()
        {
            // Duration: 0.11s. Snappy dealing flick and aerodynamic whoosh.
            float duration = 0.11f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(606);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;

                // Air whoosh: bandpassed noise sweeping upward as card flies
                float whooshEnv = Mathf.Sin((t / duration) * Mathf.PI);
                float whooshNoise = ((float)rand.NextDouble() * 2f - 1f) * whooshEnv * 0.35f;

                // Initial dealing thumb flick at t = 0 to 0.03s
                float flickEnv = Mathf.Exp(-t * 120f);
                float flick = (((float)rand.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1850f * t) * 0.4f) * flickEnv;

                // Card settle at end
                float tEnd = t - 0.08f;
                float settle = (tEnd > 0f) ? ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-tEnd * 150f) * 0.3f : 0f;

                samples[i] = Mathf.Clamp(flick * 0.8f + whooshNoise * 0.5f + settle, -1f, 1f);
            }

            ApplyLowPassFilter(samples, 5500f, SampleRate);
            WriteWavFile($"{AudioDir}/SFX_CardDeal.wav", samples, 1, SampleRate);
        }

        public static void GenerateShuffleSFX()
        {
            // Duration: 0.82s. Authentic deck riffle shuffle.
            // 36 rapid micro-flutter card edge snaps cascading with accelerating tempo, followed by bridge snap.
            float duration = 0.82f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(707);

            int numCards = 36;
            for (int c = 0; c < numCards; c++)
            {
                float progress = (float)c / numCards;
                float tCenter = 0.04f + Mathf.Pow(progress, 1.15f) * 0.58f;
                tCenter += ((float)rand.NextDouble() - 0.5f) * 0.008f;

                int startIdx = (int)(tCenter * SampleRate);
                int cardSamples = (int)(0.016f * SampleRate);

                float cardPitch = 1400f + progress * 1200f;

                for (int i = 0; i < cardSamples && (startIdx + i) < totalSamples; i++)
                {
                    float ct = (float)i / cardSamples;
                    float env = Mathf.Exp(-ct * 7f);
                    float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.45f;
                    float snap = Mathf.Sin(2f * Mathf.PI * cardPitch * (i / (float)SampleRate)) * 0.3f;
                    samples[startIdx + i] += (noise + snap) * env * 0.5f;
                }
            }

            // Bridge release snap at t = 0.68s
            int bridgeStart = (int)(0.68f * SampleRate);
            int bridgeSamples = (int)(0.08f * SampleRate);
            for (int i = 0; i < bridgeSamples && (bridgeStart + i) < totalSamples; i++)
            {
                float bt = (float)i / bridgeSamples;
                float bEnv = Mathf.Exp(-bt * 12f);
                float bNoise = ((float)rand.NextDouble() * 2f - 1f) * 0.5f;
                float bThump = Mathf.Sin(2f * Mathf.PI * 180f * (i / (float)SampleRate)) * 0.35f;
                samples[bridgeStart + i] += (bNoise + bThump) * bEnv * 0.7f;
            }

            // Master normalization
            float maxAmp = 0.001f;
            for (int i = 0; i < totalSamples; i++)
            {
                maxAmp = Mathf.Max(maxAmp, Mathf.Abs(samples[i]));
            }
            for (int i = 0; i < totalSamples; i++)
            {
                samples[i] = Mathf.Clamp(samples[i] / maxAmp * 0.85f, -1f, 1f);
            }

            WriteWavFile($"{AudioDir}/SFX_Shuffle.wav", samples, 1, SampleRate);
        }

        public static void GenerateUnoCallSFX()
        {
            // Duration: 0.95s. Upbeat celebratory fanfare with warm brass/chime arpeggio:
            // G4 (392Hz) -> C5 (523.25Hz) -> E5 (659.25Hz) -> G5 (784Hz) -> High C6 (1046.5Hz)
            float duration = 0.95f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];

            var notes = new (float freq, float start, float dur, float gain)[]
            {
                (392.00f, 0.00f, 0.16f, 0.50f),
                (523.25f, 0.09f, 0.18f, 0.60f),
                (659.25f, 0.18f, 0.22f, 0.70f),
                (783.99f, 0.27f, 0.30f, 0.85f),
                (1046.5f, 0.36f, 0.55f, 1.00f)
            };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float sum = 0f;

                foreach (var note in notes)
                {
                    float nt = t - note.start;
                    if (nt >= 0f)
                    {
                        float attack = Mathf.Clamp01(nt / 0.005f);
                        float decay = Mathf.Exp(-nt * (4f / note.dur));
                        float env = attack * decay;

                        float h1 = Mathf.Sin(2f * Mathf.PI * note.freq * nt);
                        float h2 = Mathf.Sin(2f * Mathf.PI * (note.freq * 2f) * nt) * 0.45f;
                        float h3 = Mathf.Sin(2f * Mathf.PI * (note.freq * 3f) * nt) * 0.20f;
                        float h4 = Mathf.Sin(2f * Mathf.PI * (note.freq * 4f) * nt) * 0.10f;
                        float bell = Mathf.Sin(2f * Mathf.PI * (note.freq * 5.8f) * nt) * 0.08f * Mathf.Exp(-nt * 12f);

                        sum += (h1 + h2 + h3 + h4 + bell) * env * note.gain * 0.25f;
                    }
                }

                samples[i] = Mathf.Clamp(sum, -1f, 1f);
            }

            WriteWavFile($"{AudioDir}/SFX_UnoCall.wav", samples, 1, SampleRate);
        }

        public static void GenerateButtonClickSFX()
        {
            // Duration: 0.045s. Tactile casino chip micro-click
            float duration = 0.045f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(808);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 120f);
                float knock = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1200f, 450f, t / duration) * t) * 0.5f;
                float clickNoise = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 220f) * 0.5f;

                samples[i] = Mathf.Clamp((knock + clickNoise) * env * 0.85f, -1f, 1f);
            }

            WriteWavFile($"{AudioDir}/SFX_ButtonClick.wav", samples, 1, SampleRate);
        }

        public static void GenerateCasinoLoungeBGM()
        {
            // 16.0s seamless lounge loop: Dm9 -> G13 -> Cmaj9 -> Am9
            // Fender Rhodes + Upright walking bass + Brushed jazz drums
            float duration = 16.0f;
            int totalSamples = (int)(SampleRate * duration);
            float[] samples = new float[totalSamples];
            var rand = new System.Random(909);

            float[][] chords = new float[][]
            {
                new float[] { 146.83f, 220.00f, 261.63f, 329.63f, 392.00f }, // Dm9
                new float[] {  98.00f, 196.00f, 246.94f, 329.63f, 440.00f }, // G13
                new float[] { 130.81f, 196.00f, 246.94f, 293.66f, 392.00f }, // Cmaj9
                new float[] { 110.00f, 164.81f, 220.00f, 261.63f, 329.63f }  // Am9
            };
            float[] bassNotes = new float[] { 73.42f, 98.00f, 65.41f, 55.00f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                int bar = (int)(t / 4.0f) % 4;
                float barTime = t % 4.0f;

                // 1. Rhodes electric piano chords
                float[] chord = chords[bar];
                float rhodes = 0f;
                float p1 = barTime;
                float p2 = barTime - 2.5f;
                float env1 = (p1 >= 0f) ? (1f - Mathf.Exp(-p1 * 60f)) * Mathf.Exp(-p1 * 0.75f) : 0f;
                float env2 = (p2 >= 0f) ? (1f - Mathf.Exp(-p2 * 60f)) * Mathf.Exp(-p2 * 0.85f) * 0.8f : 0f;
                float rhodesEnv = env1 + env2;
                float tremolo = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 4.8f * t);

                for (int f = 0; f < chord.Length; f++)
                {
                    float freq = chord[f];
                    float h1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                    float h2 = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.28f;
                    float h3 = Mathf.Sin(2f * Mathf.PI * (freq * 3f) * t) * 0.10f;
                    float tine = Mathf.Sin(2f * Mathf.PI * (freq * 7.2f) * t) * 0.05f * Mathf.Exp(-(barTime % 2.5f) * 15f);
                    rhodes += (h1 + h2 + h3 + tine) * 0.07f;
                }
                rhodes *= rhodesEnv * tremolo;

                // 2. Upright Acoustic Bass
                float beatTime = barTime % 1.0f;
                int beatIdx = (int)barTime;
                float rootBass = bassNotes[bar];
                float walkMultiplier = beatIdx switch { 0 => 1f, 1 => 1.25f, 2 => 1.5f, 3 => 1.33f, _ => 1f };
                float currentBassFreq = rootBass * walkMultiplier;
                float bassAttack = Mathf.Clamp01(beatTime / 0.008f);
                float bassDecay = Mathf.Exp(-beatTime * 3.2f);
                float bassEnv = bassAttack * bassDecay;
                float b1 = Mathf.Sin(2f * Mathf.PI * currentBassFreq * t);
                float b2 = Mathf.Sin(2f * Mathf.PI * (currentBassFreq * 2f) * t) * 0.35f;
                float uprightBass = (b1 + b2) * bassEnv * 0.32f;

                // 3. Brushed Jazz Drums
                float drumTime = barTime % 0.5f;
                float brush = 0f;
                if ((beatIdx == 1 || beatIdx == 3) && beatTime < 0.25f)
                {
                    float brushEnv = Mathf.Sin((beatTime / 0.25f) * Mathf.PI);
                    brush = ((float)rand.NextDouble() * 2f - 1f) * brushEnv * 0.045f;
                }
                float rideEnv = Mathf.Exp(-drumTime * 40f);
                float ride = ((float)rand.NextDouble() * 2f - 1f) * rideEnv * 0.02f;

                // Loop crossfade
                float loopFade = 1f;
                if (t < 0.3f) loopFade = t / 0.3f;
                else if (t > duration - 0.3f) loopFade = (duration - t) / 0.3f;

                samples[i] = Mathf.Clamp((rhodes + uprightBass + brush + ride) * loopFade * 0.85f, -1f, 1f);
            }

            WriteWavFile($"{AudioDir}/BGM_CasinoLounge.wav", samples, 1, SampleRate);
        }

        private static void ApplyLowPassFilter(float[] samples, float cutoffHz, int sampleRate)
        {
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / sampleRate;
            float alpha = dt / (rc + dt);
            float prev = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                prev += alpha * (samples[i] - prev);
                samples[i] = prev;
            }
        }

        private static void ApplyBandPassFilter(float[] samples, float centerHz, float q, int sampleRate)
        {
            float w0 = 2f * Mathf.PI * centerHz / sampleRate;
            float alpha = Mathf.Sin(w0) / (2f * q);
            float b0 = alpha;
            float b1 = 0f;
            float b2 = -alpha;
            float a0 = 1f + alpha;
            float a1 = -2f * Mathf.Cos(w0);
            float a2 = 1f - alpha;

            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float x0 = samples[i];
                float y0 = (b0 * x0 + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = x0;
                y2 = y1; y1 = y0;
                samples[i] = y0;
            }
        }

        private static void WriteWavFile(string filePath, float[] samples, int channels, int sampleRate)
        {
            using (var stream = new FileStream(filePath, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int sampleCount = samples.Length;
                int byteCount = sampleCount * sizeof(short);

                // RIFF chunk
                writer.Write(new char[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + byteCount);
                writer.Write(new char[] { 'W', 'A', 'V', 'E' });

                // fmt chunk
                writer.Write(new char[] { 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * sizeof(short));
                writer.Write((short)(channels * sizeof(short)));
                writer.Write((short)16);

                // data chunk
                writer.Write(new char[] { 'd', 'a', 't', 'a' });
                writer.Write(byteCount);

                // Write samples converted to 16-bit PCM
                for (int i = 0; i < sampleCount; i++)
                {
                    short pcm = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    writer.Write(pcm);
                }
            }
        }
    }
}
