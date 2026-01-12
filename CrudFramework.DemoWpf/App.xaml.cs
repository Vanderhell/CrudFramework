using CrudFramework.Core;
using System.Windows;

namespace CrudFramework.DemoWpf
{
    public partial class App : Application
    {
        public static Core.CrudFramework Framework { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Framework = new Core.CrudFramework();
            var win = new MainWindow();
            win.Show();
        }
    }
}
