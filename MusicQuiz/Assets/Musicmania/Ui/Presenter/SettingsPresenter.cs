#nullable enable

using System;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Localization;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    ///     Shows the settings as a modal panel: the language, optionally the settings of the open pack, restoring removed
    ///     packs and quitting.
    /// </summary>
    /// <remarks>
    ///     The panel rebuilds its texts when the language changes. A click on the dimmed backdrop closes it.
    /// </remarks>
    public sealed class SettingsPresenter : VisualElement
    {
        private readonly IUiText uiText;
        private readonly string? packName;
        private readonly bool offerRestore;
        private readonly VisualElement card = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="SettingsPresenter"/> class.
        /// </summary>
        /// <param name="uiText">The source of the localized labels and the available languages.</param>
        /// <param name="packName">The name of the open pack, or null outside a quiz.</param>
        /// <param name="offerRestore">Whether to offer restoring removed packs.</param>
        public SettingsPresenter(IUiText uiText, string? packName, bool offerRestore)
        {
            this.uiText = uiText;
            this.packName = packName;
            this.offerRestore = offerRestore;
            AddToClassList("overlay");
            card.AddToClassList("dialog");
            card.AddToClassList("settings");
            Add(card);
            RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == this)
                {
                    Close();
                }
            });
            RegisterCallback<AttachToPanelEvent>(_ => uiText.LanguageChanged += Build);
            RegisterCallback<DetachFromPanelEvent>(_ => uiText.LanguageChanged -= Build);
            Build();
        }

        /// <summary>
        ///     Raised when the player asks to reset the progress of the open pack.
        /// </summary>
        public event Action? ResetPackRequested;

        /// <summary>
        ///     Raised when the player asks to bring back removed packs.
        /// </summary>
        public event Action? RestorePacksRequested;

        /// <summary>
        ///     Raised when the player asks to quit the app.
        /// </summary>
        public event Action? QuitRequested;

        /// <summary>
        ///     Closes the panel.
        /// </summary>
        public void Close() => RemoveFromHierarchy();

        private static Label Heading(string text)
        {
            var label = new Label(text);
            label.AddToClassList("settings-heading");
            return label;
        }

        private void Build()
        {
            card.Clear();
            var head = new VisualElement();
            head.AddToClassList("settings-head");
            var title = new Label(uiText.Get(UiTextKeys.SettingsTitle));
            title.AddToClassList("h2");
            head.Add(title);
            var close = new Button(Close) { tooltip = uiText.Get(UiTextKeys.SettingsClose) };
            close.AddToClassList("icon-button");
            close.Add(new LineIcon(LineIconKind.Close));
            head.Add(close);
            card.Add(head);

            card.Add(Heading(uiText.Get(UiTextKeys.SettingsLanguage)));
            var languages = new VisualElement();
            languages.AddToClassList("segmented");
            foreach (var language in uiText.Languages)
            {
                var code = language.Code;
                var option = new Button(() => uiText.SetLanguage(code)) { text = language.Name };
                option.AddToClassList("segment");
                option.EnableInClassList("active", code == uiText.CurrentLanguage);
                languages.Add(option);
            }

            card.Add(languages);

            if (packName != null)
            {
                card.Add(Heading(uiText.Get(UiTextKeys.SettingsPack, packName)));
                var reset = new Button(() => ResetPackRequested?.Invoke()) { text = uiText.Get(UiTextKeys.ProgressReset) };
                reset.AddToClassList("btn-dark");
                card.Add(reset);
            }

            if (offerRestore)
            {
                card.Add(Heading(uiText.Get(UiTextKeys.SettingsPacks)));
                var restore = new Button(() => RestorePacksRequested?.Invoke()) { text = uiText.Get(UiTextKeys.SettingsRestorePacks) };
                restore.AddToClassList("btn-dark");
                card.Add(restore);
            }

            var quit = new Button(() => QuitRequested?.Invoke()) { text = uiText.Get(UiTextKeys.MenuQuit) };
            quit.AddToClassList("btn-quiet");
            quit.AddToClassList("settings-quit");
            card.Add(quit);
        }
    }
}
