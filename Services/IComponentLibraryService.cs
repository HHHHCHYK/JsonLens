using JsonLens.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JsonLens.Services
{
    public interface IComponentLibraryService
    {
        Task<List<string>> GetComponentNamesAsync();
        Task<JsonNodeModel?> LoadComponentAsync(string name);
        Task SaveComponentAsync(string name, JsonNodeModel component);
        Task DeleteComponentAsync(string name);
    }
}
