using UnityEngine;

namespace PulseDrift
{
    /// <summary>
    /// Zero-dependency procedural synthwave BGM + reactive dopamine SFX synthesizer.
    /// Generates crisp PCM AudioClips at runtime so the game sounds punchy immediately.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class PulseAudioEngine : MonoBehaviour
    {
        public static PulseAudioEngine Instance { get; private set; }

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private AudioSource _overdriveLoopSource;

        private AudioClip _bgmClip;
        private AudioClip _overdriveLayerClip;
        private AudioClip _orbClip;
        private AudioClip _grazeClip;
        private AudioClip _jumpClip;
        private AudioClip _landClip;
        private AudioClip _smashClip;
        private AudioClip _overdriveStartClip;
        private AudioClip _crashClip;
        private AudioClip _uiClickClip;

        public bool IsMuted { get; private set; }

        private const int SampleRate = 44100;

        // Pentatonic scale semitone ratios for ascending combo euphoria
        private static readonly float[] PentatonicPitch =
        {
            1.0f, 1.122f, 1.260f, 1.498f, 1.682f, 2.0f, 2.245f, 2.520f
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.volume = 0.34f;
            _bgmSource.playOnAwake = false;

            _overdriveLoopSource = gameObject.AddComponent<AudioSource>();
            _overdriveLoopSource.loop = true;
            _overdriveLoopSource.volume = 0f;
            _overdriveLoopSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.volume = 0.8f;
            _sfxSource.playOnAwake = false;

            GenerateAllClips();
            _bgmSource.clip = _bgmClip;
            _overdriveLoopSource.clip = _overdriveLayerClip;
            _bgmSource.Play();
            _overdriveLoopSource.Play();
        }

        public void EnsureStarted()
        {
            if (_bgmSource != null && !_bgmSource.isPlaying)
                _bgmSource.Play();
            if (_overdriveLoopSource != null && !_overdriveLoopSource.isPlaying)
                _overdriveLoopSource.Play();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void SetOverdriveMix(bool active, float speedRatio)
        {
            if (_bgmSource == null) return;
            float targetPitch = Mathf.Lerp(0.98f, 1.14f, speedRatio) + (active ? 0.06f : 0f);
            _bgmSource.pitch = Mathf.Lerp(_bgmSource.pitch, targetPitch, Time.unscaledDeltaTime * 5f);
            _overdriveLoopSource.pitch = _bgmSource.pitch;
            _overdriveLoopSource.volume = Mathf.Lerp(_overdriveLoopSource.volume, active ? 0.32f : 0f, Time.unscaledDeltaTime * 6f);
        }

        public void PlayOrb(int streak)
        {
            _sfxSource.pitch = PentatonicPitch[streak % PentatonicPitch.Length];
            _sfxSource.PlayOneShot(_orbClip, 0.55f);
        }

        public void PlayGraze(int combo)
        {
            _sfxSource.pitch = PentatonicPitch[Mathf.Clamp(combo - 1, 0, PentatonicPitch.Length - 1)];
            _sfxSource.PlayOneShot(_grazeClip, 0.85f);
        }

        public void PlayJump()
        {
            _sfxSource.pitch = Random.Range(0.96f, 1.06f);
            _sfxSource.PlayOneShot(_jumpClip, 0.55f);
        }

        public void PlayLand()
        {
            _sfxSource.pitch = Random.Range(0.92f, 1.05f);
            _sfxSource.PlayOneShot(_landClip, 0.48f);
        }

        public void PlaySmash(int smashCount)
        {
            _sfxSource.pitch = 1.0f + Mathf.Min(smashCount * 0.05f, 0.45f);
            _sfxSource.PlayOneShot(_smashClip, 0.95f);
        }

        public void PlayOverdriveStart()
        {
            _sfxSource.pitch = 1.0f;
            _sfxSource.PlayOneShot(_overdriveStartClip, 0.95f);
        }

        public void PlayCrash()
        {
            _sfxSource.pitch = 1.0f;
            _sfxSource.PlayOneShot(_crashClip, 0.95f);
        }

        public void PlayUiStart()
        {
            _sfxSource.pitch = 1.0f;
            _sfxSource.PlayOneShot(_uiClickClip, 0.7f);
        }

        private void GenerateAllClips()
        {
            _bgmClip = BuildSynthwaveLoop(false);
            _overdriveLayerClip = BuildSynthwaveLoop(true);
            _orbClip = BuildCrystalChime(880f, 0.14f);
            _grazeClip = BuildGrazeWhooshChime();
            _jumpClip = BuildSweep(220f, 660f, 0.16f, 0.45f);
            _landClip = BuildSweep(140f, 48f, 0.11f, 0.5f);
            _smashClip = BuildSmashImpact();
            _overdriveStartClip = BuildOverdriveRiser();
            _crashClip = BuildCrashGlitch();
            _uiClickClip = BuildCrystalChime(523.25f, 0.22f);
        }

        private AudioClip BuildSynthwaveLoop(bool hyperLead)
        {
            // 128 BPM, 4 bars = 16 beats = 7.5 seconds
            float bpm = 128f;
            float beatDur = 60f / bpm;
            float totalDur = beatDur * 16f;
            int samples = Mathf.RoundToInt(totalDur * SampleRate);
            float[] data = new float[samples];

            // Driving bass progression (C2, Ab1, Bb1, G1)
            float[] bassFreqs = { 65.41f, 51.91f, 58.27f, 49.00f };
            // Synth arpeggio notes (C minor pentatonic / synthwave)
            float[] arpNotes = { 261.63f, 311.13f, 392.00f, 466.16f, 523.25f, 466.16f, 392.00f, 311.13f };

            System.Random rng = new System.Random(hyperLead ? 42 : 7);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float beatPos = t / beatDur;
                int bar = Mathf.FloorToInt(beatPos / 4f) % 4;
                float beatFrac = beatPos - Mathf.Floor(beatPos);
                float sixteenthPos = beatPos * 4f;
                int step16 = Mathf.FloorToInt(sixteenthPos);
                float step16Frac = sixteenthPos - step16;

                float sample = 0f;

                if (!hyperLead)
                {
                    // Four-on-the-floor punchy kick
                    float kickEnv = Mathf.Exp(-beatFrac * 14f);
                    float kickFreq = 48f + 130f * Mathf.Exp(-beatFrac * 28f);
                    float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * beatFrac * beatDur) * kickEnv * 0.55f;

                    // Crisp off-beat hi-hat
                    float hat = 0f;
                    if (step16 % 2 == 1)
                    {
                        float hatEnv = Mathf.Exp(-step16Frac * 24f);
                        hat = ((float)rng.NextDouble() * 2f - 1f) * hatEnv * 0.14f;
                    }

                    // 16th-note sawtooth driving synth bass
                    float bf = bassFreqs[bar];
                    float bassEnv = Mathf.Exp(-step16Frac * 5.5f);
                    float saw = 2f * ((t * bf) - Mathf.Floor(0.5f + t * bf));
                    float sub = Mathf.Sin(2f * Mathf.PI * bf * t);
                    float bass = (saw * 0.45f + sub * 0.55f) * bassEnv * 0.34f;

                    // Subtle shimmering arp
                    float af = arpNotes[step16 % arpNotes.Length];
                    float arpEnv = Mathf.Exp(-step16Frac * 7f);
                    float arp = Mathf.Sin(2f * Mathf.PI * af * t) * arpEnv * 0.12f;

                    sample = kick + hat + bass + arp;
                }
                else
                {
                    // Hyper Overdrive octave lead + bright chord shimmer
                    float af = arpNotes[(step16 * 2) % arpNotes.Length] * 2f;
                    float arpEnv = Mathf.Exp(-step16Frac * 6f);
                    float pulse = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * af * t));
                    float fifth = Mathf.Sin(2f * Mathf.PI * af * 1.5f * t);
                    sample = (pulse * 0.22f + fifth * 0.16f) * arpEnv;
                }

                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(hyperLead ? "PulseOverdriveLoop" : "PulseBgmLoop", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildCrystalChime(float baseFreq, float duration)
        {
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 22f);
                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * baseFreq * 1.5f * t) * 0.3f
                        + Mathf.Sin(2f * Mathf.PI * baseFreq * 2.0f * t) * 0.15f;
                data[i] = s * env * 0.7f;
            }
            var clip = AudioClip.Create("PulseChime", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildGrazeWhooshChime()
        {
            float duration = 0.24f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(101);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;
                float whooshEnv = Mathf.Sin(p * Mathf.PI) * 0.22f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * whooshEnv;

                float chimeEnv = Mathf.Exp(-t * 16f);
                float freq = Mathf.Lerp(587.33f, 1174.66f, p * p);
                float chime = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t)) * chimeEnv * 0.55f;

                data[i] = Mathf.Clamp(noise + chime, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("PulseGraze", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildSweep(float startFreq, float endFreq, float duration, float gain)
        {
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;
                float f = Mathf.Lerp(startFreq, endFreq, p);
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = (1f - p) * Mathf.Min(1f, p * 18f);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            var clip = AudioClip.Create("PulseSweep", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildSmashImpact()
        {
            float duration = 0.30f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(303);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float subEnv = Mathf.Exp(-t * 15f);
                float subFreq = 150f * Mathf.Exp(-t * 12f) + 45f;
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * subEnv * 0.65f;

                float shatterEnv = Mathf.Exp(-t * 20f);
                float sparkle = Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Exp(-t * 25f) * 0.35f;
                float crunch = ((float)rng.NextDouble() * 2f - 1f) * shatterEnv * 0.45f;

                data[i] = Mathf.Clamp(sub + crunch + sparkle, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("PulseSmash", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildOverdriveRiser()
        {
            float duration = 0.45f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;
                float f = Mathf.Lerp(180f, 1200f, p * p);
                phase += 2f * Mathf.PI * f / SampleRate;
                float chord = Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 1.5f) * 0.3f + Mathf.Sin(phase * 2f) * 0.2f;
                float env = Mathf.Sin(p * Mathf.PI);
                data[i] = Mathf.Clamp(chord * env * 0.85f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("PulseOverdriveStart", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildCrashGlitch()
        {
            float duration = 0.55f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(999);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 6.5f);
                float boom = Mathf.Sin(2f * Mathf.PI * (95f * Mathf.Exp(-t * 6f) + 28f) * t) * env * 0.7f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 9f) * 0.55f;
                data[i] = Mathf.Clamp(boom + noise, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("PulseCrash", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
