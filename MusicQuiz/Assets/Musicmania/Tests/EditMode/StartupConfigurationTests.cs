#nullable enable

using System.Linq;
using Musicmania.Settings;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Musicmania.Tests
{
    public sealed class StartupConfigurationTests
    {
        [Test]
        public void BuildStartsAtAppLoadAndIncludesThePresentationScene()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.That(scenes, Is.EqualTo(new[]
            {
                "Assets/Musicmania/Scenes/AppLoad.unity",
                "Assets/Musicmania/Scenes/CategorieScene.unity",
            }));
        }

        [Test]
        public void ScreenPrefabsUseTheSharedPanelAndHaveRequiredControls()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MusicmaniaSettings>("Assets/Musicmania/Settings/MusicmaniaSettings.asset");
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.ColorProfile, Is.Not.Null);
            Assert.That(settings.UiTheme.FallbackImage, Is.Not.Null);

            var main = settings.ScreenPrefabCollection.MainScreenPrefab.GetComponent<UIDocument>();
            var quiz = settings.ScreenPrefabCollection.QuizScreenPrefab.GetComponent<UIDocument>();
            Assert.That(main.panelSettings, Is.Not.Null);
            Assert.That(quiz.panelSettings, Is.SameAs(main.panelSettings));

            AssertControls(main, "location", "menuTitle", "menuSubtitle", "addPack", "packList", "packCount", "menuStatus", "quit");
            AssertControls(quiz, "location", "exit", "packTitle", "roundLabel", "progressInfo", "progressTrack", "stageTitle", "previousRound", "nextRound", "questionList", "requirement", "nextAction", "answerBox", "answer", "mic", "submit", "hint", "answerResult", "hintSide", "revealedHints", "nextHint", "saveStatus", "retrySave", "resetProgress");
        }

        private static void AssertControls(UIDocument document, params string[] requiredNames)
        {
            Assert.That(document.visualTreeAsset, Is.Not.Null);
            var tree = document.visualTreeAsset.Instantiate();
            foreach (var name in requiredNames)
            {
                Assert.That(tree.Q(name), Is.Not.Null, $"Missing element '{name}'.");
            }
        }
    }
}
