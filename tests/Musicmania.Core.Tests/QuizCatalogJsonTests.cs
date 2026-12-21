using System.IO;
using Musicmania.Json;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Musicmania.Core.Tests
{
    [TestFixture]
    public sealed class QuizCatalogJsonTests
    {
        [Test]
        public void LoadsTheExistingGamesCatalog()
        {
            var json = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Games.json"));

            var questions = QuizCatalogJson.ReadQuestions(json, "Games");

            Assert.That(questions, Has.Count.EqualTo(47));
            Assert.That(questions[0].Name, Is.EqualTo("anno 2070"));
            Assert.That(questions[0].AskForExactName, Is.True);
            Assert.That(questions[0].QuestionSaves[0].LastAnswer, Is.Empty);
            Assert.That(questions[0].QuestionSaves[0].Category, Is.EqualTo("Games"));
            Assert.That(questions[9].AskForExactName, Is.False);
        }

        [Test]
        public void ReadsCurrentQuestionMetadata()
        {
            const string json = """
                {"questions":[{"name":"Song One","exact":false,
                  "audioResourceKey":"resources://song","imageResourceKey":"addressables://cover",
                  "tipps":["First hint"],"difficulty":2,"questionSaves":[{"category":"Games","lastAnswer":"Song"}]}]}
                """;

            var questions = QuizCatalogJson.ReadQuestions(json, "Games");

            Assert.That(questions[0].Name, Is.EqualTo("Song One"));
            Assert.That(questions[0].AskForExactName, Is.False);
            Assert.That(questions[0].AudioResourceKey, Is.EqualTo("resources://song"));
            Assert.That(questions[0].ImageResourceKey, Is.EqualTo("addressables://cover"));
            Assert.That(questions[0].Tipps, Is.EqualTo(new[] { "First hint" }));
            Assert.That(questions[0].QuestionSaves[0].LastAnswer, Is.EqualTo("Song"));
        }

        [TestCase("{}")]
        [TestCase("""{"questions":[{}]}""")]
        [TestCase("""{"questions":[null]}""")]
        public void RejectsInvalidQuestionData(string json)
        {
            Assert.Throws<JsonSerializationException>(() => QuizCatalogJson.ReadQuestions(json, "Games"));
        }

        [Test]
        public void ReadsCategoryCatalog()
        {
            const string json = """{"categories":[{"name":"Games","questionsFile":"Games.json"}]}""";

            var catalog = QuizCatalogJson.ReadCategories(json);

            Assert.That(catalog.Categories[0].Name, Is.EqualTo("Games"));
            Assert.That(catalog.Categories[0].QuestionsFile, Is.EqualTo("Games.json"));
        }

        [Test]
        public void RejectsQuestionPathsOutsideStreamingAssets()
        {
            const string json = """{"categories":[{"name":"Games","questionsFile":"../Games.json"}]}""";

            Assert.Throws<JsonSerializationException>(() => QuizCatalogJson.ReadCategories(json));
        }
    }
}
