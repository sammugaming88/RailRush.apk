using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// All audio is synthesised at startup - no audio files ship with the project.
    /// Short effects for coins, jumps, landings, crashes and power-ups, plus an
    /// eight second music loop. Both channels respect the settings screen.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        const int SampleRate = 44100;

        AudioSource sfxSource;
        AudioSource musicSource;

        AudioClip coinClip;
        AudioClip jumpClip;
        AudioClip landClip;
        AudioClip crashClip;
        AudioClip powerClip;
        AudioClip buttonClip;
        AudioClip unlockClip;
        AudioClip missionClip;

        public void Initialize(bool sfxEnabled, bool musicEnabled)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;

            coinClip = BuildCoin();
            jumpClip = BuildJump();
            landClip = BuildLand();
            crashClip = BuildCrash();
            powerClip = BuildPowerUp();
            buttonClip = BuildButton();
            unlockClip = BuildUnlock();
            missionClip = BuildMission();

            musicSource.clip = BuildMusicLoop();
            ApplySettings(sfxEnabled, musicEnabled);
        }

        public void ApplySettings(bool sfxEnabled, bool musicEnabled)
        {
            if (sfxSource != null) sfxSource.mute = !sfxEnabled;

            if (musicSource == null) return;
            musicSource.mute = !musicEnabled;
            if (musicEnabled)
            {
                musicSource.volume = 0.22f;
                if (musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
            }
            else if (musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        public void PlayCoin() { Play(coinClip, 0.55f); }
        public void PlayJump() { Play(jumpClip, 0.5f); }
        public void PlayLand() { Play(landClip, 0.4f); }
        public void PlayCrash() { Play(crashClip, 0.85f); }
        public void PlayPowerUp() { Play(powerClip, 0.6f); }
        public void PlayButton() { Play(buttonClip, 0.45f); }
        public void PlayUnlock() { Play(unlockClip, 0.7f); }
        public void PlayMissionComplete() { Play(missionClip, 0.7f); }

        void Play(AudioClip clip, float volume)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        // ------------------------------------------------------------------
        // Synthesis
        // ------------------------------------------------------------------

        static AudioClip MakeClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float[] Buffer(float seconds)
        {
            return new float[Mathf.Max(16, Mathf.RoundToInt(seconds * SampleRate))];
        }

        static void AddTone(float[] buffer, float startSeconds, float durationSeconds, float frequency,
                            float amplitude, int waveform, float attack = 0.005f)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int length = Mathf.RoundToInt(durationSeconds * SampleRate);
            int attackSamples = Mathf.Max(1, Mathf.RoundToInt(attack * SampleRate));

            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index < 0 || index >= buffer.Length) continue;

                float t = i / (float)SampleRate;
                float phase = t * frequency;
                float value;

                switch (waveform)
                {
                    case 1: value = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.7f : -0.7f; break;
                    case 2: value = Mathf.PingPong(phase * 4f, 1f) * 2f - 1f; break;
                    default: value = Mathf.Sin(phase * Mathf.PI * 2f); break;
                }

                float attackGain = Mathf.Clamp01(i / (float)attackSamples);
                float release = 1f - Mathf.Clamp01(i / (float)length);
                buffer[index] += value * amplitude * attackGain * release * release;
            }
        }

        static void AddSweep(float[] buffer, float startSeconds, float durationSeconds, float fromHz, float toHz, float amplitude)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int length = Mathf.RoundToInt(durationSeconds * SampleRate);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index < 0 || index >= buffer.Length) continue;

                float progress = i / (float)length;
                float frequency = Mathf.Lerp(fromHz, toHz, progress);
                phase += frequency / SampleRate;

                float release = 1f - progress;
                buffer[index] += Mathf.Sin(phase * Mathf.PI * 2f) * amplitude * release * release;
            }
        }

        static void AddNoise(float[] buffer, float startSeconds, float durationSeconds, float amplitude, int seed)
        {
            int start = Mathf.RoundToInt(startSeconds * SampleRate);
            int length = Mathf.RoundToInt(durationSeconds * SampleRate);
            System.Random rng = new System.Random(seed);
            float smoothed = 0f;

            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index < 0 || index >= buffer.Length) continue;

                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                smoothed = Mathf.Lerp(smoothed, noise, 0.35f);

                float progress = i / (float)length;
                float release = 1f - progress;
                buffer[index] += smoothed * amplitude * release * release;
            }
        }

        static AudioClip BuildCoin()
        {
            float[] buffer = Buffer(0.16f);
            AddTone(buffer, 0f, 0.06f, 1046f, 0.32f, 0);
            AddTone(buffer, 0.05f, 0.1f, 1568f, 0.3f, 0);
            return MakeClip("RR_Coin", buffer);
        }

        static AudioClip BuildJump()
        {
            float[] buffer = Buffer(0.2f);
            AddSweep(buffer, 0f, 0.18f, 300f, 820f, 0.3f);
            return MakeClip("RR_Jump", buffer);
        }

        static AudioClip BuildLand()
        {
            float[] buffer = Buffer(0.14f);
            AddTone(buffer, 0f, 0.1f, 110f, 0.35f, 0);
            AddNoise(buffer, 0f, 0.09f, 0.22f, 41);
            return MakeClip("RR_Land", buffer);
        }

        static AudioClip BuildCrash()
        {
            float[] buffer = Buffer(0.55f);
            AddNoise(buffer, 0f, 0.45f, 0.5f, 77);
            AddTone(buffer, 0f, 0.35f, 70f, 0.45f, 0);
            AddSweep(buffer, 0.02f, 0.3f, 240f, 60f, 0.2f);
            return MakeClip("RR_Crash", buffer);
        }

        static AudioClip BuildPowerUp()
        {
            float[] buffer = Buffer(0.36f);
            AddTone(buffer, 0f, 0.1f, 523f, 0.26f, 2);
            AddTone(buffer, 0.08f, 0.1f, 659f, 0.26f, 2);
            AddTone(buffer, 0.16f, 0.18f, 784f, 0.28f, 2);
            return MakeClip("RR_Power", buffer);
        }

        static AudioClip BuildButton()
        {
            float[] buffer = Buffer(0.07f);
            AddTone(buffer, 0f, 0.05f, 720f, 0.22f, 1);
            return MakeClip("RR_Button", buffer);
        }

        static AudioClip BuildUnlock()
        {
            float[] buffer = Buffer(0.55f);
            AddTone(buffer, 0f, 0.1f, 587f, 0.24f, 0);
            AddTone(buffer, 0.09f, 0.1f, 740f, 0.24f, 0);
            AddTone(buffer, 0.18f, 0.1f, 880f, 0.26f, 0);
            AddTone(buffer, 0.27f, 0.24f, 1175f, 0.28f, 0);
            return MakeClip("RR_Unlock", buffer);
        }

        static AudioClip BuildMission()
        {
            float[] buffer = Buffer(0.4f);
            AddTone(buffer, 0f, 0.12f, 880f, 0.24f, 2);
            AddTone(buffer, 0.11f, 0.24f, 1320f, 0.26f, 2);
            return MakeClip("RR_Mission", buffer);
        }

        static AudioClip BuildMusicLoop()
        {
            const float beat = 0.5f;
            const int bars = 4;
            float seconds = beat * 4f * bars;
            float[] buffer = Buffer(seconds);

            float[] roots = { 110f, 87.31f, 130.81f, 98f };
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f },
                new[] { 174.61f, 220f, 261.63f },
                new[] { 261.63f, 329.63f, 392f },
                new[] { 196f, 246.94f, 293.66f }
            };

            for (int bar = 0; bar < bars; bar++)
            {
                float barStart = bar * beat * 4f;
                float root = roots[bar % roots.Length];
                float[] chord = chords[bar % chords.Length];

                for (int step = 0; step < 8; step++)
                {
                    AddTone(buffer, barStart + step * beat * 0.5f, beat * 0.45f, root, 0.16f, 1, 0.01f);
                }

                for (int step = 0; step < 8; step++)
                {
                    float note = chord[step % chord.Length];
                    if (step % 2 == 1) note *= 2f;
                    AddTone(buffer, barStart + step * beat * 0.5f, beat * 0.4f, note, 0.07f, 2, 0.02f);
                }

                for (int step = 0; step < 4; step++)
                {
                    AddNoise(buffer, barStart + step * beat + beat * 0.5f, 0.05f, 0.05f, 900 + bar * 10 + step);
                }
            }

            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] = Mathf.Clamp(buffer[i], -0.85f, 0.85f);
            }

            return MakeClip("RR_MusicLoop", buffer);
        }
    }
}
