using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace ImagePimper.Core.Localization
{
    public enum AppLanguage { German, English }

    /// <summary>
    /// Very small runtime localizer. All texts live in <see cref="Strings"/>.
    /// Switching the language raises <see cref="LanguageChanged"/> so open forms can relabel themselves.
    /// </summary>
    public static class Loc
    {
        private static AppLanguage _language = AppLanguage.German;

        public static event EventHandler LanguageChanged;

        public static AppLanguage Language
        {
            get => _language;
            set
            {
                if (_language == value) return;
                _language = value;
                var culture = Culture;
                Thread.CurrentThread.CurrentUICulture = culture;
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                LanguageChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        public static CultureInfo Culture =>
            _language == AppLanguage.German ? new CultureInfo("de-DE") : new CultureInfo("en-US");

        /// <summary>Returns the text for <paramref name="key"/> in the current language.</summary>
        public static string T(string key)
        {
            if (Strings.Table.TryGetValue(key, out var pair))
                return _language == AppLanguage.German ? pair.De : pair.En;
            return key;
        }

        /// <summary>Formatted text.</summary>
        public static string T(string key, params object[] args) =>
            string.Format(Culture, T(key), args);

        public static bool Has(string key) => Strings.Table.ContainsKey(key);
    }

    public struct TextPair
    {
        public TextPair(string de, string en) { De = de; En = en; }
        public string De;
        public string En;
    }
}
