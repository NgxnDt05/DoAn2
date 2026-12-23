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
            new("2. Tour du lịch", "TOUR",
                new[] { "MaTour:v", "TenTour:n", "PhanLoai:n", "SoNgay:i", "SoDem:i", "GiaCoBan:d", "SoKhachToiDa:i", "SoKhachTieuChuan:i", "MaHDVMacDinh:v", "ThuLaoHdvNgay:d", "LoaiPhuongTienMacDinh:n", "ChiPhiXeNgay:d", "TyLeLoiNhuan:d", "PhuongTien:n", "MoTa:n", "TrangThai:n", "MuaDuLich:n", "DiemNhanMua:n", "DieuChinhGiaMua:d" }, "MaTour"),
            new("3. Khách hàng", "KHACHHANG",
                new[] { "MaKH:v", "LoaiKhach:v", "HoTen:n", "SoDienThoai:v", "Email:v", "DiaChi:n", "TenDoan:n", "SoLuongNguoi:i", "NgayTao:dt" }, "MaKH"),
            new("4. Lịch khởi hành", "LICH_KHOI_HANH",
                new[] { "MaLich:v", "MaTour:v", "NgayKhoiHanh:date", "NgayKetThuc:date", "SoChoToiDa:i", "SoChoDaDat:i", "GiaTour:d", "TrangThai:n", "GhiChu:n" }, "MaLich"),
            new("5. Đăng ký Tour", "DANGKY_TOUR",
                new[] { "MaDK:v", "MaTour:v", "MaLich:v", "MaKH:v", "TenDoan:n", "NgayKhoiHanh:date", "NgayKetThuc:date", "SoLuongKhach:i", "DonGia:d", "TongTien:d", "TienCoc:d", "TrangThai:n", "PhuongThucThanhToan:n", "LoaiPhuongTien:n", "ChiPhiPhuongTien:d", "ChiPhiVeThamQuanSnapshot:d", "NguoiTao:v", "GhiChu:n", "NgayTao:dt" }, "MaDK"),
            new("6. Phiếu thu tiền", "PHIEU_THU",
                new[] { "MaPhieu:v", "MaDK:v", "NgayThu:dt", "SoTien:d", "HinhThuc:n", "NoiDung:n", "NguoiThu:v" }, "MaPhieu"),
            new("7. Hướng dẫn viên", "HUONGDANVIEN",
                new[] { "MaHDV:v", "HoTen:n", "SoDienThoai:v", "SoTheHDV:v", "NgonNgu:n", "KinhNghiemNam:i", "ThuLaoNgay:d", "TrangThai:n" }, "MaHDV"),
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

        private static string? ResolveSqlScriptPath()
        {
            var starts = new List<string> { AppContext.BaseDirectory, Directory.GetCurrentDirectory() };
            foreach (string start in starts)
            {
                var dir = new DirectoryInfo(start);
                for (int level = 0; level < 8 && dir != null; level++, dir = dir.Parent)
                {
                    string candidate = Path.Combine(dir.FullName, "Database", "Database_BacLieuTour.sql");
                    if (File.Exists(candidate)) return candidate;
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
        /// Xuất toàn bộ dữ liệu 17 bảng từ SQL Server ra phần dữ liệu (INSERT) của Database/Database_BacLieuTour.sql.
        /// Không ném lỗi ra ngoài để không làm gián đoạn nghiệp vụ chính của ứng dụng.
        /// </summary>
        public (bool Success, string Message) SyncDatabaseToSqlScript()
        {
            lock (_sqlScriptSyncLock)
            {
                try
                {
                    string? sqlPath = ResolveSqlScriptPath();
                    if (sqlPath == null)
                        return (false, "Không tìm thấy tệp Database/Database_BacLieuTour.sql để đồng bộ.");

                    string current = File.ReadAllText(sqlPath, Encoding.UTF8);
                    int markerIdx = current.IndexOf(SeedMarker, StringComparison.Ordinal);
                    if (markerIdx < 0)
                        return (false, "Không tìm thấy mốc phần dữ liệu mẫu trong tệp .sql.");

                    int sepIdx = current.LastIndexOf("-- =====", markerIdx, StringComparison.Ordinal);
                    string prefix = sepIdx >= 0 ? current.Substring(0, sepIdx) : current.Substring(0, markerIdx);

                    var sb = new StringBuilder();
                    sb.Append(prefix);
                    sb.Append("-- =========================================================================\n");
                    sb.Append(SeedMarker).Append('\n');
                    sb.Append("-- =========================================================================\n\n");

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

                    string tempPath = sqlPath + ".tmp";
                    File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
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
    }
}
