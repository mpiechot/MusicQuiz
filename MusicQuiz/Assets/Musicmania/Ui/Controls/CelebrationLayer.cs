#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Plays a full-screen celebration of flying notes with a banner above the whole UI.
    /// </summary>
    /// <remarks>
    ///     The layer ignores the pointer, so the player can keep playing while it runs. It removes its notes when they
    ///     fade out and stops its timer when nothing is left.
    /// </remarks>
    public sealed class CelebrationLayer : VisualElement
    {
        private const float Gravity = 900f;

        private static readonly string[] Glyphs = { "♩", "♪", "♫", "♬", "\U0001D15E", "\U0001D161", "★" };

        private readonly List<Particle> particles = new();
        private readonly Label banner;
        private readonly IVisualElementScheduledItem animation;
        private float bannerAge = -1f;
        private float bannerSeconds;

        /// <summary>
        ///     Initializes a new instance of the <see cref="CelebrationLayer"/> class.
        /// </summary>
        public CelebrationLayer()
        {
            AddToClassList("celebration");
            pickingMode = PickingMode.Ignore;
            banner = new Label { pickingMode = PickingMode.Ignore };
            banner.AddToClassList("celebration-banner");
            banner.style.display = DisplayStyle.None;
            Add(banner);
            animation = schedule.Execute(Animate).Every(16);
            animation.Pause();
        }

        /// <summary>
        ///     Bursts notes from the middle of the screen, for unlocking the next round.
        /// </summary>
        /// <param name="message">The banner text.</param>
        public void Burst(string message)
        {
            var size = layout.size;
            var origin = new Vector2(size.x / 2f, size.y * 0.45f);
            for (var index = 0; index < 70; index++)
            {
                var angle = Random.Range(200f, 340f) * Mathf.Deg2Rad;
                var speed = Random.Range(380f, 900f);
                Spawn(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Random.Range(1.6f, 2.4f), Random.Range(24f, 52f));
            }

            ShowBanner(message, false, 2.2f);
        }

        /// <summary>
        ///     Rains golden and rainbow notes over the whole screen and bursts more from both sides, for a perfect round.
        /// </summary>
        /// <param name="message">The banner text.</param>
        public void Rain(string message)
        {
            var size = layout.size;
            for (var index = 0; index < 90; index++)
            {
                var start = new Vector2(Random.value * size.x, Random.Range(-size.y * 0.6f, -20f));
                Spawn(start, new Vector2(Random.Range(-60f, 60f), Random.Range(0f, 120f)), Random.Range(2.6f, 3.4f), Random.Range(26f, 60f));
            }

            foreach (var side in new[] { 0f, 1f })
            {
                var origin = new Vector2(side * size.x, size.y * 0.85f);
                for (var index = 0; index < 35; index++)
                {
                    var angle = (side < 0.5f ? Random.Range(285f, 330f) : Random.Range(210f, 255f)) * Mathf.Deg2Rad;
                    Spawn(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(700f, 1150f), Random.Range(2f, 2.8f), Random.Range(26f, 54f));
                }
            }

            ShowBanner(message, true, 3f);
        }

        private void Spawn(Vector2 position, Vector2 velocity, float lifetime, float fontSize)
        {
            var label = new Label(Glyphs[Random.Range(0, Glyphs.Length)]) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("celebration-note");
            label.style.fontSize = fontSize;
            label.style.color = Color.HSVToRGB(Random.value, 0.65f, 1f);
            Add(label);
            particles.Add(new Particle(label, position, velocity, lifetime, Random.Range(-240f, 240f)));
            banner.BringToFront();
            animation.Resume();
        }

        private void ShowBanner(string message, bool perfect, float seconds)
        {
            banner.text = message;
            banner.EnableInClassList("perfect", perfect);
            bannerAge = 0f;
            bannerSeconds = seconds;
            banner.style.display = DisplayStyle.Flex;
            animation.Resume();
        }

        private void Animate(TimerState timer)
        {
            var seconds = Mathf.Min(timer.deltaTime / 1000f, 0.05f);
            for (var index = particles.Count - 1; index >= 0; index--)
            {
                if (!particles[index].Advance(seconds))
                {
                    particles.RemoveAt(index);
                }
            }

            if (bannerAge >= 0f)
            {
                bannerAge += seconds;

                // Pop in with a small overshoot, hold, then fade out.
                var grow = Mathf.Clamp01(bannerAge / 0.35f);
                var scale = grow < 1f ? Mathf.Lerp(0.4f, 1.12f, grow) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((bannerAge - 0.35f) / 0.2f));
                banner.style.scale = new Scale(new Vector2(scale, scale));
                banner.style.opacity = Mathf.Clamp01((bannerSeconds - bannerAge) / 0.5f);
                if (bannerAge >= bannerSeconds)
                {
                    bannerAge = -1f;
                    banner.style.display = DisplayStyle.None;
                }
            }

            if (particles.Count == 0 && bannerAge < 0f)
            {
                animation.Pause();
            }
        }

        /// <summary>
        ///     Moves one flying note under gravity and fades it out at the end of its life.
        /// </summary>
        private sealed class Particle
        {
            private readonly Label label;
            private readonly float lifetime;
            private readonly float spin;
            private Vector2 position;
            private Vector2 velocity;
            private float age;

            public Particle(Label label, Vector2 position, Vector2 velocity, float lifetime, float spin)
            {
                this.label = label;
                this.position = position;
                this.velocity = velocity;
                this.lifetime = lifetime;
                this.spin = spin;
                Advance(0f);
            }

            public bool Advance(float seconds)
            {
                age += seconds;
                if (age >= lifetime)
                {
                    label.RemoveFromHierarchy();
                    return false;
                }

                velocity.y += Gravity * 0.5f * seconds;
                velocity *= 1f - (0.6f * seconds);
                position += velocity * seconds;
                label.style.translate = new Translate(position.x, position.y);
                label.style.rotate = new Rotate(spin * age);
                label.style.opacity = Mathf.Clamp01((lifetime - age) / 0.6f);
                return true;
            }
        }
    }
}
