#nullable enable

using Musicmania.Exceptions;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using UnityEngine;

namespace Musicmania.Settings.Ui
{
    /// <summary>
    ///     References the screen prefabs that the screen factory instantiates.
    /// </summary>
    [CreateAssetMenu(fileName = "ScreenPrefabCollection", menuName = "Musicmania/Screen Prefab Collection")]
    public class ScreenPrefabCollection : ScriptableObject
    {
        [SerializeField]
        private MainScreen? mainScreenPrefab;

        [SerializeField]
        private QuizScreen? quizScreenPrefab;

        /// <summary>
        ///     Gets the main menu prefab.
        /// </summary>
        public MainScreen MainScreenPrefab => SerializeFieldNotAssignedException.ThrowIfNull(mainScreenPrefab);

        /// <summary>
        ///     Gets the quiz screen prefab.
        /// </summary>
        public QuizScreen QuizScreenPrefab => SerializeFieldNotAssignedException.ThrowIfNull(quizScreenPrefab);
    }
}
