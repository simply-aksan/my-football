using UnityEngine;

namespace PitchLegend.UI
{
    // Zero-dependency procedural Console & Stadium UI Audio Engine (100% offline, instant tactile juice!)
    public static class UISoundFX
    {
        public static bool Muted = false;

        private static AudioSource _source;
        private static AudioClip _clickClip;
        private static AudioClip _tabClip;
        private static AudioClip _confirmClip;
        private static AudioClip _coinClip;
        private static AudioClip _whistleClip;
        private static AudioClip _goalClip;

        private static void EnsureInit()
        {
            if (!Application.isPlaying) return;
            if (_source == null)
            {
                GameObject go = new GameObject("UISoundFXHost");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
            if (_clickClip == null)
            {
                _clickClip = SynthesizeTone(0.032f, 880f, 420f, 0.14f, noiseMix: 0.22f);
                _tabClip = SynthesizeTone(0.042f, 640f, 920f, 0.11f, noiseMix: 0.08f);
                _confirmClip = SynthesizeChord(0.14f, new[] { 523.25f, 659.25f, 783.99f }, 0.16f);
                _coinClip = SynthesizeTwoStep(0.16f, 1046.5f, 1567.98f, 0.15f);
                _whistleClip = SynthesizeWhistle(0.32f, 2680f, 0.13f);
                _goalClip = SynthesizeChord(0.42f, new[] { 261.63f, 329.63f, 392.00f, 523.25f }, 0.22f);
            }
        }

        public static void PlayClick() => Play(_clickClip, 0.7f);
        public static void PlayTab() => Play(_tabClip, 0.75f);
        public static void PlayConfirm() => Play(_confirmClip, 0.85f);
        public static void PlayCoin() => Play(_coinClip, 0.85f);
        public static void PlayWhistle() => Play(_whistleClip, 0.80f);
        public static void PlayGoal() => Play(_goalClip, 0.95f);

        private static void Play(AudioClip clip, float vol)
        {
            if (Muted || !Application.isPlaying) return;
            EnsureInit();
            if (_source != null && clip != null) _source.PlayOneShot(clip, vol);
        }

        private static AudioClip SynthesizeTone(float duration, float startHz, float endHz, float gain, float noiseMix)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(17);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / sr;
                float s = Mathf.Sin(phase);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (s * (1f - noiseMix) + n * noiseMix) * env * gain;
            }
            AudioClip c = AudioClip.Create("sfx_tone", samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthesizeTwoStep(float duration, float hz1, float hz2, float gain)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = t < 0.38f ? hz1 : hz2;
                float env = t < 0.38f ? Mathf.Clamp01(t * 25f) : Mathf.Pow(1f - ((t - 0.38f) / 0.62f), 1.6f);
                phase += (2f * Mathf.PI * freq) / sr;
                data[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f) * env * gain;
            }
            AudioClip c = AudioClip.Create("sfx_coin", samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthesizeChord(float duration, float[] freqs, float gain)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Clamp01(t * 32f) * Mathf.Pow(1f - t, 1.5f);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float w = 2f * Mathf.PI * freqs[k] * ((float)i / sr);
                    sum += Mathf.Sin(w) + 0.22f * Mathf.Sin(w * 2f);
                }
                data[i] = (sum / freqs.Length) * env * gain;
            }
            AudioClip c = AudioClip.Create("sfx_chord", samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthesizeWhistle(float duration, float baseHz, float gain)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Clamp01(t * 18f) * Mathf.Clamp01((1f - t) * 10f);
                float trill = Mathf.Sin(2f * Mathf.PI * 32f * ((float)i / sr));
                float freq = baseHz + trill * 115f;
                phase += (2f * Mathf.PI * freq) / sr;
                data[i] = Mathf.Sin(phase) * (0.75f + 0.25f * trill) * env * gain;
            }
            AudioClip c = AudioClip.Create("sfx_whistle", samples, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
