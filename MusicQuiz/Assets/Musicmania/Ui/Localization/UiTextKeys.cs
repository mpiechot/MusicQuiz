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
        ///     The location label in the top bar of the main menu.
        /// </summary>
        public const string MenuLocation = "menu.location";

        /// <summary>
        ///     The headline of the main menu.
        /// </summary>
        public const string MenuTitle = "menu.title";

        /// <summary>
        ///     The line below the main menu headline.
        /// </summary>
        public const string MenuSubtitle = "menu.subtitle";

        /// <summary>
        ///     The label of the add pack button.
        /// </summary>
        public const string MenuAddPack = "menu.add-pack";

        /// <summary>
        ///     The message shown while custom packs are not available.
        /// </summary>
        public const string MenuAddPackUnavailable = "menu.add-pack-unavailable";

        /// <summary>
        ///     The tooltip of a pack card; placeholder <c>{0}</c> is the pack name.
        /// </summary>
        public const string MenuOpenPack = "menu.open-pack";

        /// <summary>
        ///     The tooltip of the remove button; placeholder <c>{0}</c> is the pack name.
        /// </summary>
        public const string MenuRemovePack = "menu.remove-pack";

        /// <summary>
        ///     The message shown while packs cannot be removed; placeholder <c>{0}</c> is the pack name.
        /// </summary>
        public const string MenuRemovePackUnavailable = "menu.remove-pack-unavailable";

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
        ///     The location label in the top bar of the quiz screen.
        /// </summary>
        public const string QuizLocation = "quiz.location";

        /// <summary>
        ///     The label of the link back to the main menu.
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
        ///     The range of the shown round; placeholders <c>{0}</c> and <c>{1}</c> are the first and last question number.
        /// </summary>
        public const string QuizRound = "quiz.round";

        /// <summary>
        ///     The progress of the shown round; placeholders <c>{0}</c> and <c>{1}</c> are the solved and required questions.
        /// </summary>
        public const string QuizRoundProgress = "quiz.round-progress";

        /// <summary>
        ///     The title of the record stage.
        /// </summary>
        public const string QuizPickMelody = "quiz.pick-melody";

        /// <summary>
        ///     The unlock rule; placeholder <c>{0}</c> is the number of required answers.
        /// </summary>
        public const string QuizRequirement = "quiz.requirement";

        /// <summary>
        ///     The message when the next round is unlocked.
        /// </summary>
        public const string QuizNextUnlocked = "quiz.next-unlocked";

        /// <summary>
        ///     The message when the last round meets its requirement.
        /// </summary>
        public const string QuizPackComplete = "quiz.pack-complete";

        /// <summary>
        ///     The message in the last round; placeholder <c>{0}</c> is the number of missing answers.
        /// </summary>
        public const string QuizRemaining = "quiz.remaining";

        /// <summary>
        ///     The label of the button that opens the next round.
        /// </summary>
        public const string QuizNextRound = "quiz.next-round";

        /// <summary>
        ///     The title of the answer box.
        /// </summary>
        public const string QuizAnswerTitle = "quiz.answer-title";

        /// <summary>
        ///     The answer box label before a question is selected.
        /// </summary>
        public const string QuizNoSelection = "quiz.no-selection";

        /// <summary>
        ///     The label of a question; placeholder <c>{0}</c> is the question number.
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
        ///     The feedback before a question is selected.
        /// </summary>
        public const string QuizStart = "quiz.start";

        /// <summary>
        ///     The feedback after selecting an unsolved question.
        /// </summary>
        public const string QuizSelected = "quiz.selected";

        /// <summary>
        ///     The feedback after selecting a solved question.
        /// </summary>
        public const string QuizAlreadySolved = "quiz.already-solved";

        /// <summary>
        ///     The feedback when an empty answer is submitted.
        /// </summary>
        public const string QuizEnterAnswer = "quiz.enter-answer";

        /// <summary>
        ///     The feedback for a correct answer; placeholder <c>{0}</c> is the solution.
        /// </summary>
        public const string QuizCorrect = "quiz.correct";

        /// <summary>
        ///     The feedback for an almost correct answer.
        /// </summary>
        public const string QuizClose = "quiz.close";

        /// <summary>
        ///     The feedback for an incorrect answer.
        /// </summary>
        public const string QuizIncorrect = "quiz.incorrect";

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
        ///     The status below a solved record.
        /// </summary>
        public const string QuizStatusCorrect = "quiz.status-correct";

        /// <summary>
        ///     The status below the playing record.
        /// </summary>
        public const string QuizStatusPlaying = "quiz.status-playing";

        /// <summary>
        ///     The status below the selected, paused record.
        /// </summary>
        public const string QuizStatusPaused = "quiz.status-paused";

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
        ///     The label of the reset button.
        /// </summary>
        public const string ProgressReset = "progress.reset";

        /// <summary>
        ///     The label of the reset button while it waits for confirmation.
        /// </summary>
        public const string ProgressConfirmReset = "progress.confirm-reset";

        /// <summary>
        ///     The label of the reset button while the reset is being saved.
        /// </summary>
        public const string ProgressResetting = "progress.resetting";

        /// <summary>
        ///     The status when progress cannot be reset.
        /// </summary>
        public const string ProgressResetFailed = "progress.reset-failed";

        /// <summary>
        ///     The status below a record whose question has no clip.
        /// </summary>
        public const string AudioUnavailable = "audio.unavailable";

        /// <summary>
        ///     The status below a record while its clip loads.
        /// </summary>
        public const string AudioLoading = "audio.loading";

        /// <summary>
        ///     The status below a record whose clip cannot be loaded.
        /// </summary>
        public const string AudioLoadFailed = "audio.load-failed";
    }
}
