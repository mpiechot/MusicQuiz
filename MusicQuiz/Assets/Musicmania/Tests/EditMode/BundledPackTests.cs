#nullable enable

using System;
using System.IO;
using System.Linq;
using Musicmania.Data;
using Musicmania.Questions;
using NUnit.Framework;

namespace Musicmania.Tests
{
    public sealed class BundledPackTests
    {
        private const string ResourcePrefix = "streaming-text://";

        private static string[] Resources => InstalledQuizCatalog.BundledPacks.Select(pack => pack.Resource).ToArray();

        [TestCaseSource(nameof(Resources))]
        public void BundledPackIsCompleteAndMatchesTheCatalog(string resource)
        {
            var expectedId = InstalledQuizCatalog.BundledPacks.Single(pack => pack.Resource == resource).Id;
            var path = Path.Combine("Assets/StreamingAssets", resource.Substring(ResourcePrefix.Length));
            var pack = QuizJson.Deserialize<QuestionPack>(File.ReadAllText(path));

            Assert.That(pack.Id, Is.EqualTo(expectedId));
            Assert.That(pack.Version, Is.GreaterThanOrEqualTo(1));
            Assert.That(pack.Cover, Does.StartWith("addressables://Assets/Artwork/Categories/"));
            Assert.That(File.Exists(ArtworkPath(pack.Cover)), pack.Cover);
            Assert.That(pack.Questions, Is.Not.Empty);
            Assert.That(pack.Questions.Select(question => question.Id).Distinct().Count(), Is.EqualTo(pack.Questions.Length));
            foreach (var question in pack.Questions)
            {
                Assert.That(question.Id, Is.Not.EqualTo(Guid.Empty), question.Solution);
                Assert.That(question.Solution, Is.Not.Empty);
                Assert.That(question.AudioResourceKey, Does.StartWith("addressables://Assets/Music/"), question.Solution);
                Assert.That(question.Tipps.Count(hint => !string.IsNullOrWhiteSpace(hint)), Is.EqualTo(3), question.Solution);
                if (!string.IsNullOrEmpty(question.ImageResourceKey))
                {
                    Assert.That(question.ImageResourceKey, Does.StartWith("addressables://Assets/Artwork/Questions/"), question.Solution);
                    Assert.That(File.Exists(ArtworkPath(question.ImageResourceKey)), question.ImageResourceKey);
                }
            }
        }

        [Test]
        public void BundledPacksHaveDistinctIdentifiers()
        {
            Assert.That(InstalledQuizCatalog.BundledPacks.Select(pack => pack.Id).Distinct().Count(), Is.EqualTo(InstalledQuizCatalog.BundledPacks.Count));
        }

        /// <summary>
        ///     Maps an artwork address to its file; the Addressables folder entries drop the Musicmania folder.
        /// </summary>
        /// <param name="key">The addressables resource key.</param>
        /// <returns>The asset path of the artwork file.</returns>
        private static string ArtworkPath(string key) => key.Replace("addressables://Assets/Artwork/", "Assets/Musicmania/Artwork/");
    }
}
