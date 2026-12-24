#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Shows the questions of one round as numbered records on the staff of the quiz screen.
    /// </summary>
    /// <remarks>
    ///     Each round gets its own random vertical offsets, as in the prototype, so the records look like notes on
    ///     the staff. Solved records show the question picture over their grooves; the presenter owns those picture
    ///     leases and releases them when the round changes.
    ///     <para>
    ///     Changing the round swipes the old records off to the side and leaves the empty staff. The new records then
    ///     fade in at their positions, one after another. Solved records wait briefly for their pictures.
    ///     Unsolved records preload their pictures for the answer animation. Clicks are ignored while the old records leave.
    ///     </para>
    /// </remarks>
    public sealed class QuestionRoundPresenter : VisualElement, IDisposable
    {
        private const float SwipeSeconds = 0.32f;
        private const float SwipeDistance = 420f;
        private const float EmptyStaffSeconds = 0.15f;
        private const float AppearStagger = 0.09f;
        private const float PictureTimeout = 1.5f;
        private const int FeedbackMilliseconds = 650;
        private const float MaxDiameter = 180f;

        // The random vertical offsets of up to 40 units were designed for records of this diameter.
        private const float RiseReferenceDiameter = 132f;

        private static readonly float[] Rises = { -19f, 25f, -40f, 14f, -4f };

        // Quarter, eighth, beamed eighths, beamed sixteenths, half and sixteenth note from Noto Music.
        private static readonly string[] Glyphs = { "♩", "♪", "♫", "♬", "\U0001D15E", "\U0001D161" };

        private readonly IUiText uiText;
        private readonly ResourceManager resources;
        private readonly Dictionary<int, float[]> offsets = new();
        private readonly System.Random random = new();
        private readonly List<Record> records = new();
        private readonly List<ResourceLease<Sprite>> pictures = new();
        private readonly IVisualElementScheduledItem animation;
        private CancellationTokenSource? loading;
        private (int Round, IReadOnlyList<QuizQuestion> Questions, int FirstNumber)? pendingRound;
        private (QuizQuestion? Selected, bool Playing, bool Unavailable) state;
        private float swipeStart = -1f;
        private int swipeDirection;
        private float time;
        private Vector2 staffSize;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionRoundPresenter"/> class.
        /// </summary>
        /// <param name="uiText">The source of the localized tooltips.</param>
        /// <param name="resources">The resource manager that loads the question pictures.</param>
        public QuestionRoundPresenter(IUiText uiText, ResourceManager resources)
        {
            this.uiText = uiText;
            this.resources = resources;
            AddToClassList("records");
            animation = schedule.Execute(Animate).Every(16);
        }

        /// <summary>
        ///     Raised when the player clicks a record.
        /// </summary>
        public event Action<QuizQuestion>? Selected;

        /// <summary>
        ///     Calculates the record diameter that five records use on a staff of the given size.
        /// </summary>
        /// <param name="size">The available staff width and height in panel units.</param>
        /// <returns>The record diameter in panel units.</returns>
        public static float RecordDiameter(Vector2 size) =>
            Mathf.Max(0f, Mathf.Min(MaxDiameter, Mathf.Min((size.x / 5f) - 8f, size.y * 0.72f)));

        /// <summary>
        ///     Replaces the records with the questions of a round.
        /// </summary>
        /// <param name="round">The zero-based round index.</param>
        /// <param name="questions">The up to five questions of the round.</param>
        /// <param name="firstNumber">The number the first record shows; the others count up from it.</param>
        /// <param name="direction">
        ///     1 when moving forward, -1 when moving back, 0 to replace the records without a swipe.
        /// </param>
        public void Show(int round, IReadOnlyList<QuizQuestion> questions, int firstNumber, int direction)
        {
            if (direction == 0 || records.Count == 0)
            {
                pendingRound = null;
                swipeStart = -1f;
                Build(round, questions, firstNumber);
                return;
            }

            // A second change during the swipe only replaces the round that comes in afterwards.
            pendingRound = (round, questions, firstNumber);
            if (swipeStart < 0f)
            {
                swipeStart = time;
                swipeDirection = direction;
            }
        }

        /// <summary>
        ///     Updates the state of every record.
        /// </summary>
        /// <param name="selected">The selected question, or null.</param>
        /// <param name="playing">Whether the clip of the selected question is playing.</param>
        /// <param name="unavailable">Whether the clip of the selected question is missing.</param>
        public void Refresh(QuizQuestion? selected, bool playing, bool unavailable)
        {
            state = (selected, playing, unavailable);
            foreach (var record in records)
            {
                var isSelected = record.Question == selected;
                record.Update(isSelected, isSelected && playing, isSelected && unavailable);
            }
        }

        /// <summary>
        ///     Turns a record back to its starting position, for example after its clip played to the end.
        /// </summary>
        /// <param name="question">The question of the record.</param>
        public void ResetRotation(QuizQuestion question) => Find(question)?.Vinyl.ResetRotation();

        /// <summary>
        ///     Fits the five record slots and their vertical offsets inside the available staff.
        /// </summary>
        /// <param name="size">The available staff width and height in panel units.</param>
        public void FitStaff(Vector2 size)
        {
            if (size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            staffSize = size;
            var diameter = RecordDiameter(size);
            var targetHeight = Mathf.Min(size.y, Mathf.Max(48f, diameter));

            // Reserve room for the brief correct-answer scale and up to 40 units of vertical offset on either side.
            // Smaller records (narrow portrait staffs) also get a proportionally smaller offset to stay on the lines.
            var heightScale = Mathf.Clamp01((size.y - Mathf.Max(targetHeight, diameter * 1.12f) - 4f) / 80f);
            var riseScale = Mathf.Min(heightScale, diameter / RiseReferenceDiameter);
            foreach (var record in records)
            {
                record.Fit(diameter, targetHeight, riseScale);
            }
        }

        /// <summary>
        ///     Plays the visual answer feedback on a record.
        /// </summary>
        /// <param name="question">The answered question.</param>
        /// <param name="result">The answer result.</param>
        public void Celebrate(QuizQuestion question, AnswerResult result)
        {
            var record = Find(question);
            if (record == null)
            {
                return;
            }

            var className = result switch
            {
                AnswerResult.Correct => "flash-good",
                AnswerResult.Close => "flash-near",
                _ => "flash-bad",
            };
            record.Button.AddToClassList(className);
            schedule.Execute(() => record.Button.RemoveFromClassList(className)).StartingIn(FeedbackMilliseconds);
            if (result == AnswerResult.Correct)
            {
                record.Burst(time);
            }
            else if (result == AnswerResult.Incorrect)
            {
                record.Shake(time);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            animation.Pause();
            ReleasePictures();
            records.Clear();
            RemoveFromHierarchy();
        }

        private void Build(int round, IReadOnlyList<QuizQuestion> questions, int firstNumber)
        {
            ReleasePictures();
            style.translate = new Translate(0f, 0f);
            style.opacity = 1f;
            Clear();
            records.Clear();
            if (!offsets.TryGetValue(round, out var rises))
            {
                rises = (float[])Rises.Clone();
                for (var index = rises.Length - 1; index > 0; index--)
                {
                    var other = random.Next(index + 1);
                    (rises[index], rises[other]) = (rises[other], rises[index]);
                }

                offsets[round] = rises;
            }

            for (var index = 0; index < questions.Count; index++)
            {
                var number = firstNumber + index;
                var record = new Record(questions[index], number, rises[index % rises.Length], random, time + EmptyStaffSeconds + (index * AppearStagger));
                record.Button.tooltip = uiText.Get(UiTextKeys.QuizQuestionNumber, number);
                record.Button.clicked += () =>
                {
                    if (pendingRound == null)
                    {
                        Selected?.Invoke(record.Question);
                    }
                };
                records.Add(record);
                Add(record.Button);
            }

            FitStaff(staffSize);
            Refresh(state.Selected, state.Playing, state.Unavailable);
            LoadPicturesAsync().Forget();
        }

        private Record? Find(QuizQuestion question) => records.Find(record => record.Question == question);

        private void Animate(TimerState timer)
        {
            time += Mathf.Min(timer.deltaTime / 1000f, 0.05f);
            if (swipeStart >= 0f)
            {
                var progress = Mathf.Clamp01((time - swipeStart) / SwipeSeconds);
                style.translate = new Translate(-swipeDirection * SwipeDistance * progress * progress, 0f);
                style.opacity = 1f - progress;
                if (progress >= 1f && pendingRound is { } next)
                {
                    swipeStart = -1f;
                    pendingRound = null;
                    Build(next.Round, next.Questions, next.FirstNumber);
                }
            }

            foreach (var record in records)
            {
                if (record.WaitingToAppear && (record.PictureSettled || time - record.EarliestAppear > PictureTimeout))
                {
                    record.Appear(Mathf.Max(time, record.EarliestAppear));
                }

                record.Animate(time);
            }
        }

        private async UniTask LoadPicturesAsync()
        {
            var pending = records.Where(record => record.HasPicture)
                .OrderByDescending(record => record.Question.IsSolved).ToArray();
            if (pending.Length == 0)
            {
                return;
            }

            using var request = new CancellationTokenSource();
            loading = request;
            try
            {
                foreach (var record in pending)
                {
                    try
                    {
                        var lease = await resources.GetResource<Sprite>(record.Question.Definition.ImageResourceKey).AcquireAsync(request.Token);
                        if (loading != request || !records.Contains(record))
                        {
                            lease.Dispose();
                            return;
                        }

                        pictures.Add(lease);
                        record.SetPicture(lease.Asset);
                    }
                    catch (OperationCanceledException) when (request.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception exception)
                    {
                        // A missing picture is expected for questions without artwork; the plain record stays.
                        record.PictureSettled = true;
                        Debug.Log($"Question picture not shown: {exception.Message}");
                    }
                }
            }
            finally
            {
                if (loading == request)
                {
                    loading = null;
                }
            }
        }

        private void ReleasePictures()
        {
            var request = loading;
            loading = null;
            request?.Cancel();
            foreach (var lease in pictures)
            {
                lease.Dispose();
            }

            pictures.Clear();
        }

        /// <summary>
        ///     Holds the elements and animation state of one record button.
        /// </summary>
        private sealed class Record
        {
            private readonly VisualElement noteLayer;
            private readonly VisualElement sparkLayer;
            private readonly VisualElement wrap;
            private readonly float rise;
            private readonly List<(Label Note, float Hue, float Phase)> notes = new();
            private readonly List<(Label Note, Vector2 Direction, float Start)> sparks = new();
            private float shakeStart = -1f;
            private float appearStart = -1f;
            private float pictureFadeStart = -1f;
            private bool revealPicture;

            public Record(QuizQuestion question, int number, float rise, System.Random random, float earliestAppear)
            {
                Question = question;
                this.rise = rise;
                EarliestAppear = earliestAppear;
                PictureSettled = !question.IsSolved || !HasPicture;
                Button = new Button();
                Button.AddToClassList("question");
                Button.style.opacity = 0f;

                wrap = new VisualElement { pickingMode = PickingMode.Ignore };
                wrap.AddToClassList("vinyl-wrap");
                Vinyl = new VinylRecord { Number = number.ToString() };
                wrap.Add(Vinyl);
                noteLayer = new VisualElement { pickingMode = PickingMode.Ignore };
                noteLayer.AddToClassList("notes");
                for (var index = 0; index < 4; index++)
                {
                    var note = new Label(Glyphs[random.Next(Glyphs.Length)]) { pickingMode = PickingMode.Ignore };
                    note.AddToClassList("note");
                    note.AddToClassList("note--" + index);
                    noteLayer.Add(note);
                    notes.Add((note, index / 4f, index * 1.4f));
                }

                wrap.Add(noteLayer);
                sparkLayer = new VisualElement { pickingMode = PickingMode.Ignore };
                sparkLayer.AddToClassList("sparks");
                wrap.Add(sparkLayer);
                Button.Add(wrap);
            }

            public QuizQuestion Question { get; }

            public Button Button { get; }

            public VinylRecord Vinyl { get; }

            public bool PictureSettled { get; set; }

            public float EarliestAppear { get; }

            public bool WaitingToAppear => appearStart < 0f;

            public bool HasPicture => !string.IsNullOrWhiteSpace(Question.Definition.ImageResourceKey);

            public void Appear(float start) => appearStart = start;

            public void Fit(float diameter, float targetHeight, float riseScale)
            {
                wrap.style.width = diameter;
                wrap.style.height = diameter;
                Button.style.height = targetHeight;
                Button.style.translate = new Translate(0f, rise * riseScale);
                Vinyl.Q<Label>(className: "vinyl-number").style.fontSize = Mathf.Clamp(diameter * 0.17f, 10f, 24f);
            }

            public void SetPicture(Sprite picture)
            {
                PictureSettled = true;

                // A restored answer can appear with its artwork as one element. A late picture always fades in.
                revealPicture = revealPicture || !Question.IsSolved || !WaitingToAppear;
                Vinyl.ArtOpacity = revealPicture ? 0f : 1f;
                Vinyl.ShowArt(picture);
            }

            public void Update(bool selected, bool playing, bool unavailable)
            {
                var solved = Question.IsSolved;
                Button.EnableInClassList("selected", selected);
                Button.EnableInClassList("playing", playing);
                Button.EnableInClassList("correct", solved);
                Button.EnableInClassList("unavailable", unavailable);
                Vinyl.Label = solved ? VinylLabel.Correct : selected ? VinylLabel.Selected : VinylLabel.Neutral;
                Vinyl.Rainbow = selected;
                Vinyl.Spinning = playing;
                if (!selected)
                {
                    // A record left before its clip ended turns back, so its number stays readable.
                    Vinyl.ResetRotation();
                }
            }

            public void Burst(float now)
            {
                // If the picture is ready, its fade starts on the same tick as the sparks.
                if (revealPicture)
                {
                    pictureFadeStart = now;
                }

                for (var index = 0; index < 10; index++)
                {
                    var angle = index / 10f * Mathf.PI * 2f;
                    var spark = new Label(Glyphs[index % Glyphs.Length]) { pickingMode = PickingMode.Ignore };
                    spark.AddToClassList("note");
                    spark.AddToClassList("spark");
                    spark.style.color = Color.HSVToRGB(index / 10f, 0.7f, 1f);
                    sparkLayer.Add(spark);
                    sparks.Add((spark, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), now));
                }
            }

            public void Shake(float now) => shakeStart = now;

            public void Animate(float now)
            {
                if (revealPicture && Question.IsSolved)
                {
                    if (pictureFadeStart < 0f)
                    {
                        pictureFadeStart = now;
                    }

                    var progress = Mathf.Clamp01((now - pictureFadeStart) / (FeedbackMilliseconds / 1000f));
                    Vinyl.ArtOpacity = Mathf.SmoothStep(0f, 1f, progress);
                    revealPicture = progress < 1f;
                }

                if (appearStart >= 0f && now - appearStart <= 0.5f)
                {
                    // Fade in with a small, soft overshoot in size.
                    var progress = Mathf.Clamp01((now - appearStart) / 0.45f);
                    var eased = 1f - Mathf.Pow(1f - progress, 3f);
                    var scale = Mathf.Lerp(0.78f, 1f, eased) + (Mathf.Sin(progress * Mathf.PI) * 0.04f);
                    Button.style.opacity = eased;
                    Button.style.scale = new Scale(new Vector2(scale, scale));
                }

                if (Button.ClassListContains("playing"))
                {
                    foreach (var (note, hue, phase) in notes)
                    {
                        // Mirrors the prototype's mm-float keyframes, with rainbow colors that keep shifting.
                        var wave = Mathf.Sin((now / 1.8f * Mathf.PI) + phase);
                        note.style.translate = new Translate(0f, -1.5f - (5.5f * wave));
                        note.style.rotate = new Rotate(8f * wave);
                        note.style.color = Color.HSVToRGB((hue + (now * 0.15f)) % 1f, 0.7f, 1f);
                    }
                }

                for (var index = sparks.Count - 1; index >= 0; index--)
                {
                    var (spark, direction, start) = sparks[index];
                    var age = now - start;
                    if (age > 0.9f)
                    {
                        spark.RemoveFromHierarchy();
                        sparks.RemoveAt(index);
                        continue;
                    }

                    var distance = 20f + (90f * age);
                    spark.style.translate = new Translate(direction.x * distance, direction.y * distance);
                    spark.style.opacity = 1f - (age / 0.9f);
                }

                if (shakeStart >= 0f)
                {
                    var age = now - shakeStart;
                    var offset = age < 0.45f ? Mathf.Sin(age * 60f) * 7f * (1f - (age / 0.45f)) : 0f;
                    Vinyl.style.translate = new Translate(offset, 0f);
                    if (age >= 0.45f)
                    {
                        shakeStart = -1f;
                    }
                }
            }
        }
    }
}
