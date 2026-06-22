using System.Collections.Generic;
using UnityEngine;

namespace ZeroMinute
{
    public static class AudioSynth
    {
        public enum Tone
        {
            Pickup,
            Core,
            Damage,
            Heal,
            Jump,
            Unlock,
            PhaseIn,
            PhaseOut,
            Pulse,
            Anchor,
            Gate,
            Checkpoint,
            Enemy,
            Lore,
            Buy,
            Error,
            Click
        }

        private static readonly Dictionary<Tone, AudioClip> Clips = new Dictionary<Tone, AudioClip>();

        public static void Play(Vector3 position, Tone tone, float volume)
        {
            if (!Clips.TryGetValue(tone, out AudioClip clip))
            {
                clip = CreateClip(tone);
                Clips[tone] = clip;
            }
            AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(volume));
        }

        public static AudioSource CreateAmbient(GameObject host)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.clip = CreateAmbientClip();
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 0f;
            source.volume = 0.16f;
            source.Play();
            return source;
        }

        private static AudioClip CreateClip(Tone tone)
        {
            (float frequency, float duration, int steps) = tone switch
            {
                Tone.Pickup => (880f, 0.14f, 2),
                Tone.Core => (220f, 0.85f, 4),
                Tone.Damage => (85f, 0.25f, 1),
                Tone.Heal => (520f, 0.32f, 3),
                Tone.Jump => (280f, 0.12f, 1),
                Tone.Unlock => (330f, 0.55f, 4),
                Tone.PhaseIn => (170f, 0.36f, 3),
                Tone.PhaseOut => (360f, 0.28f, 2),
                Tone.Pulse => (105f, 0.5f, 2),
                Tone.Anchor => (440f, 0.42f, 3),
                Tone.Gate => (120f, 0.65f, 1),
                Tone.Checkpoint => (260f, 0.65f, 4),
                Tone.Enemy => (70f, 0.22f, 1),
                Tone.Lore => (210f, 0.22f, 2),
                Tone.Buy => (660f, 0.28f, 3),
                Tone.Error => (115f, 0.18f, 1),
                _ => (500f, 0.1f, 1)
            };

            const int sampleRate = 44100;
            int length = Mathf.CeilToInt(duration * sampleRate);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Pow(1f - i / (float)length, 1.8f);
                float step = Mathf.Floor(t / Mathf.Max(0.04f, duration / steps));
                float f = frequency * (1f + step * 0.18f);
                float wave = Mathf.Sin(Mathf.PI * 2f * f * t);
                if (tone == Tone.Damage || tone == Tone.Enemy || tone == Tone.Error)
                {
                    wave = wave * 0.65f + Random.value * 0.18f - 0.09f;
                }
                data[i] = wave * envelope * 0.38f;
            }

            AudioClip clip = AudioClip.Create($"ZM_{tone}", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientClip()
        {
            const int sampleRate = 22050;
            const float duration = 8f;
            int length = Mathf.CeilToInt(duration * sampleRate);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float drone = Mathf.Sin(t * Mathf.PI * 2f * 43f) * 0.33f;
                drone += Mathf.Sin(t * Mathf.PI * 2f * 67f) * 0.12f;
                float pulse = Mathf.Sin(t * Mathf.PI * 2f * 0.125f) * 0.5f + 0.5f;
                data[i] = drone * (0.22f + pulse * 0.08f);
            }
            AudioClip clip = AudioClip.Create("ZeroMinute_Ambient", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
