using System;
using System.IO;
using System.Media;

namespace MultiSteam
{
    internal sealed class ChipTunePlayer : IDisposable
    {
        private const int SampleRate = 44100;
        private const double TotalSeconds = 5.0;
        private const double StepSeconds = 0.10;
        private const int TotalSteps = 50;

        private static readonly object CacheLock = new object();
        private static byte[] _cachedWav;

        // Lead MIDI notes across 50 sixteenth-note steps (5.00s at 150 BPM); 0 = rest, -1 = sustain previous note.
        private static readonly int[] LeadNotes = new int[]
        {
            // Pickup fade-in (0.00s - 0.40s): rising C-minor run into bar 1
            67, 72, 74, 75,
            // Phrase 1 - Cm (0.40s - 1.40s)
            79, -1, 79, 77, 75, 74, 75, 79, 84, -1,
            // Phrase 2 - Ab (1.40s - 2.40s)
            84, 82, 80, 79, 80, 82, 84, -1, 87, -1,
            // Phrase 3a - Fm (2.40s - 3.00s)
            86, 84, 82, 80, 79, 77,
            // Phrase 3b - G7 turnaround (3.00s - 3.60s)
            79, 80, 79, 77, 74, 83,
            // Final tonic Cm9 resolution + fade-out (3.60s - 5.00s)
            84, -1, -1, -1, -1, -1, -1, -1, -1, -1, 0, 0, 0, 0
        };

        // 3-note 60 Hz tracker arpeggio chords (MIDI notes) per step.
        private static readonly int[][] ArpChords = BuildArpSchedule();

        // Octave chip bass MIDI notes per step; 0 = rest.
        private static readonly int[] BassNotes = BuildBassSchedule();

        private MemoryStream _stream;
        private SoundPlayer _player;
        private bool _disposed;

        public ChipTunePlayer()
        {
            EnsureWavCached();
        }

        public void Play()
        {
            if (_disposed) return;
            Stop();
            byte[] wav = EnsureWavCached();
            _stream = new MemoryStream(wav, false);
            _player = new SoundPlayer(_stream);
            _player.Play();
        }

        public void Stop()
        {
            if (_player != null)
            {
                try { _player.Stop(); }
                catch { }
                _player.Dispose();
                _player = null;
            }
            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }

        internal static byte[] GetWavBytesForVerification()
        {
            return EnsureWavCached();
        }

        private static byte[] EnsureWavCached()
        {
            lock (CacheLock)
            {
                if (_cachedWav == null)
                {
                    _cachedWav = RenderTrackWav();
                }
                return _cachedWav;
            }
        }

        private static int[][] BuildArpSchedule()
        {
            var chords = new int[TotalSteps][];
            int[] cm = new int[] { 60, 63, 67 };
            int[] ab = new int[] { 56, 60, 63 };
            int[] fm = new int[] { 53, 56, 60 };
            int[] g7 = new int[] { 55, 59, 62 };
            int[] cmEnd = new int[] { 60, 67, 74 };

            for (int i = 0; i < TotalSteps; i++)
            {
                if (i < 14) chords[i] = cm;
                else if (i < 24) chords[i] = ab;
                else if (i < 30) chords[i] = fm;
                else if (i < 36) chords[i] = g7;
                else chords[i] = cmEnd;
            }
            return chords;
        }

        private static int[] BuildBassSchedule()
        {
            var bass = new int[TotalSteps];
            for (int i = 0; i < TotalSteps; i++)
            {
                if (i < 4)
                {
                    bass[i] = (i == 2 || i == 3) ? 43 : 0;
                }
                else if (i < 14)
                {
                    bass[i] = ((i % 2) == 0) ? 36 : 48;
                }
                else if (i < 24)
                {
                    bass[i] = ((i % 2) == 0) ? 32 : 44;
                }
                else if (i < 30)
                {
                    bass[i] = ((i % 2) == 0) ? 41 : 53;
                }
                else if (i < 36)
                {
                    bass[i] = ((i % 2) == 0) ? 43 : 55;
                }
                else if (i <= 44)
                {
                    bass[i] = 36;
                }
                else
                {
                    bass[i] = 0;
                }
            }
            return bass;
        }

