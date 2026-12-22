#nullable enable

using UnityEngine;

namespace Musicmania.Settings.Ui
{
    /// <summary>
    ///     Holds the colors of the app, its quiz categories and its answer states.
    /// </summary>
    [CreateAssetMenu(fileName = "ColorProfile", menuName = "MusicQuiz/Color Profile")]
    public class ColorProfile : ScriptableObject
    {
        [SerializeField]
        private Color backgroundColor;

        [SerializeField]
        private Color primaryColor;

        [SerializeField]
        private Color secondaryColor;

        [SerializeField]
        private Color defaultColor;

        [SerializeField]
        private Color gamesColor;

        [SerializeField]
        private Color animeColor;

        [SerializeField]
        private Color serienColor;

        [SerializeField]
        private Color movieColor;

        [SerializeField]
        private Color disneyColor;

        [SerializeField]
        private Color solvedColor;

        [SerializeField]
        private Color unknownColor;

        [SerializeField]
        private Color closeToSolvedColor;

        [SerializeField]
        private Color wrongColor;

        /// <summary>
        ///     Gets the screen background color.
        /// </summary>
        public Color BackgroundColor => backgroundColor;

        /// <summary>
        ///     Gets the primary accent color.
        /// </summary>
        public Color PrimaryColor => primaryColor;

        /// <summary>
        ///     Gets the secondary accent color.
        /// </summary>
        public Color SecondaryColor => secondaryColor;

        /// <summary>
        ///     Gets the color of categories without their own color.
        /// </summary>
        public Color DefaultColor => defaultColor;

        /// <summary>
        ///     Gets the color of solved questions.
        /// </summary>
        public Color SolvedColor => solvedColor;

        /// <summary>
        ///     Gets the color of unanswered questions.
        /// </summary>
        public Color UnknownColor => unknownColor;

        /// <summary>
        ///     Gets the color of almost correct answers.
        /// </summary>
        public Color CloseToSolvedColor => closeToSolvedColor;

        /// <summary>
        ///     Gets the color of incorrect answers.
        /// </summary>
        public Color WrongColor => wrongColor;

        /// <summary>
        ///     Gets the color of a quiz category.
        /// </summary>
        /// <param name="category">The lower-case category identifier, for example <c>games</c>.</param>
        /// <returns>The category color, or <see cref="DefaultColor"/> for an unknown category.</returns>
        public Color GetCategoryColor(string category) => category switch
        {
            "games" => gamesColor,
            "anime" => animeColor,
            "serien" => serienColor,
            "movies" => movieColor,
            "disney" => disneyColor,
            _ => defaultColor,
        };
    }
}
