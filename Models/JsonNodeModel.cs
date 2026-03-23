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
        public string Id { get; } = Guid.NewGuid().ToString("N");
        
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

        public JsonNodeModel Clone()
        {
            var clone = new JsonNodeModel
            {
                Key = this.Key,
                Value = this.Value,
                Type = this.Type,
                IsExpanded = this.IsExpanded
            };

            foreach (var child in Children)
            {
                var childClone = child.Clone();
                childClone.Parent = clone;
                clone.Children.Add(childClone);
            }

            return clone;
        }
    }
}
