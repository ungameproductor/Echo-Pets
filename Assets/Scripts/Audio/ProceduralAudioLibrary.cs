using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Audio
{
    /// <summary>
    /// Builds short generated clips so audio feedback works without imported wav files.
    /// </summary>
    public static class ProceduralAudioLibrary
    {
        private const int SampleRate = 22050;
        private static readonly Dictionary<SoundId, AudioClip> OneShots = new Dictionary<SoundId, AudioClip>();
        private static readonly Dictionary<MusicCue, AudioClip> Music = new Dictionary<MusicCue, AudioClip>();

        public static AudioClip GetSfx(SoundId id)
        {
            if (OneShots.TryGetValue(id, out AudioClip existing) && existing != null)
            {
                return existing;
            }

            AudioClip clip = BuildSfx(id);
            OneShots[id] = clip;
            return clip;
        }

        public static AudioClip GetMusic(MusicCue cue)
        {
            if (cue == MusicCue.None) return null;
            if (Music.TryGetValue(cue, out AudioClip existing) && existing != null)
            {
                return existing;
            }

            AudioClip clip = BuildMusic(cue);
            Music[cue] = clip;
            return clip;
        }

        private static AudioClip BuildSfx(SoundId id)
        {
            switch (id)
            {
                case SoundId.UiClick:
                    return Tone("ui_click", 0.07f, 880f, 0.35f);
                case SoundId.UiNavigate:
                    return Tone("ui_nav", 0.09f, 660f, 0.3f);
                case SoundId.UiSuccess:
                    return Chord("ui_ok", 0.18f, new[] { 523f, 784f }, 0.32f);
                case SoundId.UiError:
                    return Tone("ui_err", 0.16f, 180f, 0.4f, square: true);
                case SoundId.Reward:
                    return Chord("reward", 0.28f, new[] { 523f, 659f, 784f }, 0.3f);
                case SoundId.Purchase:
                    return Chord("buy", 0.2f, new[] { 392f, 523f }, 0.28f);
                case SoundId.CareFeed:
                    return Tone("feed", 0.14f, 520f, 0.28f);
                case SoundId.CareClean:
                    return Noise("clean", 0.12f, 0.18f);
                case SoundId.CareBath:
                    return Noise("bath", 0.18f, 0.16f);
                case SoundId.CareSleep:
                    return Tone("sleep", 0.22f, 240f, 0.22f);
                case SoundId.CarePlay:
                    return Chord("play", 0.16f, new[] { 587f, 880f }, 0.26f);
                case SoundId.CareCure:
                    return Chord("cure", 0.2f, new[] { 440f, 659f }, 0.26f);
                case SoundId.MinigameStart:
                    return Chord("mg_start", 0.2f, new[] { 392f, 587f, 784f }, 0.3f);
                case SoundId.MinigameHit:
                    return Tone("mg_hit", 0.08f, 980f, 0.28f);
                case SoundId.MinigameMiss:
                    return Tone("mg_miss", 0.12f, 140f, 0.35f, square: true);
                case SoundId.MinigameEnd:
                    return Chord("mg_end", 0.26f, new[] { 349f, 440f, 523f }, 0.3f);
                default:
                    return Tone("test", 0.25f, 440f, 0.4f);
            }
        }

        private static AudioClip BuildMusic(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Minigame:
                    return Pad("music_play", 2.4f, new[] { 392f, 494f, 587f }, 0.11f);
                case MusicCue.Menu:
                    return Pad("music_menu", 3.2f, new[] { 196f, 247f, 294f }, 0.09f);
                default:
                    return Pad("music_home", 3.6f, new[] { 261f, 329f, 392f }, 0.08f);
            }
        }

        private static AudioClip Tone(string name, float seconds, float hz, float gain, bool square = false)
        {
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = 1f - i / (float)samples;
                float wave = square
                    ? (Mathf.Sin(2f * Mathf.PI * hz * t) >= 0f ? 1f : -1f)
                    : Mathf.Sin(2f * Mathf.PI * hz * t);
                data[i] = wave * gain * env * env;
            }

            return ClipFrom(name, data);
        }

        private static AudioClip Chord(string name, float seconds, float[] hz, float gain)
        {
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[samples];
            float inv = 1f / hz.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = 1f - i / (float)samples;
                float mix = 0f;
                for (int n = 0; n < hz.Length; n++)
                {
                    mix += Mathf.Sin(2f * Mathf.PI * hz[n] * t);
                }

                data[i] = mix * inv * gain * env;
            }

            return ClipFrom(name, data);
        }

        private static AudioClip Noise(string name, float seconds, float gain)
        {
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float env = 1f - i / (float)samples;
                data[i] = (Random.value * 2f - 1f) * gain * env;
            }

            return ClipFrom(name, data);
        }

        private static AudioClip Pad(string name, float seconds, float[] hz, float gain)
        {
            int samples = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[samples];
            float inv = 1f / hz.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float trem = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float mix = 0f;
                for (int n = 0; n < hz.Length; n++)
                {
                    mix += Mathf.Sin(2f * Mathf.PI * hz[n] * t);
                }

                data[i] = mix * inv * gain * trem;
            }

            return ClipFrom(name, data);
        }

        private static AudioClip ClipFrom(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
