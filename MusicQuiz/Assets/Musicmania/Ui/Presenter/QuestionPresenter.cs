#nullable enable

using System;
using Musicmania.Settings.Ui;
using Musicmania.Ui.Controls;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Presenter
{
    /// <summary>
    /// Displays a question button without revealing its answer.
    /// </summary>
    public sealed class QuestionPresenter : VisualElement, IDisposable
    {
        private readonly int index;
        private readonly ButtonControl button;

        public QuestionPresenter(int index, ButtonStyle buttonStyle)
        {
            this.index = index;
            button = new ButtonControl(buttonStyle) { Text = $"Question {index + 1}" };
            button.OnClick += OnButtonClicked;
            Add(button);
        }

        public event Action<int>? Selected;

        public void SetTheme(ButtonStyle style) => button.SetTheme(style);

        public void Dispose()
        {
            button.OnClick -= OnButtonClicked;
            button.Dispose();
        }

        private void OnButtonClicked(object? sender, EventArgs e) => Selected?.Invoke(index);
    }
}
