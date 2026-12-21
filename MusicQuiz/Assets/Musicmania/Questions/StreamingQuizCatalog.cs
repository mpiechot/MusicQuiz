#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Musicmania.Data.Categories;
using Musicmania.Json;
using Musicmania.Settings;
using UnityEngine;
using UnityEngine.Networking;

namespace Musicmania.Questions
{
    /// <summary>
    /// Reads the quiz catalog from Unity's StreamingAssets directory.
    /// </summary>
    public sealed class StreamingQuizCatalog : IQuizCatalog
    {
        private readonly string categoriesFile;

        public StreamingQuizCatalog(ResourceSettings settings)
        {
            categoriesFile = settings.CategoriesFileLocation;
        }

        public async Task<CategoriesCollectionData> LoadCategoriesAsync(CancellationToken cancellationToken)
        {
            var json = await ReadStreamingAssetAsync(categoriesFile, cancellationToken);
            return QuizCatalogJson.ReadCategories(json);
        }

        public async Task<IReadOnlyList<QuestionData>> LoadQuestionsAsync(
            CategoryData category,
            CancellationToken cancellationToken)
        {
            var json = await ReadStreamingAssetAsync(category.QuestionsFile, cancellationToken);
            return QuizCatalogJson.ReadQuestions(json, category.Name);
        }

        private static async Task<string> ReadStreamingAssetAsync(string file, CancellationToken cancellationToken)
        {
            var root = Application.streamingAssetsPath;
            if (root.Contains("://", StringComparison.Ordinal))
            {
                using var request = UnityWebRequest.Get($"{root.TrimEnd('/')}/{Uri.EscapeDataString(file)}");
                await request.SendWebRequest().WithCancellation(cancellationToken);
                return request.downloadHandler.text;
            }

            return await File.ReadAllTextAsync(Path.Combine(root, file), cancellationToken);
        }
    }
}
