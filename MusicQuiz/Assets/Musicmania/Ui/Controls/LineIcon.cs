#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Draws one of the Lucide line icons used by the UI prototype in the element's text color.
    /// </summary>
    /// <remarks>
    ///     The paths follow the Lucide icons (ISC license) on a 24 × 24 grid with a stroke width of 2. Curved
    ///     segments are approximated with arcs and lines.
    /// </remarks>
    public sealed class LineIcon : VisualElement
    {
        private const float Grid = 24f;

        /// <summary>
        ///     Initializes a new instance of the <see cref="LineIcon"/> class.
        /// </summary>
        /// <param name="kind">The icon to draw.</param>
        public LineIcon(LineIconKind kind)
        {
            Kind = kind;
            AddToClassList("icon");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>
        ///     Gets the icon this element draws.
        /// </summary>
        public LineIconKind Kind { get; }

        private void Draw(MeshGenerationContext context)
        {
            var size = Mathf.Min(contentRect.width, contentRect.height);
            if (size <= 0f)
            {
                return;
            }

            var scale = size / Grid;
            var offset = new Vector2((contentRect.width - size) / 2f, (contentRect.height - size) / 2f);
            var painter = context.painter2D;
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = 2f * scale;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;

            Vector2 P(float x, float y) => offset + (new Vector2(x, y) * scale);

            void Line(params Vector2[] points)
            {
                painter.BeginPath();
                painter.MoveTo(points[0]);
                for (var index = 1; index < points.Length; index++)
                {
                    painter.LineTo(points[index]);
                }

                painter.Stroke();
            }

            switch (Kind)
            {
                case LineIconKind.Plus:
                    Line(P(5, 12), P(19, 12));
                    Line(P(12, 5), P(12, 19));
                    break;
                case LineIconKind.Check:
                    Line(P(20, 6), P(9, 17), P(4, 12));
                    break;
                case LineIconKind.ArrowLeft:
                    Line(P(12, 19), P(5, 12), P(12, 5));
                    Line(P(19, 12), P(5, 12));
                    break;
                case LineIconKind.ChevronRight:
                    Line(P(9, 18), P(15, 12), P(9, 6));
                    break;
                case LineIconKind.Trash:
                    Line(P(3, 6), P(21, 6));
                    Line(P(19, 6), P(19, 20), P(17, 22), P(7, 22), P(5, 20), P(5, 6));
                    Line(P(8, 6), P(8, 4), P(10, 2), P(14, 2), P(16, 4), P(16, 6));
                    Line(P(10, 11), P(10, 17));
                    Line(P(14, 11), P(14, 17));
                    break;
                case LineIconKind.Microphone:
                    Line(P(12, 19), P(12, 22));
                    painter.BeginPath();
                    painter.MoveTo(P(19, 10));
                    painter.LineTo(P(19, 12));
                    painter.Arc(P(12, 12), 7f * scale, Angle.Degrees(0f), Angle.Degrees(180f));
                    painter.LineTo(P(5, 10));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(P(12, 5), 3f * scale, Angle.Degrees(180f), Angle.Degrees(360f));
                    painter.LineTo(P(15, 12));
                    painter.Arc(P(12, 12), 3f * scale, Angle.Degrees(0f), Angle.Degrees(180f));
                    painter.ClosePath();
                    painter.Stroke();
                    break;
                case LineIconKind.Lightbulb:
                    painter.BeginPath();
                    painter.MoveTo(P(9, 14));
                    painter.LineTo(P(7.5f, 11.5f));
                    painter.Arc(P(12, 8), 6f * scale, Angle.Degrees(143f), Angle.Degrees(397f));
                    painter.LineTo(P(15, 14));
                    painter.Stroke();
                    Line(P(9, 18), P(15, 18));
                    Line(P(10, 22), P(14, 22));
                    break;
                case LineIconKind.Play:
                    painter.fillColor = resolvedStyle.color;
                    painter.BeginPath();
                    painter.MoveTo(P(8, 5));
                    painter.LineTo(P(19, 12));
                    painter.LineTo(P(8, 19));
                    painter.ClosePath();
                    painter.Fill();
                    break;
                case LineIconKind.Pause:
                    painter.lineWidth = 3f * scale;
                    Line(P(9, 6), P(9, 18));
                    Line(P(15, 6), P(15, 18));
                    break;
                case LineIconKind.Settings:
                    painter.BeginPath();
                    painter.Arc(P(12, 12), 3f * scale, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Stroke();
                    painter.BeginPath();
                    painter.Arc(P(12, 12), 7f * scale, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.Stroke();
                    for (var tooth = 0; tooth < 8; tooth++)
                    {
                        var direction = new Vector2(Mathf.Cos(tooth * Mathf.PI / 4f), Mathf.Sin(tooth * Mathf.PI / 4f));
                        Line(P(12, 12) + (direction * 7f * scale), P(12, 12) + (direction * 10f * scale));
                    }

                    break;
                case LineIconKind.Edit:
                    Line(P(12, 20), P(21, 20));
                    Line(P(16.5f, 3.5f), P(20.5f, 7.5f), P(8, 20), P(4, 21), P(5, 17), P(16.5f, 3.5f));
                    break;
                case LineIconKind.Close:
                    Line(P(18, 6), P(6, 18));
                    Line(P(6, 6), P(18, 18));
                    break;
            }
        }
    }
}
