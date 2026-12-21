using System;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    [TestFixture]
    public sealed class QuizSessionTests
    {
        [Test]
        public void RetainsAnswersWhenSwitchingQuestions()
        {
            var first = new QuestionData { Name = "Song One" };
            var second = new QuestionData { Name = "Song Two" };
            var quiz = new QuizSession("Games", new[] { first, second });

            quiz.SelectQuestion(0);
            quiz.SubmitAnswer("sOnG oNe");
            Assert.That(quiz.IsAnswerCorrect, Is.True);

            quiz.SelectQuestion(1);
            Assert.That(quiz.LastAnswer, Is.Empty);
            quiz.SubmitAnswer("Wrong");
            Assert.That(quiz.IsAnswerCorrect, Is.False);

            quiz.SelectQuestion(0);
            Assert.That(quiz.LastAnswer, Is.EqualTo("sOnG oNe"));
            Assert.That(first.QuestionSaves, Has.Count.EqualTo(1));
        }

        [Test]
        public void AnswersAreIndependentAcrossCategories()
        {
            var question = new QuestionData { Name = "Song One" };
            var games = new QuizSession("Games", new[] { question });
            var films = new QuizSession("Films", new[] { question });

            games.SelectQuestion(0);
            games.SubmitAnswer("Song One");
            films.SelectQuestion(0);

            Assert.That(films.LastAnswer, Is.Empty);
            Assert.That(films.IsAnswerCorrect, Is.False);
        }

        [Test]
        public void RequiresSelectionBeforeAcceptingAnAnswer()
        {
            var quiz = new QuizSession("Games", Array.Empty<QuestionData>());

            Assert.Throws<InvalidOperationException>(() => quiz.SubmitAnswer("Song One"));
        }
    }
}
