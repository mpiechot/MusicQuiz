using System;
using System.Linq;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    /// <summary>
    ///     Verifies how a session is split into rounds of five and when the next round unlocks.
    /// </summary>
    [TestFixture]
    public sealed class QuizRoundsTests
    {
        [Test]
        public void SplitsQuestionsIntoRoundsOfFiveWithAShorterLastRound()
        {
            var session = Session(12);

            Assert.That(QuizRounds.Count(12), Is.EqualTo(3));
            Assert.That(QuizRounds.Count(0), Is.EqualTo(0));
            Assert.That(QuizRounds.Questions(session.Questions, 1).Select(question => question.Number), Is.EqualTo(new[] { 6, 7, 8, 9, 10 }));
            Assert.That(QuizRounds.Questions(session.Questions, 2).Count, Is.EqualTo(2));
            Assert.That(QuizRounds.Questions(session.Questions, 3), Is.Empty);
        }

        [Test]
        public void ThreeSolvedQuestionsUnlockTheNextRound()
        {
            var session = Session(12);
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(0));

            Solve(session, 1, 2);
            Assert.That(QuizRounds.Solved(session.Questions, 0), Is.EqualTo(2));
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(0));

            Solve(session, 5);
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(1));

            Solve(session, 6, 7, 8);
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(2));
        }

        [Test]
        public void AShortLastRoundOnlyNeedsItsOwnQuestions()
        {
            var session = Session(7);

            Assert.That(QuizRounds.Required(session.Questions, 1), Is.EqualTo(2));
            Assert.That(QuizRounds.Required(session.Questions, 0), Is.EqualTo(QuizRounds.RequiredCorrect));
        }

        [Test]
        public void SolvingLaterRoundsDoesNotSkipALockedRound()
        {
            var session = Session(15);
            Solve(session, 11, 12, 13);

            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(0));
        }

        private static QuizSession Session(int count) =>
            new(Enumerable.Range(1, count).Select(index => new QuestionData($"Song {index}", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid())), new Random(1));

        private static void Solve(QuizSession session, params int[] numbers)
        {
            foreach (var number in numbers)
            {
                var question = session.Questions.Single(item => item.Number == number);
                question.SubmitAnswer(question.Definition.Solution);
            }
        }
    }
}
