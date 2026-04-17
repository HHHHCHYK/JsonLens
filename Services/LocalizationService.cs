using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using JsonLens.Models;

namespace JsonLens.Services
{
    public sealed class LocalizationService : ILocalizationService
    {
        private static readonly IReadOnlyList<string> LanguageList = new[] { "zh-CN", "en-US" };
        private readonly ISettingsService _settingsService;
        private readonly Dictionary<string, Dictionary<string, string>> _resources = new(StringComparer.OrdinalIgnoreCase);
        private bool _isInitialized;

        public LocalizationService(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public event Action? LanguageChanged;

        public string CurrentLanguage { get; private set; } = "zh-CN";

        public IReadOnlyList<string> SupportedLanguages => LanguageList;

        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            foreach (var language in LanguageList)
            {
                _resources[language] = await LoadLanguageFileAsync(language);
            }

            ValidateResourceKeys();

            var settings = await _settingsService.LoadAsync();
            CurrentLanguage = IsSupported(settings.Language) ? settings.Language : "zh-CN";
            _isInitialized = true;
        }

        public async Task SetLanguageAsync(string language)
        {
            await InitializeAsync();
            if (!IsSupported(language) || string.Equals(CurrentLanguage, language, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            CurrentLanguage = language;
            await _settingsService.SaveAsync(new AppSettings { Language = language });
            LanguageChanged?.Invoke();
        }

        public string T(string key)
        {
            if (!_isInitialized)
            {
                InitializeAsync().GetAwaiter().GetResult();
            }

            if (_resources.TryGetValue(CurrentLanguage, out var languageMap) && languageMap.TryGetValue(key, out var value))
            {
                return value;
            }

            if (_resources.TryGetValue("en-US", out var fallbackMap) && fallbackMap.TryGetValue(key, out var fallbackValue))
            {
                return fallbackValue;
            }

            return key;
        }

        public string T(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }

        private static bool IsSupported(string? language)
        {
            return !string.IsNullOrWhiteSpace(language) && LanguageList.Any(item => string.Equals(item, language, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task<Dictionary<string, string>> LoadLanguageFileAsync(string language)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "I18n", $"{language}.json");
            await using var stream = File.OpenRead(path);
            var map = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream);
            return map ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        private void ValidateResourceKeys()
        {
            var baselineLanguage = "en-US";
            if (!_resources.TryGetValue(baselineLanguage, out var baseline))
            {
                throw new InvalidOperationException($"Missing baseline language resource: {baselineLanguage}.");
            }

            var baselineKeys = baseline.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
            foreach (var language in LanguageList.Where(language => !string.Equals(language, baselineLanguage, StringComparison.OrdinalIgnoreCase)))
            {
                if (!_resources.TryGetValue(language, out var resource))
                {
                    throw new InvalidOperationException($"Missing language resource: {language}.");
                }

                var missingKeys = baselineKeys.Where(key => !resource.ContainsKey(key)).ToArray();
                var extraKeys = resource.Keys.Where(key => !baseline.ContainsKey(key)).OrderBy(key => key, StringComparer.Ordinal).ToArray();
                if (missingKeys.Length == 0 && extraKeys.Length == 0)
                {
                    continue;
                }

                var problems = new List<string>();
                if (missingKeys.Length > 0)
                {
                    problems.Add($"missing keys: {string.Join(", ", missingKeys)}");
                }

                if (extraKeys.Length > 0)
                {
                    problems.Add($"extra keys: {string.Join(", ", extraKeys)}");
                }

                throw new InvalidOperationException($"Localization resource mismatch for {language}: {string.Join("; ", problems)}.");
            }
        }
    }
}
