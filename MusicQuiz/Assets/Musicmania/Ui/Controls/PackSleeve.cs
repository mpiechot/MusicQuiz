#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.ResourceManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Shows a pack as an album sleeve: the drawn motif of the UI prototype, the pack title and, when available,
    ///     the pack cover image on top of the motif.
    /// </summary>
    public sealed class PackSleeve : VisualElement, IDisposable
    {
        private readonly PackArt art;
        private readonly Image cover;
        private readonly ResourceManager resources;
        private CancellationTokenSource? loading;
        private ResourceLease<Sprite>? lease;

        /// <summary>
        ///     Initializes a new instance of the <see cref="PackSleeve"/> class.
        /// </summary>
        /// <param name="resources">The resource manager that loads the cover image.</param>
        /// <param name="art">The drawn motif.</param>
        /// <param name="title">The pack name on the sleeve.</param>
        /// <param name="brand">The small brand line at the top.</param>
        /// <param name="detail">The small subtitle below the title.</param>
        public PackSleeve(ResourceManager resources, PackArt art, string title, string brand, string detail)
        {
            this.resources = resources;
            this.art = art;
            AddToClassList("sleeve");
            AddToClassList("sleeve--" + art.ToString().ToLowerInvariant());
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;

            cover = new Image { scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            cover.AddToClassList("sleeve-image");
            cover.style.display = DisplayStyle.None;
            Add(cover);
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            shade.AddToClassList("sleeve-shade");
            Add(shade);

            Add(Text(brand.ToUpperInvariant(), "cover-type"));
            var bottom = new VisualElement { pickingMode = PickingMode.Ignore };
            bottom.Add(Text(title, "cover-title"));
            bottom.Add(Text(detail.ToUpperInvariant(), "cover-detail"));
            Add(bottom);
        }

        /// <summary>
        ///     Chooses the motif for a pack name.
        /// </summary>
        /// <param name="packName">The pack name.</param>
        /// <returns>The matching motif, or <see cref="PackArt.Custom"/> for an unknown pack.</returns>
        public static PackArt ArtFor(string packName) => packName.Trim().ToLowerInvariant() switch
        {
            "games" => PackArt.Games,
            "filme" or "movies" => PackArt.Films,
            "disney" => PackArt.Disney,
            _ => PackArt.Custom,
        };

        /// <summary>
        ///     Loads the cover image; the drawn motif stays visible when the key is empty or the image is missing.
        /// </summary>
        /// <param name="key">The cover resource key.</param>
        public void ShowCover(string key)
        {
            Release();
            if (!string.IsNullOrWhiteSpace(key))
            {
                LoadAsync(key).Forget();
            }
        }

        /// <inheritdoc />
        public void Dispose() => Release();

        private static Label Text(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static Vector2 At(Rect box, float x, float y) => new(box.x + (box.width * x), box.y + (box.height * y));

        private static void Polygon(Painter2D painter, Rect box, params float[] points)
        {
            painter.BeginPath();
            painter.MoveTo(At(box, points[0], points[1]));
            for (var index = 2; index < points.Length; index += 2)
            {
                painter.LineTo(At(box, points[index], points[index + 1]));
            }

            painter.ClosePath();
            painter.Fill();
        }

        private static void Disc(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }

        private static Color Hex(uint rgba) => new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

        private static void DrawGames(Painter2D painter, Rect area, FillGradient none)
        {
            var sunCenter = At(area, 0.55f, 0.14f + (0.3f * area.width / area.height));
            var sunRadius = area.width * 0.3f;
            painter.BeginPath();
            painter.Arc(sunCenter, sunRadius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.PushClip();
            painter.fillColor = Hex(0xffbd89d9);
            for (var y = sunCenter.y - sunRadius; y < sunCenter.y + sunRadius; y += 9f)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(sunCenter.x - sunRadius, y));
                painter.LineTo(new Vector2(sunCenter.x + sunRadius, y));
                painter.LineTo(new Vector2(sunCenter.x + sunRadius, y + 6f));
                painter.LineTo(new Vector2(sunCenter.x - sunRadius, y + 6f));
                painter.ClosePath();
                painter.Fill();
            }

            painter.PopClip();

            var mountains = new Rect(area.x - (area.width * 0.02f), area.y + (area.height * 0.27f), area.width * 1.04f, area.height * 0.48f);
            painter.fillGradient = FillGradient.MakeLinearGradient(Hex(0x07091bf0), Hex(0x36214ff0), At(mountains, 0f, 0f), At(mountains, 1f, 1f));
            Polygon(painter, mountains, 0f, 1f, 0f, 0.45f, 0.18f, 0f, 0.39f, 0.66f, 0.61f, 0.15f, 0.82f, 0.55f, 1f, 0.1f, 1f, 1f);
            painter.fillGradient = none;

            var horizon = area.y + (area.height * 0.66f);
            painter.strokeColor = Hex(0xa587ff77);
            painter.lineWidth = 1f;
            for (var step = 0; step < 6; step++)
            {
                var y = horizon + ((area.yMax - horizon) * step * step / 25f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(area.x, y));
                painter.LineTo(new Vector2(area.xMax, y));
                painter.Stroke();
            }

            var vanish = new Vector2(area.center.x, horizon);
            for (var column = -6; column <= 6; column++)
            {
                painter.BeginPath();
                painter.MoveTo(vanish + new Vector2(column * area.width * 0.04f, 0f));
                painter.LineTo(new Vector2(area.center.x + (column * area.width * 0.22f), area.yMax));
                painter.Stroke();
            }
        }

        private static void DrawFilms(Painter2D painter, Rect area)
        {
            var center = At(area, 0.5f, 0.48f);
            var radius = Mathf.Min(area.width, area.height) * 0.4f;
            Disc(painter, center + new Vector2(10f, 12f), radius, Hex(0x150d16aa));
            var rings = new (float Radius, uint Color)[]
            {
                (1f, 0x3f2027ff), (0.69f, 0xffc587ff), (0.675f, 0x85402eff), (0.36f, 0xf0ab73ff), (0.345f, 0x391c24ff),
                (0.19f, 0xc77d57ff), (0.1f, 0x391c24ff),
            };
            foreach (var ring in rings)
            {
                Disc(painter, center, radius * ring.Radius, Hex(ring.Color));
            }

            painter.fillColor = Hex(0x2c1822ff);
            for (var spoke = 0; spoke < 5; spoke++)
            {
                var start = -22f + (spoke * 72f);
                painter.BeginPath();
                painter.MoveTo(center);
                painter.Arc(center, radius * 0.58f, Angle.Degrees(start), Angle.Degrees(start + 32f));
                painter.ClosePath();
                painter.Fill();
            }

            Disc(painter, center, radius * 0.1f, Hex(0x391c24ff));
            painter.fillColor = Hex(0xffc38933);
            Polygon(painter, area, 0.28f, 0f, 0.46f, 0f, 0.16f, 1f, -0.02f, 1f);
        }

        private static void DrawDisney(Painter2D painter, Rect area, FillGradient none)
        {
            var moonCenter = At(area, 0.735f, 0.13f + (0.145f * area.width / area.height));
            var moonRadius = area.width * 0.145f;
            Disc(painter, moonCenter, moonRadius * 1.6f, Hex(0xf2df9d1c));
            Disc(painter, moonCenter, moonRadius, Hex(0xe8e4baff));

            painter.fillColor = Hex(0xfff2c3e6);
            foreach (var star in new[] { (0.16f, 0.24f, 6f), (0.36f, 0.18f, 4f), (0.52f, 0.12f, 6f), (0.27f, 0.36f, 3f) })
            {
                var c = At(area, star.Item1, star.Item2);
                var r = star.Item3;
                painter.BeginPath();
                painter.MoveTo(c + new Vector2(0f, -r));
                painter.LineTo(c + new Vector2(r * 0.25f, -r * 0.25f));
                painter.LineTo(c + new Vector2(r, 0f));
                painter.LineTo(c + new Vector2(r * 0.25f, r * 0.25f));
                painter.LineTo(c + new Vector2(0f, r));
                painter.LineTo(c + new Vector2(-r * 0.25f, r * 0.25f));
                painter.LineTo(c + new Vector2(-r, 0f));
                painter.LineTo(c + new Vector2(-r * 0.25f, -r * 0.25f));
                painter.ClosePath();
                painter.Fill();
            }

            var castle = new Rect(area.x + (area.width * 0.07f), area.y + (area.height * 0.25f), area.width * 0.86f, area.height * 0.66f);
            painter.fillGradient = FillGradient.MakeLinearGradient(Hex(0x718cbaff), Hex(0x17274aff), At(castle, 0f, 0f), At(castle, 0.6f, 1f));
            Polygon(
                painter,
                castle,
                0f, 1f, 0f, 0.71f, 0.11f, 0.71f, 0.11f, 0.46f, 0.17f, 0.27f, 0.23f, 0.46f, 0.23f, 0.71f, 0.32f, 0.71f, 0.32f, 0.48f,
                0.39f, 0.48f, 0.39f, 0.27f, 0.48f, 0f, 0.57f, 0.27f, 0.57f, 0.48f, 0.65f, 0.48f, 0.65f, 0.71f, 0.75f, 0.71f, 0.75f, 0.38f,
                0.81f, 0.17f, 0.87f, 0.38f, 0.87f, 0.71f, 1f, 0.71f, 1f, 1f);
            painter.fillGradient = none;
        }

        private static void DrawCustom(Painter2D painter, Rect area)
        {
            var center = At(area, 0.55f, 0.45f);
            painter.strokeColor = Hex(0x80c5c6b3);
            painter.lineWidth = 1f;
            for (var radius = 4f; radius < area.width * 0.3f; radius += 7f)
            {
                painter.BeginPath();
                painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
                painter.Stroke();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var area = new Rect(0f, 0f, layout.width, layout.height);
            if (area.width <= 0f || area.height <= 0f)
            {
                return;
            }

            var painter = context.painter2D;

            // Restore the painter's initial gradient after a gradient fill so later fills use fillColor again.
            var none = painter.fillGradient;
            switch (art)
            {
                case PackArt.Games:
                    DrawGames(painter, area, none);
                    break;
                case PackArt.Films:
                    DrawFilms(painter, area);
                    break;
                case PackArt.Disney:
                    DrawDisney(painter, area, none);
                    break;
                default:
                    DrawCustom(painter, area);
                    break;
            }
        }

        private async UniTask LoadAsync(string key)
        {
            using var request = new CancellationTokenSource();
            loading = request;
            try
            {
                var acquired = await resources.GetResource<Sprite>(key).AcquireAsync(request.Token);
                if (loading != request)
                {
                    acquired.Dispose();
                    return;
                }

                lease = acquired;
                cover.sprite = acquired.Asset;
                cover.style.display = DisplayStyle.Flex;
                AddToClassList("has-cover");
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                // A missing cover is expected until the image exists; the drawn motif stays visible.
                Debug.Log($"Pack cover not shown: {exception.Message}");
            }
            finally
            {
                if (loading == request)
                {
                    loading = null;
                }
            }
        }

        private void Release()
        {
            var request = loading;
            loading = null;
            request?.Cancel();
            lease?.Dispose();
            lease = null;
            cover.sprite = null;
            cover.style.display = DisplayStyle.None;
            RemoveFromClassList("has-cover");
        }
    }
}
