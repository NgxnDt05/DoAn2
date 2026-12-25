using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.SqlClient;

namespace TourManagerPro.Services
{
    /// <summary>
    /// Đồng bộ tự động dữ liệu hiện hành trong SQL Server (QL_TOUR_BAC_LIEU) ra tệp kịch bản
    /// Database/Database_BacLieuTour.sql (giữ nguyên phần DDL, chỉ thay thế phần dữ liệu INSERT).
    /// </summary>
    public partial class DatabaseService
    {
        private static readonly object _sqlScriptSyncLock = new();
        private static bool _initialScriptSyncDone = false;
        private const string SeedMarker = "-- CHÈN DỮ LIỆU MẪU ĐẶC SẮC BẠC LIÊU (SEED DATA TOÀN DIỆN)";
        private const int InsertChunkSize = 500;

        // Định dạng cột: "TenCot:kieu" với kiểu: v = varchar, n = nvarchar, i = int, d = decimal, date, dt = datetime, b = bit
        // (Bỏ qua các cột computed PERSISTED: DANGKY_TOUR.ConLai, DATXE_TOUR/DATPHONG_KS/DATBAN_NH.TongChiPhi)
        private sealed record ScriptTableSpec(string Title, string Table, string[] Columns, string OrderBy);

        private static readonly ScriptTableSpec[] ScriptTables =
        {
            new("1. Tài khoản hệ thống", "TAIKHOAN",
                new[] { "TenDangNhap:v", "MatKhauHash:v", "HoTen:n", "Email:v", "SoDienThoai:v", "VaiTro:n", "TrangThai:b", "NgayTao:dt" }, "TenDangNhap"),
            new("2. Hướng dẫn viên", "HUONGDANVIEN",
                new[] { "MaHDV:v", "HoTen:n", "SoDienThoai:v", "SoTheHDV:v", "NgonNgu:n", "KinhNghiemNam:i", "ThuLaoNgay:d", "TrangThai:n" }, "MaHDV"),
            new("3. Tour du lịch", "TOUR",
                new[] { "MaTour:v", "TenTour:n", "PhanLoai:n", "SoNgay:i", "SoDem:i", "GiaCoBan:d", "SoKhachToiDa:i", "SoKhachTieuChuan:i", "MaHDVMacDinh:v", "ThuLaoHdvNgay:d", "LoaiPhuongTienMacDinh:n", "ChiPhiXeNgay:d", "TyLeLoiNhuan:d", "PhuongTien:n", "MoTa:n", "TrangThai:n" }, "MaTour"),
            new("3. Khách hàng", "KHACHHANG",
                new[] { "MaKH:v", "LoaiKhach:v", "HoTen:n", "SoDienThoai:v", "Email:v", "DiaChi:n", "TenDoan:n", "SoLuongNguoi:i", "NgayTao:dt" }, "MaKH"),
            new("4. Lịch khởi hành", "LICH_KHOI_HANH",
                new[] { "MaLich:v", "MaTour:v", "NgayKhoiHanh:date", "NgayKetThuc:date", "SoChoToiDa:i", "SoChoDaDat:i", "GiaTour:d", "TrangThai:n", "GhiChu:n" }, "MaLich"),
            new("5. Đăng ký Tour", "DANGKY_TOUR",
                new[] { "MaDK:v", "MaTour:v", "MaLich:v", "MaKH:v", "TenDoan:n", "NgayKhoiHanh:date", "NgayKetThuc:date", "SoLuongKhach:i", "DonGia:d", "TongTien:d", "TienCoc:d", "TrangThai:n", "PhuongThucThanhToan:n", "LoaiPhuongTien:n", "ChiPhiPhuongTien:d", "ChiPhiVeThamQuanSnapshot:d", "NguoiTao:v", "GhiChu:n", "NgayTao:dt" }, "MaDK"),
            new("7. Phiếu thu tiền", "PHIEU_THU",
                new[] { "MaPhieu:v", "MaDK:v", "NgayThu:dt", "SoTien:d", "HinhThuc:n", "NoiDung:n", "NguoiThu:v" }, "MaPhieu"),
            new("8. Phân công hướng dẫn viên", "PHANCONG_HDV",
                new[] { "MaPhanCong:v", "MaDK:v", "MaHDV:v", "NgayBatDau:date", "NgayKetThuc:date", "VaiTro:n", "ThuLaoDuKien:d", "GhiChu:n" }, "MaPhanCong"),
            new("9. Đối tác vận chuyển (Xe du lịch)", "DOITAC_XE",
                new[] { "MaNhaXe:v", "TenNhaXe:n", "SoDienThoai:v", "DiaChi:n", "LoaiXe:n", "BienSoXe:v", "SoChoNgoi:i", "GiaThueNgay:d" }, "MaNhaXe"),
            new("10. Đặt xe cho Tour", "DATXE_TOUR",
                new[] { "MaDatXe:v", "MaDK:v", "MaNhaXe:v", "NgayDon:date", "NgayTra:date", "SoLuongXe:i", "DonGia:d", "TrangThai:n" }, "MaDatXe"),
            new("11. Khách sạn", "KHACHSAN",
                new[] { "MaKS:v", "TenKS:n", "DiaChi:n", "SoDienThoai:v", "HangSao:i", "GiaPhongDon:d", "GiaPhongDoi:d", "GiaPhongVIP:d" }, "MaKS"),
            new("11b. Hạng phòng & bảng giá theo Khách sạn / Resort", "LOAIPHONG_KS",
                new[] { "MaLoaiPhong:v", "MaKS:v", "TenLoaiPhong:n", "GiaDem:d", "GhiChu:n", "ThuTu:i" }, "MaKS, ThuTu, MaLoaiPhong"),
            new("12. Đặt phòng khách sạn", "DATPHONG_KS",
                new[] { "MaDatPhong:v", "MaDK:v", "MaKS:v", "LoaiPhong:n", "SoLuongPhong:i", "SoDem:i", "NgayNhan:date", "NgayTra:date", "DonGia:d", "TrangThai:n" }, "MaDatPhong"),
            new("13. Nhà hàng ẩm thực", "NHAHANG",
                new[] { "MaNH:v", "TenNH:n", "DiaChi:n", "SoDienThoai:v", "DacSan:n", "GiaSuatAn:d" }, "MaNH"),
            new("14. Đặt bàn nhà hàng", "DATBAN_NH",
                new[] { "MaDatBan:v", "MaDK:v", "MaNH:v", "SoLuongBan:i", "SoSuatAn:i", "BuaAn:n", "NgayAn:date", "DonGiaSuat:d", "TrangThai:n" }, "MaDatBan"),
            new("15. Điểm tham quan", "DIADIEM_THAMQUAN",
                new[] { "MaDiaDiem:v", "TenDiaDiem:n", "DiaChi:n", "MoTa:n", "GiaVe:d", "ChuDe:n", "HinhAnh:n" }, "MaDiaDiem"),
            new("16. Lộ trình tham quan của Tour", "TOUR_DIADIEM",
                new[] { "MaTour:v", "MaDiaDiem:v", "ThuTuThamQuan:i", "GhiChu:n" }, "MaTour, ThuTuThamQuan, MaDiaDiem"),
            new("16b. Định mức Khách sạn của gói Tour", "TOUR_KHACHSAN",
                new[] { "MaTourKS:v", "MaTour:v", "MaKS:v", "MaLoaiPhong:v", "TenLoaiPhong:n", "DonGiaDem:d", "SoDem:i", "SoKhachMoiPhong:i", "GhiChu:n" }, "MaTour, MaTourKS"),
            new("16c. Định mức Nhà hàng của gói Tour", "TOUR_NHAHANG",
                new[] { "MaTourNH:v", "MaTour:v", "MaNH:v", "BuaAn:n", "SoBuaAn:i", "DonGiaSuat:d", "GhiChu:n" }, "MaTour, MaTourNH"),
            new("17. Đánh giá chất lượng dịch vụ", "DANHGIA_DICHVU",
                new[] { "MaDanhGia:v", "MaDK:v", "DiemTour:i", "DiemHDV:i", "DiemKhachSan:i", "DiemNhaHang:i", "NhanXet:n", "NgayDanhGia:dt" }, "MaDanhGia"),
        };

