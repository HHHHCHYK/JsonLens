using System;
using Velopack;

namespace JsonLens
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            VelopackApp.Build().Run();
            
            var app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }
}
