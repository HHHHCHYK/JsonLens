using System.Threading.Tasks;
using JsonLens.Models;

namespace JsonLens.Services
{
    public interface ISettingsService
    {
        Task<AppSettings> LoadAsync();
        Task SaveAsync(AppSettings settings);
    }
}
