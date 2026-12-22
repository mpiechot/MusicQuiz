#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Draws a vinyl record with grooves and a colored label, as in the UI prototype.
    /// </summary>
    /// <remarks>
    ///     The record spins while <see cref="Spinning"/> is set. The rotation runs on the panel scheduler and stops
    ///     when the element leaves the panel.
    /// </remarks>
    public sealed class VinylRecord : VisualElement
    {
        private static readonly Color Surface = new Color32(0x17, 0x17, 0x1e, 0xff);
        private static readonly Color Groove = new Color32(0x29, 0x29, 0x34, 0xff);
        private static readonly Color Sheen = new Color32(0xc5, 0xc1, 0xe1, 0x19);
        private static readonly Color Hole = new Color32(0x18, 0x18, 0x20, 0xff);

        private VinylLabel label;
        private bool spinning;
        private float angle;
        private IVisualElementScheduledItem? spin;

        /// <summary>
        ///     Initializes a new instance of the <see cref="VinylRecord"/> class.
        /// </summary>
        /// <param name="label">The initial label color scheme.</param>
        public VinylRecord(VinylLabel label = VinylLabel.Neutral)
        {
            this.label = label;
            AddToClassList("vinyl");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<DetachFromPanelEvent>(_ => StopSpin());
            RegisterCallback<AttachToPanelEvent>(_ => UpdateSpin());
        }

        /// <summary>
        ///     Gets or sets the label color scheme.
        /// </summary>
        public VinylLabel Label
        {
            get
            {
                return label;
            }

            set
            {
                if (label != value)
                {
                    label = value;
                    MarkDirtyRepaint();
                }
            }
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
                    UpdateSpin();
                }
            }
        }

        private static void Circle(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }

        private static void Wedge(Painter2D painter, Vector2 center, float radius, float from, float to)
        {
            painter.fillColor = Sheen;
            painter.BeginPath();
            painter.MoveTo(center);
            painter.Arc(center, radius - 1f, Angle.Degrees(from), Angle.Degrees(to));
            painter.ClosePath();
            painter.Fill();
        }

        private static (Color Main, Color Ring, Color Edge) Colors(VinylLabel label) => label switch
        {
            VinylLabel.Selected => (new Color32(0xdf, 0xb1, 0x6e, 0xff), new Color32(0xff, 0xe4, 0xb2, 0xff), new Color32(0xf9, 0xc9, 0x7b, 0xff)),
            VinylLabel.Correct => (new Color32(0xa3, 0xec, 0xc3, 0xff), new Color32(0x69, 0x97, 0x7a, 0xff), new Color32(0x79, 0xd7, 0xaa, 0xff)),
            VinylLabel.Pack => (new Color32(0xb5, 0xa2, 0xf9, 0xff), new Color32(0x76, 0x65, 0x8e, 0xff), new Color32(0x76, 0x65, 0x8e, 0xff)),
            _ => (new Color32(0x77, 0x73, 0x83, 0xff), new Color32(0xb1, 0xac, 0xbf, 0xff), new Color32(0xa4, 0xa0, 0xb7, 0xff)),
        };

        private void UpdateSpin()
        {
            if (spinning && panel != null)
            {
                spin ??= schedule.Execute(Rotate).Every(16);
                spin.Resume();
            }
            else
            {
                StopSpin();
            }
        }

        private void StopSpin()
        {
            spin?.Pause();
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
            var center = contentRect.center;
            var radius = size / 2f;

            Circle(painter, center, radius, Surface);
            painter.strokeColor = Groove;
            painter.lineWidth = Mathf.Max(0.6f, size / 220f);
            for (var groove = radius - 3f; groove > radius * 0.36f; groove -= Mathf.Max(2.5f, size / 40f))
            {
                painter.BeginPath();
                painter.Arc(center, groove, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
            }

            Wedge(painter, center, radius, 290f, 325f);
            Wedge(painter, center, radius, 110f, 145f);

            var (main, ring, edge) = Colors(label);
            var labelRadius = radius * 0.34f;
            Circle(painter, center, labelRadius, main);
            painter.strokeColor = ring;
            painter.lineWidth = Mathf.Max(1f, labelRadius * 0.05f);
            painter.BeginPath();
            painter.Arc(center, labelRadius * 0.5f, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Stroke();
            painter.strokeColor = edge;
            painter.BeginPath();
            painter.Arc(center, labelRadius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Stroke();
            Circle(painter, center, labelRadius * 0.13f, Hole);
        }
    }
}
