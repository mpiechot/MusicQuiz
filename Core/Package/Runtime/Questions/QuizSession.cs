#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Holds the ordered questions and their state for a question pack.
    /// </summary>
    public sealed class QuizSession
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="QuizSession"/> class.
        /// </summary>
        /// <param name="questions">The questions returned by the catalog.</param>
        /// <param name="random">The random sequence used to shuffle within each difficulty.</param>
        public QuizSession(IEnumerable<QuestionData> questions, Random random)
            : this(questions, random, Array.Empty<QuestionProgress>())
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="QuizSession"/> class from saved progress.
        /// </summary>
        /// <param name="questions">The definitions currently included in the pack.</param>
        /// <param name="random">The random sequence used to order new questions within each difficulty.</param>
        /// <param name="saved">The positions and states already assigned to the profile's pack.</param>
        public QuizSession(IEnumerable<QuestionData> questions, Random random, IReadOnlyList<QuestionProgress> saved)
        {
            var definitions = questions.ToList();
            var previous = saved.ToDictionary(progress => progress.QuestionId);
            var ordered = definitions.Where(question => previous.ContainsKey(question.Id))
                .Select(question => new QuizQuestion(previous[question.Id].Position, question, previous[question.Id]))
                .OrderBy(question => question.Number)
                .ToList();
            var lastPosition = saved.Count == 0 ? 0 : saved.Max(progress => progress.Position);
            foreach (var group in definitions.Where(question => !previous.ContainsKey(question.Id)).GroupBy(question => question.Difficulty).OrderBy(group => group.Key))
            {
                var shuffled = group.ToArray();
                for (var index = shuffled.Length - 1; index > 0; index--)
                {
                    var other = random.Next(index + 1);
                    (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
                }

                foreach (var question in shuffled)
                {
                    ordered.Add(new QuizQuestion(++lastPosition, question));
                }
            }

            Questions = ordered.AsReadOnly();
        }

        /// <summary>
        ///     Gets the numbered questions in play order.
        /// </summary>
        public IReadOnlyList<QuizQuestion> Questions { get; }
    }
}
