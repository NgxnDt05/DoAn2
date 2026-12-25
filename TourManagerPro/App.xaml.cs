using System;
using System.IO;
using System.Linq;
using System.Text;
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

            // Chế độ khởi tạo CSDL tự động do bộ cài Setup gọi ngầm (--init-db [--server=...])
            if (e.Args.Any(a => a.Equals("--init-db", StringComparison.OrdinalIgnoreCase)))
            {
                RunSilentDatabaseInit(e.Args);
                Shutdown(0);
                return;
            }

            ThemeManager.LoadSavedTheme();
            ShowLoginAndLaunchMain();
        }

        private static void RunSilentDatabaseInit(string[] args)
        {
            string? serverArg = null;
            foreach (string arg in args)
            {
                if (arg.StartsWith("--server=", StringComparison.OrdinalIgnoreCase))
                {
                    serverArg = arg.Substring("--server=".Length).Trim().Trim('"');
                }
            }

            var result = DatabaseService.Instance.EnsureDatabaseReady(serverArg);
            try
            {
                string logDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "TourManagerPro");
                Directory.CreateDirectory(logDir);
                string logPath = Path.Combine(logDir, "init_db.log");
                File.WriteAllText(
                    logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Success={result.Success} | CreatedNew={result.CreatedNew} | Server={DatabaseService.Instance.ActiveServerName} | {result.Message}\n",
                    Encoding.UTF8);
            }
            catch
            {
                // Bỏ qua lỗi ghi log
            }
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
