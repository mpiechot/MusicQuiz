#nullable enable

using System;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Controls
{
    /// <summary>
    ///     Shows a modal yes/no question over a screen.
    /// </summary>
    /// <remarks>
    ///     A click on the dimmed backdrop counts as "no". The dialog removes itself after either answer.
    /// </remarks>
    public sealed class ConfirmDialog : VisualElement
    {
        private readonly Action onConfirm;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ConfirmDialog"/> class.
        /// </summary>
        /// <param name="message">The question.</param>
        /// <param name="yes">The label of the confirming button.</param>
        /// <param name="no">The label of the cancelling button.</param>
        /// <param name="onConfirm">The action that runs after the player confirms.</param>
        public ConfirmDialog(string message, string yes, string no, Action onConfirm)
        {
            this.onConfirm = onConfirm;
            AddToClassList("overlay");
            RegisterCallback<PointerDownEvent>(OnBackdrop);

            var card = new VisualElement();
            card.AddToClassList("dialog");
            var text = new Label(message);
            text.AddToClassList("dialog-text");
            card.Add(text);
            var actions = new VisualElement();
            actions.AddToClassList("dialog-actions");
            var cancel = new Button(Close) { text = no };
            cancel.AddToClassList("btn-dark");
            actions.Add(cancel);
            var confirm = new Button(Confirm) { text = yes };
            confirm.AddToClassList("btn-danger");
            actions.Add(confirm);
            card.Add(actions);
            Add(card);
        }

        /// <summary>
        ///     Shows a dialog over a host element.
        /// </summary>
        /// <param name="host">The element that covers the screen, usually the screen root.</param>
        /// <param name="message">The question.</param>
        /// <param name="yes">The label of the confirming button.</param>
        /// <param name="no">The label of the cancelling button.</param>
        /// <param name="onConfirm">The action that runs after the player confirms.</param>
        public static void Show(VisualElement host, string message, string yes, string no, Action onConfirm) =>
            host.Add(new ConfirmDialog(message, yes, no, onConfirm));

        private void OnBackdrop(PointerDownEvent evt)
        {
            if (evt.target == this)
            {
                Close();
            }
        }

        private void Confirm()
        {
            Close();
            onConfirm();
        }

        private void Close() => RemoveFromHierarchy();
    }
}
