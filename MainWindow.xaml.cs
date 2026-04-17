using JsonLens.Services;
using System.Windows;

namespace JsonLens
{
    public partial class MainWindow : Window
    {
        private readonly ILocalizationService _localizationService;

        public MainWindow()
        {
            _localizationService = (ILocalizationService)App.ServiceProvider.GetService(typeof(ILocalizationService))!;
            InitializeComponent();
            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await _localizationService.InitializeAsync();
            _localizationService.LanguageChanged += HandleLanguageChanged;
            ApplyTitle();
        }

        private void OnClosed(object? sender, System.EventArgs e)
        {
            _localizationService.LanguageChanged -= HandleLanguageChanged;
            Loaded -= OnLoaded;
            Closed -= OnClosed;
        }

        private void HandleLanguageChanged()
        {
            Dispatcher.Invoke(ApplyTitle);
        }

        private void ApplyTitle()
        {
            Title = _localizationService.T("app.title");
        }
    }
}
