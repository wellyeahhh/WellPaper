using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace WellPaper.Services
{
    public static class LocalizationService
    {
        public const string Russian = "ru";
        public const string English = "en";

        public static string CurrentLanguage { get; private set; } = Russian;

        public static event Action? LanguageChanged;

        public static string DetectSystemLanguage()
        {
            string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            return iso is "ru" or "be" or "uk" ? Russian : English;
        }

        public static string NormalizeOrDetect(string? saved)
        {
            if (string.Equals(saved, Russian, StringComparison.OrdinalIgnoreCase))
            {
                return Russian;
            }

            if (string.Equals(saved, English, StringComparison.OrdinalIgnoreCase))
            {
                return English;
            }

            return DetectSystemLanguage();
        }

        public static void ApplyLanguage(string language)
        {
            string target = string.Equals(language, English, StringComparison.OrdinalIgnoreCase)
                ? English
                : Russian;

            Application? app = Application.Current;
            if (app != null)
            {
                var dicts = app.Resources.MergedDictionaries;
                ResourceDictionary? existing = dicts.FirstOrDefault(d =>
                    d.Source != null && d.Source.OriginalString.Contains("Resources/Strings.", StringComparison.OrdinalIgnoreCase));

                var next = new ResourceDictionary
                {
                    Source = new Uri($"Resources/Strings.{target}.xaml", UriKind.Relative)
                };

                if (existing != null)
                {
                    int idx = dicts.IndexOf(existing);
                    dicts[idx] = next;
                }
                else
                {
                    dicts.Add(next);
                }
            }

            CurrentLanguage = target;
            LanguageChanged?.Invoke();
        }

        public static string Get(string key)
        {
            if (Application.Current?.TryFindResource(key) is string value)
            {
                return value;
            }

            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string template = Get(key);
            try
            {
                return string.Format(CultureInfo.CurrentCulture, template, args);
            }
            catch
            {
                return template;
            }
        }
    }
}
