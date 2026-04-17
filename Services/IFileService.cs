using System.Threading.Tasks;

namespace JsonLens.Services
{
    public interface IFileService
    {
        Task<string?> ProvideOpenFilePathAsync(string? filter = null);
        Task<string?> ProvideSaveFilePathAsync(string? filter = null);
        Task<string> ReadTextAsync(string path);
        Task WriteTextAsync(string path, string content);
    }
}
