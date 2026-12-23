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
    public partial class DatabaseService
    {
        private const string ConnectionString = @"Server=.\SQLEXPRESS;Database=QL_TOUR_BAC_LIEU;Integrated Security=True;TrustServerCertificate=True;";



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
                if (!_initialScriptSyncDone)
                {
                    _initialScriptSyncDone = true;
                    SyncDatabaseToSqlScript();
                }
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
                        ISNULL(t.SoNgay, 2) AS SoNgay,
                        ISNULL(t.SoDem, 1) AS SoDem,
                        t.GiaCoBan AS DonGia, 
                        t.SoKhachToiDa AS SoCho, 
                        ISNULL(t.SoKhachTieuChuan, CEILING(t.SoKhachToiDa * 0.7)) AS SoKhachTieuChuan,
                        ISNULL(t.MaHDVMacDinh, '') AS MaHDVMacDinh,
                        ISNULL(t.ThuLaoHdvNgay, 700000) AS ThuLaoHdvNgay,
                        ISNULL(t.LoaiPhuongTienMacDinh, N'Xe du lịch (29 - 35 chỗ)') AS LoaiPhuongTienMacDinh,
                        ISNULL(t.ChiPhiXeNgay, 3500000) AS ChiPhiXeNgay,
                        ISNULL(t.TyLeLoiNhuan, 25) AS TyLeLoiNhuan,
                        ISNULL(t.TrangThai, N'Sẵn sàng nhận khách') AS TrangThai, 
                        ISNULL(t.MoTa, N'') AS GhiChu,
                        ISNULL(t.MuaDuLich, N'Quanh năm') AS MuaDuLich,
                        ISNULL(t.DiemNhanMua, N'') AS DiemNhanMua,
                        ISNULL(t.DieuChinhGiaMua, 0) AS DieuChinhGiaMua,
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

                        var model = new TourModel(maTour, tenTour, phanLoai, donGia, ngayKhoiHanh, soCho, displayStatus, ghiChu, ngayKetThuc, soChoDaDangKy)
                        {
                            SoNgay = reader["SoNgay"] != DBNull.Value ? Convert.ToInt32(reader["SoNgay"]) : Math.Max(1, (ngayKetThuc.Date - ngayKhoiHanh.Date).Days + 1),
                            SoDem = reader["SoDem"] != DBNull.Value ? Convert.ToInt32(reader["SoDem"]) : Math.Max(0, (ngayKetThuc.Date - ngayKhoiHanh.Date).Days),
                            SoKhachTieuChuan = reader["SoKhachTieuChuan"] != DBNull.Value ? Convert.ToInt32(reader["SoKhachTieuChuan"]) : Math.Max(1, (int)Math.Ceiling(soCho * 0.7)),
                            MaHDVMacDinh = reader["MaHDVMacDinh"]?.ToString() ?? "",
                            ThuLaoHdvNgay = reader["ThuLaoHdvNgay"] != DBNull.Value ? Convert.ToDecimal(reader["ThuLaoHdvNgay"]) : 700_000m,
                            LoaiPhuongTienMacDinh = reader["LoaiPhuongTienMacDinh"]?.ToString() ?? "Xe du lịch (29 - 35 chỗ)",
                            ChiPhiXeNgay = reader["ChiPhiXeNgay"] != DBNull.Value ? Convert.ToDecimal(reader["ChiPhiXeNgay"]) : 3_500_000m,
                            TyLeLoiNhuan = reader["TyLeLoiNhuan"] != DBNull.Value ? Convert.ToDecimal(reader["TyLeLoiNhuan"]) : 25m,
                            MuaDuLich = reader["MuaDuLich"]?.ToString() ?? "Quanh năm",
                            DiemNhanMua = reader["DiemNhanMua"]?.ToString() ?? "",
                            DieuChinhGiaMua = reader["DieuChinhGiaMua"] != DBNull.Value ? Convert.ToDecimal(reader["DieuChinhGiaMua"]) : 0m
                        };
                        list.Add(model);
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
                    if (statusUpdates.Count > 0) SyncDatabaseToSqlScript();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetAllTours: {ex.Message}");
                return GetDefaultFallbackTours();
            }

            return list.Count > 0 ? list : GetDefaultFallbackTours();
        }

        public void SyncTourStatus(string maTour, bool syncScript = true)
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
                    if (syncScript) SyncDatabaseToSqlScript();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi SyncTourStatus: {ex.Message}");
            }
        }

        public (bool Success, string Message) AddTour(TourModel tour)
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
                    int soKhachTieuChuan = tour.SoKhachTieuChuan > 0
                        ? tour.SoKhachTieuChuan
                        : Math.Max(1, (int)Math.Ceiling(tour.SoCho * 0.7));
                    string loaiPt = string.IsNullOrWhiteSpace(tour.LoaiPhuongTienMacDinh)
                        ? DangKyTourModel.GoiYPhuongTienTheoSoKhach(tour.SoCho)
                        : tour.LoaiPhuongTienMacDinh;
                    decimal chiPhiXeNgay = tour.ChiPhiXeNgay > 0
                        ? tour.ChiPhiXeNgay
                        : DangKyTourModel.GetDonGiaPhuongTienNgay(loaiPt);

                    string sqlTour = @"
                        INSERT INTO TOUR (MaTour, TenTour, PhanLoai, SoNgay, SoDem, GiaCoBan, SoKhachToiDa, SoKhachTieuChuan, MaHDVMacDinh, ThuLaoHdvNgay, LoaiPhuongTienMacDinh, ChiPhiXeNgay, TyLeLoiNhuan, PhuongTien, MoTa, TrangThai, MuaDuLich, DiemNhanMua, DieuChinhGiaMua)
                        VALUES (@MaTour, @TenTour, @PhanLoai, @SoNgay, @SoDem, @GiaCoBan, @SoKhachToiDa, @SoKhachTieuChuan, @MaHDVMacDinh, @ThuLaoHdvNgay, @LoaiPhuongTienMacDinh, @ChiPhiXeNgay, @TyLeLoiNhuan, @PhuongTien, @MoTa, @TrangThai, @MuaDuLich, @DiemNhanMua, @DieuChinhGiaMua)";

                    using (var cmd = new SqlCommand(sqlTour, conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@MaTour", tour.MaTour);
                        cmd.Parameters.AddWithValue("@TenTour", tour.TenTour);
                        cmd.Parameters.AddWithValue("@PhanLoai", tour.PhanLoai);
                        cmd.Parameters.AddWithValue("@SoNgay", soNgay);
                        cmd.Parameters.AddWithValue("@SoDem", soDem);
                        cmd.Parameters.AddWithValue("@GiaCoBan", tour.DonGia);
                        cmd.Parameters.AddWithValue("@SoKhachToiDa", tour.SoCho);
                        cmd.Parameters.AddWithValue("@SoKhachTieuChuan", soKhachTieuChuan);
                        cmd.Parameters.AddWithValue("@MaHDVMacDinh", string.IsNullOrWhiteSpace(tour.MaHDVMacDinh) ? DBNull.Value : tour.MaHDVMacDinh);
                        cmd.Parameters.AddWithValue("@ThuLaoHdvNgay", tour.ThuLaoHdvNgay > 0 ? tour.ThuLaoHdvNgay : 700_000m);
                        cmd.Parameters.AddWithValue("@LoaiPhuongTienMacDinh", loaiPt);
                        cmd.Parameters.AddWithValue("@ChiPhiXeNgay", chiPhiXeNgay);
                        cmd.Parameters.AddWithValue("@TyLeLoiNhuan", tour.TyLeLoiNhuan >= 0 ? tour.TyLeLoiNhuan : 25m);
                        cmd.Parameters.AddWithValue("@PhuongTien", loaiPt);
                        cmd.Parameters.AddWithValue("@MoTa", tour.GhiChu);
                        cmd.Parameters.AddWithValue("@TrangThai", tour.TrangThai);
                        cmd.Parameters.AddWithValue("@MuaDuLich", tour.MuaDuLich);
                        cmd.Parameters.AddWithValue("@DiemNhanMua", tour.DiemNhanMua == "không có" ? DBNull.Value : tour.DiemNhanMua);
                        cmd.Parameters.AddWithValue("@DieuChinhGiaMua", tour.DieuChinhGiaMua);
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
                    SyncDatabaseToSqlScript();
                    return (true, "Thêm tour thành công");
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
                return (false, ex.Message);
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
                    int daDat = 0;
                    using (var cntCmd = new SqlCommand(@"
                        SELECT ISNULL(SUM(SoLuongKhach), 0)
                        FROM DANGKY_TOUR
                        WHERE MaTour = @MaTour AND ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')", conn, tran))
                    {
                        cntCmd.Parameters.AddWithValue("@MaTour", tour.MaTour);
                        daDat = Convert.ToInt32(cntCmd.ExecuteScalar());
                    }

                    if (tour.SoCho < daDat)
                    {
                        tran.Rollback();
                        return (false, $"Không thể giảm sức chứa xuống {tour.SoCho} chỗ vì Tour [{tour.MaTour}] đã có {daDat} khách đăng ký!");
                    }

                    string stLower = (tour.TrangThai ?? "").Trim().ToLower();
                    bool cancellingTour = stLower == "da_huy" || stLower.Contains("hủy") || stLower.Contains("huy");
                    if (cancellingTour && daDat > 0)
                    {
                        tran.Rollback();
                        return (false, $"Tour [{tour.MaTour}] đang có {daDat} khách đăng ký hoạt động. Vui lòng hủy hoặc chuyển các phiếu đăng ký sang Tour khác trước khi hủy Tour!");
                    }

                    string sqlTour = @"
                        UPDATE TOUR 
                        SET TenTour = @TenTour,
                            PhanLoai = @PhanLoai,
                            SoNgay = @SoNgay,
                            SoDem = @SoDem,
                            GiaCoBan = @GiaCoBan,
                            SoKhachToiDa = @SoKhachToiDa,
                            SoKhachTieuChuan = CASE
                                WHEN SoKhachTieuChuan IS NULL OR SoKhachTieuChuan > @SoKhachToiDa THEN CAST(CEILING(@SoKhachToiDa * 0.7) AS INT)
                                ELSE SoKhachTieuChuan
                            END,
                            MoTa = @MoTa,
                            TrangThai = @TrangThai,
                            MuaDuLich = @MuaDuLich,
                            DiemNhanMua = @DiemNhanMua,
                            DieuChinhGiaMua = @DieuChinhGiaMua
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
                    cmd.Parameters.AddWithValue("@MuaDuLich", tour.MuaDuLich);
                    cmd.Parameters.AddWithValue("@DiemNhanMua", tour.DiemNhanMua == "không có" ? DBNull.Value : tour.DiemNhanMua);
                    cmd.Parameters.AddWithValue("@DieuChinhGiaMua", tour.DieuChinhGiaMua);
                    cmd.Parameters.AddWithValue("@NgayKhoiHanh", tour.NgayKhoiHanh.Date);
                    cmd.Parameters.AddWithValue("@NgayKetThuc", tour.NgayKetThuc.Date);

                    int rows = cmd.ExecuteNonQuery();
                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không tìm thấy Tour [{tour.MaTour}] cần cập nhật");
                    }

                    tran.Commit();
                    SyncDatabaseToSqlScript();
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

        public (bool Success, string Message) DeleteTour(string maTour)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var checkCmd = new SqlCommand("SELECT COUNT(1) FROM DANGKY_TOUR WHERE MaTour = @MaTour", conn))
                {
                    checkCmd.Parameters.AddWithValue("@MaTour", maTour);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (count > 0)
                    {
                        return (false, $"Tour [{maTour}] đã có {count} phiếu đăng ký nên không thể xóa trắng. Vui lòng chuyển trạng thái sang 'Đã hủy' và bấm Cập nhật!");
                    }
                }

                using var tran = conn.BeginTransaction();
                try
                {
                    string[] deleteSql =
                    {
                        "DELETE FROM TOUR_KHACHSAN WHERE MaTour = @MaTour",
                        "DELETE FROM TOUR_NHAHANG WHERE MaTour = @MaTour",
                        "DELETE FROM TOUR_DIADIEM WHERE MaTour = @MaTour",
                        "DELETE FROM LICH_KHOI_HANH WHERE MaTour = @MaTour"
                    };
                    foreach (string sql in deleteSql)
                    {
                        using var cmd = new SqlCommand(sql, conn, tran);
                        cmd.Parameters.AddWithValue("@MaTour", maTour);
                        cmd.ExecuteNonQuery();
                    }

                    int rows;
                    using (var cmdTour = new SqlCommand("DELETE FROM TOUR WHERE MaTour = @MaTour", conn, tran))
                    {
                        cmdTour.Parameters.AddWithValue("@MaTour", maTour);
                        rows = cmdTour.ExecuteNonQuery();
                    }

                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không tìm thấy Tour [{maTour}] cần xóa");
                    }

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                SyncDatabaseToSqlScript();
                return (true, "Đã xóa Tour thành công!");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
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
                bool added = cmd.ExecuteNonQuery() > 0;
                if (added) SyncDatabaseToSqlScript();
                return added;
            }
            catch { return false; }
        }

        public string GenerateNextMaKH()
        {
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                return GenerateNextMaKH(conn, null);
            }
            catch
            {
                return $"KH{DateTime.Now:HHmmss}";
            }
        }

        private static string GenerateNextMaKH(SqlConnection conn, SqlTransaction? tran)
        {
            var used = new HashSet<int>();
            using var cmd = new SqlCommand("SELECT MaKH FROM KHACHHANG", conn, tran);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string digits = new string((r[0]?.ToString() ?? "").Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int n)) used.Add(n);
            }

            int next = 1;
            while (used.Contains(next)) next++;
            return $"KH{next:D3}";
        }

        private static (bool Allowed, string Message) ValidateBookingPaymentRules(DangKyTourModel dk)
        {
            if (dk.TongTien < 0 || dk.TienCoc < 0)
                return (false, "Tổng tiền và tiền cọc không được là số âm!");

            if (dk.TienCoc > dk.TongTien)
                return (false, $"Tiền cọc / đã thu ({dk.TienCoc:#,##0} đ) không được vượt quá Tổng giá trị tour ({dk.TongTien:#,##0} đ)!");

            if (dk.TrangThaiDisplay != "Đã hủy")
            {
                if (dk.TienCoc < dk.TongTien * 0.3m)
                    return (false, $"Tiền cọc phải đạt tối thiểu 30% tổng tiền ({dk.TongTien * 0.3m:#,##0} đ)!");

                if (dk.TrangThaiDisplay == "Đã thanh toán đủ" && dk.TienCoc < dk.TongTien)
                    return (false, $"Trạng thái 'Đã thanh toán đủ' yêu cầu số tiền đã thu bằng 100% tổng tiền ({dk.TongTien:#,##0} đ)!");
            }

            return (true, "OK");
        }

        private static string? ResolveActiveMaLichForTour(SqlConnection conn, SqlTransaction tran, string maTour)
        {
            using var cmd = new SqlCommand(
                "SELECT TOP 1 MaLich FROM LICH_KHOI_HANH WHERE MaTour = @MaTour ORDER BY NgayKhoiHanh DESC", conn, tran);
            cmd.Parameters.AddWithValue("@MaTour", maTour);
            object? res = cmd.ExecuteScalar();
            return res == null || res == DBNull.Value ? null : res.ToString();
        }

        private static decimal ComputeTourTicketCostPerGuest(SqlConnection conn, SqlTransaction tran, string maTour)
        {
            using var cmd = new SqlCommand(@"
                SELECT ISNULL(SUM(dd.GiaVe), 0)
                FROM TOUR_DIADIEM td
                JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
                WHERE td.MaTour = @MaTour", conn, tran);
            cmd.Parameters.AddWithValue("@MaTour", maTour);
            object? res = cmd.ExecuteScalar();
            return res == null || res == DBNull.Value ? 0m : Convert.ToDecimal(res);
        }

        private static void InsertPaymentReceiptIfPositive(SqlConnection conn, SqlTransaction tran, string maDK, decimal amount, string hinhThuc, string noiDung)
        {
            if (amount <= 0) return;
            string prefix = $"PT{DateTime.Now:yyyy}-";
            var used = new HashSet<int>();
            using (var q = new SqlCommand("SELECT MaPhieu FROM PHIEU_THU WHERE MaPhieu LIKE @Prefix", conn, tran))
            {
                q.Parameters.AddWithValue("@Prefix", prefix + "%");
                using var r = q.ExecuteReader();
                while (r.Read())
                {
                    string raw = r[0]?.ToString() ?? "";
                    int dash = raw.LastIndexOf('-');
                    if (dash >= 0 && int.TryParse(raw.Substring(dash + 1), out int n)) used.Add(n);
                }
            }
            int next = 1;
            while (used.Contains(next)) next++;
            string maPhieu = $"{prefix}{next:D3}";

            using var ins = new SqlCommand(@"
                INSERT INTO PHIEU_THU (MaPhieu, MaDK, NgayThu, SoTien, HinhThuc, NoiDung, NguoiThu)
                VALUES (@MaPhieu, @MaDK, GETDATE(), @SoTien, @HinhThuc, @NoiDung, @NguoiThu)", conn, tran);
            ins.Parameters.AddWithValue("@MaPhieu", maPhieu);
            ins.Parameters.AddWithValue("@MaDK", maDK);
            ins.Parameters.AddWithValue("@SoTien", amount);
            ins.Parameters.AddWithValue("@HinhThuc", string.IsNullOrWhiteSpace(hinhThuc) ? "Chuyển khoản" : hinhThuc);
            ins.Parameters.AddWithValue("@NoiDung", noiDung);
            ins.Parameters.AddWithValue("@NguoiThu", (object?)UserSession.CurrentUser?.TenDangNhap ?? DBNull.Value);
            ins.ExecuteNonQuery();
        }

        private static (bool Allowed, string Message) ValidateActiveBookingForService(SqlConnection conn, string maDK, bool allowIfCancellingService = false)
        {
            using var cmd = new SqlCommand("SELECT ISNULL(TrangThai, N'') FROM DANGKY_TOUR WHERE MaDK = @MaDK", conn);
            cmd.Parameters.AddWithValue("@MaDK", maDK);
            object? res = cmd.ExecuteScalar();
            if (res == null || res == DBNull.Value)
                return (false, $"Không tìm thấy phiếu đăng ký Tour [{maDK}] trong CSDL!");

            string status = res.ToString() ?? "";
            bool isCancelled = status.Equals("Đã hủy", StringComparison.OrdinalIgnoreCase)
                            || status.Equals("da_huy", StringComparison.OrdinalIgnoreCase);
            if (isCancelled && !allowIfCancellingService)
                return (false, $"Phiếu đăng ký [{maDK}] đã ở trạng thái 'Đã hủy', không thể đặt thêm hoặc xác nhận dịch vụ cho đoàn này!");

            return (true, "OK");
        }

        private static (bool Allowed, string Message) ValidateTourCapacityForBooking(
            SqlConnection conn,
            SqlTransaction tran,
            string maTour,
            int soLuongKhachMoi,
            string? excludeMaDK = null)
        {
            int soChoToiDa = 0;
            string trangThaiTour = "";
            using (var tourCmd = new SqlCommand("SELECT SoKhachToiDa, ISNULL(TrangThai, N'Sẵn sàng nhận khách') AS TrangThai FROM TOUR WHERE MaTour = @MaTour", conn, tran))
            {
                tourCmd.Parameters.AddWithValue("@MaTour", maTour);
                using var r = tourCmd.ExecuteReader();
                if (!r.Read())
                    return (false, $"Không tìm thấy chương trình Tour [{maTour}] trong CSDL!");

                soChoToiDa = Convert.ToInt32(r["SoKhachToiDa"]);
                trangThaiTour = r["TrangThai"]?.ToString() ?? "";
            }

            string st = trangThaiTour.Trim().ToLower();
            bool isCancelledTour = st == "da_huy" || st.Contains("hủy") || st.Contains("huy");
            bool isClosedOrDone = st.Contains("hoàn thành") || st.Contains("hoan thanh")
                               || st.Contains("ngưng") || st.Contains("ngung");

            if (excludeMaDK == null)
            {
                if (isCancelledTour || isClosedOrDone || st.Contains("đủ chỗ") || st.Contains("du cho"))
                {
                    return (false, $"Tour [{maTour}] hiện ở trạng thái '{trangThaiTour}', không thể tiếp nhận thêm đăng ký mới!");
                }
            }
            else
            {
                if (isCancelledTour)
                {
                    return (false, $"Tour [{maTour}] đã bị hủy, không thể lưu đăng ký hoạt động vào Tour này!");
                }

                // Kiểm tra bản ghi hiện tại: cho phép quyết toán thanh toán/cập nhật ghi chú trên Tour đã ngưng/hoàn thành
                // nếu KHÔNG đổi Tour, KHÔNG khôi phục từ Đã hủy và KHÔNG tăng thêm số khách!
                string oldMaTour = "";
                int oldSoKhach = 0;
                string oldStatus = "";
                using (var oldCmd = new SqlCommand("SELECT MaTour, SoLuongKhach, ISNULL(TrangThai, N'') AS TrangThai FROM DANGKY_TOUR WHERE MaDK = @MaDK", conn, tran))
                {
                    oldCmd.Parameters.AddWithValue("@MaDK", excludeMaDK);
                    using var rOld = oldCmd.ExecuteReader();
                    if (rOld.Read())
                    {
                        oldMaTour = rOld["MaTour"]?.ToString() ?? "";
                        oldSoKhach = Convert.ToInt32(rOld["SoLuongKhach"]);
                        oldStatus = rOld["TrangThai"]?.ToString() ?? "";
                    }
                }

                bool wasCancelled = oldStatus.Equals("Đã hủy", StringComparison.OrdinalIgnoreCase)
                                 || oldStatus.Equals("da_huy", StringComparison.OrdinalIgnoreCase);
                bool isSameTourAndNoNewSeats = !wasCancelled
                    && string.Equals(oldMaTour, maTour, StringComparison.OrdinalIgnoreCase)
                    && soLuongKhachMoi <= oldSoKhach;

                if (isClosedOrDone && !isSameTourAndNoNewSeats)
                {
                    return (false, $"Tour [{maTour}] đang ở trạng thái '{trangThaiTour}', không thể thêm khách mới hoặc chuyển đoàn sang Tour này (chỉ cho phép cập nhật thanh toán/ghi chú cho phiếu hiện hữu)!");
                }
            }

            int daDat;
            string sumSql = @"
                SELECT ISNULL(SUM(SoLuongKhach), 0)
                FROM DANGKY_TOUR
                WHERE MaTour = @MaTour
                  AND ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
                  AND (@ExcludeMaDK IS NULL OR MaDK <> @ExcludeMaDK)";
            using (var sumCmd = new SqlCommand(sumSql, conn, tran))
            {
                sumCmd.Parameters.AddWithValue("@MaTour", maTour);
                sumCmd.Parameters.AddWithValue("@ExcludeMaDK", (object?)excludeMaDK ?? DBNull.Value);
                daDat = Convert.ToInt32(sumCmd.ExecuteScalar());
            }

            if (daDat + soLuongKhachMoi > soChoToiDa)
            {
                int conTrong = Math.Max(0, soChoToiDa - daDat);
                return (false, $"Tour [{maTour}] chỉ còn {conTrong}/{soChoToiDa} chỗ trống (đã có {daDat} khách). Không thể đặt {soLuongKhachMoi} khách!");
            }

            return (true, "OK");
        }

        /// <summary>
        /// Lưu khách hàng + phiếu đăng ký tour trong cùng 1 SQL Transaction (tất cả cùng thành công hoặc cùng thất bại).
        /// </summary>
        public (bool Success, string Message, string MaKH) AddDangKyTourWithCustomer(KhachHangModel kh, DangKyTourModel dk)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server", kh.MaKH);
            var (payOk, payMsg) = ValidateBookingPaymentRules(dk);
            if (!payOk) return (false, payMsg, kh.MaKH);

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                string maKH = kh.MaKH;
                try
                {
                    if (!string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                    {
                        var (allowed, capMsg) = ValidateTourCapacityForBooking(conn, tran, dk.MaTour, dk.SoLuongKhach, excludeMaDK: null);
                        if (!allowed)
                        {
                            tran.Rollback();
                            return (false, capMsg, kh.MaKH);
                        }
                    }
                    bool exists = false;
                    if (!string.IsNullOrWhiteSpace(maKH))
                    {
                        using var chk = new SqlCommand("SELECT COUNT(1) FROM KHACHHANG WHERE MaKH = @MaKH", conn, tran);
                        chk.Parameters.AddWithValue("@MaKH", maKH);
                        exists = Convert.ToInt32(chk.ExecuteScalar()) > 0;
                    }
                    if (string.IsNullOrWhiteSpace(maKH) || exists)
                    {
                        maKH = GenerateNextMaKH(conn, tran);
                    }

                    string? maLich = ResolveActiveMaLichForTour(conn, tran, dk.MaTour);
                    decimal ticketSnapshot = ComputeTourTicketCostPerGuest(conn, tran, dk.MaTour) * dk.SoLuongKhach;

                    string sqlKh = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO KHACHHANG (MaKH, LoaiKhach, HoTen, SoDienThoai, Email, DiaChi, TenDoan, SoLuongNguoi)
                        VALUES (@MaKH, @LoaiKhach, @HoTen, @SoDienThoai, @Email, @DiaChi, @TenDoan, @SoLuongNguoi)";
                    using (var cmdKh = new SqlCommand(sqlKh, conn, tran))
                    {
                        cmdKh.Parameters.AddWithValue("@MaKH", maKH);
                        cmdKh.Parameters.AddWithValue("@LoaiKhach", kh.LoaiKhach);
                        cmdKh.Parameters.AddWithValue("@HoTen", kh.HoTen);
                        cmdKh.Parameters.AddWithValue("@SoDienThoai", kh.SoDienThoai);
                        cmdKh.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(kh.Email) ? DBNull.Value : kh.Email);
                        cmdKh.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(kh.DiaChi) ? DBNull.Value : kh.DiaChi);
                        cmdKh.Parameters.AddWithValue("@TenDoan", string.IsNullOrWhiteSpace(kh.TenDoan) ? DBNull.Value : kh.TenDoan);
                        cmdKh.Parameters.AddWithValue("@SoLuongNguoi", kh.SoLuongNguoi);
                        cmdKh.ExecuteNonQuery();
                    }

                    string sqlDk = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO DANGKY_TOUR (MaDK, MaTour, MaLich, MaKH, TenDoan, NgayKhoiHanh, NgayKetThuc, SoLuongKhach, DonGia, TongTien, TienCoc, TrangThai, PhuongThucThanhToan, LoaiPhuongTien, ChiPhiPhuongTien, ChiPhiVeThamQuanSnapshot, NguoiTao, GhiChu)
                        VALUES (@MaDK, @MaTour, @MaLich, @MaKH, @TenDoan, @NgayKhoiHanh, @NgayKetThuc, @SoLuongKhach, @DonGia, @TongTien, @TienCoc, @TrangThai, @PhuongThucThanhToan, @LoaiPhuongTien, @ChiPhiPhuongTien, @ChiPhiVeSnapshot, @NguoiTao, @GhiChu)";
                    using (var cmdDk = new SqlCommand(sqlDk, conn, tran))
                    {
                        cmdDk.Parameters.AddWithValue("@MaDK", dk.MaDK);
                        cmdDk.Parameters.AddWithValue("@MaTour", dk.MaTour);
                        cmdDk.Parameters.AddWithValue("@MaLich", (object?)maLich ?? DBNull.Value);
                        cmdDk.Parameters.AddWithValue("@MaKH", maKH);
                        cmdDk.Parameters.AddWithValue("@TenDoan", dk.TenDoan);
                        cmdDk.Parameters.AddWithValue("@NgayKhoiHanh", dk.NgayKhoiHanh.Date);
                        cmdDk.Parameters.AddWithValue("@NgayKetThuc", dk.NgayKetThuc.Date);
                        cmdDk.Parameters.AddWithValue("@SoLuongKhach", dk.SoLuongKhach);
                        cmdDk.Parameters.AddWithValue("@DonGia", dk.DonGia);
                        cmdDk.Parameters.AddWithValue("@TongTien", dk.TongTien);
                        cmdDk.Parameters.AddWithValue("@TienCoc", dk.TienCoc);
                        cmdDk.Parameters.AddWithValue("@TrangThai", dk.TrangThaiDisplay);
                        cmdDk.Parameters.AddWithValue("@PhuongThucThanhToan", dk.PhuongThucThanhToan);
                        cmdDk.Parameters.AddWithValue("@LoaiPhuongTien", dk.LoaiPhuongTien);
                        cmdDk.Parameters.AddWithValue("@ChiPhiPhuongTien", dk.ChiPhiPhuongTien);
                        cmdDk.Parameters.AddWithValue("@ChiPhiVeSnapshot", ticketSnapshot);
                        cmdDk.Parameters.AddWithValue("@NguoiTao", (object?)UserSession.CurrentUser?.TenDangNhap ?? DBNull.Value);
                        cmdDk.Parameters.AddWithValue("@GhiChu", dk.GhiChu);
                        cmdDk.ExecuteNonQuery();
                    }

                    if (!string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase) && dk.TienCoc > 0)
                    {
                        string receiptDesc = dk.TienCoc >= dk.TongTien
                            ? $"Thanh toán đủ 100% phiếu đăng ký {dk.MaDK}"
                            : $"Thu tiền đặt cọc phiếu đăng ký {dk.MaDK}";
                        InsertPaymentReceiptIfPositive(conn, tran, dk.MaDK, dk.TienCoc, dk.PhuongThucThanhToan, receiptDesc);
                    }

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                SyncTourStatus(dk.MaTour, syncScript: false);
                SyncDatabaseToSqlScript();
                return (true, "Thành công", maKH);
            }
            catch (SqlException ex)
            {
                return (false, ex.Message, kh.MaKH);
            }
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
                        ISNULL(kh.LoaiKhach, 'ca_nhan') AS LoaiKhach,
                        kh.HoTen AS TenKhach,
                        ISNULL(dk.TenDoan, ISNULL(kh.TenDoan, kh.HoTen)) AS TenDoan,
                        ISNULL(kh.SoDienThoai, N'') AS SoDienThoai,
                        ISNULL(kh.Email, N'') AS Email,
                        dk.NgayKhoiHanh, dk.NgayKetThuc, dk.SoLuongKhach,
                        dk.DonGia, dk.TongTien, dk.TienCoc,
                        dk.TrangThai, ISNULL(dk.PhuongThucThanhToan, N'Tiền mặt') AS PhuongThucThanhToan,
                        ISNULL(dk.LoaiPhuongTien, N'Xe du lịch (16 chỗ)') AS LoaiPhuongTien,
                        ISNULL(dk.ChiPhiPhuongTien, 0) AS ChiPhiPhuongTien,
                        ISNULL(tk.HoTen, ISNULL(dk.NguoiTao, N'')) AS NguoiTaoTen,
                        ISNULL(dk.NgayTao, GETDATE()) AS NgayTao,
                        ISNULL(dk.GhiChu, N'') AS GhiChu
                    FROM DANGKY_TOUR dk
                    JOIN TOUR t ON dk.MaTour = t.MaTour
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    LEFT JOIN TAIKHOAN tk ON dk.NguoiTao = tk.TenDangNhap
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
                        LoaiKhach = r["LoaiKhach"].ToString() ?? "ca_nhan",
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
                        LoaiPhuongTien = r["LoaiPhuongTien"]?.ToString() ?? "Xe du lịch (16 chỗ)",
                        ChiPhiPhuongTien = Convert.ToDecimal(r["ChiPhiPhuongTien"]),
                        NguoiTao = r["NguoiTaoTen"]?.ToString() ?? "",
                        NgayTao = Convert.ToDateTime(r["NgayTao"]),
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
            var (payOk, payMsg) = ValidateBookingPaymentRules(dk);
            if (!payOk) return (false, payMsg);
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    if (!string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                    {
                        var (allowed, capMsg) = ValidateTourCapacityForBooking(conn, tran, dk.MaTour, dk.SoLuongKhach, excludeMaDK: null);
                        if (!allowed)
                        {
                            tran.Rollback();
                            return (false, capMsg);
                        }
                    }

                    string? maLich = ResolveActiveMaLichForTour(conn, tran, dk.MaTour);
                    decimal ticketSnapshot = ComputeTourTicketCostPerGuest(conn, tran, dk.MaTour) * dk.SoLuongKhach;

                    string sql = @"
                        SET QUOTED_IDENTIFIER ON;
                        INSERT INTO DANGKY_TOUR (MaDK, MaTour, MaLich, MaKH, TenDoan, NgayKhoiHanh, NgayKetThuc, SoLuongKhach, DonGia, TongTien, TienCoc, TrangThai, PhuongThucThanhToan, LoaiPhuongTien, ChiPhiPhuongTien, ChiPhiVeThamQuanSnapshot, NguoiTao, GhiChu)
                        VALUES (@MaDK, @MaTour, @MaLich, @MaKH, @TenDoan, @NgayKhoiHanh, @NgayKetThuc, @SoLuongKhach, @DonGia, @TongTien, @TienCoc, @TrangThai, @PhuongThucThanhToan, @LoaiPhuongTien, @ChiPhiPhuongTien, @ChiPhiVeSnapshot, @NguoiTao, @GhiChu)";

                    using var cmd = new SqlCommand(sql, conn, tran);
                    cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                    cmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                    cmd.Parameters.AddWithValue("@MaLich", (object?)maLich ?? DBNull.Value);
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
                    cmd.Parameters.AddWithValue("@LoaiPhuongTien", dk.LoaiPhuongTien);
                    cmd.Parameters.AddWithValue("@ChiPhiPhuongTien", dk.ChiPhiPhuongTien);
                    cmd.Parameters.AddWithValue("@ChiPhiVeSnapshot", ticketSnapshot);
                    cmd.Parameters.AddWithValue("@NguoiTao", (object?)UserSession.CurrentUser?.TenDangNhap ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@GhiChu", dk.GhiChu);

                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0 && !string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase) && dk.TienCoc > 0)
                    {
                        InsertPaymentReceiptIfPositive(conn, tran, dk.MaDK, dk.TienCoc, dk.PhuongThucThanhToan, $"Thu tiền phiếu đăng ký {dk.MaDK}");
                    }
                    tran.Commit();
                    if (rows > 0)
                    {
                        SyncTourStatus(dk.MaTour, syncScript: false);
                        SyncDatabaseToSqlScript();
                    }
                    return (rows > 0, "Thành công");
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool Success, string Message) UpdateDangKyTour(DangKyTourModel dk)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            var (payOk, payMsg) = ValidateBookingPaymentRules(dk);
            if (!payOk) return (false, payMsg);
            try
            {
                bool tourChanged = false;
                bool qtyOrDatesChanged = false;
                bool isNowCancelled = string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase);

                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    string oldMaTour = "";
                    int oldSoKhach = 0;
                    decimal oldTienCoc = 0m;
                    string oldStatus = "";
                    DateTime oldStart = DateTime.Today;
                    DateTime oldEnd = DateTime.Today;
                    decimal? oldVeSnapshot = null;

                    using (var oldCmd = new SqlCommand(
                        "SELECT MaTour, SoLuongKhach, TienCoc, ISNULL(TrangThai, N'') AS TrangThai, NgayKhoiHanh, NgayKetThuc, ChiPhiVeThamQuanSnapshot FROM DANGKY_TOUR WHERE MaDK = @MaDK", conn, tran))
                    {
                        oldCmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                        using var r = oldCmd.ExecuteReader();
                        if (!r.Read())
                        {
                            tran.Rollback();
                            return (false, "Không tìm thấy phiếu đăng ký cần cập nhật");
                        }
                        oldMaTour = r["MaTour"]?.ToString() ?? "";
                        oldSoKhach = Convert.ToInt32(r["SoLuongKhach"]);
                        oldTienCoc = Convert.ToDecimal(r["TienCoc"]);
                        oldStatus = r["TrangThai"]?.ToString() ?? "";
                        oldStart = Convert.ToDateTime(r["NgayKhoiHanh"]).Date;
                        oldEnd = Convert.ToDateTime(r["NgayKetThuc"]).Date;
                        oldVeSnapshot = r["ChiPhiVeThamQuanSnapshot"] == DBNull.Value ? null : Convert.ToDecimal(r["ChiPhiVeThamQuanSnapshot"]);
                    }

                    bool wasCancelled = oldStatus.Equals("Đã hủy", StringComparison.OrdinalIgnoreCase)
                                     || oldStatus.Equals("da_huy", StringComparison.OrdinalIgnoreCase);

                    tourChanged = !string.Equals(oldMaTour, dk.MaTour, StringComparison.OrdinalIgnoreCase);
                    qtyOrDatesChanged = oldSoKhach != dk.SoLuongKhach || oldStart != dk.NgayKhoiHanh.Date || oldEnd != dk.NgayKetThuc.Date;

                    if (!isNowCancelled)
                    {
                        var (allowed, capMsg) = ValidateTourCapacityForBooking(conn, tran, dk.MaTour, dk.SoLuongKhach, excludeMaDK: dk.MaDK);
                        if (!allowed)
                        {
                            tran.Rollback();
                            return (false, capMsg);
                        }
                    }

                    string? maLich = ResolveActiveMaLichForTour(conn, tran, dk.MaTour);
                    decimal ticketSnapshot = (tourChanged || oldSoKhach != dk.SoLuongKhach || !oldVeSnapshot.HasValue)
                        ? ComputeTourTicketCostPerGuest(conn, tran, dk.MaTour) * dk.SoLuongKhach
                        : oldVeSnapshot.Value;

                    string loaiKhach = string.Equals(dk.LoaiKhach, "doan", StringComparison.OrdinalIgnoreCase)
                        || (!string.IsNullOrWhiteSpace(dk.TenDoan) && !string.Equals(dk.TenDoan.Trim(), dk.TenKhach.Trim(), StringComparison.OrdinalIgnoreCase))
                        ? "doan" : "ca_nhan";

                    string sql = @"
                        SET QUOTED_IDENTIFIER ON;
                        UPDATE DANGKY_TOUR 
                        SET MaTour = @MaTour,
                            MaLich = @MaLich,
                            TenDoan = @TenDoan,
                            NgayKhoiHanh = @NgayKhoiHanh,
                            NgayKetThuc = @NgayKetThuc,
                            SoLuongKhach = @SoLuongKhach,
                            DonGia = @DonGia,
                            TongTien = @TongTien,
                            TienCoc = @TienCoc,
                            TrangThai = @TrangThai,
                            PhuongThucThanhToan = @PhuongThucThanhToan,
                            LoaiPhuongTien = @LoaiPhuongTien,
                            ChiPhiPhuongTien = @ChiPhiPhuongTien,
                            ChiPhiVeThamQuanSnapshot = @ChiPhiVeSnapshot,
                            GhiChu = @GhiChu
                        WHERE MaDK = @MaDK;

                        IF EXISTS (SELECT 1 FROM DANGKY_TOUR WHERE MaDK = @MaDK AND MaKH IS NOT NULL)
                        BEGIN
                            UPDATE KHACHHANG
                            SET LoaiKhach = @LoaiKhach,
                                HoTen = @HoTen,
                                SoDienThoai = @SoDienThoai,
                                Email = @Email,
                                TenDoan = @TenDoanKh,
                                SoLuongNguoi = @SoLuongKhach
                            WHERE MaKH = (SELECT MaKH FROM DANGKY_TOUR WHERE MaDK = @MaDK);
                        END";

                    using var cmd = new SqlCommand(sql, conn, tran);
                    cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                    cmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                    cmd.Parameters.AddWithValue("@MaLich", (object?)maLich ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TenDoan", dk.TenDoan);
                    cmd.Parameters.AddWithValue("@NgayKhoiHanh", dk.NgayKhoiHanh.Date);
                    cmd.Parameters.AddWithValue("@NgayKetThuc", dk.NgayKetThuc.Date);
                    cmd.Parameters.AddWithValue("@SoLuongKhach", dk.SoLuongKhach);
                    cmd.Parameters.AddWithValue("@DonGia", dk.DonGia);
                    cmd.Parameters.AddWithValue("@TongTien", dk.TongTien);
                    cmd.Parameters.AddWithValue("@TienCoc", dk.TienCoc);
                    cmd.Parameters.AddWithValue("@TrangThai", dk.TrangThaiDisplay);
                    cmd.Parameters.AddWithValue("@PhuongThucThanhToan", dk.PhuongThucThanhToan);
                    cmd.Parameters.AddWithValue("@LoaiPhuongTien", dk.LoaiPhuongTien);
                    cmd.Parameters.AddWithValue("@ChiPhiPhuongTien", dk.ChiPhiPhuongTien);
                    cmd.Parameters.AddWithValue("@ChiPhiVeSnapshot", ticketSnapshot);
                    cmd.Parameters.AddWithValue("@GhiChu", dk.GhiChu);
                    cmd.Parameters.AddWithValue("@LoaiKhach", loaiKhach);
                    cmd.Parameters.AddWithValue("@HoTen", dk.TenKhach);
                    cmd.Parameters.AddWithValue("@SoDienThoai", dk.SoDienThoai);
                    cmd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(dk.Email) ? DBNull.Value : dk.Email);
                    cmd.Parameters.AddWithValue("@TenDoanKh", loaiKhach == "doan" ? (object)dk.TenDoan : DBNull.Value);

                    int rows = cmd.ExecuteNonQuery();

                    // Nếu hủy phiếu đăng ký -> tự động hủy toàn bộ phiếu KS, NH & giải phóng lịch phân công HDV gắn kèm!
                    if (rows > 0 && isNowCancelled)
                    {
                        using (var cancelKs = new SqlCommand("SET QUOTED_IDENTIFIER ON; UPDATE DATPHONG_KS SET TrangThai = N'Đã hủy' WHERE MaDK = @MaDK", conn, tran))
                        {
                            cancelKs.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            cancelKs.ExecuteNonQuery();
                        }
                        using (var cancelNh = new SqlCommand("SET QUOTED_IDENTIFIER ON; UPDATE DATBAN_NH SET TrangThai = N'Đã hủy' WHERE MaDK = @MaDK", conn, tran))
                        {
                            cancelNh.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            cancelNh.ExecuteNonQuery();
                        }
                        using (var delHdv = new SqlCommand("DELETE FROM PHANCONG_HDV WHERE MaDK = @MaDK", conn, tran))
                        {
                            delHdv.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            delHdv.ExecuteNonQuery();
                        }
                    }
                    else if (rows > 0 && wasCancelled && !isNowCancelled)
                    {
                        // Nếu khôi phục phiếu từ Đã hủy -> xác nhận lại KS & NH gắn kèm
                        using (var restoreKs = new SqlCommand("SET QUOTED_IDENTIFIER ON; UPDATE DATPHONG_KS SET TrangThai = N'Đã xác nhận' WHERE MaDK = @MaDK", conn, tran))
                        {
                            restoreKs.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            restoreKs.ExecuteNonQuery();
                        }
                        using (var restoreNh = new SqlCommand("SET QUOTED_IDENTIFIER ON; UPDATE DATBAN_NH SET TrangThai = N'Đã xác nhận' WHERE MaDK = @MaDK", conn, tran))
                        {
                            restoreNh.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            restoreNh.ExecuteNonQuery();
                        }
                    }
                    if (rows > 0 && !isNowCancelled && dk.TienCoc > oldTienCoc)
                    {
                        decimal delta = dk.TienCoc - oldTienCoc;
                        string note = dk.TienCoc >= dk.TongTien
                            ? $"Quyết toán đủ phần còn lại phiếu {dk.MaDK}"
                            : $"Thu bổ sung tiền cọc phiếu {dk.MaDK}";
                        InsertPaymentReceiptIfPositive(conn, tran, dk.MaDK, delta, dk.PhuongThucThanhToan, note);
                    }

                    tran.Commit();
                    if (rows > 0)
                    {
                        if (!isNowCancelled && (tourChanged || qtyOrDatesChanged || wasCancelled))
                        {
                            SyncPackageServicesForUpdatedBooking(dk, tourChanged);
                        }
                        SyncTourStatus(dk.MaTour, syncScript: false);
                        if (tourChanged) SyncTourStatus(oldMaTour, syncScript: false);
                        SyncDatabaseToSqlScript();
                    }
                    return rows > 0 ? (true, "Thành công") : (false, "Không tìm thấy phiếu đăng ký cần cập nhật");
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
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

        public (bool Success, string Message) DeleteDangKyTour(string maDK)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                string? maTour = null;
                string? maKH = null;
                string? maLich = null;

                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var infoCmd = new SqlCommand("SELECT MaTour, MaKH, MaLich FROM DANGKY_TOUR WHERE MaDK = @MaDK", conn))
                {
                    infoCmd.Parameters.AddWithValue("@MaDK", maDK);
                    using var r = infoCmd.ExecuteReader();
                    if (!r.Read())
                        return (false, $"Không tìm thấy phiếu đăng ký [{maDK}] trong CSDL!");

                    maTour = r["MaTour"]?.ToString();
                    maKH = r["MaKH"]?.ToString();
                    maLich = r["MaLich"] == DBNull.Value ? null : r["MaLich"]?.ToString();
                }

                using var tran = conn.BeginTransaction();
                try
                {
                    string[] childDeletes =
                    {
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM DANHGIA_DICHVU WHERE MaDK = @MaDK",
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM PHIEU_THU WHERE MaDK = @MaDK",
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM PHANCONG_HDV WHERE MaDK = @MaDK",
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM DATPHONG_KS WHERE MaDK = @MaDK",
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM DATBAN_NH WHERE MaDK = @MaDK",
                        "SET QUOTED_IDENTIFIER ON; DELETE FROM DATXE_TOUR WHERE MaDK = @MaDK"
                    };

                    foreach (string sql in childDeletes)
                    {
                        using var cmd = new SqlCommand(sql, conn, tran);
                        cmd.Parameters.AddWithValue("@MaDK", maDK);
                        cmd.ExecuteNonQuery();
                    }

                    int rows;
                    using (var delDk = new SqlCommand("SET QUOTED_IDENTIFIER ON; DELETE FROM DANGKY_TOUR WHERE MaDK = @MaDK", conn, tran))
                    {
                        delDk.Parameters.AddWithValue("@MaDK", maDK);
                        rows = delDk.ExecuteNonQuery();
                    }

                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không thể xóa phiếu đăng ký [{maDK}]!");
                    }

                    if (!string.IsNullOrWhiteSpace(maLich))
                    {
                        string updLichSql = @"
                            UPDATE l
                            SET l.SoChoDaDat = ISNULL((
                                    SELECT SUM(SoLuongKhach)
                                    FROM DANGKY_TOUR
                                    WHERE MaLich = @MaLich AND ISNULL(TrangThai, N'') NOT IN (N'da_huy', N'Đã hủy')
                                ), 0),
                                l.TrangThai = CASE
                                    WHEN ISNULL((
                                        SELECT SUM(SoLuongKhach)
                                        FROM DANGKY_TOUR
                                        WHERE MaLich = @MaLich AND ISNULL(TrangThai, N'') NOT IN (N'da_huy', N'Đã hủy')
                                    ), 0) >= l.SoChoToiDa THEN N'Het_cho'
                                    ELSE N'Mo_ban'
                                END
                            FROM LICH_KHOI_HANH l
                            WHERE l.MaLich = @MaLich";
                        using var updLich = new SqlCommand(updLichSql, conn, tran);
                        updLich.Parameters.AddWithValue("@MaLich", maLich);
                        updLich.ExecuteNonQuery();
                    }

                    if (!string.IsNullOrWhiteSpace(maKH))
                    {
                        using var chkKh = new SqlCommand("SELECT COUNT(1) FROM DANGKY_TOUR WHERE MaKH = @MaKH", conn, tran);
                        chkKh.Parameters.AddWithValue("@MaKH", maKH);
                        int remain = Convert.ToInt32(chkKh.ExecuteScalar());
                        if (remain == 0)
                        {
                            using var delKh = new SqlCommand("DELETE FROM KHACHHANG WHERE MaKH = @MaKH", conn, tran);
                            delKh.Parameters.AddWithValue("@MaKH", maKH);
                            delKh.ExecuteNonQuery();
                        }
                    }

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                if (!string.IsNullOrWhiteSpace(maTour))
                {
                    SyncTourStatus(maTour, syncScript: false);
                }
                SyncDatabaseToSqlScript();
                return (true, $"Đã xóa hoàn toàn phiếu đăng ký [{maDK}] khỏi CSDL!");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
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
                string q = @"
                    SELECT h.MaHDV, h.HoTen, h.SoDienThoai, h.SoTheHDV, h.NgonNgu, h.KinhNghiemNam, h.ThuLaoNgay,
                           CASE
                               WHEN LOWER(ISNULL(h.TrangThai, N'')) LIKE N'%nghi%' THEN h.TrangThai
                               WHEN EXISTS (
                                   SELECT 1 FROM PHANCONG_HDV pc
                                   JOIN DANGKY_TOUR dk ON pc.MaDK = dk.MaDK
                                   WHERE pc.MaHDV = h.MaHDV
                                     AND ISNULL(dk.TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
                                     AND CAST(GETDATE() AS DATE) BETWEEN pc.NgayBatDau AND pc.NgayKetThuc
                               ) THEN N'dang_di_tour'
                               ELSE N'san_sang'
                           END AS TrangThaiLive
                    FROM HUONGDANVIEN h
                    ORDER BY h.MaHDV";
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
                        TrangThai = r["TrangThaiLive"].ToString() ?? "san_sang"
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddHuongDanVien(HuongDanVienModel hdv)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            if (string.IsNullOrWhiteSpace(hdv.MaHDV) || string.IsNullOrWhiteSpace(hdv.HoTen))
                return (false, "Mã HDV và Họ tên không được để trống!");
            if (hdv.KinhNghiemNam < 0) return (false, "Số năm kinh nghiệm phải >= 0!");
            if (hdv.ThuLaoNgay < 0) return (false, "Thù lao/ngày không được là số âm!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var chkId = new SqlCommand("SELECT COUNT(1) FROM HUONGDANVIEN WHERE LOWER(MaHDV) = LOWER(@Ma)", conn))
                {
                    chkId.Parameters.AddWithValue("@Ma", hdv.MaHDV.Trim());
                    if (Convert.ToInt32(chkId.ExecuteScalar()) > 0)
                        return (false, $"Mã hướng dẫn viên [{hdv.MaHDV}] đã tồn tại!");
                }

                using (var chkCard = new SqlCommand("SELECT COUNT(1) FROM HUONGDANVIEN WHERE LOWER(SoTheHDV) = LOWER(@SoThe)", conn))
                {
                    chkCard.Parameters.AddWithValue("@SoThe", hdv.SoTheHDV.Trim());
                    if (Convert.ToInt32(chkCard.ExecuteScalar()) > 0)
                        return (false, $"Số thẻ HDV [{hdv.SoTheHDV}] đã được cấp cho hướng dẫn viên khác!");
                }

                string sql = @"
                    INSERT INTO HUONGDANVIEN (MaHDV, HoTen, SoDienThoai, SoTheHDV, NgonNgu, KinhNghiemNam, ThuLaoNgay, TrangThai)
                    VALUES (@Ma, @HoTen, @Sdt, @SoThe, @NgonNgu, @KinhNghiem, @ThuLao, @TrangThai)";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", hdv.MaHDV.Trim());
                cmd.Parameters.AddWithValue("@HoTen", hdv.HoTen.Trim());
                cmd.Parameters.AddWithValue("@Sdt", hdv.SoDienThoai.Trim());
                cmd.Parameters.AddWithValue("@SoThe", hdv.SoTheHDV.Trim());
                cmd.Parameters.AddWithValue("@NgonNgu", string.IsNullOrWhiteSpace(hdv.NgonNgu) ? "Tiếng Việt" : hdv.NgonNgu.Trim());
                cmd.Parameters.AddWithValue("@KinhNghiem", hdv.KinhNghiemNam);
                cmd.Parameters.AddWithValue("@ThuLao", hdv.ThuLaoNgay);
                cmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(hdv.TrangThai) ? "san_sang" : hdv.TrangThai);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, $"Thêm mới hướng dẫn viên [{hdv.HoTen}] thành công!") : (false, "Không thể thêm hướng dẫn viên!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateHuongDanVien(HuongDanVienModel hdv)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            if (hdv.KinhNghiemNam < 0) return (false, "Số năm kinh nghiệm phải >= 0!");
            if (hdv.ThuLaoNgay < 0) return (false, "Thù lao/ngày không được là số âm!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var chkCard = new SqlCommand("SELECT COUNT(1) FROM HUONGDANVIEN WHERE LOWER(SoTheHDV) = LOWER(@SoThe) AND MaHDV <> @Ma", conn))
                {
                    chkCard.Parameters.AddWithValue("@SoThe", hdv.SoTheHDV.Trim());
                    chkCard.Parameters.AddWithValue("@Ma", hdv.MaHDV.Trim());
                    if (Convert.ToInt32(chkCard.ExecuteScalar()) > 0)
                        return (false, $"Số thẻ HDV [{hdv.SoTheHDV}] đã thuộc về hướng dẫn viên khác!");
                }

                string sql = @"
                    UPDATE HUONGDANVIEN
                    SET HoTen = @HoTen,
                        SoDienThoai = @Sdt,
                        SoTheHDV = @SoThe,
                        NgonNgu = @NgonNgu,
                        KinhNghiemNam = @KinhNghiem,
                        ThuLaoNgay = @ThuLao,
                        TrangThai = @TrangThai
                    WHERE MaHDV = @Ma";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", hdv.MaHDV.Trim());
                cmd.Parameters.AddWithValue("@HoTen", hdv.HoTen.Trim());
                cmd.Parameters.AddWithValue("@Sdt", hdv.SoDienThoai.Trim());
                cmd.Parameters.AddWithValue("@SoThe", hdv.SoTheHDV.Trim());
                cmd.Parameters.AddWithValue("@NgonNgu", string.IsNullOrWhiteSpace(hdv.NgonNgu) ? "Tiếng Việt" : hdv.NgonNgu.Trim());
                cmd.Parameters.AddWithValue("@KinhNghiem", hdv.KinhNghiemNam);
                cmd.Parameters.AddWithValue("@ThuLao", hdv.ThuLaoNgay);
                cmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(hdv.TrangThai) ? "san_sang" : hdv.TrangThai);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, $"Cập nhật thông tin HDV [{hdv.HoTen}] thành công!") : (false, "Không tìm thấy hướng dẫn viên cần cập nhật!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) DeleteHuongDanVien(string maHDV)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var chkPc = new SqlCommand("SELECT COUNT(1) FROM PHANCONG_HDV WHERE MaHDV = @Ma", conn))
                {
                    chkPc.Parameters.AddWithValue("@Ma", maHDV);
                    int pcCount = Convert.ToInt32(chkPc.ExecuteScalar());
                    if (pcCount > 0)
                        return (false, $"HDV [{maHDV}] đang có {pcCount} lịch phân công dẫn đoàn. Vui lòng xóa lịch phân công trước hoặc chuyển sang 'Nghỉ phép'!");
                }

                using var tran = conn.BeginTransaction();
                try
                {
                    using (var clrTour = new SqlCommand("UPDATE TOUR SET MaHDVMacDinh = NULL WHERE MaHDVMacDinh = @Ma", conn, tran))
                    {
                        clrTour.Parameters.AddWithValue("@Ma", maHDV);
                        clrTour.ExecuteNonQuery();
                    }

                    int rows;
                    using (var delCmd = new SqlCommand("DELETE FROM HUONGDANVIEN WHERE MaHDV = @Ma", conn, tran))
                    {
                        delCmd.Parameters.AddWithValue("@Ma", maHDV);
                        rows = delCmd.ExecuteNonQuery();
                    }

                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không tìm thấy hướng dẫn viên [{maHDV}] cần xóa!");
                    }
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                SyncDatabaseToSqlScript();
                return (true, $"Đã xóa hướng dẫn viên [{maHDV}] khỏi hệ thống!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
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
                    ORDER BY pc.NgayBatDau DESC, pc.MaDK, pc.MaPhanCong";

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

        private static (bool Allowed, string Message) ValidateHdvRoleForBooking(SqlConnection conn, PhanCongHdvModel pc, string? excludeMaPC = null)
        {
            // Mỗi đoàn tối đa 1 Trưởng đoàn; cho phép phân công thêm 1 hoặc nhiều HDV khác với vai trò Thuyết minh viên!
            if (pc.VaiTroDisplay == "Trưởng đoàn")
            {
                string sqlLeader = @"
                    SELECT TOP 1 h.HoTen
                    FROM PHANCONG_HDV pc
                    JOIN HUONGDANVIEN h ON pc.MaHDV = h.MaHDV
                    WHERE pc.MaDK = @MaDK
                      AND (@ExcludeMaPC IS NULL OR pc.MaPhanCong <> @ExcludeMaPC)
                      AND LOWER(ISNULL(pc.VaiTro, N'')) NOT LIKE N'%thuy%'";
                using var cmd = new SqlCommand(sqlLeader, conn);
                cmd.Parameters.AddWithValue("@MaDK", pc.MaDK);
                cmd.Parameters.AddWithValue("@ExcludeMaPC", (object?)excludeMaPC ?? DBNull.Value);
                object? leader = cmd.ExecuteScalar();
                if (leader != null && leader != DBNull.Value)
                {
                    return (false, $"Đoàn [{pc.MaDK}] đã có Trưởng đoàn ({leader}). Vui lòng chọn vai trò 'Thuyết minh viên' khi phân công thêm HDV thứ 2 cho đoàn này!");
                }
            }
            return (true, "OK");
        }

        public (bool Success, string Message) AddPhanCongHdv(PhanCongHdvModel pc)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            if (pc.ThuLaoDuKien < 0) return (false, "Thù lao hướng dẫn viên không được là số âm!");
            if (pc.NgayKetThuc.Date < pc.NgayBatDau.Date) return (false, "Ngày kết thúc phân công phải sau hoặc bằng ngày bắt đầu!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, pc.MaDK, allowIfCancellingService: false);
                if (!bkOk) return (false, bkMsg);

                using (var hdvCmd = new SqlCommand("SELECT ISNULL(TrangThai, N'san_sang') FROM HUONGDANVIEN WHERE MaHDV = @MaHDV", conn))
                {
                    hdvCmd.Parameters.AddWithValue("@MaHDV", pc.MaHDV);
                    string hdvSt = (hdvCmd.ExecuteScalar()?.ToString() ?? "").ToLower();
                    if (hdvSt.Contains("nghi"))
                        return (false, $"Hướng dẫn viên [{pc.MaHDV}] đang tạm nghỉ phép, không thể phân công dẫn đoàn!");
                }

                var (roleOk, roleMsg) = ValidateHdvRoleForBooking(conn, pc, excludeMaPC: null);
                if (!roleOk) return (false, roleMsg);

                string sql = @"
                    INSERT INTO PHANCONG_HDV (MaPhanCong, MaDK, MaHDV, NgayBatDau, NgayKetThuc, VaiTro, ThuLaoDuKien, GhiChu)
                    VALUES (@MaPC, @MaDK, @MaHDV, @NgayBD, @NgayKT, @VaiTro, @ThuLao, @GhiChu)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaPC", pc.MaPhanCong);
                cmd.Parameters.AddWithValue("@MaDK", pc.MaDK);
                cmd.Parameters.AddWithValue("@MaHDV", pc.MaHDV);
                cmd.Parameters.AddWithValue("@NgayBD", pc.NgayBatDau.Date);
                cmd.Parameters.AddWithValue("@NgayKT", pc.NgayKetThuc.Date);
                cmd.Parameters.AddWithValue("@VaiTro", pc.VaiTroDisplay);
                cmd.Parameters.AddWithValue("@ThuLao", pc.ThuLaoDuKien);
                cmd.Parameters.AddWithValue("@GhiChu", pc.GhiChu);

                cmd.ExecuteNonQuery();
                SyncDatabaseToSqlScript();
                return (true, $"Phân công [{pc.TenHDV}] ({pc.VaiTroDisplay}) cho đoàn [{pc.MaDK}] thành công!");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        public (bool Success, string Message) UpdatePhanCongHdv(PhanCongHdvModel pc)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            if (pc.ThuLaoDuKien < 0) return (false, "Thù lao hướng dẫn viên không được là số âm!");
            if (pc.NgayKetThuc.Date < pc.NgayBatDau.Date) return (false, "Ngày kết thúc phân công phải sau hoặc bằng ngày bắt đầu!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, pc.MaDK, allowIfCancellingService: false);
                if (!bkOk) return (false, bkMsg);

                using (var hdvCmd = new SqlCommand("SELECT ISNULL(TrangThai, N'san_sang') FROM HUONGDANVIEN WHERE MaHDV = @MaHDV", conn))
                {
                    hdvCmd.Parameters.AddWithValue("@MaHDV", pc.MaHDV);
                    string hdvSt = (hdvCmd.ExecuteScalar()?.ToString() ?? "").ToLower();
                    if (hdvSt.Contains("nghi"))
                        return (false, $"Hướng dẫn viên [{pc.MaHDV}] đang tạm nghỉ phép, không thể phân công dẫn đoàn!");
                }

                var (roleOk, roleMsg) = ValidateHdvRoleForBooking(conn, pc, excludeMaPC: pc.MaPhanCong);
                if (!roleOk) return (false, roleMsg);

                string sql = @"
                    UPDATE PHANCONG_HDV
                    SET MaDK = @MaDK,
                        MaHDV = @MaHDV,
                        NgayBatDau = @NgayBD,
                        NgayKetThuc = @NgayKT,
                        VaiTro = @VaiTro,
                        ThuLaoDuKien = @ThuLao,
                        GhiChu = @GhiChu
                    WHERE MaPhanCong = @MaPC";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaPC", pc.MaPhanCong);
                cmd.Parameters.AddWithValue("@MaDK", pc.MaDK);
                cmd.Parameters.AddWithValue("@MaHDV", pc.MaHDV);
                cmd.Parameters.AddWithValue("@NgayBD", pc.NgayBatDau.Date);
                cmd.Parameters.AddWithValue("@NgayKT", pc.NgayKetThuc.Date);
                cmd.Parameters.AddWithValue("@VaiTro", pc.VaiTroDisplay);
                cmd.Parameters.AddWithValue("@ThuLao", pc.ThuLaoDuKien);
                cmd.Parameters.AddWithValue("@GhiChu", pc.GhiChu);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, $"Cập nhật phân công [{pc.MaPhanCong}] thành công!") : (false, "Không tìm thấy mã phân công cần cập nhật!");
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
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted;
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
                string q = "SELECT MaKS, TenKS, DiaChi, SoDienThoai, HangSao, GiaPhongDon, GiaPhongDoi, GiaPhongVIP FROM KHACHSAN ORDER BY HangSao DESC, MaKS ASC";
                using (var cmd = new SqlCommand(q, conn))
                using (var r = cmd.ExecuteReader())
                {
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

                // Nạp danh sách hạng phòng riêng theo từng khách sạn / resort từ bảng LOAIPHONG_KS
                var roomByHotel = new Dictionary<string, List<LoaiPhongKsModel>>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    string qRooms = @"
                        SELECT MaLoaiPhong, MaKS, TenLoaiPhong, GiaDem, ISNULL(GhiChu, N'') AS GhiChu, ISNULL(ThuTu, 1) AS ThuTu
                        FROM LOAIPHONG_KS
                        ORDER BY MaKS ASC, ThuTu ASC, GiaDem ASC";
                    using var cmdRooms = new SqlCommand(qRooms, conn);
                    using var rRooms = cmdRooms.ExecuteReader();
                    while (rRooms.Read())
                    {
                        var room = new LoaiPhongKsModel
                        {
                            MaLoaiPhong = rRooms["MaLoaiPhong"].ToString() ?? "",
                            MaKS = rRooms["MaKS"].ToString() ?? "",
                            TenLoaiPhong = rRooms["TenLoaiPhong"].ToString() ?? "",
                            GiaDem = Convert.ToDecimal(rRooms["GiaDem"]),
                            GhiChu = rRooms["GhiChu"]?.ToString() ?? "",
                            ThuTu = Convert.ToInt32(rRooms["ThuTu"])
                        };
                        if (!roomByHotel.TryGetValue(room.MaKS, out var rooms))
                        {
                            rooms = new List<LoaiPhongKsModel>();
                            roomByHotel[room.MaKS] = rooms;
                        }
                        rooms.Add(room);
                    }
                }
                catch (Exception exRooms)
                {
                    System.Diagnostics.Debug.WriteLine($"Lỗi đọc LOAIPHONG_KS: {exRooms.Message}");
                }

                foreach (var ks in list)
                {
                    if (roomByHotel.TryGetValue(ks.MaKS, out var rooms) && rooms.Count > 0)
                    {
                        ks.DanhSachLoaiPhong = rooms;
                    }
                    else
                    {
                        ks.DanhSachLoaiPhong = new List<LoaiPhongKsModel>
                        {
                            new() { MaKS = ks.MaKS, TenLoaiPhong = "Đơn Standard", GiaDem = ks.GiaPhongDon, ThuTu = 1 },
                            new() { MaKS = ks.MaKS, TenLoaiPhong = "Đôi Standard", GiaDem = ks.GiaPhongDoi, ThuTu = 2 },
                            new() { MaKS = ks.MaKS, TenLoaiPhong = "Phòng VIP", GiaDem = ks.GiaPhongVIP, ThuTu = 3 }
                        };
                    }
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
            if (dp.DonGia < 0) return (false, "Đơn giá phòng không được là số âm!");
            if (dp.SoLuongPhong <= 0) return (false, "Số lượng phòng phải lớn hơn 0!");
            if (dp.NgayTra.Date <= dp.NgayNhan.Date) return (false, "Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm!");
            int actualNights = (dp.NgayTra.Date - dp.NgayNhan.Date).Days;
            if (dp.SoDem != actualNights) return (false, $"Số đêm lưu trú ({dp.SoDem}) phải khớp với khoảng Ngày nhận → Ngày trả ({actualNights} đêm)!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, dp.MaDK, allowIfCancellingService: dp.TrangThaiDisplay == "Đã hủy");
                if (!bkOk) return (false, bkMsg);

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
                SyncDatabaseToSqlScript();
                return (true, "Đặt phòng khách sạn thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDatPhongKs(DatPhongKsModel dp)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            if (dp.DonGia < 0) return (false, "Đơn giá phòng không được là số âm!");
            if (dp.SoLuongPhong <= 0) return (false, "Số lượng phòng phải lớn hơn 0!");
            if (dp.NgayTra.Date <= dp.NgayNhan.Date) return (false, "Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm!");
            int actualNights = (dp.NgayTra.Date - dp.NgayNhan.Date).Days;
            if (dp.SoDem != actualNights) return (false, $"Số đêm lưu trú ({dp.SoDem}) phải khớp với khoảng Ngày nhận → Ngày trả ({actualNights} đêm)!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, dp.MaDK, allowIfCancellingService: dp.TrangThaiDisplay == "Đã hủy");
                if (!bkOk) return (false, bkMsg);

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
                if (rows > 0) SyncDatabaseToSqlScript();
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
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted;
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
            if (db.DonGiaSuat < 0) return (false, "Đơn giá suất ăn không được là số âm!");
            if (db.SoLuongBan <= 0 || db.SoSuatAn <= 0) return (false, "Số bàn và số suất ăn phải lớn hơn 0!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, db.MaDK, allowIfCancellingService: db.TrangThaiDisplay == "Đã hủy");
                if (!bkOk) return (false, bkMsg);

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
                SyncDatabaseToSqlScript();
                return (true, "Đặt bàn & suất ăn nhà hàng thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDatBanNh(DatBanNhModel db)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            if (db.DonGiaSuat < 0) return (false, "Đơn giá suất ăn không được là số âm!");
            if (db.SoLuongBan <= 0 || db.SoSuatAn <= 0) return (false, "Số bàn và số suất ăn phải lớn hơn 0!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                var (bkOk, bkMsg) = ValidateActiveBookingForService(conn, db.MaDK, allowIfCancellingService: db.TrangThaiDisplay == "Đã hủy");
                if (!bkOk) return (false, bkMsg);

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
                if (rows > 0) SyncDatabaseToSqlScript();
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
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted;
            }
            catch { return false; }
        }

        // =========================================================================
        // 5b. NGHIỆP VỤ THUÊ XE DU LỊCH & ĐỐI TÁC NHÀ XE (DOITAC_XE, DATXE_TOUR)
        // =========================================================================
        public List<DoiTacXeModel> GetAllDoiTacXe()
        {
            var list = new List<DoiTacXeModel>();
            if (!TestConnection()) return list;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = "SELECT MaNhaXe, TenNhaXe, ISNULL(SoDienThoai, '') AS SoDienThoai, ISNULL(DiaChi, N'') AS DiaChi, LoaiXe, ISNULL(BienSoXe, '') AS BienSoXe, SoChoNgoi, ISNULL(GiaThueNgay, 0) AS GiaThueNgay FROM DOITAC_XE ORDER BY MaNhaXe";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DoiTacXeModel
                    {
                        MaNhaXe = r["MaNhaXe"].ToString() ?? "",
                        TenNhaXe = r["TenNhaXe"].ToString() ?? "",
                        SoDienThoai = r["SoDienThoai"].ToString() ?? "",
                        DiaChi = r["DiaChi"].ToString() ?? "",
                        LoaiXe = r["LoaiXe"].ToString() ?? "",
                        BienSoXe = r["BienSoXe"].ToString() ?? "",
                        SoChoNgoi = Convert.ToInt32(r["SoChoNgoi"]),
                        GiaThueNgay = Convert.ToDecimal(r["GiaThueNgay"])
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddDoiTacXe(DoiTacXeModel xe)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    INSERT INTO DOITAC_XE (MaNhaXe, TenNhaXe, SoDienThoai, DiaChi, LoaiXe, BienSoXe, SoChoNgoi, GiaThueNgay)
                    VALUES (@Ma, @Ten, @Sdt, @DiaChi, @LoaiXe, @BienSo, @SoCho, @Gia)";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", xe.MaNhaXe);
                cmd.Parameters.AddWithValue("@Ten", xe.TenNhaXe);
                cmd.Parameters.AddWithValue("@Sdt", string.IsNullOrWhiteSpace(xe.SoDienThoai) ? DBNull.Value : xe.SoDienThoai.Trim());
                cmd.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(xe.DiaChi) ? "Tỉnh Bạc Liêu" : xe.DiaChi.Trim());
                cmd.Parameters.AddWithValue("@LoaiXe", xe.LoaiXe);
                cmd.Parameters.AddWithValue("@BienSo", string.IsNullOrWhiteSpace(xe.BienSoXe) ? DBNull.Value : xe.BienSoXe.Trim());
                cmd.Parameters.AddWithValue("@SoCho", xe.SoChoNgoi);
                cmd.Parameters.AddWithValue("@Gia", xe.GiaThueNgay);
                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, "Thêm nhà xe đối tác thành công!") : (false, "Không thể thêm nhà xe đối tác!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDoiTacXe(DoiTacXeModel xe)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    UPDATE DOITAC_XE
                    SET TenNhaXe = @Ten,
                        SoDienThoai = @Sdt,
                        DiaChi = @DiaChi,
                        LoaiXe = @LoaiXe,
                        BienSoXe = @BienSo,
                        SoChoNgoi = @SoCho,
                        GiaThueNgay = @Gia
                    WHERE MaNhaXe = @Ma";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", xe.MaNhaXe);
                cmd.Parameters.AddWithValue("@Ten", xe.TenNhaXe);
                cmd.Parameters.AddWithValue("@Sdt", string.IsNullOrWhiteSpace(xe.SoDienThoai) ? DBNull.Value : xe.SoDienThoai.Trim());
                cmd.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(xe.DiaChi) ? "Tỉnh Bạc Liêu" : xe.DiaChi.Trim());
                cmd.Parameters.AddWithValue("@LoaiXe", xe.LoaiXe);
                cmd.Parameters.AddWithValue("@BienSo", string.IsNullOrWhiteSpace(xe.BienSoXe) ? DBNull.Value : xe.BienSoXe.Trim());
                cmd.Parameters.AddWithValue("@SoCho", xe.SoChoNgoi);
                cmd.Parameters.AddWithValue("@Gia", xe.GiaThueNgay);
                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, "Cập nhật thông tin nhà xe thành công!") : (false, "Không tìm thấy mã nhà xe cần cập nhật!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) DeleteDoiTacXe(string maNhaXe)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using (var chk = new SqlCommand("SELECT COUNT(1) FROM DATXE_TOUR WHERE MaNhaXe = @Ma", conn))
                {
                    chk.Parameters.AddWithValue("@Ma", maNhaXe);
                    int cnt = Convert.ToInt32(chk.ExecuteScalar());
                    if (cnt > 0)
                        return (false, $"Nhà xe [{maNhaXe}] đang có {cnt} phiếu thuê xe trong CSDL. Vui lòng xóa phiếu thuê trước!");
                }
                using var cmd = new SqlCommand("DELETE FROM DOITAC_XE WHERE MaNhaXe = @Ma", conn);
                cmd.Parameters.AddWithValue("@Ma", maNhaXe);
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted ? (true, "Đã xóa nhà xe đối tác!") : (false, "Không tìm thấy nhà xe cần xóa!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public List<DatXeTourModel> GetAllDatXeTour()
        {
            var list = new List<DatXeTourModel>();
            if (!TestConnection()) return list;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string q = @"
                    SELECT dx.MaDatXe, dx.MaDK, ISNULL(dk.TenDoan, kh.HoTen) AS TenDoan, dk.SoLuongKhach,
                           dx.MaNhaXe, xe.TenNhaXe, xe.LoaiXe, ISNULL(xe.BienSoXe, '') AS BienSoXe, xe.SoChoNgoi,
                           dx.NgayDon, dx.NgayTra, ISNULL(dx.SoLuongXe, 1) AS SoLuongXe, dx.DonGia,
                           ISNULL(dx.TrangThai, N'Đã xác nhận') AS TrangThai
                    FROM DATXE_TOUR dx
                    JOIN DANGKY_TOUR dk ON dx.MaDK = dk.MaDK
                    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                    JOIN DOITAC_XE xe ON dx.MaNhaXe = xe.MaNhaXe
                    ORDER BY dx.NgayDon DESC, dx.MaDatXe DESC";
                using var cmd = new SqlCommand(q, conn);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new DatXeTourModel
                    {
                        MaDatXe = r["MaDatXe"].ToString() ?? "",
                        MaDK = r["MaDK"].ToString() ?? "",
                        TenDoan = r["TenDoan"].ToString() ?? "",
                        SoLuongKhach = Convert.ToInt32(r["SoLuongKhach"]),
                        MaNhaXe = r["MaNhaXe"].ToString() ?? "",
                        TenNhaXe = r["TenNhaXe"].ToString() ?? "",
                        LoaiXe = r["LoaiXe"].ToString() ?? "",
                        BienSoXe = r["BienSoXe"].ToString() ?? "",
                        SoChoNgoi = Convert.ToInt32(r["SoChoNgoi"]),
                        NgayDon = Convert.ToDateTime(r["NgayDon"]),
                        NgayTra = Convert.ToDateTime(r["NgayTra"]),
                        SoLuongXe = Convert.ToInt32(r["SoLuongXe"]),
                        DonGia = Convert.ToDecimal(r["DonGia"]),
                        TrangThai = r["TrangThai"].ToString() ?? "Đã xác nhận"
                    });
                }
            }
            catch { }
            return list;
        }

        public (bool Success, string Message) AddDatXeTour(DatXeTourModel dx)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    INSERT INTO DATXE_TOUR (MaDatXe, MaDK, MaNhaXe, NgayDon, NgayTra, SoLuongXe, DonGia, TrangThai)
                    VALUES (@Ma, @MaDK, @MaXe, @NgayDon, @NgayTra, @SoLuongXe, @DonGia, @TrangThai)";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", dx.MaDatXe);
                cmd.Parameters.AddWithValue("@MaDK", dx.MaDK);
                cmd.Parameters.AddWithValue("@MaXe", dx.MaNhaXe);
                cmd.Parameters.AddWithValue("@NgayDon", dx.NgayDon.Date);
                cmd.Parameters.AddWithValue("@NgayTra", dx.NgayTra.Date);
                cmd.Parameters.AddWithValue("@SoLuongXe", dx.SoLuongXe);
                cmd.Parameters.AddWithValue("@DonGia", dx.DonGia);
                cmd.Parameters.AddWithValue("@TrangThai", dx.TrangThaiDisplay);
                cmd.ExecuteNonQuery();
                SyncDatabaseToSqlScript();
                return (true, "Đặt xe vận chuyển cho đoàn thành công!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateDatXeTour(DatXeTourModel dx)
        {
            if (!TestConnection()) return (false, "Mất kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SET QUOTED_IDENTIFIER ON;
                    UPDATE DATXE_TOUR
                    SET MaDK = @MaDK,
                        MaNhaXe = @MaXe,
                        NgayDon = @NgayDon,
                        NgayTra = @NgayTra,
                        SoLuongXe = @SoLuongXe,
                        DonGia = @DonGia,
                        TrangThai = @TrangThai
                    WHERE MaDatXe = @Ma";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", dx.MaDatXe);
                cmd.Parameters.AddWithValue("@MaDK", dx.MaDK);
                cmd.Parameters.AddWithValue("@MaXe", dx.MaNhaXe);
                cmd.Parameters.AddWithValue("@NgayDon", dx.NgayDon.Date);
                cmd.Parameters.AddWithValue("@NgayTra", dx.NgayTra.Date);
                cmd.Parameters.AddWithValue("@SoLuongXe", dx.SoLuongXe);
                cmd.Parameters.AddWithValue("@DonGia", dx.DonGia);
                cmd.Parameters.AddWithValue("@TrangThai", dx.TrangThaiDisplay);
                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, "Cập nhật phiếu thuê xe thành công!") : (false, "Không tìm thấy mã đặt xe cần cập nhật!");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteDatXeTour(string maDatXe)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = "SET QUOTED_IDENTIFIER ON; DELETE FROM DATXE_TOUR WHERE MaDatXe = @Ma";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", maDatXe);
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted;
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
                string q = "SELECT MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe, ISNULL(HinhAnh, N'') AS HinhAnh FROM DIADIEM_THAMQUAN ORDER BY MaDiaDiem";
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
                        ChuDe = r["ChuDe"]?.ToString() ?? "",
                        HinhAnh = r["HinhAnh"]?.ToString() ?? ""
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
                    INSERT INTO DIADIEM_THAMQUAN (MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe, HinhAnh)
                    VALUES (@MaDD, @TenDD, @DiaChi, @MoTa, @GiaVe, @ChuDe, @HinhAnh)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDD", dd.MaDiaDiem);
                cmd.Parameters.AddWithValue("@TenDD", dd.TenDiaDiem);
                cmd.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(dd.DiaChi) ? "Tỉnh Bạc Liêu" : dd.DiaChi);
                cmd.Parameters.AddWithValue("@MoTa", dd.MoTa);
                cmd.Parameters.AddWithValue("@GiaVe", dd.GiaVe);
                cmd.Parameters.AddWithValue("@ChuDe", dd.ChuDe);
                cmd.Parameters.AddWithValue("@HinhAnh", string.IsNullOrWhiteSpace(dd.HinhAnh) ? DBNull.Value : dd.HinhAnh.Trim());

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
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
                        ChuDe = @ChuDe,
                        HinhAnh = @HinhAnh
                    WHERE MaDiaDiem = @MaDD";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaDD", dd.MaDiaDiem);
                cmd.Parameters.AddWithValue("@TenDD", dd.TenDiaDiem);
                cmd.Parameters.AddWithValue("@MoTa", dd.MoTa);
                cmd.Parameters.AddWithValue("@GiaVe", dd.GiaVe);
                cmd.Parameters.AddWithValue("@ChuDe", dd.ChuDe);
                cmd.Parameters.AddWithValue("@HinhAnh", string.IsNullOrWhiteSpace(dd.HinhAnh) ? DBNull.Value : dd.HinhAnh.Trim());

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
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
                bool deletedDd = cmd.ExecuteNonQuery() > 0;
                if (deletedDd) SyncDatabaseToSqlScript();
                return deletedDd ? (true, "Đã xóa địa điểm tham quan!") : (false, "Không tìm thấy địa điểm cần xóa");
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
                    SELECT td.MaTour, td.MaDiaDiem, dd.TenDiaDiem, td.ThuTuThamQuan, dd.GiaVe,
                           ISNULL(dd.MoTa, N'') AS MoTa, ISNULL(dd.HinhAnh, N'') AS HinhAnh, td.GhiChu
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
                        MoTa = r["MoTa"]?.ToString() ?? "",
                        HinhAnh = r["HinhAnh"]?.ToString() ?? "",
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
                SyncDatabaseToSqlScript();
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
                bool deleted = cmd.ExecuteNonQuery() > 0;
                if (deleted) SyncDatabaseToSqlScript();
                return deleted;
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
                        MuaDuLich = HasColumn(r, "MuaDuLich") ? (r["MuaDuLich"]?.ToString() ?? "Quanh năm") : "Quanh năm",
                        TrangThaiTour = r["TrangThaiTour"]?.ToString() ?? "",
                        NgayKhoiHanh = Convert.ToDateTime(r["NgayKhoiHanh"]),
                        NgayKetThuc = Convert.ToDateTime(r["NgayKetThuc"]),
                        SoLuongKhach = Convert.ToInt32(r["SoLuongKhach"]),
                        DonGiaVe = HasColumn(r, "DonGiaVe") ? Convert.ToDecimal(r["DonGiaVe"]) : 0m,
                        PhuongThucThanhToan = HasColumn(r, "PhuongThucThanhToan") ? (r["PhuongThucThanhToan"]?.ToString() ?? "Chuyển khoản") : "Chuyển khoản",
                        LoaiPhuongTien = HasColumn(r, "LoaiPhuongTien") ? (r["LoaiPhuongTien"]?.ToString() ?? "") : "",
                        NguoiTao = HasColumn(r, "NguoiTao") ? (r["NguoiTao"]?.ToString() ?? "") : "",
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

        private static bool HasColumn(SqlDataReader reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public List<ChiTietChiPhiDichVuItem> GetChiTietChiPhiDoan(string maDK, string maTour, int soLuongKhach)
        {
            var items = new List<ChiTietChiPhiDichVuItem>();
            if (string.IsNullOrWhiteSpace(maDK) || !TestConnection()) return items;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                AppendChiTietChiPhiForBooking(conn, items, maDK, maTour, soLuongKhach, tenDoan: null, tenTour: null);
                decimal totalCost = items.Sum(x => x.ThanhTien);
                foreach (var it in items)
                {
                    it.TyTrongChiPhi = totalCost > 0 ? (double)(it.ThanhTien / totalCost * 100m) : 0d;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetChiTietChiPhiDoan: {ex.Message}");
            }

            return items;
        }

        /// <summary>
        /// Lấy toàn bộ bảng kê chi tiết từng khoản phí vận hành (KS, NH, HDV, Xe, Vé thắng cảnh)
        /// cho danh sách đoàn đang hiển thị trên Báo biểu (tự động đối soát 100% với ChiPhiVeThamQuanSnapshot).
        /// </summary>
        public List<ChiTietChiPhiDichVuItem> GetBangKeChiTietChiPhiTheoDanhSachDoan(IEnumerable<BaoCaoLoiNhuanModel> bookings)
        {
            var items = new List<ChiTietChiPhiDichVuItem>();
            var list = bookings?.ToList() ?? new List<BaoCaoLoiNhuanModel>();
            if (list.Count == 0 || !TestConnection()) return items;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                foreach (var b in list)
                {
                    AppendChiTietChiPhiForBooking(conn, items, b.MaDK, b.MaTour, b.SoLuongKhach, b.TenDoan, b.TenTour);
                }

                decimal grandTotalCost = items.Sum(x => x.ThanhTien);
                foreach (var it in items)
                {
                    it.TyTrongChiPhi = grandTotalCost > 0 ? (double)(it.ThanhTien / grandTotalCost * 100m) : 0d;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetBangKeChiTietChiPhiTheoDanhSachDoan: {ex.Message}");
            }

            return items;
        }

        private static void AppendChiTietChiPhiForBooking(
            SqlConnection conn,
            List<ChiTietChiPhiDichVuItem> items,
            string maDK,
            string maTour,
            int soLuongKhach,
            string? tenDoan,
            string? tenTour)
        {
            // 0. Đọc thông tin phiếu Đăng ký Tour trước để kiểm tra trạng thái hủy, xe và snapshot vé
            bool isBookingCancelled = false;
            string loaiXe = "Xe du lịch (16 chỗ)";
            decimal chiPhiXe = 0m;
            decimal? snapshotVe = null;
            DateTime ngayKH = DateTime.Today;
            DateTime ngayKT = DateTime.Today;
            int soKhachThuc = soLuongKhach;
            string resolvedTenDoan = tenDoan ?? "";
            string resolvedTenTour = tenTour ?? "";
            string resolvedMaTour = maTour ?? "";

            string qBooking = @"
                SELECT dk.MaDK, dk.MaTour,
                       ISNULL(dk.TenDoan, ISNULL(kh.TenDoan, kh.HoTen)) AS TenDoan,
                       t.TenTour,
                       ISNULL(dk.TrangThai, N'') AS TrangThai,
                       ISNULL(dk.LoaiPhuongTien, N'Xe du lịch (16 chỗ)') AS LoaiPhuongTien,
                       ISNULL(dk.ChiPhiPhuongTien, 0) AS ChiPhiPhuongTien,
                       dk.ChiPhiVeThamQuanSnapshot,
                       dk.NgayKhoiHanh, dk.NgayKetThuc, dk.SoLuongKhach
                FROM DANGKY_TOUR dk
                JOIN TOUR t ON dk.MaTour = t.MaTour
                JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
                WHERE dk.MaDK = @MaDK";
            using (var cmd = new SqlCommand(qBooking, conn))
            {
                cmd.Parameters.AddWithValue("@MaDK", maDK);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    string stDk = r["TrangThai"]?.ToString() ?? "";
                    isBookingCancelled = stDk.Equals("Đã hủy", StringComparison.OrdinalIgnoreCase)
                                      || stDk.Equals("da_huy", StringComparison.OrdinalIgnoreCase);
                    loaiXe = r["LoaiPhuongTien"]?.ToString() ?? "Xe du lịch (16 chỗ)";
                    chiPhiXe = Convert.ToDecimal(r["ChiPhiPhuongTien"]);
                    snapshotVe = r["ChiPhiVeThamQuanSnapshot"] == DBNull.Value
                        ? null
                        : Convert.ToDecimal(r["ChiPhiVeThamQuanSnapshot"]);
                    ngayKH = Convert.ToDateTime(r["NgayKhoiHanh"]);
                    ngayKT = Convert.ToDateTime(r["NgayKetThuc"]);
                    soKhachThuc = Convert.ToInt32(r["SoLuongKhach"]);
                    if (string.IsNullOrWhiteSpace(resolvedTenDoan)) resolvedTenDoan = r["TenDoan"]?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(resolvedTenTour)) resolvedTenTour = r["TenTour"]?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(resolvedMaTour)) resolvedMaTour = r["MaTour"]?.ToString() ?? "";
                }
            }

            int soNgayTour = Math.Max(1, (ngayKT.Date - ngayKH.Date).Days + 1);

            // 1. Khách sạn
            string qKs = @"
                SELECT dp.MaDatPhong, ks.TenKS, ISNULL(ks.HangSao, 3) AS HangSao, ISNULL(ks.DiaChi, N'') AS DiaChi,
                       dp.LoaiPhong, dp.SoLuongPhong, dp.SoDem,
                       dp.NgayNhan, dp.NgayTra, dp.DonGia, dp.TongChiPhi, ISNULL(dp.TrangThai, N'Đã xác nhận') AS TrangThai
                FROM DATPHONG_KS dp
                JOIN KHACHSAN ks ON dp.MaKS = ks.MaKS
                WHERE dp.MaDK = @MaDK
                ORDER BY dp.NgayNhan ASC, dp.MaDatPhong ASC";
            using (var cmd = new SqlCommand(qKs, conn))
            {
                cmd.Parameters.AddWithValue("@MaDK", maDK);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    string status = isBookingCancelled
                        ? "Đã hủy"
                        : ServiceStatusHelper.ToConfirmOrCancelDisplay(r["TrangThai"]?.ToString());
                    int soPhong = Convert.ToInt32(r["SoLuongPhong"]);
                    int soDem = Convert.ToInt32(r["SoDem"]);
                    decimal donGia = Convert.ToDecimal(r["DonGia"]);
                    decimal tongCp = Convert.ToDecimal(r["TongChiPhi"]);
                    DateTime nhan = Convert.ToDateTime(r["NgayNhan"]);
                    DateTime tra = Convert.ToDateTime(r["NgayTra"]);
                    int hangSao = Convert.ToInt32(r["HangSao"]);
                    string diaChi = r["DiaChi"]?.ToString() ?? "";

                    items.Add(new ChiTietChiPhiDichVuItem
                    {
                        MaDK = maDK,
                        TenDoan = resolvedTenDoan,
                        MaTour = resolvedMaTour,
                        TenTour = resolvedTenTour,
                        NgayKhoiHanh = ngayKH,
                        NhomDichVu = "Khách sạn",
                        MaThamChieu = r["MaDatPhong"].ToString() ?? "",
                        TenDichVu = $"{r["TenKS"]} ({hangSao}★) — {r["LoaiPhong"]}",
                        ThoiGianThucHien = $"{nhan:dd/MM/yyyy} → {tra:dd/MM/yyyy}",
                        SoLuongQuyCach = $"{soPhong} phòng × {soDem} đêm",
                        DonGia = donGia,
                        DonViTinh = "phòng/đêm",
                        ChiTiet = $"{soPhong} phòng × {soDem} đêm × {donGia:#,##0} đ ({nhan:dd/MM}–{tra:dd/MM})",
                        TrangThai = status,
                        ThanhTien = status == "Đã hủy" ? 0m : tongCp,
                        GhiChu = isBookingCancelled ? "Hủy theo phiếu ĐK" : diaChi
                    });
                }
            }

            // 2. Nhà hàng
            string qNh = @"
                SELECT db.MaDatBan, nh.TenNH, ISNULL(nh.DacSan, N'') AS DacSan,
                       ISNULL(db.BuaAn, N'Trưa') AS BuaAn, db.SoLuongBan, db.SoSuatAn,
                       db.NgayAn, db.DonGiaSuat, db.TongChiPhi, ISNULL(db.TrangThai, N'Đã xác nhận') AS TrangThai
                FROM DATBAN_NH db
                JOIN NHAHANG nh ON db.MaNH = nh.MaNH
                WHERE db.MaDK = @MaDK
                ORDER BY db.NgayAn ASC, db.MaDatBan ASC";
            using (var cmd = new SqlCommand(qNh, conn))
            {
                cmd.Parameters.AddWithValue("@MaDK", maDK);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    string status = isBookingCancelled
                        ? "Đã hủy"
                        : ServiceStatusHelper.ToConfirmOrCancelDisplay(r["TrangThai"]?.ToString());
                    int soBan = Convert.ToInt32(r["SoLuongBan"]);
                    int soSuat = Convert.ToInt32(r["SoSuatAn"]);
                    decimal donGiaSuat = Convert.ToDecimal(r["DonGiaSuat"]);
                    decimal tongCp = Convert.ToDecimal(r["TongChiPhi"]);
                    DateTime ngayAn = Convert.ToDateTime(r["NgayAn"]);
                    string dacSan = r["DacSan"]?.ToString() ?? "";

                    items.Add(new ChiTietChiPhiDichVuItem
                    {
                        MaDK = maDK,
                        TenDoan = resolvedTenDoan,
                        MaTour = resolvedMaTour,
                        TenTour = resolvedTenTour,
                        NgayKhoiHanh = ngayKH,
                        NhomDichVu = "Nhà hàng",
                        MaThamChieu = r["MaDatBan"].ToString() ?? "",
                        TenDichVu = $"{r["TenNH"]} — Bữa {r["BuaAn"]}",
                        ThoiGianThucHien = $"{ngayAn:dd/MM/yyyy}",
                        SoLuongQuyCach = $"{soBan} bàn ({soSuat} suất)",
                        DonGia = donGiaSuat,
                        DonViTinh = "suất",
                        ChiTiet = $"{soBan} bàn / {soSuat} suất × {donGiaSuat:#,##0} đ (Ngày {ngayAn:dd/MM/yyyy})",
                        TrangThai = status,
                        ThanhTien = status == "Đã hủy" ? 0m : tongCp,
                        GhiChu = isBookingCancelled ? "Hủy theo phiếu ĐK" : (string.IsNullOrWhiteSpace(dacSan) ? "" : $"Đặc sản: {dacSan}")
                    });
                }
            }

            // 3. Hướng dẫn viên
            string qHdv = @"
                SELECT pc.MaPhanCong, hdv.HoTen, ISNULL(hdv.SoTheHDV, '') AS SoTheHDV,
                       ISNULL(hdv.ThuLaoNgay, 0) AS ThuLaoNgay,
                       pc.VaiTro, pc.NgayBatDau, pc.NgayKetThuc, pc.ThuLaoDuKien, ISNULL(pc.GhiChu, N'') AS GhiChu
                FROM PHANCONG_HDV pc
                JOIN HUONGDANVIEN hdv ON pc.MaHDV = hdv.MaHDV
                WHERE pc.MaDK = @MaDK
                ORDER BY pc.NgayBatDau ASC, pc.MaPhanCong ASC";
            using (var cmd = new SqlCommand(qHdv, conn))
            {
                cmd.Parameters.AddWithValue("@MaDK", maDK);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    string rawRole = (r["VaiTro"]?.ToString() ?? "").ToLower();
                    string roleDisplay = rawRole.Contains("thuyet") || rawRole.Contains("thuyết") ? "Thuyết minh viên" : "Trưởng đoàn";
                    DateTime bd = Convert.ToDateTime(r["NgayBatDau"]);
                    DateTime kt = Convert.ToDateTime(r["NgayKetThuc"]);
                    int soNgayHdv = Math.Max(1, (kt.Date - bd.Date).Days + 1);
                    decimal thuLao = Convert.ToDecimal(r["ThuLaoDuKien"]);
                    decimal thuLaoNgay = Convert.ToDecimal(r["ThuLaoNgay"]);
                    decimal donGiaHdv = soNgayHdv > 0 ? Math.Round(thuLao / soNgayHdv, 0) : thuLao;
                    string ghiChuPc = r["GhiChu"]?.ToString()?.Trim() ?? "";
                    string soThe = r["SoTheHDV"]?.ToString()?.Trim() ?? "";

                    string note = (!string.IsNullOrWhiteSpace(ghiChuPc) && !ghiChuPc.Equals("không có", StringComparison.OrdinalIgnoreCase))
                        ? ghiChuPc
                        : (string.IsNullOrWhiteSpace(soThe) ? $"Định mức HDV: {thuLaoNgay:#,##0} đ/ngày" : $"Thẻ: {soThe} • ĐM {thuLaoNgay:#,##0} đ/ngày");

                    items.Add(new ChiTietChiPhiDichVuItem
                    {
                        MaDK = maDK,
                        TenDoan = resolvedTenDoan,
                        MaTour = resolvedMaTour,
                        TenTour = resolvedTenTour,
                        NgayKhoiHanh = ngayKH,
                        NhomDichVu = "Hướng dẫn viên",
                        MaThamChieu = r["MaPhanCong"].ToString() ?? "",
                        TenDichVu = $"{r["HoTen"]} — {roleDisplay}",
                        ThoiGianThucHien = $"{bd:dd/MM/yyyy} → {kt:dd/MM/yyyy}",
                        SoLuongQuyCach = $"{soNgayHdv} ngày",
                        DonGia = donGiaHdv,
                        DonViTinh = "ngày",
                        ChiTiet = $"{soNgayHdv} ngày ({bd:dd/MM}–{kt:dd/MM/yyyy}) • {donGiaHdv:#,##0} đ/ngày",
                        TrangThai = isBookingCancelled ? "Đã hủy" : "Đã phân công",
                        ThanhTien = isBookingCancelled ? 0m : thuLao,
                        GhiChu = isBookingCancelled ? "Hủy theo phiếu ĐK" : note
                    });
                }
            }

            // 4. Phương tiện vận chuyển (gắn trực tiếp theo phiếu Đăng ký Tour)
            if (chiPhiXe > 0 || !string.IsNullOrWhiteSpace(loaiXe))
            {
                decimal donGiaXeNgay = soNgayTour > 0 ? Math.Round(chiPhiXe / soNgayTour, 0) : chiPhiXe;
                decimal binhQuanKhachXe = soKhachThuc > 0 ? Math.Round(chiPhiXe / soKhachThuc, 0) : 0m;
                items.Add(new ChiTietChiPhiDichVuItem
                {
                    MaDK = maDK,
                    TenDoan = resolvedTenDoan,
                    MaTour = resolvedMaTour,
                    TenTour = resolvedTenTour,
                    NgayKhoiHanh = ngayKH,
                    NhomDichVu = "Phương tiện xe",
                    MaThamChieu = maDK,
                    TenDichVu = loaiXe,
                    ThoiGianThucHien = $"{ngayKH:dd/MM/yyyy} → {ngayKT:dd/MM/yyyy}",
                    SoLuongQuyCach = $"{soNgayTour} ngày ({soKhachThuc} khách)",
                    DonGia = donGiaXeNgay,
                    DonViTinh = "ngày",
                    ChiTiet = $"{soNgayTour} ngày ({ngayKH:dd/MM}–{ngayKT:dd/MM}) • ~{donGiaXeNgay:#,##0} đ/ngày",
                    TrangThai = isBookingCancelled ? "Đã hủy" : "Theo phiếu ĐK",
                    ThanhTien = isBookingCancelled ? 0m : chiPhiXe,
                    GhiChu = isBookingCancelled ? "Hủy theo phiếu ĐK" : $"Bình quân {binhQuanKhachXe:#,##0} đ/khách"
                });
            }

            // 5. Vé tham quan theo lộ trình Tour (+ đối soát ChiPhiVeThamQuanSnapshot)
            if (!string.IsNullOrWhiteSpace(resolvedMaTour))
            {
                decimal sumLiveTickets = 0m;
                string qVe = @"
                    SELECT td.MaDiaDiem, dd.TenDiaDiem, ISNULL(dd.ChuDe, N'') AS ChuDe,
                           td.ThuTuThamQuan, dd.GiaVe, ISNULL(td.GhiChu, N'') AS GhiChu
                    FROM TOUR_DIADIEM td
                    JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
                    WHERE td.MaTour = @MaTour
                    ORDER BY td.ThuTuThamQuan ASC";
                using (var cmd = new SqlCommand(qVe, conn))
                {
                    cmd.Parameters.AddWithValue("@MaTour", resolvedMaTour);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        decimal giaVe = Convert.ToDecimal(r["GiaVe"]);
                        decimal thanhTienVe = isBookingCancelled ? 0m : giaVe * soKhachThuc;
                        sumLiveTickets += giaVe * soKhachThuc;
                        string tdNote = r["GhiChu"]?.ToString()?.Trim() ?? "";
                        string chuDe = r["ChuDe"]?.ToString()?.Trim() ?? "";

                        items.Add(new ChiTietChiPhiDichVuItem
                        {
                            MaDK = maDK,
                            TenDoan = resolvedTenDoan,
                            MaTour = resolvedMaTour,
                            TenTour = resolvedTenTour,
                            NgayKhoiHanh = ngayKH,
                            NhomDichVu = "Vé thắng cảnh",
                            MaThamChieu = r["MaDiaDiem"].ToString() ?? "",
                            TenDichVu = $"#{r["ThuTuThamQuan"]}. {r["TenDiaDiem"]}",
                            ThoiGianThucHien = $"{ngayKH:dd/MM/yyyy} → {ngayKT:dd/MM/yyyy}",
                            SoLuongQuyCach = $"{soKhachThuc} vé",
                            DonGia = giaVe,
                            DonViTinh = "vé",
                            ChiTiet = giaVe == 0 ? "Miễn phí vé tham quan" : $"{soKhachThuc} khách × {giaVe:#,##0} đ/vé",
                            TrangThai = isBookingCancelled ? "Đã hủy" : "Theo lộ trình",
                            ThanhTien = thanhTienVe,
                            GhiChu = isBookingCancelled
                                ? "Hủy theo phiếu ĐK"
                                : (!string.IsNullOrWhiteSpace(tdNote) && !tdNote.Equals("không có", StringComparison.OrdinalIgnoreCase) ? tdNote : chuDe)
                        });
                    }
                }

                // Đối soát chênh lệch nếu giá vé điểm tham quan thay đổi sau thời điểm chốt phiếu đăng ký
                if (!isBookingCancelled && snapshotVe.HasValue && snapshotVe.Value != sumLiveTickets)
                {
                    decimal diff = snapshotVe.Value - sumLiveTickets;
                    decimal diffPerGuest = soKhachThuc > 0 ? Math.Round(diff / soKhachThuc, 0) : diff;
                    items.Add(new ChiTietChiPhiDichVuItem
                    {
                        MaDK = maDK,
                        TenDoan = resolvedTenDoan,
                        MaTour = resolvedMaTour,
                        TenTour = resolvedTenTour,
                        NgayKhoiHanh = ngayKH,
                        NhomDichVu = "Vé thắng cảnh",
                        MaThamChieu = "CHOT-GIA",
                        TenDichVu = "Điều chỉnh theo giá vé chốt lúc đặt Tour",
                        ThoiGianThucHien = $"{ngayKH:dd/MM/yyyy}",
                        SoLuongQuyCach = $"{soKhachThuc} khách",
                        DonGia = diffPerGuest,
                        DonViTinh = "khách",
                        ChiTiet = $"Chốt giá {snapshotVe.Value:#,##0} đ vs Giá hiện hành {sumLiveTickets:#,##0} đ",
                        TrangThai = "Điều chỉnh chốt giá",
                        ThanhTien = diff,
                        GhiChu = "Bảo toàn chi phí vé đã chốt khi lập phiếu ĐK"
                    });
                }
            }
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
                if (rows > 0) SyncDatabaseToSqlScript();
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
