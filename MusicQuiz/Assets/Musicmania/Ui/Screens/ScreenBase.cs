#nullable enable

using Musicmania.Exceptions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Musicmania.Ui.Screens
{
    /// <summary>
    ///     Retains the screen's visual tree between visits.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public abstract class ScreenBase : MonoBehaviour
    {
        [SerializeField]
        private UIDocument? document;

        /// <summary>
        ///     Gets the root element of the screen's UI document.
        /// </summary>
        protected VisualElement Root => SerializeFieldNotAssignedException.ThrowIfNull(document).rootVisualElement;

        /// <summary>
        ///     Makes the screen visible and interactive.
        /// </summary>
        public virtual void Show() => Root.style.display = DisplayStyle.Flex;

        /// <summary>
        ///     Hides the screen and its controls.
        /// </summary>
        public virtual void Hide() => Root.style.display = DisplayStyle.None;
    }
}
