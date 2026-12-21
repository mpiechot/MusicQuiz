#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Musicmania.Questions
{
    /// <summary>
    ///     Holds the ordered questions and their state for a category during the current app run.
    /// </summary>
    public sealed class QuizSession
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="QuizSession"/> class.
        /// </summary>
        /// <param name="questions">The questions returned by the catalog.</param>
        /// <param name="random">The random sequence used to shuffle within each difficulty.</param>
        public QuizSession(IEnumerable<QuestionData> questions, Random random)
        {
            var ordered = new List<QuizQuestion>();
            foreach (var group in questions.GroupBy(question => question.Difficulty).OrderBy(group => group.Key))
            {
                var shuffled = group.ToArray();
                for (var index = shuffled.Length - 1; index > 0; index--)
                {
                    var other = random.Next(index + 1);
                    (shuffled[index], shuffled[other]) = (shuffled[other], shuffled[index]);
                }

                foreach (var question in shuffled)
                {
                    ordered.Add(new QuizQuestion(ordered.Count + 1, question));
                }
            }

            Questions = ordered.AsReadOnly();
        }

        /// <summary>Gets the numbered questions in play order.</summary>
        public IReadOnlyList<QuizQuestion> Questions { get; }
    }
}
