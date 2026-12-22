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
        ///     The title of the pack list.
        /// </summary>
        public const string MenuTitle = "menu.title";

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
        ///     The prompt shown before a question is selected.
        /// </summary>
        public const string QuizSelectQuestion = "quiz.select-question";

        /// <summary>
        ///     The prompt for questions that ask for the exact title.
        /// </summary>
        public const string QuizAskTitle = "quiz.ask-title";

        /// <summary>
        ///     The prompt for questions that ask for the series.
        /// </summary>
        public const string QuizAskSeries = "quiz.ask-series";

        /// <summary>
        ///     The result for a correct answer.
        /// </summary>
        public const string QuizCorrect = "quiz.correct";

        /// <summary>
        ///     The result for an almost correct answer.
        /// </summary>
        public const string QuizClose = "quiz.close";

        /// <summary>
        ///     The result for an incorrect answer.
        /// </summary>
        public const string QuizIncorrect = "quiz.incorrect";

        /// <summary>
        ///     The label of the answer field.
        /// </summary>
        public const string QuizAnswer = "quiz.answer";

        /// <summary>
        ///     The label of the submit button.
        /// </summary>
        public const string QuizSubmit = "quiz.submit";

        /// <summary>
        ///     The label of the replay button.
        /// </summary>
        public const string QuizRepeat = "quiz.repeat";

        /// <summary>
        ///     The label of the hint button.
        /// </summary>
        public const string QuizHint = "quiz.hint";

        /// <summary>
        ///     One line in the list of revealed hints; placeholder <c>{0}</c> is the hint number and <c>{1}</c> the hint text.
        /// </summary>
        public const string QuizHintLine = "quiz.hint-line";

        /// <summary>
        ///     The label of the back button.
        /// </summary>
        public const string QuizExit = "quiz.exit";

        /// <summary>
        ///     The label of a question list entry; placeholder <c>{0}</c> is the question number.
        /// </summary>
        public const string QuizQuestionNumber = "quiz.question-number";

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
        ///     The status when a question has no clip.
        /// </summary>
        public const string AudioUnavailable = "audio.unavailable";

        /// <summary>
        ///     The status while a clip is loading.
        /// </summary>
        public const string AudioLoading = "audio.loading";

        /// <summary>
        ///     The status when a clip cannot be loaded.
        /// </summary>
        public const string AudioLoadFailed = "audio.load-failed";
    }
}
