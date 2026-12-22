#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Fills the screen behind the UI with a purple and pink glow and slowly drifting, strongly blurred notes, like
    ///     music seen through frosted glass.
    /// </summary>
    /// <remarks>
    ///     Notes never vanish abruptly. Each note either drifts up until it has fully left the screen, or it dissolves
    ///     on the way: it swells and fades while a few small notes float out of it, a soft puff rather than an
    ///     explosion. A note then starts again below the screen. The blur is one USS <c>filter</c> on the note layer,
    ///     so it costs a single extra pass. The animation only runs while the backdrop is active or fading out.
    /// </remarks>
    public sealed class MusicBackdrop : VisualElement
    {
        private const int NoteCount = 16;
        private const float FadeSeconds = 1.2f;
        private const float DissolveChance = 0.45f;
        private const float DissolveSeconds = 1.1f;

        private static readonly string[] Glyphs = { "♩", "♪", "♫", "♬", "\U0001D15E", "\U0001D160" };

        private static readonly Color[] Palette =
        {
            new Color32(0xb4, 0x6c, 0xff, 0xff),
            new Color32(0xff, 0x6e, 0xc7, 0xff),
            new Color32(0xff, 0xa8, 0xc8, 0xff),
            new Color32(0x8a, 0x7d, 0xff, 0xff),
        };

        private readonly List<Note> notes = new();
        private readonly List<Puff> puffs = new();
        private readonly VisualElement noteLayer;
        private readonly IVisualElementScheduledItem animation;
        private bool active;
        private float idle;

        /// <summary>
        ///     Initializes a new instance of the <see cref="MusicBackdrop"/> class.
        /// </summary>
        public MusicBackdrop()
        {
            AddToClassList("music-backdrop");
            pickingMode = PickingMode.Ignore;

            foreach (var tint in new[] { "purple", "pink", "rose" })
            {
                var glow = new VisualElement { pickingMode = PickingMode.Ignore };
                glow.AddToClassList("backdrop-glow");
                glow.AddToClassList("backdrop-glow--" + tint);
                Add(glow);
            }

            noteLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            noteLayer.AddToClassList("backdrop-notes");
            Add(noteLayer);

            for (var index = 0; index < NoteCount; index++)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("backdrop-note");
                noteLayer.Add(label);
                var note = new Note(label);
                note.Restart(Random.value * 1.1f);
                notes.Add(note);
            }

            animation = schedule.Execute(Animate).Every(33);
            animation.Pause();
        }

        /// <summary>
        ///     Gets or sets a value indicating whether the backdrop glows; it fades in and out.
        /// </summary>
        public bool Active
        {
            get
            {
                return active;
            }

            set
            {
                active = value;
                EnableInClassList("active", value);
                if (value)
                {
                    idle = 0f;
                    animation.Resume();
                }
            }
        }

        private static Color PaletteColor() => Palette[Random.Range(0, Palette.Length)];

        private void Animate(TimerState timer)
        {
            var seconds = Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            if (!active)
            {
                // Keep moving while the USS opacity transition fades the layer out, then stop the timer.
                idle += seconds;
                if (idle > FadeSeconds)
                {
                    animation.Pause();
                    return;
                }
            }

            var size = layout.size;
            foreach (var note in notes)
            {
                if (note.Advance(seconds, size))
                {
                    SpawnPuff(note, size);
                }
            }

            for (var index = puffs.Count - 1; index >= 0; index--)
            {
                if (!puffs[index].Advance(seconds))
                {
                    puffs.RemoveAt(index);
                }
            }
        }

        private void SpawnPuff(Note note, Vector2 size)
        {
            var center = note.Center(size);
            var count = Random.Range(5, 8);
            for (var index = 0; index < count; index++)
            {
                var angle = ((index / (float)count) * Mathf.PI * 2f) + Random.Range(-0.3f, 0.3f);
                var label = new Label(Glyphs[Random.Range(0, Glyphs.Length)]) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("backdrop-note");
                label.style.fontSize = Random.Range(18f, 32f);
                label.style.color = note.Color;
                noteLayer.Add(label);
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(22f, 55f);
                puffs.Add(new Puff(label, center, velocity + new Vector2(0f, -12f), Random.Range(1.4f, 2.1f)));
            }
        }

        /// <summary>
        ///     Moves one large note upward with a gentle sway; it leaves the screen or dissolves, then starts again.
        /// </summary>
        private sealed class Note
        {
            private readonly Label label;
            private float x;
            private float y;
            private float speed;
            private float phase;
            private float fontSize;
            private float dissolveAt;
            private float dissolving = -1f;

            public Note(Label label)
            {
                this.label = label;
            }

            public Color Color { get; private set; }

            public void Restart(float startY)
            {
                x = Random.value;
                y = startY;
                speed = Random.Range(0.025f, 0.06f);
                phase = Random.value * Mathf.PI * 2f;
                fontSize = Random.Range(60f, 140f);
                Color = PaletteColor();
                // The dissolve point must lie ahead of the start, otherwise a note would puff the moment it appears.
                dissolveAt = Random.value < DissolveChance ? Mathf.Min(Random.Range(0.1f, 0.65f), startY - 0.15f) : float.NegativeInfinity;
                if (dissolveAt < 0.05f)
                {
                    dissolveAt = float.NegativeInfinity;
                }
                dissolving = -1f;
                label.text = Glyphs[Random.Range(0, Glyphs.Length)];
                label.style.fontSize = fontSize;
                label.style.color = Color;
                label.style.opacity = 1f;
                label.style.scale = new Scale(Vector2.one);
            }

            public Vector2 Center(Vector2 size) => new((x * size.x) + (fontSize * 0.3f), (y * size.y) + (fontSize * 0.6f));

            /// <summary>
            ///     Advances the note.
            /// </summary>
            /// <param name="seconds">The elapsed time.</param>
            /// <param name="size">The size of the backdrop.</param>
            /// <returns>Whether the note just started to dissolve and its puff should be spawned.</returns>
            public bool Advance(float seconds, Vector2 size)
            {
                var startedDissolving = false;
                y -= speed * seconds;
                phase += seconds * 0.8f;
                if (dissolving < 0f && y <= dissolveAt)
                {
                    dissolving = 0f;
                    startedDissolving = true;
                }

                if (dissolving >= 0f)
                {
                    dissolving += seconds;
                    var progress = Mathf.Clamp01(dissolving / DissolveSeconds);
                    label.style.opacity = 1f - (progress * progress);
                    var scale = 1f + (0.35f * progress);
                    label.style.scale = new Scale(new Vector2(scale, scale));
                    if (progress >= 1f)
                    {
                        Restart(1.05f + (Random.value * 0.3f));
                    }
                }
                else if ((y * size.y) + (fontSize * 1.6f) < 0f)
                {
                    // Only once the glyph and its blur are completely above the screen.
                    Restart(1.05f + (Random.value * 0.3f));
                }

                var sway = Mathf.Sin(phase) * 0.04f;
                label.style.translate = new Translate((x + sway) * size.x, y * size.y);
                label.style.rotate = new Rotate(Mathf.Sin(phase * 0.7f) * 18f);
                return startedDissolving;
            }
        }

        /// <summary>
        ///     Floats one small note out of a dissolving note; it fades in briefly, drifts, slows down and fades out.
        /// </summary>
        private sealed class Puff
        {
            private readonly Label label;
            private readonly float lifetime;
            private Vector2 position;
            private Vector2 velocity;
            private float age;

            public Puff(Label label, Vector2 position, Vector2 velocity, float lifetime)
            {
                this.label = label;
                this.position = position;
                this.velocity = velocity;
                this.lifetime = lifetime;
                label.style.opacity = 0f;
            }

            public bool Advance(float seconds)
            {
                age += seconds;
                if (age >= lifetime)
                {
                    label.RemoveFromHierarchy();
                    return false;
                }

                velocity *= 1f - (0.9f * seconds);
                position += velocity * seconds;
                var progress = age / lifetime;
                label.style.translate = new Translate(position.x, position.y);
                label.style.opacity = Mathf.Min(progress * 5f, 1f) * (1f - progress);
                label.style.rotate = new Rotate(progress * 40f);
                return true;
            }
        }
    }
}
