using System;
using System.Configuration;

namespace TourManagerPro.Data
{
    /// <summary>
    /// Lớp quản lý cấu hình kết nối CSDL SQL Server tập trung
    /// </summary>
    public static class DbConfig
    {
        private const string DefaultConnectionString =
            "Server=.;Database=QuanLyTourDuLich;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;";

        /// <summary>
        /// Chuỗi kết nối đến CSDL SQL Server
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                try
                {
                    var configStr = ConfigurationManager.ConnectionStrings["TourManagerDb"]?.ConnectionString;
                    return !string.IsNullOrWhiteSpace(configStr) ? configStr : DefaultConnectionString;
                }
                catch
                {
                    return DefaultConnectionString;
                }
            }
        }

        /// <summary>
        /// Chế độ hoạt động: "Auto", "SqlOnly", "Mock"
        /// </summary>
        public static string DatabaseMode
        {
            get
            {
                try
                {
                    var mode = ConfigurationManager.AppSettings["DatabaseMode"];
                    return !string.IsNullOrWhiteSpace(mode) ? mode : "Auto";
                }
                catch
                {
                    return "Auto";
                }
            }
        }
    }
}
