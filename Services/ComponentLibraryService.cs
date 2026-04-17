using JsonLens.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace JsonLens.Services
{
    public class ComponentLibraryService : IComponentLibraryService
    {
        private readonly string _storageDir;
        private readonly JsonSerializerOptions _options;

        public ComponentLibraryService()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _storageDir = Path.Combine(appData, "JsonLens", "Components");
            if (!Directory.Exists(_storageDir))
            {
                Directory.CreateDirectory(_storageDir);
            }
            // Include cycle reference handler just in case, though our clones shouldn't serialize Parents (set Parent to null before saving).
            _options = new JsonSerializerOptions 
            { 
                WriteIndented = true,
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
            };
        }

        public Task<List<string>> GetComponentNamesAsync()
        {
            var files = Directory.GetFiles(_storageDir, "*.json");
            var names = files
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Cast<string>()
                .ToList();
            return Task.FromResult(names);
        }

        public async Task<JsonNodeModel?> LoadComponentAsync(string name)
        {
            var path = Path.Combine(_storageDir, $"{name}.json");
            if (!File.Exists(path)) return null;
            
            var json = await File.ReadAllTextAsync(path);
            var node = JsonSerializer.Deserialize<JsonNodeModel>(json, _options);
            if (node != null)
            {
                RestoreParents(node);
            }
            return node;
        }

        public async Task SaveComponentAsync(string name, JsonNodeModel component)
        {
            var path = Path.Combine(_storageDir, $"{name}.json");
            var json = JsonSerializer.Serialize(component, _options);
            await File.WriteAllTextAsync(path, json);
        }

        public Task DeleteComponentAsync(string name)
        {
            var path = Path.Combine(_storageDir, $"{name}.json");
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            return Task.CompletedTask;
        }

        private void RestoreParents(JsonNodeModel node)
        {
            foreach (var child in node.Children)
            {
                child.Parent = node;
                RestoreParents(child);
            }
        }
    }
}
