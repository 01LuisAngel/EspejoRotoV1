using System;
using System.Collections.Generic;
using UnityEngine;

namespace EspejoRoto
{
    /// <summary>
    /// Réplica de la Web Audio API del original: cinco ambientes sintetizados con fundido cruzado
    /// y el tecleo de máquina de escribir. Debe estar en el mismo objeto que el AudioListener.
    /// Nota: OnAudioFilterRead no existe en WebGL.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public class ProceduralAudio : MonoBehaviour
    {
        public List<KeyedClip> overrideClips = new List<KeyedClip>();
        public float fadeSeconds = 2.2f;

        private struct Biquad
        {
            private double b0, b1, b2, a1, a2, x1, x2, y1, y2;

            public static Biquad LowPass(double frequency, double qDecibels, double sampleRate)
            {
                double w = 2 * Math.PI * frequency / sampleRate;
                double alpha = Math.Sin(w) / (2 * Math.Pow(10, qDecibels / 20));
                double cos = Math.Cos(w);
                double a0 = 1 + alpha;
                return new Biquad
                {
                    b0 = (1 - cos) / 2 / a0, b1 = (1 - cos) / a0, b2 = (1 - cos) / 2 / a0,
                    a1 = -2 * cos / a0, a2 = (1 - alpha) / a0
                };
            }

            public static Biquad BandPass(double frequency, double q, double sampleRate)
            {
                double w = 2 * Math.PI * frequency / sampleRate;
                double alpha = Math.Sin(w) / (2 * q);
                double a0 = 1 + alpha;
                return new Biquad
                {
                    b0 = alpha / a0, b1 = 0, b2 = -alpha / a0,
                    a1 = -2 * Math.Cos(w) / a0, a2 = (1 - alpha) / a0
                };
            }

            public double Process(double x)
            {
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                return y;
            }
        }

        private class Track
        {
            public string key;
            public double[] notes;
            public double wind;
            public double pulse;
            public double[] notePhase;
            public double[] lfoPhase;
            public double pulsePhase;
            public double pulseTonePhase;
            public Biquad lowPass;
            public Biquad windFilter;
            public int noisePosition;
            public double level;
            public AudioSource source;
        }

        private struct Click
        {
            public bool active;
            public double position;
            public double rate;
            public float gain;
            public Biquad filter;
        }

        private Track[] tracks;
        private float[] windNoise;
        private float[] clickNoise;
        private readonly Click[] clicks = new Click[4];
        private readonly object clickLock = new object();
        private System.Random random;
        private double sampleRate;
        private int nextClick;

        private volatile int currentTrack = -1;
        private volatile bool paused;
        private volatile float musicGain;
        private volatile bool ready;

        private VolumePrefs music;
        private VolumePrefs typing;
        private int typedCount;
        private float lastClickTime;

        public float MusicVolume
        {
            get => music.volume;
            set { music.volume = Mathf.Clamp01(value); SaveMusic(); }
        }

        public bool MusicMuted
        {
            get => music.muted;
            set { music.muted = value; SaveMusic(); }
        }

        public float TypeVolume
        {
            get => typing.volume;
            set { typing.volume = Mathf.Clamp01(value); SaveSystem.WriteVolume(SaveSystem.TypeKey, typing); }
        }

        public bool TypeMuted
        {
            get => typing.muted;
            set { typing.muted = value; SaveSystem.WriteVolume(SaveSystem.TypeKey, typing); }
        }

        private void Awake()
        {
            music = SaveSystem.ReadVolume(SaveSystem.MusicKey, 0.4f);
            typing = SaveSystem.ReadVolume(SaveSystem.TypeKey, 0.5f);
            musicGain = music.muted ? 0f : music.volume;
            sampleRate = AudioSettings.outputSampleRate;
            random = new System.Random();

            windNoise = new float[(int)sampleRate * 4];
            double brown = 0;
            for (int i = 0; i < windNoise.Length; i++)
            {
                brown = (brown + 0.02 * (random.NextDouble() * 2 - 1)) / 1.02;
                windNoise[i] = (float)(brown * 3);
            }

            clickNoise = new float[(int)(sampleRate * 0.04)];
            for (int i = 0; i < clickNoise.Length; i++)
                clickNoise[i] = (float)((random.NextDouble() * 2 - 1) * Math.Pow(1 - (double)i / clickNoise.Length, 5));

            tracks = new[]
            {
                CreateTrack("investigacion", new[] { 110.0, 164.8, 220.0 }, 700, 0.10, 0),
                CreateTrack("oficina", new[] { 98.0, 146.8, 196.0, 246.9 }, 600, 0.04, 0),
                CreateTrack("suspenso", new[] { 55.0, 58.3, 110.0, 155.6 }, 420, 0.18, 1.1),
                CreateTrack("forense", new[] { 73.4, 110.0, 311.1, 329.6 }, 900, 0.05, 0),
                CreateTrack("revelacion", new[] { 65.4, 98.0, 155.6, 196.0, 233.1 }, 1100, 0.10, 1.7)
            };
            ready = true;
        }

        private Track CreateTrack(string key, double[] notes, double cutoff, double wind, double pulse)
        {
            var track = new Track
            {
                key = key,
                notes = notes,
                wind = wind,
                pulse = pulse,
                notePhase = new double[notes.Length],
                lfoPhase = new double[notes.Length],
                lowPass = Biquad.LowPass(cutoff, 1, sampleRate),
                windFilter = Biquad.BandPass(cutoff * 0.7, 1, sampleRate)
            };
            KeyedClip custom = overrideClips.Find(item => item.key == key && item.clip != null);
            if (custom == null) return track;
            // En un objeto hijo, para no alterar la cadena de OnAudioFilterRead del AudioListener.
            var holder = new GameObject("Pista " + key);
            holder.transform.SetParent(transform, false);
            track.source = holder.AddComponent<AudioSource>();
            track.source.clip = custom.clip;
            track.source.loop = true;
            track.source.playOnAwake = false;
            track.source.volume = 0f;
            return track;
        }

        private void SaveMusic()
        {
            musicGain = music.muted ? 0f : music.volume;
            SaveSystem.WriteVolume(SaveSystem.MusicKey, music);
        }

        /// <summary>Cambia de ambiente con fundido cruzado. Cadena vacía = silencio.</summary>
        public void PlayTrack(string key)
        {
            if (tracks == null) return;
            currentTrack = Array.FindIndex(tracks, track => track.key == key);
        }

        public void SetPaused(bool value)
        {
            paused = value;
        }

        public void TypeKey(char c)
        {
            if (typing.muted || typing.volume <= 0f || !char.IsLetterOrDigit(c)) return;
            if (typedCount++ % 2 != 0) return;                          // 1 de cada 2 caracteres
            if (Time.unscaledTime - lastClickTime < 0.055f) return;     // y no antes de 55 ms
            lastClickTime = Time.unscaledTime;
            PlayClick();
        }

        public void TestClick()
        {
            if (!typing.muted) PlayClick();
        }

        private void PlayClick()
        {
            if (!ready) return;
            double frequency = 1700 + UnityEngine.Random.value * 900;
            var click = new Click
            {
                active = true,
                rate = 0.85 + UnityEngine.Random.value * 0.3,
                gain = typing.volume * 0.5f * (0.75f + UnityEngine.Random.value * 0.25f),
                filter = Biquad.BandPass(frequency, 1.4, sampleRate)
            };
            lock (clickLock)
            {
                clicks[nextClick] = click;
                nextClick = (nextClick + 1) % clicks.Length;
            }
        }

        // Pistas externas opcionales: mismo fundido de potencia constante.
        private void Update()
        {
            if (tracks == null) return;
            for (int i = 0; i < tracks.Length; i++)
            {
                Track track = tracks[i];
                if (track.source == null) continue;
                bool wanted = !paused && i == currentTrack;
                track.level = Mathf.MoveTowards((float)track.level, wanted ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
                track.source.volume = musicGain * Mathf.Sin((float)track.level * Mathf.PI * 0.5f);
                if (wanted && !track.source.isPlaying) track.source.Play();
                else if (!wanted && track.level <= 0 && track.source.isPlaying) track.source.Pause();
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!ready) return;
            int frames = data.Length / channels;
            double step = 1.0 / (fadeSeconds * sampleRate);

            for (int t = 0; t < tracks.Length; t++)
            {
                Track track = tracks[t];
                if (track.source != null) continue;
                double target = !paused && t == currentTrack ? 1 : 0;
                if (target <= 0 && track.level <= 0) continue;
                for (int frame = 0; frame < frames; frame++)
                {
                    if (track.level < target) track.level = Math.Min(target, track.level + step);
                    else if (track.level > target) track.level = Math.Max(target, track.level - step);
                    float sample = (float)(NextSample(track) * musicGain * Math.Sin(track.level * Math.PI * 0.5));
                    for (int channel = 0; channel < channels; channel++) data[frame * channels + channel] += sample;
                }
            }

            lock (clickLock)
            {
                for (int i = 0; i < clicks.Length; i++)
                {
                    if (!clicks[i].active) continue;
                    for (int frame = 0; frame < frames; frame++)
                    {
                        int index = (int)clicks[i].position;
                        if (index >= clickNoise.Length)
                        {
                            clicks[i].active = false;
                            break;
                        }
                        float sample = (float)clicks[i].filter.Process(clickNoise[index]) * clicks[i].gain;
                        clicks[i].position += clicks[i].rate;
                        for (int channel = 0; channel < channels; channel++) data[frame * channels + channel] += sample;
                    }
                }
            }
        }

        private double NextSample(Track track)
        {
            int count = track.notes.Length;
            double tones = 0;
            for (int i = 0; i < count; i++)
            {
                double lfo = Math.Sin(2 * Math.PI * track.lfoPhase[i]);
                double amplitude = 0.5 / count + lfo * 0.3 / count;
                double phase = track.notePhase[i];
                double wave = i < 2
                    ? Math.Sin(2 * Math.PI * phase)
                    : 1 - 4 * Math.Abs((phase + 0.25) % 1 - 0.5);
                tones += wave * amplitude;
                track.notePhase[i] = (phase + track.notes[i] / sampleRate) % 1;
                track.lfoPhase[i] = (track.lfoPhase[i] + (0.05 + i * 0.031) / sampleRate) % 1;
            }
            if (track.pulse > 0)
            {
                double amplitude = 0.16 + 0.16 * Math.Sin(2 * Math.PI * track.pulsePhase);
                tones += Math.Sin(2 * Math.PI * track.pulseTonePhase) * amplitude;
                track.pulsePhase = (track.pulsePhase + track.pulse / sampleRate) % 1;
                track.pulseTonePhase = (track.pulseTonePhase + track.notes[0] / sampleRate) % 1;
            }
            double filtered = track.lowPass.Process(tones);
            double wind = track.windFilter.Process(windNoise[track.noisePosition]) * track.wind;
            track.noisePosition = (track.noisePosition + 1) % windNoise.Length;
            return filtered + wind;
        }
    }
}
