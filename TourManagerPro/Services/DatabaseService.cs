using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using TourManagerPro.Models;

namespace TourManagerPro.Services
{
    /// <summary>
    /// Service xử lý kết nối và thao tác dữ liệu với SQL Server (QL_TOUR_BAC_LIEU)
    /// </summary>
    public class DatabaseService
    {
        private const string ConnectionString = "Server=.;Database=QL_TOUR_BAC_LIEU;Integrated Security=True;TrustServerCertificate=True;";

        private static DatabaseService? _instance;
        public static DatabaseService Instance => _instance ??= new DatabaseService();

        public bool IsConnected { get; private set; } = false;

        public DatabaseService()
        {
            TestConnection();
        }

        public bool TestConnection()
        {
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                IsConnected = true;
                return true;
            }
            catch
            {
                IsConnected = false;
                return false;
            }
        }

        // =========================================================================
        // 1. NGHIỆP VỤ TOUR DU LỊCH (BẢNG TOUR)
        // =========================================================================
        private static bool _initialTourSyncDone = false;

        public List<TourModel> GetAllTours(bool? syncStatuses = null)
        {
            var list = new List<TourModel>();
            if (!TestConnection()) return GetDefaultFallbackTours();

            bool shouldSync = syncStatuses ?? !_initialTourSyncDone;
            if (shouldSync) _initialTourSyncDone = true;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string query = @"
                    SELECT 
                        t.MaTour, 
                        t.TenTour, 
                        ISNULL(t.PhanLoai, N'Tour Văn hóa - Lịch sử') AS PhanLoai, 
                        t.GiaCoBan AS DonGia, 
                        t.SoKhachToiDa AS SoCho, 
                        ISNULL(t.TrangThai, N'Sẵn sàng nhận khách') AS TrangThai, 
                        ISNULL(t.MoTa, N'') AS GhiChu,
                        ISNULL(l.NgayKhoiHanh, DATEADD(DAY, 3, CAST(GETDATE() AS DATE))) AS NgayKhoiHanh,
                        ISNULL(l.NgayKetThuc, DATEADD(DAY, 4, CAST(GETDATE() AS DATE))) AS NgayKetThuc,
                        ISNULL(dk.TongKhach, 0) AS SoChoDaDangKy
                    FROM TOUR t
                    LEFT JOIN (
                        SELECT MaTour, MIN(NgayKhoiHanh) AS NgayKhoiHanh, MAX(NgayKetThuc) AS NgayKetThuc
                        FROM LICH_KHOI_HANH
                        GROUP BY MaTour
                    ) l ON t.MaTour = l.MaTour
                    LEFT JOIN (
                        SELECT MaTour, SUM(SoLuongKhach) AS TongKhach
                        FROM DANGKY_TOUR
                        WHERE TrangThai NOT IN (N'Đã hủy', N'da_huy')
                        GROUP BY MaTour
                    ) dk ON t.MaTour = dk.MaTour
                    ORDER BY t.MaTour ASC";

                var statusUpdates = new List<(string MaTour, string NewStatus)>();

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string maTour = reader["MaTour"]?.ToString() ?? "";
                        string tenTour = reader["TenTour"]?.ToString() ?? "";
                        string phanLoai = reader["PhanLoai"]?.ToString() ?? "";
                        decimal donGia = reader["DonGia"] != DBNull.Value ? Convert.ToDecimal(reader["DonGia"]) : 0;
                        int soCho = reader["SoCho"] != DBNull.Value ? Convert.ToInt32(reader["SoCho"]) : 30;
                        string rawStatus = reader["TrangThai"]?.ToString() ?? "Sẵn sàng nhận khách";
                        string ghiChu = reader["GhiChu"]?.ToString() ?? "";
                        DateTime ngayKhoiHanh = reader["NgayKhoiHanh"] != DBNull.Value ? Convert.ToDateTime(reader["NgayKhoiHanh"]) : DateTime.Today.AddDays(3);
                        DateTime ngayKetThuc = reader["NgayKetThuc"] != DBNull.Value ? Convert.ToDateTime(reader["NgayKetThuc"]) : ngayKhoiHanh.AddDays(1);
                        int soChoDaDangKy = reader["SoChoDaDangKy"] != DBNull.Value ? Convert.ToInt32(reader["SoChoDaDangKy"]) : 0;

                        string displayStatus = rawStatus;
                        if (shouldSync)
                        {
                            displayStatus = TourModel.ComputeAutoStatus(rawStatus, soChoDaDangKy, soCho, ngayKhoiHanh, ngayKetThuc);
                            if (!string.Equals(rawStatus, displayStatus, StringComparison.Ordinal))
                            {
                                statusUpdates.Add((maTour, displayStatus));
                            }
                        }

                        list.Add(new TourModel(maTour, tenTour, phanLoai, donGia, ngayKhoiHanh, soCho, displayStatus, ghiChu, ngayKetThuc, soChoDaDangKy));
                    }
                }

                // Tự động lưu lại trạng thái đã đồng bộ vào SQL Server
                if (shouldSync)
                {
                    foreach (var (maTour, newStatus) in statusUpdates)
                    {
                        using var updCmd = new SqlCommand("UPDATE TOUR SET TrangThai = @TrangThai WHERE MaTour = @MaTour", conn);
                        updCmd.Parameters.AddWithValue("@TrangThai", newStatus);
                        updCmd.Parameters.AddWithValue("@MaTour", maTour);
                        updCmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetAllTours: {ex.Message}");
                return GetDefaultFallbackTours();
            }

            return list.Count > 0 ? list : GetDefaultFallbackTours();
        }

        public void SyncTourStatus(string maTour)
        {
            if (string.IsNullOrWhiteSpace(maTour) || !TestConnection()) return;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT 
                        t.SoKhachToiDa AS SoCho,
                        ISNULL(t.TrangThai, N'Sẵn sàng nhận khách') AS TrangThai,
                        ISNULL(l.NgayKhoiHanh, DATEADD(DAY, 3, CAST(GETDATE() AS DATE))) AS NgayKhoiHanh,
                        ISNULL(l.NgayKetThuc, DATEADD(DAY, 4, CAST(GETDATE() AS DATE))) AS NgayKetThuc,
                        ISNULL((
                            SELECT SUM(SoLuongKhach)
                            FROM DANGKY_TOUR
                            WHERE MaTour = t.MaTour AND TrangThai NOT IN (N'Đã hủy', N'da_huy')
                        ), 0) AS SoChoDaDangKy
                    FROM TOUR t
                    LEFT JOIN (
                        SELECT MaTour, MIN(NgayKhoiHanh) AS NgayKhoiHanh, MAX(NgayKetThuc) AS NgayKetThuc
                        FROM LICH_KHOI_HANH
                        GROUP BY MaTour
                    ) l ON t.MaTour = l.MaTour
                    WHERE t.MaTour = @MaTour";

                string currentStatus = "";
                int soCho = 0;
                int soDaDk = 0;
                DateTime start = DateTime.Today.AddDays(3);
                DateTime end = DateTime.Today.AddDays(4);

                using (var cmd = new SqlCommand(q, conn))
                {
                    cmd.Parameters.AddWithValue("@MaTour", maTour);
                    using var r = cmd.ExecuteReader();
                    if (!r.Read()) return;
                    soCho = r["SoCho"] != DBNull.Value ? Convert.ToInt32(r["SoCho"]) : 30;
                    currentStatus = r["TrangThai"]?.ToString() ?? "Sẵn sàng nhận khách";
                    start = Convert.ToDateTime(r["NgayKhoiHanh"]);
                    end = Convert.ToDateTime(r["NgayKetThuc"]);
                    soDaDk = Convert.ToInt32(r["SoChoDaDangKy"]);
                }

                string nextStatus = TourModel.ComputeAutoStatus(currentStatus, soDaDk, soCho, start, end);
                if (!string.Equals(currentStatus, nextStatus, StringComparison.Ordinal))
                {
                    using var upd = new SqlCommand("UPDATE TOUR SET TrangThai = @TrangThai WHERE MaTour = @MaTour", conn);
                    upd.Parameters.AddWithValue("@TrangThai", nextStatus);
                    upd.Parameters.AddWithValue("@MaTour", maTour);
                    upd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi SyncTourStatus: {ex.Message}");
            }
        }

        public bool AddTour(TourModel tour)
        {
            if (!TestConnection()) return false;
            try
            {
                int soNgay = Math.Max(1, (tour.NgayKetThuc.Date - tour.NgayKhoiHanh.Date).Days + 1);
                int soDem = Math.Max(0, soNgay - 1);

                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    string sqlTour = @"
                        INSERT INTO TOUR (MaTour, TenTour, PhanLoai, SoNgay, SoDem, GiaCoBan, SoKhachToiDa, PhuongTien, MoTa, TrangThai)
                        VALUES (@MaTour, @TenTour, @PhanLoai, @SoNgay, @SoDem, @GiaCoBan, @SoKhachToiDa, @PhuongTien, @MoTa, @TrangThai)";

                    using (var cmd = new SqlCommand(sqlTour, conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@MaTour", tour.MaTour);
                        cmd.Parameters.AddWithValue("@TenTour", tour.TenTour);
                        cmd.Parameters.AddWithValue("@PhanLoai", tour.PhanLoai);
                        cmd.Parameters.AddWithValue("@SoNgay", soNgay);
                        cmd.Parameters.AddWithValue("@SoDem", soDem);
                        cmd.Parameters.AddWithValue("@GiaCoBan", tour.DonGia);
                        cmd.Parameters.AddWithValue("@SoKhachToiDa", tour.SoCho);
                        cmd.Parameters.AddWithValue("@PhuongTien", "Xe du lịch chất lượng cao");
                        cmd.Parameters.AddWithValue("@MoTa", tour.GhiChu);
                        cmd.Parameters.AddWithValue("@TrangThai", tour.TrangThai);
                        cmd.ExecuteNonQuery();
                    }

                    string maLich = "LICH-" + tour.MaTour;
                    string sqlLich = @"
                        IF NOT EXISTS (SELECT 1 FROM LICH_KHOI_HANH WHERE MaLich = @MaLich)
                        BEGIN
                            INSERT INTO LICH_KHOI_HANH (MaLich, MaTour, NgayKhoiHanh, NgayKetThuc, SoChoToiDa, SoChoDaDat, GiaTour, TrangThai, GhiChu)
                            VALUES (@MaLich, @MaTour, @NgayKhoiHanh, @NgayKetThuc, @SoChoToiDa, 0, @GiaTour, N'Mo_ban', @GhiChu)
                        END";

                    using (var cmdLich = new SqlCommand(sqlLich, conn, tran))
                    {
                        cmdLich.Parameters.AddWithValue("@MaLich", maLich);
                        cmdLich.Parameters.AddWithValue("@MaTour", tour.MaTour);
                        cmdLich.Parameters.AddWithValue("@NgayKhoiHanh", tour.NgayKhoiHanh.Date);
                        cmdLich.Parameters.AddWithValue("@NgayKetThuc", tour.NgayKetThuc.Date);
                        cmdLich.Parameters.AddWithValue("@SoChoToiDa", tour.SoCho);
                        cmdLich.Parameters.AddWithValue("@GiaTour", tour.DonGia);
                        cmdLich.Parameters.AddWithValue("@GhiChu", tour.GhiChu);
                        cmdLich.ExecuteNonQuery();
                    }

                    tran.Commit();
                    return true;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi AddTour: {ex.Message}");
                return false;
            }
        }

        public (bool Success, string Message) UpdateTour(TourModel tour)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                int soNgay = Math.Max(1, (tour.NgayKetThuc.Date - tour.NgayKhoiHanh.Date).Days + 1);
                int soDem = Math.Max(0, soNgay - 1);

                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    string sqlTour = @"
                        UPDATE TOUR 
                        SET TenTour = @TenTour,
                            PhanLoai = @PhanLoai,
                            SoNgay = @SoNgay,
                            SoDem = @SoDem,
                            GiaCoBan = @GiaCoBan,
                            SoKhachToiDa = @SoKhachToiDa,
                            MoTa = @MoTa,
                            TrangThai = @TrangThai
                        WHERE MaTour = @MaTour;

                        IF EXISTS (SELECT 1 FROM LICH_KHOI_HANH WHERE MaTour = @MaTour)
                        BEGIN
                            UPDATE LICH_KHOI_HANH
                            SET NgayKhoiHanh = @NgayKhoiHanh,
                                NgayKetThuc = @NgayKetThuc,
                                SoChoToiDa = @SoKhachToiDa,
                                GiaTour = @GiaCoBan
                            WHERE MaTour = @MaTour;
                        END
                        ELSE
                        BEGIN
                            INSERT INTO LICH_KHOI_HANH (MaLich, MaTour, NgayKhoiHanh, NgayKetThuc, SoChoToiDa, SoChoDaDat, GiaTour, TrangThai, GhiChu)
                            VALUES (@MaLich, @MaTour, @NgayKhoiHanh, @NgayKetThuc, @SoKhachToiDa, 0, @GiaCoBan, N'Mo_ban', @MoTa);
                        END";

                    using var cmd = new SqlCommand(sqlTour, conn, tran);
                    cmd.Parameters.AddWithValue("@MaTour", tour.MaTour);
                    cmd.Parameters.AddWithValue("@MaLich", "LICH-" + tour.MaTour);
                    cmd.Parameters.AddWithValue("@TenTour", tour.TenTour);
                    cmd.Parameters.AddWithValue("@PhanLoai", tour.PhanLoai);
                    cmd.Parameters.AddWithValue("@SoNgay", soNgay);
                    cmd.Parameters.AddWithValue("@SoDem", soDem);
                    cmd.Parameters.AddWithValue("@GiaCoBan", tour.DonGia);
                    cmd.Parameters.AddWithValue("@SoKhachToiDa", tour.SoCho);
                    cmd.Parameters.AddWithValue("@MoTa", tour.GhiChu);
                    cmd.Parameters.AddWithValue("@TrangThai", tour.TrangThai);
                    cmd.Parameters.AddWithValue("@NgayKhoiHanh", tour.NgayKhoiHanh.Date);
                    cmd.Parameters.AddWithValue("@NgayKetThuc", tour.NgayKetThuc.Date);

                    int rows = cmd.ExecuteNonQuery();
                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không tìm thấy Tour [{tour.MaTour}] cần cập nhật");
                    }

                    tran.Commit();
                    return (true, "Thành công");
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi UpdateTour: {ex.Message}");
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi UpdateTour: {ex.Message}");
                return (false, ex.Message);
            }
        }

        public bool DeleteTour(string maTour)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "UPDATE TOUR SET TrangThai = N'Đã hủy' WHERE MaTour = @MaTour";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch
            {
                return false;
            }
        }

        // =========================================================================
        // 2. NGHIỆP VỤ KHÁCH HÀNG & TIẾP NHẬN ĐĂNG KÝ TOUR (BẢNG KHACHHANG, DANGKY_TOUR)
        // =========================================================================
        public List<KhachHangModel> GetAllKhachHang()
        {
            var list = new List<KhachHangModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string query = "SELECT MaKH, LoaiKhach, HoTen, SoDienThoai, Email, DiaChi, TenDoan, SoLuongNguoi FROM KHACHHANG ORDER BY MaKH DESC";
                using var cmd = new SqlCommand(query, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new KhachHangModel(
                        r["MaKH"].ToString() ?? "",
                        r["LoaiKhach"].ToString() ?? "ca_nhan",
                        r["HoTen"].ToString() ?? "",
                        r["SoDienThoai"].ToString() ?? "",
                        r["Email"]?.ToString() ?? "",
                        r["DiaChi"]?.ToString() ?? "",
                        r["TenDoan"]?.ToString() ?? "",
                        r["SoLuongNguoi"] != DBNull.Value ? Convert.ToInt32(r["SoLuongNguoi"]) : 1
                    ));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetAllKhachHang: {ex.Message}");
            }
            return list;
        }

        public bool AddKhachHang(KhachHangModel kh)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    INSERT INTO KHACHHANG (MaKH, LoaiKhach, HoTen, SoDienThoai, Email, DiaChi, TenDoan, SoLuongNguoi)
                    VALUES (@MaKH, @LoaiKhach, @HoTen, @SoDienThoai, @Email, @DiaChi, @TenDoan, @SoLuongNguoi)";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaKH", kh.MaKH);
                cmd.Parameters.AddWithValue("@LoaiKhach", kh.LoaiKhach);
                cmd.Parameters.AddWithValue("@HoTen", kh.HoTen);
                cmd.Parameters.AddWithValue("@SoDienThoai", kh.SoDienThoai);
                cmd.Parameters.AddWithValue("@Email", kh.Email ?? "");
                cmd.Parameters.AddWithValue("@DiaChi", kh.DiaChi ?? "");
                cmd.Parameters.AddWithValue("@TenDoan", kh.TenDoan ?? "");
                cmd.Parameters.AddWithValue("@SoLuongNguoi", kh.SoLuongNguoi);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        public List<DangKyTourModel> GetAllDangKyTour()
        {
            var list = new List<DangKyTourModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string query = @"
                    SELECT 
                        dk.MaDK, dk.MaTour, t.TenTour, dk.MaKH,
                        kh.HoTen AS TenKhach,
                        ISNULL(dk.TenDoan, ISNULL(kh.TenDoan, kh.HoTen)) AS TenDoan,
                        ISNULL(kh.SoDienThoai, N'') AS SoDienThoai,
                        ISNULL(kh.Email, N'') AS Email,
                        dk.NgayKhoiHanh, dk.NgayKetThuc, dk.SoLuongKhach,
                        dk.DonGia, dk.TongTien, dk.TienCoc,
                        dk.TrangThai, ISNULL(dk.PhuongThucThanhToan, N'Tiền mặt') AS PhuongThucThanhToan,
                        ISNULL(dk.GhiChu, N'') AS GhiChu
                    FROM DANGKY_TOUR dk
                    JOIN TOUR t ON dk.MaTour = t.MaTour
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    ORDER BY dk.NgayTao DESC, dk.NgayKhoiHanh DESC";

                using var cmd = new SqlCommand(query, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DangKyTourModel
                    {
                        MaDK = r["MaDK"].ToString() ?? "",
                        MaTour = r["MaTour"].ToString() ?? "",
                        TenTour = r["TenTour"].ToString() ?? "",
                        MaKH = r["MaKH"].ToString() ?? "",
                        TenKhach = r["TenKhach"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        SoDienThoai = r["SoDienThoai"].ToString() ?? "",
                        Email = r["Email"].ToString() ?? "",
                        NgayKhoiHanh = Convert.ToDateTime(r["NgayKhoiHanh"]),
                        NgayKetThuc = Convert.ToDateTime(r["NgayKetThuc"]),
                        SoLuongKhach = Convert.ToInt32(r["SoLuongKhach"]),
                        DonGia = Convert.ToDecimal(r["DonGia"]),
                        TongTien = Convert.ToDecimal(r["TongTien"]),
                        TienCoc = Convert.ToDecimal(r["TienCoc"]),
                        TrangThai = r["TrangThai"].ToString() ?? "Đã đặt cọc",
                        PhuongThucThanhToan = r["PhuongThucThanhToan"].ToString() ?? "Chuyển khoản",
                        GhiChu = r["GhiChu"]?.ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetAllDangKyTour: {ex.Message}");
            }
            return list;
        }

        public (bool Success, string Message) AddDangKyTour(DangKyTourModel dk)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    INSERT INTO DANGKY_TOUR (MaDK, MaTour, MaKH, TenDoan, NgayKhoiHanh, NgayKetThuc, SoLuongKhach, DonGia, TongTien, TienCoc, TrangThai, PhuongThucThanhToan, NguoiTao, GhiChu)
                    VALUES (@MaDK, @MaTour, @MaKH, @TenDoan, @NgayKhoiHanh, @NgayKetThuc, @SoLuongKhach, @DonGia, @TongTien, @TienCoc, @TrangThai, @PhuongThucThanhToan, @NguoiTao, @GhiChu)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                cmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                cmd.Parameters.AddWithValue("@MaKH", dk.MaKH);
                cmd.Parameters.AddWithValue("@TenDoan", dk.TenDoan);
                cmd.Parameters.AddWithValue("@NgayKhoiHanh", dk.NgayKhoiHanh.Date);
                cmd.Parameters.AddWithValue("@NgayKetThuc", dk.NgayKetThuc.Date);
                cmd.Parameters.AddWithValue("@SoLuongKhach", dk.SoLuongKhach);
                cmd.Parameters.AddWithValue("@DonGia", dk.DonGia);
                cmd.Parameters.AddWithValue("@TongTien", dk.TongTien);
                cmd.Parameters.AddWithValue("@TienCoc", dk.TienCoc);
                cmd.Parameters.AddWithValue("@TrangThai", dk.TrangThaiDisplay);
                cmd.Parameters.AddWithValue("@PhuongThucThanhToan", dk.PhuongThucThanhToan);
                cmd.Parameters.AddWithValue("@NguoiTao", (object?)UserSession.CurrentUser?.TenDangNhap ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@GhiChu", dk.GhiChu);

                int rows = cmd.ExecuteNonQuery();
                return (rows > 0, "Thành công");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool Success, string Message) UpdateDangKyTour(DangKyTourModel dk)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    UPDATE DANGKY_TOUR 
                    SET MaTour = @MaTour,
                        TenDoan = @TenDoan,
                        NgayKhoiHanh = @NgayKhoiHanh,
                        NgayKetThuc = @NgayKetThuc,
                        SoLuongKhach = @SoLuongKhach,
                        DonGia = @DonGia,
                        TongTien = @TongTien,
                        TienCoc = @TienCoc,
                        TrangThai = @TrangThai,
                        PhuongThucThanhToan = @PhuongThucThanhToan,
                        GhiChu = @GhiChu
                    WHERE MaDK = @MaDK;

                    IF EXISTS (SELECT 1 FROM DANGKY_TOUR WHERE MaDK = @MaDK AND MaKH IS NOT NULL)
                    BEGIN
                        UPDATE KHACHHANG
                        SET HoTen = @HoTen,
                            SoDienThoai = @SoDienThoai,
                            Email = @Email,
                            TenDoan = @TenDoan
                        WHERE MaKH = (SELECT MaKH FROM DANGKY_TOUR WHERE MaDK = @MaDK);
                    END";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                cmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                cmd.Parameters.AddWithValue("@TenDoan", dk.TenDoan);
                cmd.Parameters.AddWithValue("@NgayKhoiHanh", dk.NgayKhoiHanh.Date);
                cmd.Parameters.AddWithValue("@NgayKetThuc", dk.NgayKetThuc.Date);
                cmd.Parameters.AddWithValue("@SoLuongKhach", dk.SoLuongKhach);
                cmd.Parameters.AddWithValue("@DonGia", dk.DonGia);
                cmd.Parameters.AddWithValue("@TongTien", dk.TongTien);
                cmd.Parameters.AddWithValue("@TienCoc", dk.TienCoc);
                cmd.Parameters.AddWithValue("@TrangThai", dk.TrangThaiDisplay);
                cmd.Parameters.AddWithValue("@PhuongThucThanhToan", dk.PhuongThucThanhToan);
                cmd.Parameters.AddWithValue("@GhiChu", dk.GhiChu);
                cmd.Parameters.AddWithValue("@HoTen", dk.TenKhach);
                cmd.Parameters.AddWithValue("@SoDienThoai", dk.SoDienThoai);
                cmd.Parameters.AddWithValue("@Email", dk.Email);

                int rows = cmd.ExecuteNonQuery();
                return rows > 0 ? (true, "Thành công") : (false, "Không tìm thấy phiếu đăng ký cần cập nhật");
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi UpdateDangKyTour: {ex.Message}");
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi UpdateDangKyTour: {ex.Message}");
                return (false, ex.Message);
            }
        }

        public bool DeleteDangKyTour(string maDK)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "SET QUOTED_IDENTIFIER ON; UPDATE DANGKY_TOUR SET TrangThai = N'Đã hủy' WHERE MaDK = @MaDK";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDK", maDK);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        // =========================================================================
        // 3. NGHIỆP VỤ HƯỚNG DẪN VIÊN & PHÂN CÔNG (BẢNG HUONGDANVIEN, PHANCONG_HDV)
        // =========================================================================
        public List<HuongDanVienModel> GetAllHuongDanVien()
        {
            var list = new List<HuongDanVienModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = "SELECT MaHDV, HoTen, SoDienThoai, SoTheHDV, NgonNgu, KinhNghiemNam, ThuLaoNgay, TrangThai FROM HUONGDANVIEN ORDER BY MaHDV";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new HuongDanVienModel
                    {
                        MaHDV = r["MaHDV"].ToString() ?? "",
                        HoTen = r["HoTen"].ToString() ?? "",
                        SoDienThoai = r["SoDienThoai"].ToString() ?? "",
                        SoTheHDV = r["SoTheHDV"].ToString() ?? "",
                        NgonNgu = r["NgonNgu"].ToString() ?? "Tiếng Việt",
                        KinhNghiemNam = Convert.ToInt32(r["KinhNghiemNam"]),
                        ThuLaoNgay = Convert.ToDecimal(r["ThuLaoNgay"]),
                        TrangThai = r["TrangThai"].ToString() ?? "san_sang"
                    });
                }
            }
            catch { }
            return list;
        }

        public List<PhanCongHdvModel> GetAllPhanCongHdv()
        {
            var list = new List<PhanCongHdvModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT pc.MaPhanCong, pc.MaDK, ISNULL(dk.TenDoan, kh.HoTen) AS TenDoan,
                           pc.MaHDV, hdv.HoTen AS TenHDV, pc.NgayBatDau, pc.NgayKetThuc,
                           pc.VaiTro, pc.ThuLaoDuKien, ISNULL(pc.GhiChu, N'') AS GhiChu
                    FROM PHANCONG_HDV pc
                    JOIN DANGKY_TOUR dk ON pc.MaDK = dk.MaDK
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    JOIN HUONGDANVIEN hdv ON pc.MaHDV = hdv.MaHDV
                    ORDER BY pc.NgayBatDau DESC";

                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new PhanCongHdvModel
                    {
                        MaPhanCong = r["MaPhanCong"].ToString() ?? "",
                        MaDK = r["MaDK"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        MaHDV = r["MaHDV"].ToString() ?? "",
                        TenHDV = r["TenHDV"].ToString() ?? "",
                        NgayBatDau = Convert.ToDateTime(r["NgayBatDau"]),
                        NgayKetThuc = Convert.ToDateTime(r["NgayKetThuc"]),
                        VaiTro = r["VaiTro"].ToString() ?? "truong_doan",
                        ThuLaoDuKien = Convert.ToDecimal(r["ThuLaoDuKien"]),
                        GhiChu = r["GhiChu"]?.ToString() ?? ""
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddPhanCongHdv(PhanCongHdvModel pc)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    INSERT INTO PHANCONG_HDV (MaPhanCong, MaDK, MaHDV, NgayBatDau, NgayKetThuc, VaiTro, ThuLaoDuKien, GhiChu)
                    VALUES (@MaPC, @MaDK, @MaHDV, @NgayBD, @NgayKT, @VaiTro, @ThuLao, @GhiChu)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaPC", pc.MaPhanCong);
                cmd.Parameters.AddWithValue("@MaDK", pc.MaDK);
                cmd.Parameters.AddWithValue("@MaHDV", pc.MaHDV);
                cmd.Parameters.AddWithValue("@NgayBD", pc.NgayBatDau.Date);
                cmd.Parameters.AddWithValue("@NgayKT", pc.NgayKetThuc.Date);
                cmd.Parameters.AddWithValue("@VaiTro", pc.VaiTro);
                cmd.Parameters.AddWithValue("@ThuLao", pc.ThuLaoDuKien);
                cmd.Parameters.AddWithValue("@GhiChu", pc.GhiChu);

                cmd.ExecuteNonQuery();
                return (true, "Phân công hướng dẫn viên thành công!");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public bool DeletePhanCongHdv(string maPC)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "DELETE FROM PHANCONG_HDV WHERE MaPhanCong = @MaPC";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaPC", maPC);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        // =========================================================================
        // 4. NGHIỆP VỤ KHÁCH SẠN & ĐẶT PHÒNG (BẢNG KHACHSAN, DATPHONG_KS)
        // =========================================================================
        public List<KhachSanModel> GetAllKhachSan()
        {
            var list = new List<KhachSanModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = "SELECT MaKS, TenKS, DiaChi, SoDienThoai, HangSao, GiaPhongDon, GiaPhongDoi, GiaPhongVIP FROM KHACHSAN ORDER BY HangSao DESC";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new KhachSanModel
                    {
                        MaKS = r["MaKS"].ToString() ?? "",
                        TenKS = r["TenKS"].ToString() ?? "",
                        DiaChi = r["DiaChi"].ToString() ?? "",
                        SoDienThoai = r["SoDienThoai"]?.ToString() ?? "",
                        HangSao = Convert.ToInt32(r["HangSao"]),
                        GiaPhongDon = Convert.ToDecimal(r["GiaPhongDon"]),
                        GiaPhongDoi = Convert.ToDecimal(r["GiaPhongDoi"]),
                        GiaPhongVIP = Convert.ToDecimal(r["GiaPhongVIP"])
                    });
                }
            }
            catch { }
            return list;
        }

        public List<DatPhongKsModel> GetAllDatPhongKs()
        {
            var list = new List<DatPhongKsModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT dp.MaDatPhong, dp.MaDK, ISNULL(dk.TenDoan, kh.HoTen) AS TenDoan,
                           dp.MaKS, ks.TenKS, dp.LoaiPhong, dp.SoLuongPhong, dp.SoDem,
                           dp.NgayNhan, dp.NgayTra, dp.DonGia, dp.TrangThai
                    FROM DATPHONG_KS dp
                    JOIN DANGKY_TOUR dk ON dp.MaDK = dk.MaDK
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    JOIN KHACHSAN ks ON dp.MaKS = ks.MaKS
                    ORDER BY dp.NgayNhan DESC";

                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DatPhongKsModel
                    {
                        MaDatPhong = r["MaDatPhong"].ToString() ?? "",
                        MaDK = r["MaDK"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        MaKS = r["MaKS"].ToString() ?? "",
                        TenKS = r["TenKS"].ToString() ?? "",
                        LoaiPhong = r["LoaiPhong"].ToString() ?? "Đôi Standard",
                        SoLuongPhong = Convert.ToInt32(r["SoLuongPhong"]),
                        SoDem = Convert.ToInt32(r["SoDem"]),
                        NgayNhan = Convert.ToDateTime(r["NgayNhan"]),
                        NgayTra = Convert.ToDateTime(r["NgayTra"]),
                        DonGia = Convert.ToDecimal(r["DonGia"]),
                        TrangThai = r["TrangThai"].ToString() ?? "Đã xác nhận"
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddDatPhongKs(DatPhongKsModel dp)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    INSERT INTO DATPHONG_KS (MaDatPhong, MaDK, MaKS, LoaiPhong, SoLuongPhong, SoDem, NgayNhan, NgayTra, DonGia, TrangThai)
                    VALUES (@MaDP, @MaDK, @MaKS, @LoaiPhong, @SoLuongPhong, @SoDem, @NgayNhan, @NgayTra, @DonGia, @TrangThai)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDP", dp.MaDatPhong);
                cmd.Parameters.AddWithValue("@MaDK", dp.MaDK);
                cmd.Parameters.AddWithValue("@MaKS", dp.MaKS);
                cmd.Parameters.AddWithValue("@LoaiPhong", dp.LoaiPhong);
                cmd.Parameters.AddWithValue("@SoLuongPhong", dp.SoLuongPhong);
                cmd.Parameters.AddWithValue("@SoDem", dp.SoDem);
                cmd.Parameters.AddWithValue("@NgayNhan", dp.NgayNhan.Date);
                cmd.Parameters.AddWithValue("@NgayTra", dp.NgayTra.Date);
                cmd.Parameters.AddWithValue("@DonGia", dp.DonGia);
                cmd.Parameters.AddWithValue("@TrangThai", dp.TrangThaiDisplay);

                cmd.ExecuteNonQuery();
                return (true, "Đặt phòng khách sạn thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDatPhongKs(DatPhongKsModel dp)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    UPDATE DATPHONG_KS
                    SET MaDK = @MaDK,
                        MaKS = @MaKS,
                        LoaiPhong = @LoaiPhong,
                        SoLuongPhong = @SoLuongPhong,
                        SoDem = @SoDem,
                        NgayNhan = @NgayNhan,
                        NgayTra = @NgayTra,
                        DonGia = @DonGia,
                        TrangThai = @TrangThai
                    WHERE MaDatPhong = @MaDP";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDP", dp.MaDatPhong);
                cmd.Parameters.AddWithValue("@MaDK", dp.MaDK);
                cmd.Parameters.AddWithValue("@MaKS", dp.MaKS);
                cmd.Parameters.AddWithValue("@LoaiPhong", dp.LoaiPhong);
                cmd.Parameters.AddWithValue("@SoLuongPhong", dp.SoLuongPhong);
                cmd.Parameters.AddWithValue("@SoDem", dp.SoDem);
                cmd.Parameters.AddWithValue("@NgayNhan", dp.NgayNhan.Date);
                cmd.Parameters.AddWithValue("@NgayTra", dp.NgayTra.Date);
                cmd.Parameters.AddWithValue("@DonGia", dp.DonGia);
                cmd.Parameters.AddWithValue("@TrangThai", dp.TrangThaiDisplay);

                int rows = cmd.ExecuteNonQuery();
                return rows > 0 ? (true, "Cập nhật đặt phòng thành công!") : (false, "Không tìm thấy mã đặt phòng cần cập nhật!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteDatPhongKs(string maDP)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "SET QUOTED_IDENTIFIER ON; DELETE FROM DATPHONG_KS WHERE MaDatPhong = @MaDP";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDP", maDP);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        // =========================================================================
        // 5. NGHIỆP VỤ NHÀ HÀNG & ĐẶT BÀN (BẢNG NHAHANG, DATBAN_NH)
        // =========================================================================
        public List<NhaHangModel> GetAllNhaHang()
        {
            var list = new List<NhaHangModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = "SELECT MaNH, TenNH, DiaChi, SoDienThoai, DacSan, GiaSuatAn FROM NHAHANG ORDER BY MaNH";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new NhaHangModel
                    {
                        MaNH = r["MaNH"].ToString() ?? "",
                        TenNH = r["TenNH"].ToString() ?? "",
                        DiaChi = r["DiaChi"].ToString() ?? "",
                        SoDienThoai = r["SoDienThoai"]?.ToString() ?? "",
                        DacSan = r["DacSan"]?.ToString() ?? "",
                        GiaSuatAn = Convert.ToDecimal(r["GiaSuatAn"])
                    });
                }
            }
            catch { }
            return list;
        }

        public List<DatBanNhModel> GetAllDatBanNh()
        {
            var list = new List<DatBanNhModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT db.MaDatBan, db.MaDK, ISNULL(dk.TenDoan, kh.HoTen) AS TenDoan,
                           db.MaNH, nh.TenNH, db.SoLuongBan, db.SoSuatAn,
                           db.BuaAn, db.NgayAn, db.DonGiaSuat, db.TrangThai
                    FROM DATBAN_NH db
                    JOIN DANGKY_TOUR dk ON db.MaDK = dk.MaDK
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    JOIN NHAHANG nh ON db.MaNH = nh.MaNH
                    ORDER BY db.NgayAn DESC";

                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DatBanNhModel
                    {
                        MaDatBan = r["MaDatBan"].ToString() ?? "",
                        MaDK = r["MaDK"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        MaNH = r["MaNH"].ToString() ?? "",
                        TenNH = r["TenNH"].ToString() ?? "",
                        SoLuongBan = Convert.ToInt32(r["SoLuongBan"]),
                        SoSuatAn = Convert.ToInt32(r["SoSuatAn"]),
                        BuaAn = r["BuaAn"].ToString() ?? "Trưa",
                        NgayAn = Convert.ToDateTime(r["NgayAn"]),
                        DonGiaSuat = Convert.ToDecimal(r["DonGiaSuat"]),
                        TrangThai = r["TrangThai"].ToString() ?? "Đã xác nhận"
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddDatBanNh(DatBanNhModel db)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    INSERT INTO DATBAN_NH (MaDatBan, MaDK, MaNH, SoLuongBan, SoSuatAn, BuaAn, NgayAn, DonGiaSuat, TrangThai)
                    VALUES (@MaDB, @MaDK, @MaNH, @SoLuongBan, @SoSuatAn, @BuaAn, @NgayAn, @DonGiaSuat, @TrangThai)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDB", db.MaDatBan);
                cmd.Parameters.AddWithValue("@MaDK", db.MaDK);
                cmd.Parameters.AddWithValue("@MaNH", db.MaNH);
                cmd.Parameters.AddWithValue("@SoLuongBan", db.SoLuongBan);
                cmd.Parameters.AddWithValue("@SoSuatAn", db.SoSuatAn);
                cmd.Parameters.AddWithValue("@BuaAn", db.BuaAn);
                cmd.Parameters.AddWithValue("@NgayAn", db.NgayAn.Date);
                cmd.Parameters.AddWithValue("@DonGiaSuat", db.DonGiaSuat);
                cmd.Parameters.AddWithValue("@TrangThai", db.TrangThaiDisplay);

                cmd.ExecuteNonQuery();
                return (true, "Đặt bàn & suất ăn nhà hàng thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDatBanNh(DatBanNhModel db)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    UPDATE DATBAN_NH
                    SET MaDK = @MaDK,
                        MaNH = @MaNH,
                        SoLuongBan = @SoLuongBan,
                        SoSuatAn = @SoSuatAn,
                        BuaAn = @BuaAn,
                        NgayAn = @NgayAn,
                        DonGiaSuat = @DonGiaSuat,
                        TrangThai = @TrangThai
                    WHERE MaDatBan = @MaDB";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDB", db.MaDatBan);
                cmd.Parameters.AddWithValue("@MaDK", db.MaDK);
                cmd.Parameters.AddWithValue("@MaNH", db.MaNH);
                cmd.Parameters.AddWithValue("@SoLuongBan", db.SoLuongBan);
                cmd.Parameters.AddWithValue("@SoSuatAn", db.SoSuatAn);
                cmd.Parameters.AddWithValue("@BuaAn", db.BuaAn);
                cmd.Parameters.AddWithValue("@NgayAn", db.NgayAn.Date);
                cmd.Parameters.AddWithValue("@DonGiaSuat", db.DonGiaSuat);
                cmd.Parameters.AddWithValue("@TrangThai", db.TrangThaiDisplay);

                int rows = cmd.ExecuteNonQuery();
                return rows > 0 ? (true, "Cập nhật đặt bàn thành công!") : (false, "Không tìm thấy mã đặt bàn cần cập nhật!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteDatBanNh(string maDB)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "SET QUOTED_IDENTIFIER ON; DELETE FROM DATBAN_NH WHERE MaDatBan = @MaDB";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDB", maDB);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        // =========================================================================
        // 6. NGHIỆP VỤ ĐIỂM THAM QUAN & THẮNG CẢNH (BẢNG DIADIEM_THAMQUAN, TOUR_DIADIEM)
        // =========================================================================
        public List<DiaDiemThamQuanModel> GetAllDiaDiemThamQuan()
        {
            var list = new List<DiaDiemThamQuanModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = "SELECT MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe FROM DIADIEM_THAMQUAN ORDER BY MaDiaDiem";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DiaDiemThamQuanModel
                    {
                        MaDiaDiem = r["MaDiaDiem"].ToString() ?? "",
                        TenDiaDiem = r["TenDiaDiem"].ToString() ?? "",
                        DiaChi = r["DiaChi"].ToString() ?? "",
                        MoTa = r["MoTa"]?.ToString() ?? "",
                        GiaVe = Convert.ToDecimal(r["GiaVe"]),
                        ChuDe = r["ChuDe"]?.ToString() ?? ""
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddDiaDiemThamQuan(DiaDiemThamQuanModel dd)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    INSERT INTO DIADIEM_THAMQUAN (MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe)
                    VALUES (@MaDD, @TenDD, @DiaChi, @MoTa, @GiaVe, @ChuDe)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDD", dd.MaDiaDiem);
                cmd.Parameters.AddWithValue("@TenDD", dd.TenDiaDiem);
                cmd.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(dd.DiaChi) ? "Tỉnh Bạc Liêu" : dd.DiaChi);
                cmd.Parameters.AddWithValue("@MoTa", dd.MoTa);
                cmd.Parameters.AddWithValue("@GiaVe", dd.GiaVe);
                cmd.Parameters.AddWithValue("@ChuDe", dd.ChuDe);

                int rows = cmd.ExecuteNonQuery();
                return rows > 0 ? (true, "Thêm mới địa điểm tham quan thành công!") : (false, "Không thể thêm địa điểm tham quan");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool Success, string Message) UpdateDiaDiemThamQuan(DiaDiemThamQuanModel dd)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    UPDATE DIADIEM_THAMQUAN
                    SET TenDiaDiem = @TenDD,
                        MoTa = @MoTa,
                        GiaVe = @GiaVe,
                        ChuDe = @ChuDe
                    WHERE MaDiaDiem = @MaDD";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDD", dd.MaDiaDiem);
                cmd.Parameters.AddWithValue("@TenDD", dd.TenDiaDiem);
                cmd.Parameters.AddWithValue("@MoTa", dd.MoTa);
                cmd.Parameters.AddWithValue("@GiaVe", dd.GiaVe);
                cmd.Parameters.AddWithValue("@ChuDe", dd.ChuDe);

                int rows = cmd.ExecuteNonQuery();
                return rows > 0 ? (true, "Cập nhật địa điểm tham quan thành công!") : (false, "Không tìm thấy mã địa điểm cần cập nhật");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool Success, string Message) DeleteDiaDiemThamQuan(string maDiaDiem)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var checkCmd = new SqlCommand("SELECT COUNT(1) FROM TOUR_DIADIEM WHERE MaDiaDiem = @MaDD", conn))
                {
                    checkCmd.Parameters.AddWithValue("@MaDD", maDiaDiem);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (count > 0)
                    {
                        return (false, $"Địa điểm [{maDiaDiem}] đang được gán trong lộ trình của {count} Tour. Vui lòng xóa khỏi lộ trình trước!");
                    }
                }

                using var cmd = new SqlCommand("DELETE FROM DIADIEM_THAMQUAN WHERE MaDiaDiem = @MaDD", conn);
                cmd.Parameters.AddWithValue("@MaDD", maDiaDiem);
                return cmd.ExecuteNonQuery() > 0 ? (true, "Đã xóa địa điểm tham quan!") : (false, "Không tìm thấy địa điểm cần xóa");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public List<TourDiaDiemModel> GetLoTrinhTour(string maTour)
        {
            var list = new List<TourDiaDiemModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT td.MaTour, td.MaDiaDiem, dd.TenDiaDiem, td.ThuTuThamQuan, dd.GiaVe, td.GhiChu
                    FROM TOUR_DIADIEM td
                    JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
                    WHERE (@MaTour = '' OR td.MaTour = @MaTour)
                    ORDER BY td.MaTour, td.ThuTuThamQuan ASC";

                using var cmd = new SqlCommand(q, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour ?? "");
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new TourDiaDiemModel
                    {
                        MaTour = r["MaTour"].ToString() ?? "",
                        MaDiaDiem = r["MaDiaDiem"].ToString() ?? "",
                        TenDiaDiem = r["TenDiaDiem"].ToString() ?? "",
                        ThuTuThamQuan = Convert.ToInt32(r["ThuTuThamQuan"]),
                        GiaVe = Convert.ToDecimal(r["GiaVe"]),
                        GhiChu = r["GhiChu"]?.ToString() ?? ""
                    });
                }
            }
            catch { }
            return list;
        }

        public int GetNextThuTuThamQuan(string maTour)
        {
            if (string.IsNullOrWhiteSpace(maTour) || !TestConnection()) return 1;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "SELECT ISNULL(MAX(ThuTuThamQuan), 0) + 1 FROM TOUR_DIADIEM WHERE MaTour = @MaTour";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour);
                object? result = cmd.ExecuteScalar();
                return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 1;
            }
            catch
            {
                return 1;
            }
        }

        public (bool Success, string Message) AddTourDiaDiem(TourDiaDiemModel td)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                string checkSql = @"
                    SELECT TOP 1 ISNULL(dd.TenDiaDiem, td.MaDiaDiem)
                    FROM TOUR_DIADIEM td
                    LEFT JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
                    WHERE td.MaTour = @MaTour AND td.ThuTuThamQuan = @ThuTu AND td.MaDiaDiem <> @MaDiaDiem";
                using (var checkCmd = new SqlCommand(checkSql, conn))
                {
                    checkCmd.Parameters.AddWithValue("@MaTour", td.MaTour);
                    checkCmd.Parameters.AddWithValue("@ThuTu", td.ThuTuThamQuan);
                    checkCmd.Parameters.AddWithValue("@MaDiaDiem", td.MaDiaDiem);

                    object? duplicatePlace = checkCmd.ExecuteScalar();
                    if (duplicatePlace != null && duplicatePlace != DBNull.Value)
                    {
                        return (false, $"Thứ tự tham quan số {td.ThuTuThamQuan} đã bị trùng trong Tour [{td.MaTour}] (điểm '{duplicatePlace}'). Vui lòng chọn thứ tự khác!");
                    }
                }

                string sql = @"
                    IF EXISTS (SELECT 1 FROM TOUR_DIADIEM WHERE MaTour = @MaTour AND MaDiaDiem = @MaDiaDiem)
                    BEGIN
                        UPDATE TOUR_DIADIEM 
                        SET ThuTuThamQuan = @ThuTu, GhiChu = @GhiChu
                        WHERE MaTour = @MaTour AND MaDiaDiem = @MaDiaDiem
                    END
                    ELSE
                    BEGIN
                        INSERT INTO TOUR_DIADIEM (MaTour, MaDiaDiem, ThuTuThamQuan, GhiChu)
                        VALUES (@MaTour, @MaDiaDiem, @ThuTu, @GhiChu)
                    END";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", td.MaTour);
                cmd.Parameters.AddWithValue("@MaDiaDiem", td.MaDiaDiem);
                cmd.Parameters.AddWithValue("@ThuTu", td.ThuTuThamQuan);
                cmd.Parameters.AddWithValue("@GhiChu", td.GhiChu ?? "");

                cmd.ExecuteNonQuery();
                return (true, "Cập nhật lộ trình tham quan thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteTourDiaDiem(string maTour, string maDiaDiem)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "DELETE FROM TOUR_DIADIEM WHERE MaTour = @MaTour AND MaDiaDiem = @MaDiaDiem";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour);
                cmd.Parameters.AddWithValue("@MaDiaDiem", maDiaDiem);
                return cmd.ExecuteNonQuery() > 0;
            }
            catch { return false; }
        }

        // =========================================================================
        // 7. BÁO CÁO DOANH THU & LỢI NHUẬN GỘP (GỌI STORED PROCEDURE SP_BAOCAODOANHTHUVALOINHUANTOUR)
        // =========================================================================
        public List<BaoCaoLoiNhuanModel> GetBaoCaoDoanhThuVaLoiNhuan(DateTime? tuNgay = null, DateTime? denNgay = null, bool includeCancelled = false)
        {
            var list = new List<BaoCaoLoiNhuanModel>();
            if (!TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var cmd = new SqlCommand("sp_BaoCaoDoanhThuVaLoiNhuanTour", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@TuNgay", tuNgay.HasValue ? (object)tuNgay.Value.Date : DBNull.Value);
                cmd.Parameters.AddWithValue("@DenNgay", denNgay.HasValue ? (object)denNgay.Value.Date : DBNull.Value);
                cmd.Parameters.AddWithValue("@IncludeCancelled", includeCancelled);

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new BaoCaoLoiNhuanModel
                    {
                        MaDK = r["MaDK"].ToString() ?? "",
                        MaTour = r["MaTour"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        TenTour = r["TenTour"].ToString() ?? "",
                        PhanLoai = r["PhanLoai"]?.ToString() ?? "",
                        NgayKhoiHanh = Convert.ToDateTime(r["NgayKhoiHanh"]),
                        NgayKetThuc = Convert.ToDateTime(r["NgayKetThuc"]),
                        SoLuongKhach = Convert.ToInt32(r["SoLuongKhach"]),
                        TrangThaiDangKy = r["TrangThaiDangKy"]?.ToString() ?? "",
                        DoanhThu = Convert.ToDecimal(r["DoanhThu"]),
                        DaThu = Convert.ToDecimal(r["DaThu"]),
                        ConLai = Convert.ToDecimal(r["ConLai"]),
                        ChiPhiKhachSan = Convert.ToDecimal(r["ChiPhiKhachSan"]),
                        ChiPhiNhaHang = Convert.ToDecimal(r["ChiPhiNhaHang"]),
                        ChiPhiHDV = Convert.ToDecimal(r["ChiPhiHDV"]),
                        ChiPhiXe = Convert.ToDecimal(r["ChiPhiXe"]),
                        ChiPhiVeThamQuan = Convert.ToDecimal(r["ChiPhiVeThamQuan"]),
                        TongChiPhi = Convert.ToDecimal(r["TongChiPhi"]),
                        LoiNhuanGop = Convert.ToDecimal(r["LoiNhuanGop"])
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi Stored Procedure: {ex.Message}");
            }
            return list;
        }

        public List<ChiTietChiPhiDichVuItem> GetChiTietChiPhiDoan(string maDK, string maTour, int soLuongKhach)
        {
            var items = new List<ChiTietChiPhiDichVuItem>();
            if (string.IsNullOrWhiteSpace(maDK) || !TestConnection()) return items;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                // 1. Khách sạn
                string qKs = @"
                    SELECT dp.MaDatPhong, ks.TenKS, dp.LoaiPhong, dp.SoLuongPhong, dp.SoDem,
                           dp.NgayNhan, dp.NgayTra, dp.DonGia, dp.TongChiPhi, ISNULL(dp.TrangThai, N'Đã xác nhận') AS TrangThai
                    FROM DATPHONG_KS dp
                    JOIN KHACHSAN ks ON dp.MaKS = ks.MaKS
                    WHERE dp.MaDK = @MaDK";
                using (var cmd = new SqlCommand(qKs, conn))
                {
                    cmd.Parameters.AddWithValue("@MaDK", maDK);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        string status = ServiceStatusHelper.ToConfirmOrCancelDisplay(r["TrangThai"]?.ToString());
                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            NhomDichVu = "Khách sạn",
                            MaThamChieu = r["MaDatPhong"].ToString() ?? "",
                            TenDichVu = $"{r["TenKS"]} ({r["LoaiPhong"]})",
                            ChiTiet = $"{r["SoLuongPhong"]} phòng × {r["SoDem"]} đêm × {Convert.ToDecimal(r["DonGia"]):#,##0} đ ({Convert.ToDateTime(r["NgayNhan"]):dd/MM}-{Convert.ToDateTime(r["NgayTra"]):dd/MM})",
                            TrangThai = status,
                            ThanhTien = status == "Đã hủy" ? 0m : Convert.ToDecimal(r["TongChiPhi"])
                        });
                    }
                }

                // 2. Nhà hàng
                string qNh = @"
                    SELECT db.MaDatBan, nh.TenNH, ISNULL(db.BuaAn, N'Trưa') AS BuaAn, db.SoLuongBan, db.SoSuatAn,
                           db.NgayAn, db.DonGiaSuat, db.TongChiPhi, ISNULL(db.TrangThai, N'Đã xác nhận') AS TrangThai
                    FROM DATBAN_NH db
                    JOIN NHAHANG nh ON db.MaNH = nh.MaNH
                    WHERE db.MaDK = @MaDK";
                using (var cmd = new SqlCommand(qNh, conn))
                {
                    cmd.Parameters.AddWithValue("@MaDK", maDK);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        string status = ServiceStatusHelper.ToConfirmOrCancelDisplay(r["TrangThai"]?.ToString());
                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            NhomDichVu = "Nhà hàng",
                            MaThamChieu = r["MaDatBan"].ToString() ?? "",
                            TenDichVu = $"{r["TenNH"]} (Bữa {r["BuaAn"]})",
                            ChiTiet = $"{r["SoLuongBan"]} bàn / {r["SoSuatAn"]} suất × {Convert.ToDecimal(r["DonGiaSuat"]):#,##0} đ (Ngày {Convert.ToDateTime(r["NgayAn"]):dd/MM/yyyy})",
                            TrangThai = status,
                            ThanhTien = status == "Đã hủy" ? 0m : Convert.ToDecimal(r["TongChiPhi"])
                        });
                    }
                }

                // 3. Hướng dẫn viên
                string qHdv = @"
                    SELECT pc.MaPhanCong, hdv.HoTen, pc.VaiTro, pc.NgayBatDau, pc.NgayKetThuc, pc.ThuLaoDuKien
                    FROM PHANCONG_HDV pc
                    JOIN HUONGDANVIEN hdv ON pc.MaHDV = hdv.MaHDV
                    WHERE pc.MaDK = @MaDK";
                using (var cmd = new SqlCommand(qHdv, conn))
                {
                    cmd.Parameters.AddWithValue("@MaDK", maDK);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        string rawRole = (r["VaiTro"]?.ToString() ?? "").ToLower();
                        string roleDisplay = rawRole.Contains("thuyet") || rawRole.Contains("thuyết") ? "Thuyết minh viên" : "Trưởng đoàn";
                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            NhomDichVu = "Hướng dẫn viên",
                            MaThamChieu = r["MaPhanCong"].ToString() ?? "",
                            TenDichVu = $"{r["HoTen"]} ({roleDisplay})",
                            ChiTiet = $"Từ {Convert.ToDateTime(r["NgayBatDau"]):dd/MM/yyyy} đến {Convert.ToDateTime(r["NgayKetThuc"]):dd/MM/yyyy}",
                            TrangThai = "Đã phân công",
                            ThanhTien = Convert.ToDecimal(r["ThuLaoDuKien"])
                        });
                    }
                }

                // 4. Vận chuyển xe
                string qXe = @"
                    SELECT dx.MaDatXe, xe.TenNhaXe, xe.LoaiXe, ISNULL(xe.BienSoXe, N'') AS BienSoXe,
                           dx.SoLuongXe, dx.NgayDon, dx.NgayTra, dx.DonGia, dx.TongChiPhi, ISNULL(dx.TrangThai, N'Đã xác nhận') AS TrangThai
                    FROM DATXE_TOUR dx
                    JOIN DOITAC_XE xe ON dx.MaNhaXe = xe.MaNhaXe
                    WHERE dx.MaDK = @MaDK";
                using (var cmd = new SqlCommand(qXe, conn))
                {
                    cmd.Parameters.AddWithValue("@MaDK", maDK);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        string status = ServiceStatusHelper.ToConfirmOrCancelDisplay(r["TrangThai"]?.ToString());
                        string bs = r["BienSoXe"]?.ToString() ?? "";
                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            NhomDichVu = "Vận chuyển xe",
                            MaThamChieu = r["MaDatXe"].ToString() ?? "",
                            TenDichVu = string.IsNullOrWhiteSpace(bs) ? $"{r["TenNhaXe"]} ({r["LoaiXe"]})" : $"{r["TenNhaXe"]} ({r["LoaiXe"]} - {bs})",
                            ChiTiet = $"{r["SoLuongXe"]} xe × {Convert.ToDecimal(r["DonGia"]):#,##0} đ ({Convert.ToDateTime(r["NgayDon"]):dd/MM}-{Convert.ToDateTime(r["NgayTra"]):dd/MM})",
                            TrangThai = status,
                            ThanhTien = status == "Đã hủy" ? 0m : Convert.ToDecimal(r["TongChiPhi"])
                        });
                    }
                }

                // 5. Vé tham quan theo lộ trình Tour
                if (!string.IsNullOrWhiteSpace(maTour))
                {
                    string qVe = @"
                        SELECT td.MaDiaDiem, dd.TenDiaDiem, td.ThuTuThamQuan, dd.GiaVe
                        FROM TOUR_DIADIEM td
                        JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
                        WHERE td.MaTour = @MaTour
                        ORDER BY td.ThuTuThamQuan ASC";
                    using var cmd = new SqlCommand(qVe, conn);
                    cmd.Parameters.AddWithValue("@MaTour", maTour);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        decimal giaVe = Convert.ToDecimal(r["GiaVe"]);
                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            NhomDichVu = "Vé thắng cảnh",
                            MaThamChieu = r["MaDiaDiem"].ToString() ?? "",
                            TenDichVu = $"#{r["ThuTuThamQuan"]}. {r["TenDiaDiem"]}",
                            ChiTiet = giaVe == 0 ? "Miễn phí vé tham quan" : $"{soLuongKhach} khách × {giaVe:#,##0} đ/vé",
                            TrangThai = "Theo lộ trình",
                            ThanhTien = giaVe * soLuongKhach
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetChiTietChiPhiDoan: {ex.Message}");
            }

            return items;
        }

        // =========================================================================
        // 8. XÁC THỰC & QUẢN LÝ TÀI KHOẢN (TAIKHOAN)
        // =========================================================================
        public (bool Success, TaiKhoanModel? Account, string Message) AuthenticateUser(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return (false, null, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!");

            if (!TestConnection())
                return (false, null, "Không thể kết nối CSDL SQL Server (QL_TOUR_BAC_LIEU)!");

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SELECT TenDangNhap, MatKhauHash, HoTen, ISNULL(Email, '') AS Email,
                           ISNULL(SoDienThoai, '') AS SoDienThoai, VaiTro, ISNULL(TrangThai, 1) AS TrangThai,
                           ISNULL(NgayTao, GETDATE()) AS NgayTao
                    FROM TAIKHOAN
                    WHERE LOWER(TenDangNhap) = LOWER(@User)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@User", username.Trim());

                using var r = cmd.ExecuteReader();
                if (!r.Read())
                {
                    return (false, null, "Tên đăng nhập không tồn tại trong hệ thống!");
                }

                bool isActive = Convert.ToBoolean(r["TrangThai"]);
                if (!isActive)
                {
                    return (false, null, "Tài khoản này đang bị khóa. Vui lòng liên hệ Quản trị viên!");
                }

                string storedHash = r["MatKhauHash"].ToString() ?? "";
                if (!VerifyPassword(password, storedHash))
                {
                    return (false, null, "Mật khẩu không chính xác. Vui lòng kiểm tra lại!");
                }

                var account = new TaiKhoanModel
                {
                    TenDangNhap = r["TenDangNhap"].ToString() ?? "",
                    HoTen = r["HoTen"].ToString() ?? "",
                    Email = r["Email"].ToString() ?? "",
                    SoDienThoai = r["SoDienThoai"].ToString() ?? "",
                    VaiTro = r["VaiTro"].ToString() ?? "DieuHanh",
                    TrangThai = isActive,
                    NgayTao = Convert.ToDateTime(r["NgayTao"])
                };

                return (true, account, $"Chào mừng {account.HoTen}!");
            }
            catch (SqlException ex)
            {
                return (false, null, $"Lỗi truy vấn đăng nhập: {ex.Message}");
            }
        }

        public (bool Success, string Message) ChangePassword(string username, string currentPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                return (false, "Mật khẩu mới phải có ít nhất 6 ký tự!");

            var (ok, _, msg) = AuthenticateUser(username, currentPassword);
            if (!ok) return (false, msg);

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "UPDATE TAIKHOAN SET MatKhauHash = @NewHash WHERE LOWER(TenDangNhap) = LOWER(@User)";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@NewHash", ComputeSha256Hex(newPassword));
                cmd.Parameters.AddWithValue("@User", username.Trim());

                int rows = cmd.ExecuteNonQuery();
                return rows > 0
                    ? (true, "Đổi mật khẩu thành công!")
                    : (false, "Không tìm thấy tài khoản để cập nhật mật khẩu.");
            }
            catch (SqlException ex)
            {
                return (false, $"Lỗi cập nhật mật khẩu: {ex.Message}");
            }
        }

        private static bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.Equals(storedHash, plainPassword, StringComparison.Ordinal))
                return true;

            string sha = ComputeSha256Hex(plainPassword);
            return string.Equals(storedHash, sha, StringComparison.OrdinalIgnoreCase);
        }

        private static string ComputeSha256Hex(string input)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static List<TourModel> GetDefaultFallbackTours()
        {
            return new List<TourModel>
            {
                new("TOUR001", "Khám Phá Xứ Công Tử & Miền Tây Đệ Nhất", "Tour Văn hóa - Lịch sử", 1850000m, DateTime.Today.AddDays(3), 30, "Đang nhận khách", "Dinh thự Công tử, Điện gió, Chùa Xiêm Cán"),
                new("TOUR002", "Hành Hương Mẹ Nam Hải & Cha Diệp Tắc Sậy", "Tour Tâm linh - Hành hương", 1200000m, DateTime.Today.AddDays(5), 45, "Sẵn sàng nhận khách", "Viếng Phật Bà Nam Hải, Nhà thờ Cha Diệp"),
                new("TOUR003", "Văn Hóa Khmer & Đờn Ca Tài Tử Bạc Liêu", "Tour Văn hóa - Lịch sử", 2650000m, DateTime.Today.AddDays(8), 25, "Đã đủ chỗ", "Chùa Ghositaram, Khu lưu niệm Cao Văn Lầu"),
                new("TOUR004", "Tour Sinh Thái Rừng Ngập Mặn & Biển Bạc Liêu", "Tour Sinh thái - Rừng ngập mặn", 1550000m, DateTime.Today.AddDays(10), 35, "Sẵn sàng nhận khách", "Vườn chim Bạc Liêu, Cây xoài 300 năm, Điện gió")
            };
        }
    }
}
