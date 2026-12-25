using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Data.SqlClient;

namespace TourManagerPro.Services
{
    /// <summary>
    /// Tự động dò tìm SQL Server nội bộ (., .\SQLEXPRESS, (localdb)\MSSQLLocalDB, localhost)
    /// và tự động khởi tạo cơ sở dữ liệu QL_TOUR_BAC_LIEU từ Database\Database_BacLieuTour.sql
    /// nếu máy mới chưa có CSDL (tuyệt đối KHÔNG ghi đè nếu CSDL đã tồn tại).
    /// </summary>
    public partial class DatabaseService
    {
        private const string TargetDatabaseName = "QL_TOUR_BAC_LIEU";
        private static readonly object _bootstrapLock = new();
        private bool _bootstrapAttempted = false;

        private static readonly string UserDbConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TourManagerPro",
            "dbconfig.txt");

        private static readonly string AppLocalDbConfigPath = Path.Combine(
            AppContext.BaseDirectory,
            "dbconfig.txt");

        private static readonly string[] DefaultServerCandidates =
        {
            ".",
            @".\SQLEXPRESS",
            @"(localdb)\MSSQLLocalDB",
            "localhost",
            @"(localdb)\ProjectsV13"
        };

        public string ActiveServerName { get; private set; } = ".";
        public string LastBootstrapStatus { get; private set; } = "";
        public bool WasDatabaseAutoCreated { get; private set; } = false;

        private string? _customFullConnectionString;

        private string ConnectionString =>
            !string.IsNullOrWhiteSpace(_customFullConnectionString)
                ? _customFullConnectionString!
                : BuildConnectionString(ActiveServerName, TargetDatabaseName, timeoutSeconds: 15);

        private static string BuildConnectionString(string server, string database, int timeoutSeconds = 5)
            => $"Server={server};Database={database};Integrated Security=True;TrustServerCertificate=True;Connect Timeout={timeoutSeconds};";

        private static string? ReadConfiguredServer()
        {
            try
            {
                // Ưu tiên file cấu hình người dùng ở %LocalAppData%, sau đó tới file đặt cạnh .exe (do bộ cài ghi nếu có)
                foreach (string path in new[] { UserDbConfigPath, AppLocalDbConfigPath })
                {
                    if (!File.Exists(path)) continue;
                    string raw = File.ReadAllText(path, Encoding.UTF8).Trim();
                    if (!string.IsNullOrWhiteSpace(raw) && !raw.StartsWith("#"))
                        return raw;
                }
            }
            catch
            {
                // Bỏ qua nếu không đọc được file cấu hình
            }
            return null;
        }

        private static void SaveDetectedServer(string serverName)
        {
            try
            {
                string? dir = Path.GetDirectoryName(UserDbConfigPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(UserDbConfigPath, serverName.Trim(), Encoding.UTF8);
            }
            catch
            {
                // Bỏ qua lỗi ghi file cấu hình cục bộ
            }
        }

        /// <summary>
        /// Kiểm tra kết nối SQL Server; tự động dò tìm máy chủ SQL đang chạy trên máy
        /// và tự khởi tạo CSDL QL_TOUR_BAC_LIEU (20 bảng + trigger + SP + dữ liệu mẫu) nếu chưa tồn tại.
        /// </summary>
        public (bool Success, string Message, bool CreatedNew) EnsureDatabaseReady(string? preferredServer = null)
        {
            lock (_bootstrapLock)
            {
                _bootstrapAttempted = true;
                WasDatabaseAutoCreated = false;

                string? configured = !string.IsNullOrWhiteSpace(preferredServer)
                    ? preferredServer.Trim()
                    : ReadConfiguredServer();

                // Nếu người dùng cấu hình nguyên chuỗi ConnectionString đầy đủ
                if (!string.IsNullOrWhiteSpace(configured) &&
                    (configured.Contains("Server=", StringComparison.OrdinalIgnoreCase) ||
                     configured.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)))
                {
                    _customFullConnectionString = configured;
                    try
                    {
                        using var conn = new SqlConnection(_customFullConnectionString);
                        conn.Open();
                        IsConnected = true;
                        ActiveServerName = conn.DataSource;
                        LastBootstrapStatus = $"Đã kết nối SQL Server ({ActiveServerName})";
                        return (true, LastBootstrapStatus, false);
                    }
                    catch (Exception ex)
                    {
                        _customFullConnectionString = null;
                        LastBootstrapStatus = $"Không kết nối được chuỗi cấu hình tùy chỉnh: {ex.Message}";
                    }
                }

                var candidates = new List<string>();
                if (!string.IsNullOrWhiteSpace(configured) &&
                    !configured.Equals("AUTO", StringComparison.OrdinalIgnoreCase))
                {
                    candidates.Add(configured);
                }
                foreach (string srv in DefaultServerCandidates)
                {
                    if (!candidates.Any(c => c.Equals(srv, StringComparison.OrdinalIgnoreCase)))
                        candidates.Add(srv);
                }

                // 1. Fast-path: kiểm tra xem QL_TOUR_BAC_LIEU đã sẵn sàng với bảng TAIKHOAN chưa
                foreach (string srv in candidates)
                {
                    if (TryCheckDatabaseHasSchema(srv))
                    {
                        ActiveServerName = srv;
                        IsConnected = true;
                        SaveDetectedServer(srv);
                        LastBootstrapStatus = $"SQL Server ({srv}): Đã kết nối (QL_TOUR_BAC_LIEU)";
                        return (true, LastBootstrapStatus, false);
                    }
                }

                // 2. Dò tìm một SQL Server instance đang hoạt động thông qua CSDL master
                string? reachableServer = null;
                foreach (string srv in candidates)
                {
                    if (TryConnectMaster(srv))
                    {
                        reachableServer = srv;
                        break;
                    }
                }

                if (reachableServer == null)
                {
                    IsConnected = false;
                    LastBootstrapStatus =
                        "Không tìm thấy SQL Server đang chạy (đã dò: ., .\\SQLEXPRESS, LocalDB). " +
                        "Vui lòng cài đặt hoặc khởi động dịch vụ Microsoft SQL Server.";
                    return (false, LastBootstrapStatus, false);
                }

                // 3. Tự động khởi tạo QL_TOUR_BAC_LIEU nếu chưa có hoặc chưa đủ bảng
                var init = InitializeDatabaseFromScript(reachableServer);
                if (init.Success)
                {
                    ActiveServerName = reachableServer;
                    IsConnected = true;
                    WasDatabaseAutoCreated = true;
                    SaveDetectedServer(reachableServer);
                    LastBootstrapStatus = $"SQL Server ({reachableServer}): Đã tự động khởi tạo CSDL QL_TOUR_BAC_LIEU";
                    return (true, LastBootstrapStatus, true);
                }

                IsConnected = false;
                LastBootstrapStatus = init.Message;
                return (false, init.Message, false);
            }
        }

