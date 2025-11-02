// App.xaml.cs
using System.Windows;

namespace NewOB
{
    public partial class App : Application
    {
        private MainWindow? _mainWindow;

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 1. 创建主窗口实例
            _mainWindow = new MainWindow();

            // 2. 显示主窗口
            _mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // 3. 当应用程序关闭时，调用 MainWindow 中的方法来安全停止服务器
            _mainWindow?.StopServer();
            base.OnExit(e);
        }
    }
}