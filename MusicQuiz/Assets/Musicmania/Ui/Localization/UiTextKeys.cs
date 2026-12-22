#nullable enable

namespace Musicmania.Ui.Localization
{
    /// <summary>
    ///     Lists the keys of the <c>UI</c> localization table.
    /// </summary>
    /// <remarks>
    ///     Every key needs a German and an English entry; the EditMode tests enforce this.
    /// </remarks>
    public static class UiTextKeys
    {
        /// <summary>
        ///     The label of the settings button in the top bar.
        /// </summary>
        public const string NavSettings = "nav.settings";

        /// <summary>
        ///     The label of the pack creator button in the top bar.
        /// </summary>
        public const string NavCreator = "nav.creator";

        /// <summary>
        ///     The message shown while the pack creator is not available.
        /// </summary>
        public const string CreatorUnavailable = "nav.creator-unavailable";

        /// <summary>
        ///     The title of the settings panel.
        /// </summary>
        public const string SettingsTitle = "settings.title";

        /// <summary>
        ///     The tooltip of the button that closes the settings.
        /// </summary>
        public const string SettingsClose = "settings.close";

        /// <summary>
        ///     The heading of the language choice.
        /// </summary>
        public const string SettingsLanguage = "settings.language";

        /// <summary>
        ///     The heading of the settings of the open pack; placeholder <c>{0}</c> is the pack name.
        /// </summary>
        public const string SettingsPack = "settings.pack";

        /// <summary>
        ///     The heading of the pack management.
        /// </summary>
        public const string SettingsPacks = "settings.packs";

        /// <summary>
        ///     The label of the button that brings back removed packs.
        /// </summary>
        public const string SettingsRestorePacks = "settings.restore-packs";

        /// <summary>
        ///     The confirming button of a dialog.
        /// </summary>
        public const string DialogYes = "dialog.yes";

        /// <summary>
        ///     The cancelling button of a dialog.
        /// </summary>
        public const string DialogNo = "dialog.no";

        /// <summary>
        ///     The progress of a pack; placeholders <c>{0}</c> and <c>{1}</c> are the solved and total questions.
        /// </summary>
        public const string MenuPackProgress = "menu.pack-progress";

        /// <summary>
        ///     The pack count in the footer; placeholder <c>{0}</c> is the number of packs.
        /// </summary>
        public const string MenuPackCount = "menu.pack-count";

        /// <summary>
        ///     The pack count in the footer for a single pack.
        /// </summary>
        public const string MenuPackCountOne = "menu.pack-count-one";

        /// <summary>
        ///     The small line on the Games sleeve.
        /// </summary>
        public const string MenuSubtitleGames = "menu.subtitle-games";

        /// <summary>
        ///     The small line on the Filme sleeve.
        /// </summary>
        public const string MenuSubtitleFilms = "menu.subtitle-films";

        /// <summary>
        ///     The small line on the Disney sleeve.
        /// </summary>
        public const string MenuSubtitleDisney = "menu.subtitle-disney";

        /// <summary>
        ///     The small line on the sleeve of other packs.
        /// </summary>
        public const string MenuSubtitleCustom = "menu.subtitle-custom";

        /// <summary>
        ///     The remove button of the selection mode; placeholder <c>{0}</c> is the number of selected packs.
        /// </summary>
        public const string MenuRemoveSelected = "menu.remove-selected";

        /// <summary>
        ///     The question before removing packs; placeholder <c>{0}</c> lists the pack names.
        /// </summary>
        public const string MenuRemoveConfirm = "menu.remove-confirm";

        /// <summary>
        ///     The status when removing packs fails.
        /// </summary>
        public const string MenuRemoveFailed = "menu.remove-failed";

        /// <summary>
        ///     The status after restoring packs; placeholder <c>{0}</c> is their number.
        /// </summary>
        public const string MenuRestored = "menu.restored";

        /// <summary>
        ///     The status when no pack was removed.
        /// </summary>
        public const string MenuNothingToRestore = "menu.nothing-to-restore";

        /// <summary>
        ///     The label of the quit button.
        /// </summary>
        public const string MenuQuit = "menu.quit";

        /// <summary>
        ///     The status while the pack list is loading.
        /// </summary>
        public const string MenuLoading = "menu.loading";

        /// <summary>
        ///     The status when no pack is installed.
        /// </summary>
        public const string MenuEmpty = "menu.empty";

        /// <summary>
        ///     The status when the pack list cannot be loaded.
        /// </summary>
        public const string MenuLoadFailed = "menu.load-failed";

        /// <summary>
        ///     The tooltip of the logo, which leads back to the main menu.
        /// </summary>
        public const string QuizBack = "quiz.back";

        /// <summary>
        ///     The status while the questions of a pack are loading.
        /// </summary>
        public const string QuizLoading = "quiz.loading";

        /// <summary>
        ///     The status when the selected pack has no questions.
        /// </summary>
        public const string QuizEmpty = "quiz.empty";

        /// <summary>
        ///     The status when the questions of a pack cannot be loaded.
        /// </summary>
        public const string QuizLoadFailed = "quiz.load-failed";