        private static bool TryCheckDatabaseHasSchema(string server)
        {
            try
            {
                using var conn = new SqlConnection(BuildConnectionString(server, TargetDatabaseName, timeoutSeconds: 3));
                conn.Open();
                using var cmd = new SqlCommand(
                    "SELECT CASE WHEN OBJECT_ID(N'dbo.TAIKHOAN', 'U') IS NOT NULL AND OBJECT_ID(N'dbo.TOUR', 'U') IS NOT NULL THEN 1 ELSE 0 END;",
                    conn)
                {
                    CommandTimeout = 5
                };
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryConnectMaster(string server)
        {
            try
            {
                using var conn = new SqlConnection(BuildConnectionString(server, "master", timeoutSeconds: 3));
                conn.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static (bool Success, string Message) InitializeDatabaseFromScript(string server)
        {
            string? scriptPath = ResolveSqlScriptPath(forRepoSync: false);
            if (scriptPath == null || !File.Exists(scriptPath))
            {
                return (false,
                    $"Tìm thấy SQL Server ({server}) nhưng không thấy tệp Database\\Database_BacLieuTour.sql để tự khởi tạo CSDL.");
            }

            try
            {
                string fullSql = File.ReadAllText(scriptPath, Encoding.UTF8);
                // Tách các batch lệnh theo từ khóa GO đứng độc lập trên dòng
                var batches = Regex.Split(fullSql, @"^\s*GO\s*(?:--.*)?$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                    .Select(b => b.Trim())
                    .Where(b => !string.IsNullOrWhiteSpace(b))
                    .ToList();

                // Bước 3a: Tạo CSDL QL_TOUR_BAC_LIEU trên master nếu chưa tồn tại
                using (var masterConn = new SqlConnection(BuildConnectionString(server, "master", timeoutSeconds: 15)))
                {
                    masterConn.Open();
                    using var createCmd = new SqlCommand(
                        $"IF DB_ID(N'{TargetDatabaseName}') IS NULL CREATE DATABASE [{TargetDatabaseName}];",
                        masterConn)
                    {
                        CommandTimeout = 60
                    };
                    createCmd.ExecuteNonQuery();
                }

                // Chờ ngắn để SQL Server hoàn tất mở CSDL mới tạo (đặc biệt trên SQL Express / LocalDB)
                SqlConnection? targetConn = null;
                Exception? lastOpenEx = null;
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    try
                    {
                        var conn = new SqlConnection(BuildConnectionString(server, TargetDatabaseName, timeoutSeconds: 15));
                        conn.Open();
                        targetConn = conn;
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastOpenEx = ex;
                        Thread.Sleep(500);
                    }
                }

                if (targetConn == null)
                {
                    return (false, $"Đã tạo CSDL nhưng không thể mở kết nối tới {TargetDatabaseName}: {lastOpenEx?.Message}");
                }

                using (targetConn)
                {
                    foreach (string batch in batches)
                    {
                        // Bỏ qua batch chỉ tạo DB hoặc chỉ gọi USE (ta đã kết nối trực tiếp vào QL_TOUR_BAC_LIEU)
                        if (Regex.IsMatch(batch, @"^\s*IF\s+NOT\s+EXISTS\s*\(.*sys\.databases", RegexOptions.IgnoreCase | RegexOptions.Singleline) &&
                            batch.Contains("CREATE DATABASE", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        if (Regex.IsMatch(batch, @"^\s*USE\s+\[?QL_TOUR_BAC_LIEU\]?\s*;?\s*$", RegexOptions.IgnoreCase))
                        {
                            continue;
                        }

                        using var cmd = new SqlCommand(batch, targetConn)
                        {
                            CommandTimeout = 120
                        };
                        cmd.ExecuteNonQuery();
                    }
                }

                return (true, $"Khởi tạo thành công CSDL {TargetDatabaseName} trên {server}.");
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi khi tự động khởi tạo CSDL trên {server}: {ex.Message}");
            }
        }
    }
}
