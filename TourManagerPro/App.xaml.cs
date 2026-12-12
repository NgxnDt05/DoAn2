using System.Windows;
using TourManagerPro.Services;
using TourManagerPro.Views;

namespace TourManagerPro
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            ShowLoginAndLaunchMain();
        }

        private void ShowLoginAndLaunchMain()
        {
            UserSession.Clear();

            var loginWindow = new LoginWindow();
            if (loginWindow.ShowDialog() != true || !UserSession.IsLoggedIn)
            {
                Shutdown();
                return;
            }

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Closed += (s, args) =>
            {
                if (mainWindow.IsLogoutRequested)
                {
                    ShowLoginAndLaunchMain();
                }
                else
                {
                    Shutdown();
                }
            };
            mainWindow.Show();
        }
    }
}
