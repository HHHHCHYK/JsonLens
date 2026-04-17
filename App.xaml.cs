using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;

namespace JsonLens
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; } = null!;

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            var services = new ServiceCollection();
            services.AddWpfBlazorWebView();
            
            services.AddSingleton<JsonLens.Services.IFileService, JsonLens.Services.FileService>();
            services.AddSingleton<JsonLens.Services.IComponentLibraryService, JsonLens.Services.ComponentLibraryService>();
            services.AddSingleton<JsonLens.Services.CommentService>();
            services.AddSingleton<JsonLens.Services.ISettingsService, JsonLens.Services.SettingsService>();
            services.AddSingleton<JsonLens.Services.ILocalizationService, JsonLens.Services.LocalizationService>();

            ServiceProvider = services.BuildServiceProvider();

            var mainWindow = new MainWindow();
            mainWindow.Show();
        }
    }
}
