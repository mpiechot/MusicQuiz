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
    ///     The blur is one USS <c>filter</c> on the note layer, so it costs a single extra pass. The animation only
    ///     runs while the backdrop is active or fading out.
    /// </remarks>
    public sealed class MusicBackdrop : VisualElement
    {
        private const int NoteCount = 16;
        private const float FadeSeconds = 1.2f;

        private static readonly string[] Glyphs = { "♩", "♪", "♫", "♬", "\U0001D15E", "\U0001D160" };

        private static readonly Color[] Palette =
        {
            new Color32(0xb4, 0x6c, 0xff, 0xff),
            new Color32(0xff, 0x6e, 0xc7, 0xff),
            new Color32(0xff, 0xa8, 0xc8, 0xff),
            new Color32(0x8a, 0x7d, 0xff, 0xff),
        };

        private readonly List<Note> notes = new();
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
                var label = new Label(Glyphs[index % Glyphs.Length]) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("backdrop-note");
                label.style.fontSize = Random.Range(60f, 140f);
                label.style.color = Palette[index % Palette.Length];
                noteLayer.Add(label);
                notes.Add(new Note(label, Random.value, Random.value, Random.Range(0.025f, 0.06f), Random.value * Mathf.PI * 2f));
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

        private void Animate(TimerState timer)
        {
            var seconds = timer.deltaTime / 1000f;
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
                note.Advance(seconds, size);
            }
        }

        /// <summary>
        ///     Moves one note upward with a gentle sway and wraps it to the bottom when it leaves the screen.
        /// </summary>
        private sealed class Note
        {
            private readonly Label label;
            private readonly float x;
            private readonly float speed;
            private float y;
            private float phase;

            public Note(Label label, float x, float y, float speed, float phase)
            {
                this.label = label;
                this.x = x;
                this.y = y;
                this.speed = speed;
                this.phase = phase;
            }

            public void Advance(float seconds, Vector2 size)
            {
                y -= speed * seconds;
                if (y < -0.2f)
                {
                    y = 1.1f;
                }

                phase += seconds * 0.8f;
                var sway = Mathf.Sin(phase) * 0.04f;
                label.style.translate = new Translate((x + sway) * size.x, y * size.y);
                label.style.rotate = new Rotate(Mathf.Sin(phase * 0.7f) * 18f);
            }
        }
    }
}
