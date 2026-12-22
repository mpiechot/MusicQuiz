using System;
using System.Linq;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    /// <summary>
    ///     Verifies how a session is split into rounds of five per difficulty and when rounds and difficulties unlock.
    /// </summary>
    [TestFixture]
    public sealed class QuizRoundsTests
    {
        [Test]
        public void SplitsQuestionsIntoRoundsOfFiveWithAShorterLastRound()
        {
            var session = Session((QuestionDifficulty.Easy, 12));

            Assert.That(QuizRounds.Count(session.Questions), Is.EqualTo(3));
            Assert.That(QuizRounds.Count(Array.Empty<QuizQuestion>()), Is.EqualTo(0));
            Assert.That(QuizRounds.Questions(session.Questions, 1).Select(question => question.Number), Is.EqualTo(new[] { 6, 7, 8, 9, 10 }));
            Assert.That(QuizRounds.Questions(session.Questions, 2).Count, Is.EqualTo(2));
            Assert.That(QuizRounds.Questions(session.Questions, 3), Is.Empty);
        }

        [Test]
        public void RoundsNeverMixDifficulties()
        {
            var session = Session((QuestionDifficulty.Easy, 7), (QuestionDifficulty.Medium, 6));

            Assert.That(QuizRounds.Count(session.Questions), Is.EqualTo(4));
            Assert.That(QuizRounds.Questions(session.Questions, 1).Count, Is.EqualTo(2));
            Assert.That(QuizRounds.Difficulty(session.Questions, 1), Is.EqualTo(QuestionDifficulty.Easy));
            Assert.That(QuizRounds.Difficulty(session.Questions, 2), Is.EqualTo(QuestionDifficulty.Medium));
            Assert.That(QuizRounds.Difficulty(session.Questions, 4), Is.Null);
            Assert.That(QuizRounds.NextDifficultyRound(session.Questions, 0), Is.EqualTo(2));
            Assert.That(QuizRounds.NextDifficultyRound(session.Questions, 2), Is.EqualTo(-1));
        }

        [Test]
        public void ShownNumbersCountTheRoundsEvenWhenPositionsHaveGaps()
        {
            // Saved positions 1-6 with question 2 moved to a harder difficulty by a pack update.
            var definitions = Enumerable.Range(1, 6)
                .Select(index => new QuestionData($"Song {index}", string.Empty, QuestionDifficulty.Easy, true, Guid.NewGuid()))
                .ToList();
            var first = new QuizSession(definitions, new Random(1));
            var saved = first.Questions.Select(question => question.CaptureProgress()).ToList();
            var moved = first.Questions.Single(question => question.Number == 2).Definition;
            definitions[definitions.IndexOf(moved)] = new QuestionData(moved.Solution, string.Empty, QuestionDifficulty.Hard, true, moved.Id, revision: 2);
            var session = new QuizSession(definitions, new Random(1), saved);

            Assert.That(QuizRounds.Questions(session.Questions, 0).Select(question => question.Number), Is.EqualTo(new[] { 1, 3, 4, 5, 6 }));
            Assert.That(QuizRounds.FirstNumber(session.Questions, 0), Is.EqualTo(1));
            Assert.That(QuizRounds.FirstNumber(session.Questions, 1), Is.EqualTo(6));
        }

        [Test]
        public void ThreeSolvedQuestionsUnlockTheNextRound()
        {
            var session = Session((QuestionDifficulty.Easy, 12));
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
        public void SeventyPercentOfADifficultyUnlockTheNextDifficulty()
        {
            var session = Session((QuestionDifficulty.Easy, 10), (QuestionDifficulty.Medium, 5));
            var progress = QuizRounds.Progress(session.Questions, QuestionDifficulty.Easy);
            Assert.That((progress.Solved, progress.Total, progress.Required), Is.EqualTo((0, 10, 7)));

            // Three in each easy round unlock the second easy round, but not yet the medium one.
            Solve(session, 1, 2, 3, 6, 7, 8);
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(1));

            Solve(session, 4);
            Assert.That(QuizRounds.Progress(session.Questions, QuestionDifficulty.Easy).Solved, Is.EqualTo(7));
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(2));
        }

        [Test]
        public void TheShareOpensTheNextDifficultyEvenWhenALaterRoundStaysLocked()
        {
            var session = Session((QuestionDifficulty.Easy, 21), (QuestionDifficulty.Medium, 5));

            // Rounds one to three are full, round four has nothing, so round five stays locked.
            Solve(session, Enumerable.Range(1, 15).ToArray());

            Assert.That(QuizRounds.Unlocked(session.Questions), Is.EqualTo(new[] { true, true, true, true, false, true }));
            Assert.That(QuizRounds.NearestUnlocked(session.Questions, 3, 1), Is.EqualTo(5));
            Assert.That(QuizRounds.NearestUnlocked(session.Questions, 5, -1), Is.EqualTo(3));
            Assert.That(QuizRounds.NearestUnlocked(session.Questions, 5, 1), Is.EqualTo(-1));
            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(5));
        }

        [Test]
        public void TheRequiredShareRoundsUp()
        {
            var session = Session((QuestionDifficulty.Hard, 21));

            Assert.That(QuizRounds.Progress(session.Questions, QuestionDifficulty.Hard).Required, Is.EqualTo(15));
        }

        [Test]
        public void AShortLastRoundOnlyNeedsItsOwnQuestions()
        {
            var session = Session((QuestionDifficulty.Easy, 7));

            Assert.That(QuizRounds.Required(session.Questions, 1), Is.EqualTo(2));
            Assert.That(QuizRounds.Required(session.Questions, 0), Is.EqualTo(QuizRounds.RequiredCorrect));
        }

        [Test]
        public void SolvingLaterRoundsDoesNotSkipALockedRound()
        {
            var session = Session((QuestionDifficulty.Easy, 15));
            Solve(session, 11, 12, 13);

            Assert.That(QuizRounds.HighestUnlocked(session.Questions), Is.EqualTo(0));
        }

        private static QuizSession Session(params (QuestionDifficulty Difficulty, int Count)[] groups) =>
            new(
                groups.SelectMany(group => Enumerable.Range(1, group.Count)
                    .Select(index => new QuestionData($"{group.Difficulty} {index}", string.Empty, group.Difficulty, true, Guid.NewGuid()))),
                new Random(1));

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
