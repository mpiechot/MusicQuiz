#nullable enable

using System.Collections;
using System.Linq;
using Musicmania.Ui.Controls;
using Musicmania.Ui.Screens;
using Musicmania.Ui.Screens.MainMenu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Musicmania.Tests
{
    public sealed class ScreenNavigationTests
    {
        [UnityTest]
        public IEnumerator StartupSceneNavigatesFromMenuToQuizAndBack()
        {
            yield return SceneManager.LoadSceneAsync(0);

            yield return WaitForButton<MainScreen>("Games");
            Click(GetButton<MainScreen>("Games")!);

            yield return WaitForButton<QuizScreen>("Question 1");
            var quiz = Object.FindFirstObjectByType<QuizScreen>();
            Assert.That(Object.FindFirstObjectByType<MainScreen>(), Is.Null);
            Click(GetButton<QuizScreen>("Question 1")!);

            var root = quiz.GetComponent<UIDocument>().rootVisualElement;
            var input = root.Q<TextInputControl>();
            Assert.That(input.enabledSelf, Is.True);
            input.value = "ANNO 2070";
            Assert.That(root.Q<Label>("answerFeedback").text, Is.EqualTo("Correct!"));

            Click(GetButton<QuizScreen>("Exit")!);
            yield return WaitForButton<MainScreen>("Games");
            Assert.That(quiz.gameObject.activeSelf, Is.False);

            Click(GetButton<MainScreen>("Games")!);
            yield return WaitForButton<QuizScreen>("Question 1");
            Assert.That(Object.FindFirstObjectByType<QuizScreen>(), Is.SameAs(quiz));
            Assert.That(quiz.GetComponent<UIDocument>().rootVisualElement.Q<TextInputControl>().enabledSelf, Is.False);
        }

        private static IEnumerator WaitForButton<TScreen>(string text)
            where TScreen : ScreenBase
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while (GetButton<TScreen>(text) == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(GetButton<TScreen>(text), Is.Not.Null, $"Expected button '{text}' on {typeof(TScreen).Name}.");
        }

        private static ButtonControl? GetButton<TScreen>(string text)
            where TScreen : ScreenBase
        {
            var screen = Object.FindFirstObjectByType<TScreen>();
            return screen == null
                ? null
                : screen.GetComponent<UIDocument>().rootVisualElement.Query<ButtonControl>().ToList()
                    .FirstOrDefault(button => button.text == text);
        }

        private static void Click(ButtonControl button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }
    }
}
