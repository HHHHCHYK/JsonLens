using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JsonLens.Services
{
    public interface ILocalizationService
    {
        event Action? LanguageChanged;

        string CurrentLanguage { get; }
        IReadOnlyList<string> SupportedLanguages { get; }
        Task InitializeAsync();
        Task SetLanguageAsync(string language);
        string T(string key);
        string T(string key, params object[] args);
    }
}
