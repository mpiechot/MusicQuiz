#nullable enable

using System.Collections.Generic;

namespace Musicmania.Questions
{
    /// <summary>
    /// Describes one quiz question and its in-memory progress.
    /// </summary>
    public sealed class QuestionData
    {
        public string Name { get; set; } = string.Empty;

        public string ImageResourceKey { get; set; } = string.Empty;

        public bool AskForExactName { get; set; }

        public string AudioResourceKey { get; set; } = string.Empty;

        public List<string> Tipps { get; set; } = new();

        public QuestionDifficulty Difficulty { get; set; }

        public List<QuestionSaveData> QuestionSaves { get; set; } = new();
    }
}
