#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Draws a vinyl record with grooves, a colored center label with an optional number, an optional picture over
    ///     the grooves and an optional rainbow rim.
    /// </summary>
    /// <remarks>
    ///     The whole record, including the number, rotates while <see cref="Spinning"/> is set. Rotation and rainbow
    ///     animation run on the panel scheduler and pause when the element leaves the panel.
    /// </remarks>
    public sealed class VinylRecord : VisualElement
    {
        private static readonly Color Surface = new Color32(0x17, 0x17, 0x1e, 0xff);
        private static readonly Color Groove = new Color32(0x29, 0x29, 0x34, 0xff);
        private static readonly Color Sheen = new Color32(0xc5, 0xc1, 0xe1, 0x19);

        private readonly VisualElement art;
        private readonly CenterLabel center;
        private readonly RainbowRim rim;
        private bool spinning;
        private float angle;
        private IVisualElementScheduledItem? spin;
        private IVisualElementScheduledItem? rainbow;

        /// <summary>
        ///     Initializes a new instance of the <see cref="VinylRecord"/> class.
        /// </summary>
        /// <param name="label">The initial label color scheme.</param>
        public VinylRecord(VinylLabel label = VinylLabel.Neutral)
        {
            AddToClassList("vinyl");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;

            art = new VisualElement { pickingMode = PickingMode.Ignore };
            art.AddToClassList("vinyl-art");
            art.style.display = DisplayStyle.None;
            art.style.opacity = 1f;
            Add(art);
            center = new CenterLabel(label);
            Add(center);
            rim = new RainbowRim();
            rim.style.display = DisplayStyle.None;
            Add(rim);

            RegisterCallback<DetachFromPanelEvent>(_ => PauseAnimations());
            RegisterCallback<AttachToPanelEvent>(_ => UpdateAnimations());
        }

        /// <summary>
        ///     Gets or sets the label color scheme.
        /// </summary>
        public VinylLabel Label
        {
            get
            {
                return center.Scheme;
            }

            set
            {
                center.Scheme = value;
            }
        }

        /// <summary>
        ///     Gets or sets the text in the middle of the label, for example the question number.
        /// </summary>
        public string Number
        {
            get
            {
                return center.Number.text;
            }

            set
            {
                center.Number.text = value;
                center.MarkDirtyRepaint();
            }
        }

        /// <summary>
        ///     Gets or sets the opacity of the artwork over the grooves.
        /// </summary>
        public float ArtOpacity
        {
            get => art.style.opacity.value;
            set => art.style.opacity = value;
        }

        /// <summary>
        ///     Gets or sets a value indicating whether the record rotates.
        /// </summary>
        public bool Spinning
        {
            get
            {
                return spinning;
            }

            set
            {
                if (spinning != value)
                {
                    spinning = value;
                    UpdateAnimations();
                }
            }
        }

        /// <summary>
        ///     Gets or sets a value indicating whether the record has an animated rainbow rim.
        /// </summary>
        public bool Rainbow
        {
            get
            {
                return rim.style.display == DisplayStyle.Flex;
            }

            set
            {
                rim.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                UpdateAnimations();
            }
        }

        /// <summary>
        ///     Shows a picture over the grooves, or hides it.
        /// </summary>
        /// <param name="picture">The picture, or null to show the plain record.</param>
        public void ShowArt(Sprite? picture)
        {
            art.style.backgroundImage = picture == null ? new StyleBackground(StyleKeyword.None) : new StyleBackground(picture);
            art.style.display = picture == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>
        ///     Turns the record back to its starting position.
        /// </summary>
        public void ResetRotation()
        {
            angle = 0f;
            style.rotate = new Rotate(0f);
        }

        private static void Disc(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }

        private void UpdateAnimations()
        {
            if (panel == null)
            {
                return;
            }

            spin ??= schedule.Execute(Rotate).Every(16);
            rainbow ??= schedule.Execute(rim.Advance).Every(33);
            if (spinning)
            {
                spin.Resume();
            }
            else
            {
                spin.Pause();
            }

            if (Rainbow)
            {
                rainbow.Resume();
            }
            else
            {
                rainbow.Pause();
            }
        }

        private void PauseAnimations()
        {
            spin?.Pause();
            rainbow?.Pause();
        }

        private void Rotate(TimerState timer)
        {
            // One turn every four seconds, as in the prototype's mm-spin animation.
            angle = (angle + (timer.deltaTime / 4000f * 360f)) % 360f;
            style.rotate = new Rotate(angle);
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0f)
            {
                return;
            }

            var painter = context.painter2D;
            var middle = contentRect.center;
            var radius = size / 2f;
            Disc(painter, middle, radius, Surface);
            painter.strokeColor = Groove;
            painter.lineWidth = Mathf.Max(0.6f, size / 220f);
            for (var groove = radius - 3f; groove > radius * 0.36f; groove -= Mathf.Max(2.5f, size / 40f))
            {
                painter.BeginPath();
                painter.Arc(middle, groove, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
            }

            foreach (var (from, to) in new[] { (290f, 325f), (110f, 145f) })
            {
                painter.fillColor = Sheen;
                painter.BeginPath();
                painter.MoveTo(middle);
                painter.Arc(middle, radius - 1f, Angle.Degrees(from), Angle.Degrees(to));
                painter.ClosePath();
                painter.Fill();
            }
        }

        /// <summary>
        ///     Draws the colored center label and holds the number text.
        /// </summary>
        private sealed class CenterLabel : VisualElement
        {
            private static readonly Color Hole = new Color32(0x18, 0x18, 0x20, 0xff);
            private VinylLabel scheme;

            public CenterLabel(VinylLabel scheme)
            {
                this.scheme = scheme;
                AddToClassList("vinyl-center");
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
                Number = new Label { pickingMode = PickingMode.Ignore };
                Number.AddToClassList("vinyl-number");
                Add(Number);
            }

            public Label Number { get; }

            public VinylLabel Scheme
            {
                get
                {
                    return scheme;
                }

                set
                {
                    if (scheme != value)
                    {
                        scheme = value;
                        MarkDirtyRepaint();
                    }
                }
            }

            private static (Color Main, Color Ring, Color Edge) Colors(VinylLabel label) => label switch
            {
                VinylLabel.Selected => (new Color32(0xdf, 0xb1, 0x6e, 0xff), new Color32(0xff, 0xe4, 0xb2, 0xff), new Color32(0xf9, 0xc9, 0x7b, 0xff)),
                VinylLabel.Correct => (new Color32(0xa3, 0xec, 0xc3, 0xff), new Color32(0x69, 0x97, 0x7a, 0xff), new Color32(0x79, 0xd7, 0xaa, 0xff)),
                VinylLabel.Pack => (new Color32(0xb5, 0xa2, 0xf9, 0xff), new Color32(0x76, 0x65, 0x8e, 0xff), new Color32(0x76, 0x65, 0x8e, 0xff)),
                _ => (new Color32(0x77, 0x73, 0x83, 0xff), new Color32(0xb1, 0xac, 0xbf, 0xff), new Color32(0xa4, 0xa0, 0xb7, 0xff)),
            };

            private void Draw(MeshGenerationContext context)
            {
                var size = Mathf.Min(contentRect.width, contentRect.height);
                if (size <= 0f)
                {
                    return;
                }

                var painter = context.painter2D;
                var middle = contentRect.center;
                var radius = size / 2f;
                var (main, ring, edge) = Colors(scheme);
                Disc(painter, middle, radius, main);
                painter.lineWidth = Mathf.Max(1f, radius * 0.05f);
                painter.strokeColor = ring;
                painter.BeginPath();
                painter.Arc(middle, radius * 0.72f, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
                painter.strokeColor = edge;
                painter.BeginPath();
                painter.Arc(middle, radius - (painter.lineWidth / 2f), Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
                if (string.IsNullOrEmpty(Number.text))
                {
                    Disc(painter, middle, radius * 0.13f, Hole);
                }
            }
        }

        /// <summary>
        ///     Draws a rim of rainbow colors whose hues shift over time.
        /// </summary>
        private sealed class RainbowRim : VisualElement
        {
            private const int Segments = 48;
            private float shift;

            public RainbowRim()
            {
                AddToClassList("vinyl-rainbow");
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            public void Advance(TimerState timer)
            {
                shift = (shift + (timer.deltaTime / 3000f)) % 1f;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext context)
            {
                var size = Mathf.Min(contentRect.width, contentRect.height);
                if (size <= 0f)
                {
                    return;
                }

                var painter = context.painter2D;
                var middle = contentRect.center;
                painter.lineWidth = Mathf.Max(3f, size * 0.035f);
                var radius = (size / 2f) - (painter.lineWidth / 2f);
                var step = 360f / Segments;
                for (var segment = 0; segment < Segments; segment++)
                {
                    painter.strokeColor = Color.HSVToRGB(((segment / (float)Segments) + shift) % 1f, 0.75f, 1f);
                    painter.BeginPath();
                    painter.Arc(middle, radius, Angle.Degrees(segment * step), Angle.Degrees(((segment + 1) * step) + 0.5f));
                    painter.Stroke();
                }
            }
        }
    }
}
