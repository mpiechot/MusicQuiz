#nullable enable

using Musicmania.Exceptions;
using UnityEngine;

namespace Musicmania.Settings.Ui
{
    /// <summary>
    ///     Groups the shared visual assets of the UI Toolkit screens.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Musicmania/UI/Theme")]
    public sealed class UITheme : ScriptableObject
    {
        [SerializeField]
        private ButtonStyle? buttonStyle;

        [SerializeField]
        private Sprite? fallbackImage;

        /// <summary>
        ///     Gets the shared fallback image for missing or failed artwork.
        /// </summary>
        public Sprite FallbackImage => SerializeFieldNotAssignedException.ThrowIfNull(fallbackImage);

        /// <summary>
        ///     Gets the style of the themed buttons.
        /// </summary>
        public ButtonStyle ButtonStyle => SerializeFieldNotAssignedException.ThrowIfNull(buttonStyle);

        /// <summary>
        ///     Creates a runtime button style when none is assigned in the inspector.
        /// </summary>
        public void EnsureDefaults()
        {
            if (buttonStyle == null)
            {
                buttonStyle = ScriptableObject.CreateInstance<ButtonStyle>();
                ButtonStyle.name = "RuntimeDefaultButtonStyle";
                ButtonStyle.FontSize = 24;
                ButtonStyle.TextColor = Color.white;
                ButtonStyle.NormalColor = new Color(0.15f, 0.15f, 0.15f, 1f);
                ButtonStyle.HighlightedColor = new Color(0.20f, 0.20f, 0.20f, 1f);
                ButtonStyle.PressedColor = new Color(0.10f, 0.10f, 0.10f, 1f);
            }
        }

        private void OnEnable() => EnsureDefaults();

#if UNITY_EDITOR
        private void OnValidate() => EnsureDefaults();
#endif
    }
}
