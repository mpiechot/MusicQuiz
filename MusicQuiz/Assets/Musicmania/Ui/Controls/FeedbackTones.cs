#nullable enable

using UnityEngine;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Synthesizes the short answer sounds of the quiz, so no audio files are needed.
    /// </summary>
    /// <remarks>
    ///     The clips are created on first use on the main thread and live for the app lifetime.
    /// </remarks>
    public static class FeedbackTones
    {
        private const int SampleRate = 44100;
        private static AudioClip? correct;
        private static AudioClip? close;
        private static AudioClip? wrong;
        private static AudioClip? unlocked;
        private static AudioClip? perfect;

        /// <summary>
        ///     Gets a rising major arpeggio for a correct answer.
        /// </summary>
        public static AudioClip Correct => correct ??= Create("correct", (523.25f, 0.09f), (659.25f, 0.09f), (783.99f, 0.09f), (1046.5f, 0.22f));

        /// <summary>
        ///     Gets two short equal tones for an almost correct answer.
        /// </summary>
        public static AudioClip Close => close ??= Create("close", (659.25f, 0.1f), (0f, 0.05f), (659.25f, 0.14f));

        /// <summary>
        ///     Gets a low falling tone for an incorrect answer.
        /// </summary>
        public static AudioClip Wrong => wrong ??= Create("wrong", (220f, 0.12f), (174.61f, 0.24f));

        /// <summary>
        ///     Gets a quick rising arpeggio over two octaves for unlocking the next round.
        /// </summary>
        public static AudioClip Unlocked => unlocked ??= Create("unlocked", (523.25f, 0.07f), (659.25f, 0.07f), (783.99f, 0.07f), (1046.5f, 0.07f), (1318.5f, 0.07f), (1568f, 0.35f));

        /// <summary>
        ///     Gets a short fanfare for answering every question of a round.
        /// </summary>
        public static AudioClip Perfect => perfect ??= Create("perfect", (392f, 0.1f), (523.25f, 0.1f), (659.25f, 0.1f), (783.99f, 0.22f), (0f, 0.06f), (659.25f, 0.1f), (783.99f, 0.1f), (1046.5f, 0.5f));

        private static AudioClip Create(string name, params (float Frequency, float Seconds)[] notes)
        {
            var total = 0;
            foreach (var note in notes)
            {
                total += Mathf.RoundToInt(note.Seconds * SampleRate);
            }

            var samples = new float[total];
            var offset = 0;
            foreach (var (frequency, seconds) in notes)
            {
                var length = Mathf.RoundToInt(seconds * SampleRate);
                for (var index = 0; index < length && frequency > 0f; index++)
                {
                    var time = index / (float)SampleRate;

                    // A short attack and an exponential decay keep the tone soft and avoid clicks.
                    var envelope = Mathf.Min(1f, time * 200f) * Mathf.Exp(-time * 6f) * Mathf.Min(1f, (length - index) / 400f);
                    var wave = Mathf.Sin(2f * Mathf.PI * frequency * time) + (0.25f * Mathf.Sin(4f * Mathf.PI * frequency * time));
                    samples[offset + index] = 0.25f * envelope * wave;
                }

                offset += length;
            }

            var clip = AudioClip.Create("Musicmania " + name, total, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
