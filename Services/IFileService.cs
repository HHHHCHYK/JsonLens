using System.Threading.Tasks;

namespace JsonLens.Services
{
    public interface IFileService
    {
        Task<string?> ProvideOpenFilePathAsync(string filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*");
        Task<string?> ProvideSaveFilePathAsync(string filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*");
        Task<string> ReadTextAsync(string path);
        Task WriteTextAsync(string path, string content);
    }
}
