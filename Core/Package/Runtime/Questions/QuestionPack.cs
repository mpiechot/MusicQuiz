#nullable enable

using System;

namespace Musicmania.Questions
{
    /// <summary>A versioned question pack with explicit question membership.</summary>
    public sealed class QuestionPack
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Cover { get; set; } = string.Empty;
        public int Version { get; set; } = 1;
        public QuestionData[] Questions { get; set; } = Array.Empty<QuestionData>();
    }
}