        private static byte[] RenderTrackWav()
        {
            int totalSamples = (int)(SampleRate * TotalSeconds);
            int delaySamples = (int)(SampleRate * 0.30);
            var delayL = new double[delaySamples];
            var delayR = new double[delaySamples];
            int delayIdx = 0;

            double leadPhase = 0.0;
            double arpPhase = 0.0;
            double bassPhase = 0.0;
            double kickPhase = 0.0;
            uint lfsr = 0xACE1u;

            int activeLeadMidi = 0;
            double leadNoteAge = 0.0;

            int dataBytes = totalSamples * 4;
            var buffer = new byte[44 + dataBytes];
            WriteWavHeader(buffer, SampleRate, totalSamples);

            int prevStep = -1;
            int outPos = 44;

            for (int n = 0; n < totalSamples; n++)
            {
                double t = (double)n / SampleRate;
                int step = Math.Min(TotalSteps - 1, (int)(t / StepSeconds));
                double stepTime = t - (step * StepSeconds);

                if (step != prevStep)
                {
                    prevStep = step;
                    int rawLead = LeadNotes[step];
                    if (rawLead > 0)
                    {
                        activeLeadMidi = rawLead;
                        leadNoteAge = 0.0;
                    }
                    else if (rawLead == 0)
                    {
                        activeLeadMidi = 0;
                        leadNoteAge = 0.0;
                    }
                }

                // Channel 1: 25%/12.5% pulse lead with tracker vibrato
                double leadSample = 0.0;
                if (activeLeadMidi > 0)
                {
                    double vib = leadNoteAge > 0.035
                        ? Math.Sin(2.0 * Math.PI * 6.2 * (leadNoteAge - 0.035)) * 0.18
                        : 0.0;
                    double leadFreq = MidiToHz(activeLeadMidi + vib);
                    leadPhase += leadFreq / SampleRate;
                    if (leadPhase >= 1.0) leadPhase -= Math.Floor(leadPhase);

                    double duty = step >= 36 ? 0.25 : ((step % 4 < 2) ? 0.25 : 0.125);
                    double pulse = leadPhase < duty ? 1.0 : -1.0;
                    double env = step >= 36
                        ? Math.Exp(-Math.Max(0.0, t - 3.60) * 1.15)
                        : Math.Min(1.0, leadNoteAge / 0.004) * Math.Exp(-leadNoteAge * 1.6);
                    leadSample = pulse * env * 0.23;
                    leadNoteAge += 1.0 / SampleRate;
                }

                // Channel 2: 60 Hz 3-note tracker chord arpeggiator (0xy effect)
                int[] chord = ArpChords[step];
                int arpSlot = ((int)(t * 60.0)) % chord.Length;
                double arpFreq = MidiToHz(chord[arpSlot] + 12);
                arpPhase += arpFreq / SampleRate;
                if (arpPhase >= 1.0) arpPhase -= Math.Floor(arpPhase);
                double arpWave = arpPhase < 0.5 ? 1.0 : -1.0;
                double arpEnv = step >= 36
                    ? Math.Exp(-Math.Max(0.0, t - 3.60) * 1.05)
                    : 0.85;
                double arpSample = arpWave * arpEnv * 0.14;

                // Channel 3: Triangle + soft-square octave chip bass
                double bassSample = 0.0;
                int bassMidi = BassNotes[step];
                if (bassMidi > 0)
                {
                    double bassFreq = MidiToHz(bassMidi);
                    bassPhase += bassFreq / SampleRate;
                    if (bassPhase >= 1.0) bassPhase -= Math.Floor(bassPhase);

                    double tri = 4.0 * Math.Abs(bassPhase - 0.5) - 1.0;
                    double bassEnv = step >= 36
                        ? Math.Exp(-Math.Max(0.0, t - 3.60) * 1.35)
                        : Math.Min(1.0, stepTime / 0.003) * Math.Exp(-stepTime * 5.5);
                    bassSample = tri * bassEnv * 0.28;
                }

                // Channel 4: 8-bit pitch-swept kick + LFSR noise snare/hi-hat
                double drumSample = 0.0;
                if ((n & 3) == 0)
                {
                    uint bit = ((lfsr >> 0) ^ (lfsr >> 2) ^ (lfsr >> 3) ^ (lfsr >> 5)) & 1u;
                    lfsr = (lfsr >> 1) | (bit << 15);
                }
                double noise = ((lfsr & 1u) != 0) ? 1.0 : -1.0;

                bool isKick = (step >= 4 && step < 36 && ((step - 4) % 4 == 0)) || step == 36;
                bool isSnare = (step >= 4 && step < 36 && ((step - 4) % 4 == 2)) || step == 3;
                bool isHat = step >= 4 && step < 36 && ((step % 2) == 1);

                if (isKick && stepTime < 0.085)
                {
                    if (stepTime < (1.0 / SampleRate)) kickPhase = 0.0;
                    double kFreq = 52.0 + (150.0 * Math.Exp(-stepTime * 48.0));
                    kickPhase += kFreq / SampleRate;
                    double kEnv = Math.Exp(-stepTime * 28.0);
                    drumSample += Math.Sin(2.0 * Math.PI * kickPhase) * kEnv * 0.32;
                }
                if (isSnare && stepTime < 0.09)
                {
                    double sEnv = Math.Exp(-stepTime * 34.0);
                    drumSample += noise * sEnv * 0.16;
                }
                else if (isHat && stepTime < 0.035)
                {
                    double hEnv = Math.Exp(-stepTime * 80.0);
                    drumSample += noise * hEnv * 0.07;
                }
                if (step == 36 && stepTime < 0.35)
                {
                    double crashEnv = Math.Exp(-stepTime * 7.5);
                    drumSample += noise * crashEnv * 0.10;
                }

                // Stereo mix + dotted-8th ping-pong tracker echo
                double dryL = (leadSample * 0.64) + (arpSample * 0.36) + bassSample + drumSample;
                double dryR = (leadSample * 0.36) + (arpSample * 0.64) + bassSample + drumSample;

                double echoL = delayL[delayIdx];
                double echoR = delayR[delayIdx];
                delayL[delayIdx] = (leadSample * 0.45) + (arpSample * 0.25) + (echoR * 0.28);
                delayR[delayIdx] = (arpSample * 0.45) + (leadSample * 0.25) + (echoL * 0.28);
                delayIdx++;
                if (delayIdx >= delaySamples) delayIdx = 0;

                double mixL = dryL + (echoL * 0.34);
                double mixR = dryR + (echoR * 0.34);

                // Composed master fade-in (0.00s -> 0.42s) and fade-out (3.65s -> 4.92s, silent by 5.00s)
                double masterGain = ComputeMasterEnvelope(t);
                mixL = Math.Tanh(mixL * 1.15) * masterGain * 0.82;
                mixR = Math.Tanh(mixR * 1.15) * masterGain * 0.82;

                short pcmL = (short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(mixL * 32767.0)));
                short pcmR = (short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(mixR * 32767.0)));

