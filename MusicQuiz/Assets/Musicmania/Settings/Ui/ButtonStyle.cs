#nullable enable

using UnityEngine;

namespace Musicmania.Settings.Ui
{
    /// <summary>
    ///     Describes the text and background appearance of the themed buttons.
    /// </summary>
    [CreateAssetMenu(fileName = "ButtonStyle", menuName = "Musicmania/UI/Button Style", order = 0)]
    public class ButtonStyle : ScriptableObject
    {
        /// <summary>
        ///     Gets or sets the label font size in pixels.
        /// </summary>
        [Header("Text Settings")]
        [field: SerializeField]
        public int FontSize { get; set; } = 36;

        /// <summary>
        ///     Gets or sets the label color.
        /// </summary>
        [field: SerializeField]
        public Color TextColor { get; set; } = Color.white;

        /// <summary>
        ///     Gets or sets the background color in the idle state.
        /// </summary>
        [Header("Background Settings")]
        [field: SerializeField]
        public Color NormalColor { get; set; } = new Color(0.2f, 0.2f, 0.2f);

        /// <summary>
        ///     Gets or sets the background color while the pointer is over the button.
        /// </summary>
        [field: SerializeField]
        public Color HighlightedColor { get; set; } = new Color(0.3f, 0.3f, 0.3f);

        /// <summary>
        ///     Gets or sets the background color while the button is pressed.
        /// </summary>
        [field: SerializeField]
        public Color PressedColor { get; set; } = new Color(0.15f, 0.15f, 0.15f);

        /// <summary>
        ///     Gets or sets the optional background sprite.
        /// </summary>
        [field: SerializeField]
        public Sprite BackgroundSprite { get; set; } = null!;
    }
}
