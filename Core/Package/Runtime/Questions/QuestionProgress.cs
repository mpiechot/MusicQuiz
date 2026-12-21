#nullable enable

namespace Musicmania.Questions
{
    /// <summary>A durable snapshot of one numbered question.</summary>
    public sealed class QuestionProgress
    {
        public QuestionProgress(string questionId, int position, int revision, string answer, AnswerResult result, bool solved, int hints)
        {
            QuestionId = questionId;
            Position = position;
            Revision = revision;
            Answer = answer;
            Result = result;
            Solved = solved;
            Hints = hints;
        }

        public string QuestionId { get; }
        public int Position { get; }
        public int Revision { get; }
        public string Answer { get; }
        public AnswerResult Result { get; }
        public bool Solved { get; }
        public int Hints { get; }
    }
}
