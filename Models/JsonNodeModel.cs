using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace JsonLens.Models
{
    public enum JsonNodeType
    {
        Object,
        Array,
        String,
        Number,
        Boolean,
        Null
    }

    public class JsonNodeModel : INotifyPropertyChanged
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public bool IsGhost { get; set; } = false;
        public bool IsInvalidDrop { get; set; } = false;
        
        public bool IsComment { get; set; } = false;
        public bool IsOrphanContainer { get; set; } = false;
        
        private string _key = string.Empty;
        private string _value = string.Empty;
        private JsonNodeType _type;
        private bool _isExpanded = true;

        public string Key
        {
            get => _key;
            set { _key = value; OnPropertyChanged(); }
        }

        public string Value
        {
            get => _value;
            set { _value = value; OnPropertyChanged(); }
        }

        public JsonNodeType Type
        {
            get => _type;
            set { _type = value; OnPropertyChanged(); }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; OnPropertyChanged(); }
        }

        public JsonNodeModel? Parent { get; set; }

        public ObservableCollection<JsonNodeModel> Children { get; set; } = new();

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public JsonNodeModel Clone(bool preserveIds = false)
        {
            var clone = new JsonNodeModel
            {
                Id = preserveIds ? this.Id : Guid.NewGuid().ToString("N"),
                Key = this.Key,
                Value = this.Value,
                Type = this.Type,
                IsExpanded = this.IsExpanded,
                IsGhost = this.IsGhost,
                IsInvalidDrop = this.IsInvalidDrop,
                IsComment = this.IsComment,
                IsOrphanContainer = this.IsOrphanContainer
            };

            foreach (var child in Children)
            {
                var childClone = child.Clone(preserveIds);
                childClone.Parent = clone;
                clone.Children.Add(childClone);
            }

            return clone;
        }
    }
}
