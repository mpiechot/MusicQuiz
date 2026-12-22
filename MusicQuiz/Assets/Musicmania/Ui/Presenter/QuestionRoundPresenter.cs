#nullable enable

using System;
using System.Collections.Generic;
using Musicmania.Questions;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Shows the questions of one round as records on the staff of the quiz screen.
    /// </summary>
    /// <remarks>
    ///     Each round gets its own random vertical offsets, as in the prototype, so the records look like notes on
    ///     the staff. The offsets stay stable while the screen is open.
    /// </remarks>
    public sealed class QuestionRoundPresenter : VisualElement, IDisposable
    {
        private static readonly float[] Rises = { -19f, 25f, -40f, 14f, -4f };

        private readonly IUiText uiText;
        private readonly Dictionary<int, float[]> offsets = new();
        private readonly System.Random random = new();
        private readonly List<Record> records = new();
        private readonly IVisualElementScheduledItem notes;
        private float time;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionRoundPresenter"/> class.
        /// </summary>
        /// <param name="uiText">The source of the localized labels.</param>
        public QuestionRoundPresenter(IUiText uiText)
        {
            this.uiText = uiText;
            AddToClassList("records");
            notes = schedule.Execute(AnimateNotes).Every(33);
            notes.Pause();
        }

        /// <summary>
        ///     Raised when the player clicks a record.
        /// </summary>
        public event Action<QuizQuestion>? Selected;

        /// <summary>
        ///     Replaces the records with the questions of a round.
        /// </summary>
        /// <param name="round">The zero-based round index.</param>
        /// <param name="questions">The up to five questions of the round.</param>
        public void Show(int round, IReadOnlyList<QuizQuestion> questions)
        {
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
                var record = new Record(questions[index], uiText, rises[index % rises.Length]);
                record.Button.clicked += () => Selected?.Invoke(record.Question);
                records.Add(record);
                Add(record.Button);
            }
        }

        /// <summary>
        ///     Updates the state of every record.
        /// </summary>
        /// <param name="selected">The selected question, or null.</param>
        /// <param name="playing">Whether the selected clip is playing.</param>
        /// <param name="status">The status shown below the selected record, for example while its clip loads.</param>
        public void Refresh(QuizQuestion? selected, bool playing, string status)
        {
            var anyPlaying = false;
            foreach (var record in records)
            {
                var isSelected = record.Question == selected;
                var isPlaying = isSelected && playing && !record.Question.IsSolved;
                anyPlaying |= isPlaying;
                record.Update(isSelected, isPlaying, isSelected ? status : string.Empty, uiText);
            }

            if (anyPlaying)
            {
                notes.Resume();
            }
            else
            {
                notes.Pause();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            notes.Pause();
            records.Clear();
            RemoveFromHierarchy();
        }

        private void AnimateNotes(TimerState timer)
        {
            time += timer.deltaTime / 1000f;
            foreach (var record in records)
            {
                record.Animate(time);
            }
        }

        /// <summary>
        ///     Holds the elements of one record button.
        /// </summary>
        private sealed class Record
        {
            private readonly VinylRecord vinyl;
            private readonly VisualElement mark;
            private readonly VisualElement noteLayer;
            private readonly Label status;
            private LineIconKind? markKind;

            public Record(QuizQuestion question, IUiText uiText, float rise)
            {
                Question = question;
                Button = new Button();
                Button.AddToClassList("question");
                Button.style.translate = new Translate(0f, rise);

                var wrap = new VisualElement { pickingMode = PickingMode.Ignore };
                wrap.AddToClassList("vinyl-wrap");
                vinyl = new VinylRecord();
                wrap.Add(vinyl);
                mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.AddToClassList("play-mark");
                wrap.Add(mark);
                noteLayer = new VisualElement { pickingMode = PickingMode.Ignore };
                noteLayer.AddToClassList("notes");
                for (var index = 0; index < 3; index++)
                {
                    var note = new VisualElement { pickingMode = PickingMode.Ignore };
                    note.AddToClassList("note");
                    note.AddToClassList("note--" + index);
                    noteLayer.Add(note);
                }

                wrap.Add(noteLayer);
                Button.Add(wrap);

                var label = new Label(uiText.Get(UiTextKeys.QuizQuestionNumber, question.Number)) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("q-label");
                Button.Add(label);
                status = new Label { pickingMode = PickingMode.Ignore };
                status.AddToClassList("q-status");
                Button.Add(status);
            }

            public QuizQuestion Question { get; }

            public Button Button { get; }

            public void Update(bool selected, bool playing, string selectedStatus, IUiText uiText)
            {
                var solved = Question.IsSolved;
                Button.EnableInClassList("selected", selected);
                Button.EnableInClassList("playing", playing);
                Button.EnableInClassList("correct", solved);
                vinyl.Label = solved ? VinylLabel.Correct : selected ? VinylLabel.Selected : VinylLabel.Neutral;
                vinyl.Spinning = playing;
                SetMark(solved ? LineIconKind.Check : playing ? LineIconKind.Pause : LineIconKind.Play);
                if (solved)
                {
                    status.text = uiText.Get(UiTextKeys.QuizStatusCorrect);
                }
                else if (!string.IsNullOrEmpty(selectedStatus))
                {
                    status.text = selectedStatus;
                }
                else if (playing)
                {
                    status.text = uiText.Get(UiTextKeys.QuizStatusPlaying);
                }
                else
                {
                    status.text = selected ? uiText.Get(UiTextKeys.QuizStatusPaused) : string.Empty;
                }
            }

            public void Animate(float time)
            {
                if (!Button.ClassListContains("playing"))
                {
                    return;
                }

                var index = 0;
                foreach (var note in noteLayer.Children())
                {
                    // Mirrors the prototype's mm-float keyframes: up and down with a slight tilt, phase-shifted.
                    var phase = Mathf.Sin((time / 1.8f * Mathf.PI) + (index * 1.4f));
                    note.style.translate = new Translate(0f, -1.5f - (5.5f * phase));
                    note.style.rotate = new Rotate(8f * phase);
                    index++;
                }
            }

            private void SetMark(LineIconKind kind)
            {
                if (markKind == kind)
                {
                    return;
                }

                markKind = kind;
                mark.Clear();
                mark.Add(new LineIcon(kind));
            }
        }
    }
}