        /// <summary>
        ///     The progress of the shown round; placeholders <c>{0}</c> and <c>{1}</c> are the solved and required questions.
        /// </summary>
        public const string QuizRoundProgress = "quiz.round-progress";

        /// <summary>
        ///     The label of the button that opens the next round.
        /// </summary>
        public const string QuizNextRound = "quiz.next-round";

        /// <summary>
        ///     The name of the very easy difficulty.
        /// </summary>
        public const string QuizDifficultyVeryEasy = "quiz.difficulty-very-easy";

        /// <summary>
        ///     The name of the easy difficulty.
        /// </summary>
        public const string QuizDifficultyEasy = "quiz.difficulty-easy";

        /// <summary>
        ///     The name of the medium difficulty.
        /// </summary>
        public const string QuizDifficultyMedium = "quiz.difficulty-medium";

        /// <summary>
        ///     The name of the hard difficulty.
        /// </summary>
        public const string QuizDifficultyHard = "quiz.difficulty-hard";

        /// <summary>
        ///     The name of the very hard difficulty.
        /// </summary>
        public const string QuizDifficultyVeryHard = "quiz.difficulty-very-hard";

        /// <summary>
        ///     The progress towards the next difficulty; placeholders <c>{0}</c>, <c>{1}</c> and <c>{2}</c> are the solved and required questions and the next difficulty.
        /// </summary>
        public const string QuizDifficultyProgress = "quiz.difficulty-progress";

        /// <summary>
        ///     The status once the next difficulty is unlocked; placeholder <c>{0}</c> is its name.
        /// </summary>
        public const string QuizDifficultyUnlocked = "quiz.difficulty-unlocked";

        /// <summary>
        ///     The button that jumps to the first round of the next difficulty; placeholder <c>{0}</c> is its name.
        /// </summary>
        public const string QuizSkipDifficulty = "quiz.skip-difficulty";

        /// <summary>
        ///     The celebration banner when a difficulty is unlocked; placeholder <c>{0}</c> is its name.
        /// </summary>
        public const string QuizDifficultyBanner = "quiz.difficulty-banner";

        /// <summary>
        ///     The banner when a correct answer unlocks the next round.
        /// </summary>
        public const string QuizUnlocked = "quiz.unlocked";

        /// <summary>
        ///     The banner when every question of a round is solved; placeholder <c>{0}</c> is the number of questions.
        /// </summary>
        public const string QuizPerfect = "quiz.perfect";

        /// <summary>
        ///     The tooltip of a record; placeholder <c>{0}</c> is the question number.
        /// </summary>
        public const string QuizQuestionNumber = "quiz.question-number";

        /// <summary>
        ///     The answer placeholder for questions that ask for the exact title.
        /// </summary>
        public const string QuizPlaceholderTitle = "quiz.placeholder-title";

        /// <summary>
        ///     The answer placeholder for questions that ask for the series.
        /// </summary>
        public const string QuizPlaceholderSeries = "quiz.placeholder-series";

        /// <summary>
        ///     The label of the submit button.
        /// </summary>
        public const string QuizSubmit = "quiz.submit";

        /// <summary>
        ///     The label of the hint button.
        /// </summary>
        public const string QuizHint = "quiz.hint";

        /// <summary>
        ///     The title of the hint column.
        /// </summary>
        public const string QuizHintsTitle = "quiz.hints-title";

        /// <summary>
        ///     The hint counter; placeholders <c>{0}</c> and <c>{1}</c> are the revealed and available hints.
        /// </summary>
        public const string QuizHintCount = "quiz.hint-count";

        /// <summary>
        ///     The label of the button that reveals the next hint.
        /// </summary>
        public const string QuizNextHint = "quiz.next-hint";

        /// <summary>
        ///     The tooltip of the disabled microphone button.
        /// </summary>
        public const string QuizMicUnavailable = "quiz.mic-unavailable";

        /// <summary>
        ///     The status while progress is being saved.
        /// </summary>
        public const string ProgressSaving = "progress.saving";

        /// <summary>
        ///     The status when progress cannot be saved.
        /// </summary>
        public const string ProgressSaveFailed = "progress.save-failed";

        /// <summary>
        ///     The label of the retry-save button.
        /// </summary>
        public const string ProgressRetrySave = "progress.retry-save";

        /// <summary>
        ///     The menu status when progress cannot be saved after leaving the quiz.
        /// </summary>
        public const string ProgressRetryAfterReopen = "progress.retry-after-reopen";

        /// <summary>
        ///     The status when progress can be neither loaded nor saved.
        /// </summary>
        public const string ProgressUnavailable = "progress.unavailable";

        /// <summary>
        ///     The label of the reset button in the pack settings.
        /// </summary>
        public const string ProgressReset = "progress.reset";

        /// <summary>
        ///     The question before resetting a pack; placeholder <c>{0}</c> is the pack name.
        /// </summary>
        public const string ProgressResetQuestion = "progress.reset-question";

        /// <summary>
        ///     The status when progress cannot be reset.
        /// </summary>
        public const string ProgressResetFailed = "progress.reset-failed";
    }
}
