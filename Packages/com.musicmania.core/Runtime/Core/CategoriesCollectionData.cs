#nullable enable

using System.Collections.Generic;

namespace Musicmania.Data.Categories
{
    /// <summary>
    /// Represents the available quiz categories.
    /// </summary>
    public sealed class CategoriesCollectionData
    {
        public List<CategoryData> Categories { get; set; } = new();
    }
}
