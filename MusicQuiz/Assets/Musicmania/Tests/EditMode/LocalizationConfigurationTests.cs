#nullable enable

using System.Linq;
using System.Reflection;
using Musicmania.Ui.Localization;
using NUnit.Framework;
using Unity.Localization;
using UnityEditor;

namespace Musicmania.Tests
{
    public sealed class LocalizationConfigurationTests
    {
        private const string SettingsPath = "Assets/Musicmania/Localization/Localization Settings.asset";

        private static string[] Keys => typeof(UiTextKeys)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue())
            .ToArray();

        [Test]
        public void SettingsOfferGermanAndEnglishWithEnglishAsFallback()
        {
            var settings = LoadSettings();

            Assert.That(settings.AvailableLocales.Select(locale => locale.Code), Is.EquivalentTo(new[] { "de", "en" }));
            Assert.That(settings.ProjectLocale?.Code, Is.EqualTo("en"));
            var fallback = settings.StartupSelectors.OfType<SpecificLocaleSelector>().Single();
            Assert.That(fallback.LocaleId.Code, Is.EqualTo("en"));
        }

        [TestCase("de")]
        [TestCase("en")]
        public void EveryUiTextKeyHasATranslation(string code)
        {
            var settings = LoadSettings();
            var locale = settings.GetLocale(new LocaleIdentifier(code));
            Assert.That(locale, Is.Not.Null);
            Assert.That(Keys, Is.Not.Empty);

            foreach (var key in Keys)
            {
                var text = settings.Database.GetLocalizedString(LocalizationUiText.TableName, key, locale, new object[] { 1 }, false, null);
                Assert.That(text, Is.Not.Null.And.Not.Empty, $"Missing '{code}' text for '{key}'.");
            }
        }

        [TestCase("de", "Frage 7")]
        [TestCase("en", "Question 7")]
        public void QuestionNumberFormatsItsPlaceholder(string code, string expected)
        {
            var settings = LoadSettings();
            var locale = settings.GetLocale(new LocaleIdentifier(code));

            var text = settings.Database.GetLocalizedString(LocalizationUiText.TableName, UiTextKeys.QuizQuestionNumber, locale, new object[] { 7 }, false, null);

            Assert.That(text, Is.EqualTo(expected));
        }

        private static LocalizationSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
            Assert.That(settings, Is.Not.Null);
            return settings;
        }
    }
}