        private static string? ResolveSqlScriptPath(bool forRepoSync = false)
        {
            if (!forRepoSync)
            {
                // Khi khởi tạo CSDL mới hoặc sao lưu trên máy cài Setup, ưu tiên tệp đi kèm cạnh ứng dụng trước
                string bundled = Path.Combine(AppContext.BaseDirectory, "Database", "Database_BacLieuTour.sql");
                if (File.Exists(bundled)) return bundled;
            }

            var starts = new List<string> { AppContext.BaseDirectory, Directory.GetCurrentDirectory() };
            foreach (string start in starts)
            {
                var dir = new DirectoryInfo(start);
                for (int level = 0; level < 8 && dir != null; level++, dir = dir.Parent)
                {
                    string candidate = Path.Combine(dir.FullName, "Database", "Database_BacLieuTour.sql");
                    if (!File.Exists(candidate)) continue;

                    // Khi tự động đồng bộ mã nguồn, chỉ ghi vào thư mục repo thật (tránh ghi đè file trong Program Files)
                    if (forRepoSync)
                    {
                        bool isSourceRepo = File.Exists(Path.Combine(dir.FullName, "TourManagerPro", "TourManagerPro.csproj"));
                        if (!isSourceRepo) continue;
                    }
                    return candidate;
                }
            }
            return null;
        }

