#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Musicmania.Questions
{
    /// <summary>
    /// Manages question selection and answers for a single category.
    /// </summary>
    public sealed class QuizSession
    {
        private readonly string categoryName;
        private QuestionSaveData? progress;

        public QuizSession(string categoryName, IReadOnlyList<QuestionData> questions)
        {
            this.categoryName = categoryName ?? throw new ArgumentNullException(nameof(categoryName));
            Questions = questions ?? throw new ArgumentNullException(nameof(questions));
        }

        public IReadOnlyList<QuestionData> Questions { get; }

        public QuestionData? SelectedQuestion { get; private set; }

        public string LastAnswer => progress?.LastAnswer ?? string.Empty;

        public bool IsAnswerCorrect => SelectedQuestion != null
            && string.Equals(SelectedQuestion.Name, LastAnswer, StringComparison.OrdinalIgnoreCase);

        public void SelectQuestion(int index)
        {
            var question = Questions[index];
            SelectedQuestion = question;
            progress = question.QuestionSaves.FirstOrDefault(save => save.Category == categoryName);
        }

        public void SubmitAnswer(string answer)
        {
            if (SelectedQuestion == null)
            {
                throw new InvalidOperationException("Select a question before submitting an answer.");
            }

            if (progress == null)
            {
                progress = new QuestionSaveData { Category = categoryName };
                SelectedQuestion.QuestionSaves.Add(progress);
            }

            progress.LastAnswer = answer ?? throw new ArgumentNullException(nameof(answer));
        }
    }
}
