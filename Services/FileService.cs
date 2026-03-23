using Microsoft.Win32;
using System.IO;
using System.Threading.Tasks;

namespace JsonLens.Services
{
    public class FileService : IFileService
    {
        public Task<string?> ProvideOpenFilePathAsync(string filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*")
        {
            var dialog = new OpenFileDialog { Filter = filter };
            if (dialog.ShowDialog() == true)
            {
                return Task.FromResult<string?>(dialog.FileName);
            }
            return Task.FromResult<string?>(null);
        }

        public Task<string?> ProvideSaveFilePathAsync(string filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*")
        {
            var dialog = new SaveFileDialog { Filter = filter };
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
