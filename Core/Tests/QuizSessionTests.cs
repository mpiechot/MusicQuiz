using System;
using System.Linq;
using Musicmania.Data;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    [TestFixture]
    public sealed class QuizSessionTests
    {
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

        [TestCase(" SONg one ", AnswerResult.Correct)]
        [TestCase("Song on", AnswerResult.Close)]
        [TestCase("Completely wrong", AnswerResult.Incorrect)]
        [TestCase("  ", AnswerResult.Unanswered)]
        public void EvaluatesExistingAnswerStates(string answer, AnswerResult result)
        {
            var definition = new QuestionData("Song One", "resources://song", QuestionDifficulty.Easy, true);
            var session = new QuizSession(new[] { definition }, new Random(12));

            session.Questions[0].SubmitAnswer(answer);

            Assert.That(session.Questions[0].Result, Is.EqualTo(result));
            Assert.That(definition.QuestionSaves, Is.Empty);
        }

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
            Assert.That(question.CurrentHint, Is.Null);

            question.RevealHint();
            Assert.That(question.CurrentHint, Is.EqualTo("First hint"));

            question.RevealHint();
            Assert.That(question.CurrentHint, Is.EqualTo("Second hint"));
            Assert.That(question.HasNextHint, Is.False);
        }

        private sealed class ZeroRandom : Random
        {
            public override int Next(int maxValue) => 0;
        }
    }
}