        private static string FormatSqlValue(object? val, string sqlType)
        {
            if (val == null || val == DBNull.Value) return "NULL";

            switch (sqlType)
            {
                case "b":
                    return Convert.ToBoolean(val, CultureInfo.InvariantCulture) ? "1" : "0";
                case "i":
                    return Convert.ToInt32(val, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                case "d":
                    return Convert.ToDecimal(val, CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture);
                case "date":
                    return $"'{Convert.ToDateTime(val, CultureInfo.InvariantCulture):yyyy-MM-dd}'";
                case "dt":
                {
                    DateTime dt = Convert.ToDateTime(val, CultureInfo.InvariantCulture);
                    return dt.Millisecond == 0
                        ? $"'{dt:yyyy-MM-dd HH:mm:ss}'"
                        : $"'{dt:yyyy-MM-dd HH:mm:ss.fff}'";
                }
                case "n":
                    return "N'" + Convert.ToString(val, CultureInfo.InvariantCulture)!.Replace("'", "''") + "'";
                default: // varchar
                    return "'" + Convert.ToString(val, CultureInfo.InvariantCulture)!.Replace("'", "''") + "'";
            }
        }

        /// <summary>
        /// Tạo nội dung kịch bản SQL hoàn chỉnh (DDL từ Database_BacLieuTour.sql + toàn bộ dữ liệu thực tế của 20 bảng).
        /// </summary>
        private (bool Success, string ScriptContent, int TotalRows, string ErrorMessage) BuildFullDatabaseSqlScript(bool includeBackupHeader)
        {
            string? sqlPath = ResolveSqlScriptPath(forRepoSync: !includeBackupHeader);
            string prefix;
            if (sqlPath != null)
            {
                string current = File.ReadAllText(sqlPath, Encoding.UTF8);
                int markerIdx = current.IndexOf(SeedMarker, StringComparison.Ordinal);
                if (markerIdx < 0)
                    return (false, "", 0, "Không tìm thấy mốc phần dữ liệu mẫu trong tệp .sql.");

                int sepIdx = current.LastIndexOf("-- =====", markerIdx, StringComparison.Ordinal);
                prefix = sepIdx >= 0 ? current.Substring(0, sepIdx) : current.Substring(0, markerIdx);
            }
            else if (includeBackupHeader)
            {
                // Nếu ứng dụng chạy độc lập ngoài thư mục mã nguồn (không có Database_BacLieuTour.sql),
                // vẫn cho phép xuất toàn bộ dữ liệu INSERT 20 bảng kèm chỉ dẫn khôi phục.
                prefix =
                    "-- =========================================================================\n" +
                    "-- BẢN SAO LƯU DỮ LIỆU SQL (QL_TOUR_BAC_LIEU)\n" +
                    $"-- Thời điểm sao lưu: {DateTime.Now:dd/MM/yyyy HH:mm:ss}\n" +
                    "-- =========================================================================\n" +
                    "USE QL_TOUR_BAC_LIEU;\nGO\n\n";
            }
            else
            {
                return (false, "", 0, "Không tìm thấy tệp Database/Database_BacLieuTour.sql để đồng bộ.");
            }

            var sb = new StringBuilder();
            if (includeBackupHeader)
            {
                sb.Append("-- =========================================================================\n");
                sb.Append("-- BẢN SAO LƯU CƠ SỞ DỮ LIỆU HỆ THỐNG QUẢN LÝ TOUR DU LỊCH BẠC LIÊU\n");
                sb.Append($"-- Cơ sở dữ liệu: QL_TOUR_BAC_LIEU | Thời điểm: {DateTime.Now:dd/MM/yyyy HH:mm:ss}\n");
                sb.Append("-- =========================================================================\n\n");
            }
            sb.Append(prefix);
            sb.Append("-- =========================================================================\n");
            sb.Append(SeedMarker).Append('\n');
            sb.Append("-- =========================================================================\n\n");

            int totalRows = 0;
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            foreach (var spec in ScriptTables)
            {
                var colNames = new string[spec.Columns.Length];
                var colTypes = new string[spec.Columns.Length];
                for (int i = 0; i < spec.Columns.Length; i++)
                {
                    string[] parts = spec.Columns[i].Split(':');
                    colNames[i] = parts[0];
                    colTypes[i] = parts[1];
                }

                string columnList = string.Join(", ", colNames);
                var rows = new List<string>();

                using (var cmd = new SqlCommand($"SELECT {columnList} FROM {spec.Table} ORDER BY {spec.OrderBy}", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var vals = new string[colNames.Length];
                        for (int i = 0; i < colNames.Length; i++)
                        {
                            vals[i] = FormatSqlValue(r.GetValue(i), colTypes[i]);
                        }
                        rows.Add("(" + string.Join(", ", vals) + ")");
                    }
                }

                totalRows += rows.Count;
                sb.Append("-- ").Append(spec.Title).Append('\n');
                if (rows.Count == 0)
                {
                    sb.Append("-- (Chưa có dữ liệu)\n\n");
                    continue;
                }

                for (int offset = 0; offset < rows.Count; offset += InsertChunkSize)
                {
                    int take = Math.Min(InsertChunkSize, rows.Count - offset);
                    sb.Append("INSERT INTO ").Append(spec.Table).Append(" (").Append(columnList).Append(") VALUES\n");
                    for (int k = 0; k < take; k++)
                    {
                        sb.Append(rows[offset + k]);
                        sb.Append(k < take - 1 ? ",\n" : ";\n");
                    }
                }
                sb.Append('\n');
            }

            sb.Append("GO\n");
            return (true, sb.ToString(), totalRows, "");
        }

        /// <summary>
        /// Xuất toàn bộ dữ liệu 20 bảng từ SQL Server ra phần dữ liệu (INSERT) của Database/Database_BacLieuTour.sql.
        /// Không ném lỗi ra ngoài để không làm gián đoạn nghiệp vụ chính của ứng dụng.
        /// </summary>
        public (bool Success, string Message) SyncDatabaseToSqlScript()
        {
            lock (_sqlScriptSyncLock)
            {
                try
                {
                    string? sqlPath = ResolveSqlScriptPath(forRepoSync: true);
                    if (sqlPath == null)
                        return (false, "Không tìm thấy tệp Database/Database_BacLieuTour.sql trong thư mục mã nguồn.");

                    var built = BuildFullDatabaseSqlScript(includeBackupHeader: false);
                    if (!built.Success)
                        return (false, built.ErrorMessage);

                    string tempPath = sqlPath + ".tmp";
                    File.WriteAllText(tempPath, built.ScriptContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                    File.Move(tempPath, sqlPath, overwrite: true);

                    return (true, "Đã đồng bộ dữ liệu ra tệp Database_BacLieuTour.sql");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Lỗi SyncDatabaseToSqlScript: {ex.Message}");
                    return (false, ex.Message);
                }
            }
        }

        /// <summary>
        /// Sao lưu toàn bộ cơ sở dữ liệu QL_TOUR_BAC_LIEU ra tệp do người dùng chọn:
        /// - Định dạng .sql: Kịch bản SQL hoàn chỉnh (cấu trúc + toàn bộ dữ liệu 20 bảng), không phụ thuộc quyền NTFS của SQL Service.
        /// - Định dạng .bak: Bản sao lưu nhị phân trực tiếp từ SQL Server (BACKUP DATABASE ... TO DISK).
        /// </summary>
        public (bool Success, string Message, string SavedPath) BackupDatabase(string targetFilePath)
        {
            if (string.IsNullOrWhiteSpace(targetFilePath))
                return (false, "Vui lòng chọn đường dẫn lưu tệp sao lưu hợp lệ!", "");

            lock (_sqlScriptSyncLock)
            {
                try
                {
                    string fullPath = Path.GetFullPath(targetFilePath);
                    string? dir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    string ext = Path.GetExtension(fullPath);
                    if (ext.Equals(".bak", StringComparison.OrdinalIgnoreCase))
                    {
                        using var conn = new SqlConnection(ConnectionString);
                        conn.Open();
                        using var cmd = new SqlCommand(
                            "BACKUP DATABASE [QL_TOUR_BAC_LIEU] TO DISK = @BackupPath WITH FORMAT, INIT, NAME = N'QL_TOUR_BAC_LIEU Full Backup';",
                            conn)
                        {
                            CommandTimeout = 120
                        };
                        cmd.Parameters.AddWithValue("@BackupPath", fullPath);
                        cmd.ExecuteNonQuery();

                        long sizeKb = File.Exists(fullPath) ? Math.Max(1, new FileInfo(fullPath).Length / 1024) : 0;
                        string sizeText = sizeKb > 0 ? $" ({sizeKb:N0} KB)" : "";
                        return (true, $"Sao lưu SQL Server (.bak) thành công{sizeText}!", fullPath);
                    }
                    else
                    {
                        var built = BuildFullDatabaseSqlScript(includeBackupHeader: true);
                        if (!built.Success)
                            return (false, built.ErrorMessage, "");

                        string tempPath = fullPath + ".tmp";
                        File.WriteAllText(tempPath, built.ScriptContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                        File.Move(tempPath, fullPath, overwrite: true);

                        long sizeKb = Math.Max(1, new FileInfo(fullPath).Length / 1024);
                        return (true, $"Sao lưu thành công {ScriptTables.Length} bảng ({built.TotalRows:N0} dòng • {sizeKb:N0} KB)!", fullPath);
                    }
                }
                catch (SqlException sqlEx)
                {
                    if (targetFilePath.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                    {
                        return (false,
                            $"SQL Server không có quyền ghi trực tiếp tệp .bak vào thư mục này ({sqlEx.Message}). " +
                            "Vui lòng chọn thư mục công khai (vd: C:\\Backup) hoặc chọn định dạng kịch bản .sql.",
                            "");
                    }
                    return (false, $"Lỗi SQL Server khi sao lưu: {sqlEx.Message}", "");
                }
                catch (Exception ex)
                {
                    return (false, $"Không thể sao lưu cơ sở dữ liệu: {ex.Message}", "");
                }
            }
        }
    }
}
