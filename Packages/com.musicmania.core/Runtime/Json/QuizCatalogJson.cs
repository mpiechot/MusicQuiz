#nullable enable

using System.Collections.Generic;
using System.IO;
using Musicmania.Data.Categories;
using Musicmania.Questions;
using Newtonsoft.Json;

namespace Musicmania.Json
{
    /// <summary>
    /// Reads the current quiz catalog and the legacy StreamingAssets question files.
    /// </summary>
    public static class QuizCatalogJson
    {
        public static CategoriesCollectionData ReadCategories(string json)
        {
            var collection = JsonConvert.DeserializeObject<CategoriesCollectionData>(json);
            if (collection?.Categories == null)
            {
                throw new JsonSerializationException("Expected a categories collection.");
            }

            foreach (var category in collection.Categories)
            {
                if (category == null || string.IsNullOrWhiteSpace(category.Name)
                    || string.IsNullOrWhiteSpace(category.QuestionsFile)
                    || category.QuestionsFile.IndexOfAny(new[] { '/', '\\', ':' }) >= 0
                    || !string.Equals(Path.GetExtension(category.QuestionsFile), ".json", System.StringComparison.OrdinalIgnoreCase))
                {
                    throw new JsonSerializationException("Each category must have a name and a question JSON file name.");
                }

                category.ThumbnailResourceKey ??= string.Empty;
            }

            return collection;
        }

        public static IReadOnlyList<QuestionData> ReadQuestions(string json, string categoryName)
        {
            var collection = JsonConvert.DeserializeObject<QuestionCollection>(json)?.Questions
                ?? throw new JsonSerializationException("Expected a questions collection.");

            var questions = new List<QuestionData>(collection.Count);
            foreach (var entry in collection)
            {
                var name = entry?.Name ?? entry?.SourcePath;
                if (entry == null || string.IsNullOrWhiteSpace(name))
                {
                    throw new JsonSerializationException("Each question must have a name or legacy source path.");
                }

                var question = new QuestionData
                {
                    Name = name,
                    ImageResourceKey = entry.ImageResourceKey ?? string.Empty,
                    AudioResourceKey = entry.AudioResourceKey ?? string.Empty,
                    AskForExactName = entry.Exact ?? !entry.OnlySeries,
                    Tipps = entry.Tipps ?? new List<string>(),
                    Difficulty = entry.Difficulty,
                    QuestionSaves = entry.QuestionSaves ?? new List<QuestionSaveData>(),
                };

                if (entry.SourcePath != null && entry.QuestionSaves == null)
                {
                    question.QuestionSaves.Add(new QuestionSaveData
                    {
                        Category = categoryName,
                        LastAnswer = entry.LastAnswer is "?" or null ? string.Empty : entry.LastAnswer,
                        TippCount = entry.ActualTipLevel,
                        IsLocked = !entry.Unlocked,
                        Position = questions.Count,
                    });
                }

                questions.Add(question);
            }

            return questions;
        }

        private sealed class QuestionCollection
        {
            public List<QuestionEntry?>? Questions { get; set; }
        }

        private sealed class QuestionEntry
        {
            public string? Name { get; set; }

            public string? SourcePath { get; set; }

            public string? ImageResourceKey { get; set; }

            public string? AudioResourceKey { get; set; }

            public bool? Exact { get; set; }

            public bool OnlySeries { get; set; }

            public List<string>? Tipps { get; set; }

            public QuestionDifficulty Difficulty { get; set; }

            public List<QuestionSaveData>? QuestionSaves { get; set; }

            public string? LastAnswer { get; set; }

            public int ActualTipLevel { get; set; }

            public bool Unlocked { get; set; }
        }
    }
}
