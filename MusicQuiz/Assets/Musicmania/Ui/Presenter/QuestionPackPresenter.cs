#nullable enable

using System;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Shows one pack as an album card: a sleeve with the pack name and a record peeking out, and below it the
    ///     progress of the current profile.
    /// </summary>
    /// <remarks>
    ///     A long press raises <see cref="LongPressed"/> instead of <see cref="Clicked"/>. While the card is marked as
    ///     selected it wiggles and shows a check badge, like removing apps on a phone home screen.
    /// </remarks>
    public sealed class QuestionPackPresenter : VisualElement, IDisposable
    {
        private const long LongPressMilliseconds = 550;
        private const float MoveTolerance = 12f;

        private readonly PackSleeve sleeve;
        private readonly IVisualElementScheduledItem wiggle;
        private IVisualElementScheduledItem? pressTimer;
        private Vector2 pressStart;
        private bool longPressFired;
        private float wigglePhase;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuestionPackPresenter"/> class.
        /// </summary>
        /// <param name="pack">The pack summary.</param>
        /// <param name="resources">The resource manager that loads the pack cover.</param>
        /// <param name="uiText">The source of the localized labels.</param>
        public QuestionPackPresenter(QuestionPackSummary pack, ResourceManager resources, IUiText uiText)
        {
            Pack = pack;
            AddToClassList("pack-card");

            var art = PackSleeve.ArtFor(pack.Name);
            var open = new Button(OnClicked);
            open.AddToClassList("pack-open");
            var artBox = new VisualElement { pickingMode = PickingMode.Ignore };
            artBox.AddToClassList("pack-art");
            var record = new VinylRecord(VinylLabel.Pack);
            record.AddToClassList("cover-vinyl");
            artBox.Add(record);
            artBox.RegisterCallback<GeometryChangedEvent>(evt => FitRecord(record, evt.newRect.size));
            sleeve = new PackSleeve(resources, art, pack.Name, "Musicmania");
            sleeve.ShowCover(pack.ThumbnailResourceKey);
            artBox.Add(sleeve);
            var badge = new VisualElement { pickingMode = PickingMode.Ignore };
            badge.AddToClassList("select-badge");
            badge.Add(new LineIcon(LineIconKind.Check));
            artBox.Add(badge);
            open.Add(artBox);
            Add(open);

            var progress = new Label(uiText.Get(UiTextKeys.MenuPackProgress, pack.SolvedCount, pack.QuestionCount));
            progress.AddToClassList("pack-progress");
            Add(progress);

            open.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            open.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            open.RegisterCallback<PointerUpEvent>(_ => CancelPress(), TrickleDown.TrickleDown);
            open.RegisterCallback<PointerLeaveEvent>(_ => CancelPress());
            wiggle = schedule.Execute(Wiggle).Every(16);
            wiggle.Pause();
        }

        /// <summary>
        ///     Raised on a normal click or tap.
        /// </summary>
        public event Action<QuestionPackPresenter>? Clicked;

        /// <summary>
        ///     Raised when the player holds the card.
        /// </summary>
        public event Action<QuestionPackPresenter>? LongPressed;

        /// <summary>
        ///     Gets the pack this card shows.
        /// </summary>
        public QuestionPackSummary Pack { get; }

        /// <summary>
        ///     Gets or sets a value indicating whether the card is selected for removal.
        /// </summary>
        public bool Selected
        {
            get
            {
                return ClassListContains("selected");
            }

            set
            {
                EnableInClassList("selected", value);
            }
        }

        /// <summary>
        ///     Starts or stops the wiggle that marks the selection mode.
        /// </summary>
        /// <param name="active">Whether the selection mode is active.</param>
        public void SetWiggling(bool active)
        {
            EnableInClassList("wiggling", active);
            if (active)
            {
                // Different phases keep neighboring cards from moving in lockstep.
                wigglePhase = UnityEngine.Random.value * Mathf.PI * 2f;
                wiggle.Resume();
            }
            else
            {
                wiggle.Pause();
                style.rotate = new Rotate(0f);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            CancelPress();
            wiggle.Pause();
            sleeve.Dispose();
            RemoveFromHierarchy();
        }

        /// <summary>
        ///     Keeps the record behind the sleeve exactly square, so its shadow and grooves form one circle.
        /// </summary>
        /// <param name="record">The record behind the sleeve.</param>
        /// <param name="box">The size of the art box.</param>
        /// <remarks>
        ///     Percentages in USS refer to the width for one axis and the height for the other; with rounding they
        ///     leave the element slightly oval, and the round shadow then no longer matches the drawn disc.
        /// </remarks>
        private static void FitRecord(VisualElement record, Vector2 box)
        {
            var size = Mathf.Round(Mathf.Min(box.x * 0.79f, box.y * 0.9f));
            record.style.width = size;
            record.style.height = size;
            record.style.top = Mathf.Round((box.y - size) / 2f);
        }

        private void OnClicked()
        {
            // The button still reports the click that ends a long press; the long press already handled it.
            if (longPressFired)
            {
                longPressFired = false;
                return;
            }

            Clicked?.Invoke(this);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            longPressFired = false;
            pressStart = evt.position;
            pressTimer?.Pause();
            pressTimer = schedule.Execute(() =>
            {
                longPressFired = true;
                LongPressed?.Invoke(this);
            }).StartingIn(LongPressMilliseconds);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (pressTimer != null && Vector2.Distance(pressStart, evt.position) > MoveTolerance)
            {
                CancelPress();
            }
        }

        private void CancelPress()
        {
            pressTimer?.Pause();
            pressTimer = null;
        }

        private void Wiggle(TimerState timer)
        {
            wigglePhase += timer.deltaTime / 1000f * 22f;
            style.rotate = new Rotate(Mathf.Sin(wigglePhase) * 1.6f);
        }
    }
}
