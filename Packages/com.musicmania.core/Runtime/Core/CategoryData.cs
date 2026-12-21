#nullable enable

namespace Musicmania.Data.Categories
{
    /// <summary>
    /// Describes a quiz category and the resources used to display and load it.
    /// </summary>
    public sealed class CategoryData
    {
        public string Name { get; set; } = string.Empty;

        public string ThumbnailResourceKey { get; set; } = string.Empty;

        public string QuestionsFile { get; set; } = string.Empty;
    }
}
