#nullable enable

namespace Musicmania.Data.Categories
{
    /// <summary>
    /// Represents a category of music with a name and a thumbnail resource.
    /// </summary>
    public class CategoryData
    {
        /// <summary>
        ///     Gets or sets the stable identifier supplied by the catalog.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        public int Version { get; set; } = 1;

        public int QuestionCount { get; set; }

        public int SolvedCount { get; set; }

        /// <summary>
        ///     Gets or sets the name of the category.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        ///    Gets or sets the thumbnail resource key of the category.
        ///    This is used to load the resource via the Unity resource manager
        /// </summary>
        public string ThumbnailResourceKey { get; set; } = string.Empty;
    }
}
