#nullable enable

using System;
using Musicmania.Questions;
using Musicmania.ResourceManagement;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Shows one pack as an album card: a sleeve with a record peeking out, the name, the description and the
    ///     progress of the current profile.
    /// </summary>
    public sealed class QuestionPackPresenter : VisualElement, IDisposable
    {
        private readonly Button open;
        private readonly Button remove;
        private readonly PackSleeve sleeve;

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
            open = new Button(OnOpen) { tooltip = uiText.Get(UiTextKeys.MenuOpenPack, pack.Name) };
            open.AddToClassList("pack-open");
            var artBox = new VisualElement { pickingMode = PickingMode.Ignore };
            artBox.AddToClassList("pack-art");
            var record = new VinylRecord(VinylLabel.Pack);
            record.AddToClassList("cover-vinyl");
            artBox.Add(record);
            sleeve = new PackSleeve(resources, art, pack.Name, "Musicmania", uiText.Get(SubtitleKey(art)));
            sleeve.ShowCover(pack.ThumbnailResourceKey);
            artBox.Add(sleeve);
            open.Add(artBox);
            Add(open);

            var row = new VisualElement();
            row.AddToClassList("pack-name-row");
            var texts = new VisualElement();
            texts.AddToClassList("pack-texts");
            var name = new Label(pack.Name);
            name.AddToClassList("pack-name");
            texts.Add(name);
            var progress = uiText.Get(UiTextKeys.MenuPackProgress, pack.SolvedCount, pack.QuestionCount);
            var description = new Label(string.IsNullOrWhiteSpace(pack.Description) ? progress : $"{pack.Description} · {progress}");
            description.AddToClassList("pack-desc");
            texts.Add(description);
            row.Add(texts);

            remove = new Button(OnRemove) { tooltip = uiText.Get(UiTextKeys.MenuRemovePack, pack.Name) };
            remove.AddToClassList("remove");
            remove.Add(new LineIcon(LineIconKind.Trash));
            row.Add(remove);
            Add(row);
        }

        /// <summary>
        ///     Raised when the player opens the pack.
        /// </summary>
        public event Action<QuestionPackSummary>? Selected;

        /// <summary>
        ///     Raised when the player asks to remove the pack.
        /// </summary>
        public event Action<QuestionPackSummary>? RemoveRequested;

        /// <summary>
        ///     Gets the pack this card shows.
        /// </summary>
        public QuestionPackSummary Pack { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            sleeve.Dispose();
            RemoveFromHierarchy();
        }

        private static string SubtitleKey(PackArt art) => art switch
        {
            PackArt.Games => UiTextKeys.MenuSubtitleGames,
            PackArt.Films => UiTextKeys.MenuSubtitleFilms,
            PackArt.Disney => UiTextKeys.MenuSubtitleDisney,
            _ => UiTextKeys.MenuSubtitleCustom,
        };

        private void OnOpen() => Selected?.Invoke(Pack);

        private void OnRemove() => RemoveRequested?.Invoke(Pack);
    }
}
