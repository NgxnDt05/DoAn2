using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace TourManagerPro.Helpers
{
    public static class ImageAssetHelper
    {
        public static string? ResolvePlaceImagePath(string? fileNameOrPath)
        {
            if (string.IsNullOrWhiteSpace(fileNameOrPath)) return null;
            string cleaned = fileNameOrPath.Trim();

            if (Path.IsPathRooted(cleaned) && File.Exists(cleaned))
                return cleaned;

            string baseCandidate = Path.Combine(AppContext.BaseDirectory, "Assets", "Places", cleaned);
            if (File.Exists(baseCandidate))
                return baseCandidate;

            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                string srcCandidate = Path.Combine(dir.FullName, "TourManagerPro", "Assets", "Places", cleaned);
                if (File.Exists(srcCandidate)) return srcCandidate;

                string directCandidate = Path.Combine(dir.FullName, "Assets", "Places", cleaned);
                if (File.Exists(directCandidate)) return directCandidate;
            }

            return null;
        }

        public static BitmapImage? LoadBitmapSafe(string? fileNameOrPath, int decodePixelWidth = 0)
        {
            try
            {
                string? fullPath = ResolvePlaceImagePath(fileNameOrPath);
                if (string.IsNullOrEmpty(fullPath)) return null;

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                if (decodePixelWidth > 0) bmp.DecodePixelWidth = decodePixelWidth;
                bmp.UriSource = new Uri(fullPath, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        public static BitmapImage? LoadAppLogoBitmap()
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri("pack://application:,,,/Assets/app_logo.png", UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Sao chép ảnh người dùng chọn vào thư mục Assets/Places (cả thư mục bin và mã nguồn nếu tồn tại)
        /// và trả về tên file gọn để lưu vào cột DIADIEM_THAMQUAN.HinhAnh.
        /// </summary>
        public static string ImportImageToPlacesFolder(string sourceFilePath, string codePrefix)
        {
            string ext = Path.GetExtension(sourceFilePath);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";
            char[] invalidChars = Path.GetInvalidFileNameChars();
            string rawPrefix = string.IsNullOrWhiteSpace(codePrefix) ? "place" : codePrefix.Trim().ToLowerInvariant();
            string safeCode = new string(rawPrefix.Where(c => !Array.Exists(invalidChars, ic => ic == c) && c != '.' && c != '/' && c != '\\').ToArray());
            if (string.IsNullOrWhiteSpace(safeCode)) safeCode = "place";
            string fileName = $"{safeCode}_{DateTime.Now:yyyyMMddHHmmss}{ext.ToLowerInvariant()}";

            string binPlaces = Path.Combine(AppContext.BaseDirectory, "Assets", "Places");
            Directory.CreateDirectory(binPlaces);
            File.Copy(sourceFilePath, Path.Combine(binPlaces, fileName), overwrite: true);

            // Cũng lưu vào thư mục source nếu đang chạy trong workspace phát triển
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                string srcPlaces = Path.Combine(dir.FullName, "TourManagerPro", "Assets", "Places");
                if (Directory.Exists(srcPlaces))
                {
                    File.Copy(sourceFilePath, Path.Combine(srcPlaces, fileName), overwrite: true);
                    break;
                }
            }

            return fileName;
        }
    }
}
