using System;
using System.Linq;
using Musicmania.Data;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    /// <summary>
    ///     Verifies the core quiz ordering, answer evaluation and hint behavior without Unity.
    /// </summary>
    [TestFixture]
    public sealed class QuizSessionTests
    {
        /// <summary>
        ///     Verifies that difficulty groups remain ordered and the initial shuffle assigns sequential display numbers.
        /// </summary>
        [Test]
        public void GroupsByDifficultyAndNumbersShuffledQuestionsOnce()
        {
            var questions = new[]
            {
                new QuestionData("Hard", "resources://hard", QuestionDifficulty.Hard, true),
                new QuestionData("First", "resources://first", QuestionDifficulty.Easy, true),
                new QuestionData("Second", "resources://second", QuestionDifficulty.Easy, true),
            };

            var session = new QuizSession(questions, new ZeroRandom());

            Assert.That(session.Questions.Select(question => question.Number), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(session.Questions.Select(question => question.Definition.Solution),
                Is.EqualTo(new[] { "Second", "First", "Hard" }));
        }

        /// <summary>
        ///     Verifies the expected domain result for the supplied answer.
        /// </summary>
        /// <param name="answer">The candidate answer.</param>
        /// <param name="result">The expected answer classification.</param>
        [TestCase(" SONg one ", AnswerResult.Correct)]
        [TestCase("Song on", AnswerResult.Close)]
        [TestCase("Completely wrong", AnswerResult.Incorrect)]
        [TestCase("  ", AnswerResult.Unanswered)]
        public void EvaluatesExistingAnswerStates(string answer, AnswerResult result)
        {
            var definition = new QuestionData("Song One", "resources://song", QuestionDifficulty.Easy, true);
            var session = new QuizSession(new[] { definition }, new Random(12));

            var question = session.Questions[0];
            Assert.That(question.SubmitAnswer(answer), Is.EqualTo(result != AnswerResult.Unanswered));
            Assert.That(question.Result, Is.EqualTo(result));
            Assert.That(question.SubmitAnswer(answer), Is.False);
            Assert.That(question.SubmitAnswer(null), Is.False);
        }

        /// <summary>
        ///     Verifies that blank and placeholder hints do not enter the reveal sequence.
        /// </summary>
        [Test]
        public void RevealsOnlyActualHintsFromTheDefinition()
        {
            var definition = QuizJson.Deserialize<QuestionData>("""
                {"name":"Song One","audioResourceKey":"resources://song","difficulty":1,
                 "exact":true,"tipps":["?","First hint"," ","Second hint"]}
                """);
            var session = new QuizSession(new[] { definition }, new Random(12));
            var question = session.Questions[0];

            Assert.That(definition.Solution, Is.EqualTo("Song One"));
            Assert.That(definition.AudioResourceKey, Is.EqualTo("resources://song"));
            Assert.That(definition.AskForExactName, Is.True);
            Assert.That(question.RevealedHints, Is.Empty);

            Assert.That(question.RevealHint(), Is.True);
            Assert.That(question.RevealedHints, Is.EqualTo(new[] { "First hint" }));

            Assert.That(question.RevealHint(), Is.True);
            Assert.That(question.RevealedHints, Is.EqualTo(new[] { "First hint", "Second hint" }));
            Assert.That(question.HasNextHint, Is.False);
            Assert.That(question.RevealHint(), Is.False);
        }

        /// <summary>
        ///     Provides a deterministic shuffle for the question ordering test.
        /// </summary>
        private sealed class ZeroRandom : Random
        {
            /// <inheritdoc />
            public override int Next(int maxValue) => 0;
        }
    }
}