                buffer[outPos++] = (byte)(pcmL & 0xFF);
                buffer[outPos++] = (byte)((pcmL >> 8) & 0xFF);
                buffer[outPos++] = (byte)(pcmR & 0xFF);
                buffer[outPos++] = (byte)((pcmR >> 8) & 0xFF);
            }

            return buffer;
        }

        private static double ComputeMasterEnvelope(double t)
        {
            const double fadeInEnd = 0.42;
            const double fadeOutStart = 3.65;
            const double fadeOutEnd = 4.92;

            if (t <= 0.0 || t >= fadeOutEnd) return 0.0;
            if (t < fadeInEnd)
            {
                double u = t / fadeInEnd;
                return 0.5 - (0.5 * Math.Cos(Math.PI * u));
            }
            if (t > fadeOutStart)
            {
                double u = (t - fadeOutStart) / (fadeOutEnd - fadeOutStart);
                return 0.5 * (1.0 + Math.Cos(Math.PI * u));
            }
            return 1.0;
        }

        private static double MidiToHz(double midiNote)
        {
            return 440.0 * Math.Pow(2.0, (midiNote - 69.0) / 12.0);
        }

        private static void WriteWavHeader(byte[] buf, int sampleRate, int frameCount)
        {
            int dataBytes = frameCount * 4;
            int riffChunkSize = 36 + dataBytes;
            int byteRate = sampleRate * 4;

            WriteAscii4(buf, 0, "RIFF");
            WriteInt32Le(buf, 4, riffChunkSize);
            WriteAscii4(buf, 8, "WAVE");
            WriteAscii4(buf, 12, "fmt ");
            WriteInt32Le(buf, 16, 16);
            WriteInt16Le(buf, 20, 1);
            WriteInt16Le(buf, 22, 2);
            WriteInt32Le(buf, 24, sampleRate);
            WriteInt32Le(buf, 28, byteRate);
            WriteInt16Le(buf, 32, 4);
            WriteInt16Le(buf, 34, 16);
            WriteAscii4(buf, 36, "data");
            WriteInt32Le(buf, 40, dataBytes);
        }

        private static void WriteAscii4(byte[] buf, int offset, string tag)
        {
            buf[offset + 0] = (byte)tag[0];
            buf[offset + 1] = (byte)tag[1];
            buf[offset + 2] = (byte)tag[2];
            buf[offset + 3] = (byte)tag[3];
        }

        private static void WriteInt16Le(byte[] buf, int offset, short value)
        {
            buf[offset + 0] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteInt32Le(byte[] buf, int offset, int value)
        {
            buf[offset + 0] = (byte)(value & 0xFF);
            buf[offset + 1] = (byte)((value >> 8) & 0xFF);
            buf[offset + 2] = (byte)((value >> 16) & 0xFF);
            buf[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }
}
