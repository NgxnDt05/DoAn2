using System;
using System.IO;
using TourManagerPro.Models;

namespace TourManagerPro.Services
{
    public static class UserSession
    {
        private static readonly string PrefsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TourManagerPro");

        private static readonly string RememberFile = Path.Combine(PrefsDir, "remember_user.txt");

        public static TaiKhoanModel? CurrentUser { get; private set; }
        public static bool IsLoggedIn => CurrentUser != null;

        public static void SetUser(TaiKhoanModel user)
        {
            CurrentUser = user;
        }

        public static void Clear()
        {
            CurrentUser = null;
        }

        public static string LoadRememberedUsername()
        {
            try
            {
                if (File.Exists(RememberFile))
                {
                    return File.ReadAllText(RememberFile).Trim();
                }
            }
            catch { }
            return string.Empty;
        }

        public static void SaveRememberedUsername(string? username)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username))
                {
                    if (File.Exists(RememberFile)) File.Delete(RememberFile);
                    return;
                }

                Directory.CreateDirectory(PrefsDir);
                File.WriteAllText(RememberFile, username.Trim());
            }
            catch { }
        }
    }
}
