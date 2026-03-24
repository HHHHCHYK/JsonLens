using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;

namespace JsonLens
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            var services = new ServiceCollection();
            services.AddWpfBlazorWebView();
            
            services.AddSingleton<JsonLens.Services.IFileService, JsonLens.Services.FileService>();
            services.AddSingleton<JsonLens.Services.IComponentLibraryService, JsonLens.Services.ComponentLibraryService>();
            services.AddSingleton<JsonLens.Services.CommentService>();

            ServiceProvider = services.BuildServiceProvider();

            var mainWindow = new MainWindow();
            mainWindow.Show();
        }
    }
}
