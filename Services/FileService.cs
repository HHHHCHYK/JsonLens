using Microsoft.Win32;
using System.IO;
using System.Threading.Tasks;

namespace JsonLens.Services
{
    public class FileService : IFileService
    {
        private readonly ILocalizationService _localizationService;

        public FileService(ILocalizationService localizationService)
        {
            _localizationService = localizationService;
        }

        public Task<string?> ProvideOpenFilePathAsync(string? filter = null)
        {
            var dialog = new OpenFileDialog { Filter = filter ?? _localizationService.T("fileDialog.filter") };
            if (dialog.ShowDialog() == true)
            {
                return Task.FromResult<string?>(dialog.FileName);
            }
            return Task.FromResult<string?>(null);
        }

        public Task<string?> ProvideSaveFilePathAsync(string? filter = null)
        {
            var dialog = new SaveFileDialog { Filter = filter ?? _localizationService.T("fileDialog.filter") };
            if (dialog.ShowDialog() == true)
            {
                return Task.FromResult<string?>(dialog.FileName);
            }
            return Task.FromResult<string?>(null);
        }

        public async Task<string> ReadTextAsync(string path)
        {
            return await File.ReadAllTextAsync(path);
        }

        public async Task WriteTextAsync(string path, string content)
        {
            await File.WriteAllTextAsync(path, content);
        }
    }
}
