using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using TourManagerPro.Models;

namespace TourManagerPro.Services
{
    /// <summary>
    /// Quản lý Định mức Dịch vụ Gói Tour chuẩn (TOUR_KHACHSAN, TOUR_NHAHANG),
    /// chiết tính giá vé theo định mức 70% sức chứa và tự động sinh phiếu KS/NH khi khách đặt Tour có sẵn.
    /// </summary>
    public partial class DatabaseService
    {
        // =========================================================================
        // A. ĐỊNH MỨC KHÁCH SẠN GẮN VỚI TOUR (TOUR_KHACHSAN)
        // =========================================================================
        public List<TourKhachSanModel> GetTourKhachSan(string maTour)
        {
            var list = new List<TourKhachSanModel>();
            if (string.IsNullOrWhiteSpace(maTour) || !TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SELECT tk.MaTourKS, tk.MaTour, tk.MaKS, ks.TenKS, ks.HangSao, ISNULL(ks.DiaChi, N'') AS DiaChiKS,
                           ISNULL(tk.MaLoaiPhong, '') AS MaLoaiPhong, tk.TenLoaiPhong,
                           tk.DonGiaDem, tk.SoDem, tk.SoKhachMoiPhong, ISNULL(tk.GhiChu, N'') AS GhiChu
                    FROM TOUR_KHACHSAN tk
                    JOIN KHACHSAN ks ON tk.MaKS = ks.MaKS
                    WHERE tk.MaTour = @MaTour
                    ORDER BY tk.MaTourKS ASC";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new TourKhachSanModel
                    {
                        MaTourKS = r["MaTourKS"].ToString() ?? "",
                        MaTour = r["MaTour"].ToString() ?? "",
                        MaKS = r["MaKS"].ToString() ?? "",
                        TenKS = r["TenKS"].ToString() ?? "",
                        HangSao = Convert.ToInt32(r["HangSao"]),
                        DiaChiKS = r["DiaChiKS"]?.ToString() ?? "",
                        MaLoaiPhong = r["MaLoaiPhong"]?.ToString() ?? "",
                        TenLoaiPhong = r["TenLoaiPhong"].ToString() ?? "",
                        DonGiaDem = Convert.ToDecimal(r["DonGiaDem"]),
                        SoDem = Convert.ToInt32(r["SoDem"]),
                        SoKhachMoiPhong = Convert.ToInt32(r["SoKhachMoiPhong"]),
                        GhiChu = r["GhiChu"]?.ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetTourKhachSan: {ex.Message}");
            }
            return list;
        }

        public (bool Success, string Message) AddTourKhachSan(TourKhachSanModel item)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            if (item.DonGiaDem <= 0) return (false, "Đơn giá phòng/đêm phải lớn hơn 0 đ!");
            if (item.SoDem <= 0) return (false, "Số đêm lưu trú phải lớn hơn 0!");
            if (item.SoKhachMoiPhong <= 0) return (false, "Số khách/phòng phải >= 1!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var dupCmd = new SqlCommand(
                    "SELECT COUNT(1) FROM TOUR_KHACHSAN WHERE MaTour = @MaTour AND MaKS = @MaKS AND LOWER(TenLoaiPhong) = LOWER(@TenLP)", conn))
                {
                    dupCmd.Parameters.AddWithValue("@MaTour", item.MaTour);
                    dupCmd.Parameters.AddWithValue("@MaKS", item.MaKS);
                    dupCmd.Parameters.AddWithValue("@TenLP", item.TenLoaiPhong);
                    if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                        return (false, $"Khách sạn [{item.TenKS}] với hạng phòng [{item.TenLoaiPhong}] đã có trong gói Tour này!");
                }

                if (string.IsNullOrWhiteSpace(item.MaTourKS))
                    item.MaTourKS = GenerateNextPrefixedCode(conn, null, "TOUR_KHACHSAN", "MaTourKS", "TKS", 3);

                string sql = @"
                    INSERT INTO TOUR_KHACHSAN (MaTourKS, MaTour, MaKS, MaLoaiPhong, TenLoaiPhong, DonGiaDem, SoDem, SoKhachMoiPhong, GhiChu)
                    VALUES (@Ma, @MaTour, @MaKS, @MaLP, @TenLP, @DonGia, @SoDem, @SoKhachPhong, @GhiChu)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", item.MaTourKS);
                cmd.Parameters.AddWithValue("@MaTour", item.MaTour);
                cmd.Parameters.AddWithValue("@MaKS", item.MaKS);
                cmd.Parameters.AddWithValue("@MaLP", string.IsNullOrWhiteSpace(item.MaLoaiPhong) ? DBNull.Value : item.MaLoaiPhong);
                cmd.Parameters.AddWithValue("@TenLP", item.TenLoaiPhong);
                cmd.Parameters.AddWithValue("@DonGia", item.DonGiaDem);
                cmd.Parameters.AddWithValue("@SoDem", item.SoDem);
                cmd.Parameters.AddWithValue("@SoKhachPhong", item.SoKhachMoiPhong);
                cmd.Parameters.AddWithValue("@GhiChu", item.GhiChu);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, "Đã thêm khách sạn vào định mức gói Tour!") : (false, "Không thể thêm khách sạn vào gói Tour");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteTourKhachSan(string maTourKS)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var cmd = new SqlCommand("DELETE FROM TOUR_KHACHSAN WHERE MaTourKS = @Ma", conn);
                cmd.Parameters.AddWithValue("@Ma", maTourKS);
                bool ok = cmd.ExecuteNonQuery() > 0;
                if (ok) SyncDatabaseToSqlScript();
                return ok;
            }
            catch { return false; }
        }

        // =========================================================================
        // B. ĐỊNH MỨC NHÀ HÀNG GẮN VỚI TOUR (TOUR_NHAHANG)
        // =========================================================================
        public List<TourNhaHangModel> GetTourNhaHang(string maTour)
        {
            var list = new List<TourNhaHangModel>();
            if (string.IsNullOrWhiteSpace(maTour) || !TestConnection()) return list;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                string sql = @"
                    SELECT tn.MaTourNH, tn.MaTour, tn.MaNH, nh.TenNH, ISNULL(nh.DiaChi, N'') AS DiaChiNH,
                           ISNULL(nh.DacSan, N'') AS DacSan, ISNULL(tn.BuaAn, N'Trưa') AS BuaAn,
                           tn.SoBuaAn, tn.DonGiaSuat, ISNULL(tn.GhiChu, N'') AS GhiChu
                    FROM TOUR_NHAHANG tn
                    JOIN NHAHANG nh ON tn.MaNH = nh.MaNH
                    WHERE tn.MaTour = @MaTour
                    ORDER BY tn.MaTourNH ASC";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@MaTour", maTour);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new TourNhaHangModel
                    {
                        MaTourNH = r["MaTourNH"].ToString() ?? "",
                        MaTour = r["MaTour"].ToString() ?? "",
                        MaNH = r["MaNH"].ToString() ?? "",
                        TenNH = r["TenNH"].ToString() ?? "",
                        DiaChiNH = r["DiaChiNH"]?.ToString() ?? "",
                        DacSan = r["DacSan"]?.ToString() ?? "",
                        BuaAn = r["BuaAn"]?.ToString() ?? "Trưa",
                        SoBuaAn = Convert.ToInt32(r["SoBuaAn"]),
                        DonGiaSuat = Convert.ToDecimal(r["DonGiaSuat"]),
                        GhiChu = r["GhiChu"]?.ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi GetTourNhaHang: {ex.Message}");
            }
            return list;
        }

        public (bool Success, string Message) AddTourNhaHang(TourNhaHangModel item)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            if (item.DonGiaSuat <= 0) return (false, "Đơn giá suất ăn phải lớn hơn 0 đ!");
            if (item.SoBuaAn <= 0) return (false, "Số bữa ăn phải lớn hơn 0!");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                using (var dupCmd = new SqlCommand(
                    "SELECT COUNT(1) FROM TOUR_NHAHANG WHERE MaTour = @MaTour AND MaNH = @MaNH AND LOWER(BuaAn) = LOWER(@BuaAn)", conn))
                {
                    dupCmd.Parameters.AddWithValue("@MaTour", item.MaTour);
                    dupCmd.Parameters.AddWithValue("@MaNH", item.MaNH);
                    dupCmd.Parameters.AddWithValue("@BuaAn", item.BuaAn);
                    if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                        return (false, $"Nhà hàng [{item.TenNH}] cho bữa [{item.BuaAn}] đã có trong gói Tour này!");
                }

                if (string.IsNullOrWhiteSpace(item.MaTourNH))
                    item.MaTourNH = GenerateNextPrefixedCode(conn, null, "TOUR_NHAHANG", "MaTourNH", "TNH", 3);

                string sql = @"
                    INSERT INTO TOUR_NHAHANG (MaTourNH, MaTour, MaNH, BuaAn, SoBuaAn, DonGiaSuat, GhiChu)
                    VALUES (@Ma, @MaTour, @MaNH, @BuaAn, @SoBua, @DonGia, @GhiChu)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Ma", item.MaTourNH);
                cmd.Parameters.AddWithValue("@MaTour", item.MaTour);
                cmd.Parameters.AddWithValue("@MaNH", item.MaNH);
                cmd.Parameters.AddWithValue("@BuaAn", item.BuaAn);
                cmd.Parameters.AddWithValue("@SoBua", item.SoBuaAn);
                cmd.Parameters.AddWithValue("@DonGia", item.DonGiaSuat);
                cmd.Parameters.AddWithValue("@GhiChu", item.GhiChu);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) SyncDatabaseToSqlScript();
                return rows > 0 ? (true, "Đã thêm nhà hàng vào định mức gói Tour!") : (false, "Không thể thêm nhà hàng vào gói Tour");
            }
            catch (SqlException ex) { return (false, ex.Message); }
        }

        public bool DeleteTourNhaHang(string maTourNH)
        {
            if (!TestConnection()) return false;
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var cmd = new SqlCommand("DELETE FROM TOUR_NHAHANG WHERE MaTourNH = @Ma", conn);
                cmd.Parameters.AddWithValue("@Ma", maTourNH);
                bool ok = cmd.ExecuteNonQuery() > 0;
                if (ok) SyncDatabaseToSqlScript();
                return ok;
            }
            catch { return false; }
        }

        // =========================================================================
        // C. CẬP NHẬT THÔNG SỐ CHIẾT TÍNH & GIÁ VÉ BÁN RA CỦA TOUR
        // =========================================================================
        public (bool Success, string Message) UpdateTourPackageCosting(
            string maTour,
            decimal giaCoBanMoi,
            int soKhachTieuChuan,
            string? maHdvMacDinh,
            decimal thuLaoHdvNgay,
            string loaiPhuongTienMacDinh,
            decimal chiPhiXeNgay,
            decimal tyLeLoiNhuan)
        {
            if (!TestConnection()) return (false, "Không thể kết nối SQL Server");
            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                using var tran = conn.BeginTransaction();
                try
                {
                    int soChoToiDa = 0;
                    using (var chkCmd = new SqlCommand("SELECT SoKhachToiDa FROM TOUR WHERE MaTour = @MaTour", conn, tran))
                    {
                        chkCmd.Parameters.AddWithValue("@MaTour", maTour);
                        object? val = chkCmd.ExecuteScalar();
                        if (val == null || val == DBNull.Value)
                        {
                            tran.Rollback();
                            return (false, $"Không tìm thấy Tour [{maTour}]!");
                        }
                        soChoToiDa = Convert.ToInt32(val);
                    }

                    if (soKhachTieuChuan <= 0 || soKhachTieuChuan > soChoToiDa)
                    {
                        tran.Rollback();
                        return (false, $"Số khách tiêu chuẩn ({soKhachTieuChuan}) phải nằm trong khoảng 1 đến {soChoToiDa} (sức chứa tối đa của Tour)!");
                    }

                    string sql = @"
                        UPDATE TOUR
                        SET GiaCoBan = @GiaCoBan,
                            SoKhachTieuChuan = @SoKhachTC,
                            MaHDVMacDinh = @MaHDV,
                            ThuLaoHdvNgay = @ThuLaoHdv,
                            LoaiPhuongTienMacDinh = @LoaiPT,
                            PhuongTien = @LoaiPT,
                            ChiPhiXeNgay = @ChiPhiXe,
                            TyLeLoiNhuan = @TyLeLN
                        WHERE MaTour = @MaTour;

                        UPDATE LICH_KHOI_HANH
                        SET GiaTour = @GiaCoBan
                        WHERE MaTour = @MaTour
                          AND ISNULL(TrangThai, N'Mo_ban') NOT IN (N'Hoan_thanh', N'Da_huy');";

                    using var cmd = new SqlCommand(sql, conn, tran);
                    cmd.Parameters.AddWithValue("@MaTour", maTour);
                    cmd.Parameters.AddWithValue("@GiaCoBan", giaCoBanMoi);
                    cmd.Parameters.AddWithValue("@SoKhachTC", Math.Max(1, soKhachTieuChuan));
                    cmd.Parameters.AddWithValue("@MaHDV", string.IsNullOrWhiteSpace(maHdvMacDinh) ? DBNull.Value : maHdvMacDinh);
                    cmd.Parameters.AddWithValue("@ThuLaoHdv", Math.Max(0m, thuLaoHdvNgay));
                    cmd.Parameters.AddWithValue("@LoaiPT", string.IsNullOrWhiteSpace(loaiPhuongTienMacDinh) ? "Xe du lịch (29 - 35 chỗ)" : loaiPhuongTienMacDinh);
                    cmd.Parameters.AddWithValue("@ChiPhiXe", Math.Max(0m, chiPhiXeNgay));
                    cmd.Parameters.AddWithValue("@TyLeLN", Math.Max(0m, tyLeLoiNhuan));

                    int rows = cmd.ExecuteNonQuery();
                    if (rows <= 0)
                    {
                        tran.Rollback();
                        return (false, $"Không tìm thấy Tour [{maTour}]!");
                    }
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                SyncDatabaseToSqlScript();
                return (true, $"Đã lưu định mức và áp dụng giá vé {giaCoBanMoi:#,##0} đ/khách cho Tour [{maTour}]!");
            }
            catch (SqlException ex)
            {
                return (false, ex.Message);
            }
        }

        // =========================================================================
        // D. TỰ ĐỘNG SINH PHIẾU ĐẶT PHÒNG KS & ĐẶT BÀN NH THEO GÓI TOUR KHI KHÁCH ĐẶT
        // =========================================================================
        public (int HotelsCreated, int RestaurantsCreated, string Summary) AutoCreatePackageServicesForBooking(DangKyTourModel dk)
        {
            if (dk == null || string.IsNullOrWhiteSpace(dk.MaDK) || string.IsNullOrWhiteSpace(dk.MaTour) || !TestConnection())
                return (0, 0, "");

            if (string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                return (0, 0, "");

            int ksCreated = 0;
            int nhCreated = 0;
            int hdvCreated = 0;

            try
            {
                var pkgHotels = GetTourKhachSan(dk.MaTour);
                var pkgRestaurants = GetTourNhaHang(dk.MaTour);
                int tourSpanDays = Math.Max(0, (dk.NgayKetThuc.Date - dk.NgayKhoiHanh.Date).Days);
                int tourDays = tourSpanDays + 1;

                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                string? defaultHdvId = null;
                decimal thuLaoHdvNgay = 700000m;
                using (var tourCmd = new SqlCommand(@"
                    SELECT ISNULL(t.MaHDVMacDinh, '') AS MaHDVMacDinh,
                           ISNULL(t.ThuLaoHdvNgay, ISNULL(h.ThuLaoNgay, 700000)) AS ThuLaoNgay,
                           ISNULL(h.TrangThai, N'san_sang') AS HdvTrangThai
                    FROM TOUR t
                    LEFT JOIN HUONGDANVIEN h ON t.MaHDVMacDinh = h.MaHDV
                    WHERE t.MaTour = @MaTour", conn))
                {
                    tourCmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                    using var r = tourCmd.ExecuteReader();
                    if (r.Read())
                    {
                        string hdvId = r["MaHDVMacDinh"]?.ToString()?.Trim() ?? "";
                        string hdvSt = (r["HdvTrangThai"]?.ToString() ?? "").ToLower();
                        if (!string.IsNullOrEmpty(hdvId) && !hdvSt.Contains("nghi"))
                        {
                            defaultHdvId = hdvId;
                            thuLaoHdvNgay = Convert.ToDecimal(r["ThuLaoNgay"]);
                        }
                    }
                }

                if (pkgHotels.Count == 0 && pkgRestaurants.Count == 0 && string.IsNullOrEmpty(defaultHdvId))
                    return (0, 0, "");

                using var tran = conn.BeginTransaction();
                try
                {
                    // 1. Tự động sinh phiếu Đặt phòng Khách sạn từ TOUR_KHACHSAN (cộng dồn ngày liên tiếp nếu có nhiều KS)
                    DateTime runningCheckIn = dk.NgayKhoiHanh.Date;
                    foreach (var ks in pkgHotels)
                    {
                        string maDP = GenerateNextPrefixedCode(conn, tran, "DATPHONG_KS", "MaDatPhong", "DP", 3);
                        int soPhong = Math.Max(1, (int)Math.Ceiling((double)dk.SoLuongKhach / Math.Max(1, ks.SoKhachMoiPhong)));
                        int soDem = Math.Max(1, ks.SoDem);
                        DateTime ngayNhan = runningCheckIn;
                        DateTime ngayTra = ngayNhan.AddDays(soDem);
                        runningCheckIn = ngayTra;

                        string sqlDp = @"
                            SET QUOTED_IDENTIFIER ON;
                            INSERT INTO DATPHONG_KS (MaDatPhong, MaDK, MaKS, LoaiPhong, SoLuongPhong, SoDem, NgayNhan, NgayTra, DonGia, TrangThai)
                            VALUES (@MaDP, @MaDK, @MaKS, @LoaiPhong, @SoPhong, @SoDem, @NgayNhan, @NgayTra, @DonGia, N'Đã xác nhận')";
                        using var cmd = new SqlCommand(sqlDp, conn, tran);
                        cmd.Parameters.AddWithValue("@MaDP", maDP);
                        cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                        cmd.Parameters.AddWithValue("@MaKS", ks.MaKS);
                        cmd.Parameters.AddWithValue("@LoaiPhong", ks.TenLoaiPhong);
                        cmd.Parameters.AddWithValue("@SoPhong", soPhong);
                        cmd.Parameters.AddWithValue("@SoDem", soDem);
                        cmd.Parameters.AddWithValue("@NgayNhan", ngayNhan);
                        cmd.Parameters.AddWithValue("@NgayTra", ngayTra);
                        cmd.Parameters.AddWithValue("@DonGia", ks.DonGiaDem);
                        cmd.ExecuteNonQuery();
                        ksCreated++;
                    }

                    // 2. Tự động sinh phiếu Đặt bàn Nhà hàng từ TOUR_NHAHANG (mỗi bữa ăn 1 phiếu theo ngày hành trình)
                    int soBan = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 6.0));
                    foreach (var nh in pkgRestaurants)
                    {
                        int soBua = Math.Max(1, nh.SoBuaAn);
                        for (int b = 0; b < soBua; b++)
                        {
                            string maDB = GenerateNextPrefixedCode(conn, tran, "DATBAN_NH", "MaDatBan", "DB", 3);
                            DateTime ngayAn = dk.NgayKhoiHanh.Date.AddDays(Math.Min(b, tourSpanDays));

                            string sqlDb = @"
                                SET QUOTED_IDENTIFIER ON;
                                INSERT INTO DATBAN_NH (MaDatBan, MaDK, MaNH, SoLuongBan, SoSuatAn, BuaAn, NgayAn, DonGiaSuat, TrangThai)
                                VALUES (@MaDB, @MaDK, @MaNH, @SoBan, @SoSuat, @BuaAn, @NgayAn, @DonGia, N'Đã xác nhận')";
                            using var cmd = new SqlCommand(sqlDb, conn, tran);
                            cmd.Parameters.AddWithValue("@MaDB", maDB);
                            cmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            cmd.Parameters.AddWithValue("@MaNH", nh.MaNH);
                            cmd.Parameters.AddWithValue("@SoBan", soBan);
                            cmd.Parameters.AddWithValue("@SoSuat", dk.SoLuongKhach);
                            cmd.Parameters.AddWithValue("@BuaAn", nh.BuaAn);
                            cmd.Parameters.AddWithValue("@NgayAn", ngayAn);
                            cmd.Parameters.AddWithValue("@DonGia", nh.DonGiaSuat);
                            cmd.ExecuteNonQuery();
                            nhCreated++;
                        }
                    }

                    // 3. Tự động phân công HDV mặc định của gói Tour (nếu chưa có Trưởng đoàn và HDV rảnh lịch)
                    if (!string.IsNullOrEmpty(defaultHdvId))
                    {
                        using var chkCmd = new SqlCommand(@"
                            SELECT
                                CASE WHEN EXISTS (SELECT 1 FROM PHANCONG_HDV WHERE MaDK = @MaDK) THEN 1 ELSE 0 END AS HasAssigned,
                                CASE WHEN EXISTS (
                                    SELECT 1
                                    FROM PHANCONG_HDV p1
                                    JOIN DANGKY_TOUR dk1 ON p1.MaDK = dk1.MaDK
                                    WHERE p1.MaHDV = @MaHDV
                                      AND ISNULL(dk1.TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
                                      AND (@NgayBD <= p1.NgayKetThuc AND @NgayKT >= p1.NgayBatDau)
                                      AND NOT (dk1.MaTour = @MaTour AND dk1.NgayKhoiHanh = @NgayBD AND dk1.NgayKetThuc = @NgayKT)
                                ) THEN 1 ELSE 0 END AS IsBusy", conn, tran);
                        chkCmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                        chkCmd.Parameters.AddWithValue("@MaHDV", defaultHdvId);
                        chkCmd.Parameters.AddWithValue("@MaTour", dk.MaTour);
                        chkCmd.Parameters.AddWithValue("@NgayBD", dk.NgayKhoiHanh.Date);
                        chkCmd.Parameters.AddWithValue("@NgayKT", dk.NgayKetThuc.Date);

                        bool canAssignHdv = false;
                        using (var r = chkCmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                canAssignHdv = Convert.ToInt32(r["HasAssigned"]) == 0 && Convert.ToInt32(r["IsBusy"]) == 0;
                            }
                        }

                        if (canAssignHdv)
                        {
                            string maPC = GenerateNextPrefixedCode(conn, tran, "PHANCONG_HDV", "MaPhanCong", "PC", 3);
                            decimal thuLaoDuKien = Math.Max(0m, thuLaoHdvNgay * tourDays);
                            string sqlPc = @"
                                INSERT INTO PHANCONG_HDV (MaPhanCong, MaDK, MaHDV, NgayBatDau, NgayKetThuc, VaiTro, ThuLaoDuKien, GhiChu)
                                VALUES (@MaPC, @MaDK, @MaHDV, @NgayBD, @NgayKT, N'Trưởng đoàn', @ThuLao, N'Tự động phân công HDV mặc định theo gói Tour')";
                            using var pcCmd = new SqlCommand(sqlPc, conn, tran);
                            pcCmd.Parameters.AddWithValue("@MaPC", maPC);
                            pcCmd.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            pcCmd.Parameters.AddWithValue("@MaHDV", defaultHdvId);
                            pcCmd.Parameters.AddWithValue("@NgayBD", dk.NgayKhoiHanh.Date);
                            pcCmd.Parameters.AddWithValue("@NgayKT", dk.NgayKetThuc.Date);
                            pcCmd.Parameters.AddWithValue("@ThuLao", thuLaoDuKien);
                            pcCmd.ExecuteNonQuery();
                            hdvCreated++;
                        }
                    }

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }

                if (ksCreated > 0 || nhCreated > 0 || hdvCreated > 0)
                {
                    SyncDatabaseToSqlScript();
                }

                var parts = new List<string>();
                if (ksCreated > 0) parts.Add($"{ksCreated} phiếu KS");
                if (nhCreated > 0) parts.Add($"{nhCreated} phiếu NH");
                if (hdvCreated > 0) parts.Add($"{hdvCreated} phân công HDV");
                return (ksCreated, nhCreated, parts.Count > 0 ? string.Join(" & ", parts) : "");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi AutoCreatePackageServicesForBooking: {ex.Message}");
                return (0, 0, "");
            }
        }

        /// <summary>
        /// Đồng bộ lại số phòng KS & số suất/số bàn NH khi phiếu Đăng ký Tour thay đổi số lượng khách hoặc ngày khởi hành.
        /// Nếu đổi sang Tour khác sẽ cập nhật lại toàn bộ dịch vụ theo gói Tour mới.
        /// </summary>
        public (int HotelsUpdated, int RestaurantsUpdated, string Summary) SyncPackageServicesForUpdatedBooking(
            DangKyTourModel dk,
            bool tourChanged)
        {
            if (dk == null || string.IsNullOrWhiteSpace(dk.MaDK) || !TestConnection())
                return (0, 0, "");

            if (string.Equals(dk.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase))
                return (0, 0, "");

            try
            {
                if (tourChanged)
                {
                    using (var conn = new SqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using var tran = conn.BeginTransaction();
                        try
                        {
                            using (var cmdKs = new SqlCommand("SET QUOTED_IDENTIFIER ON; DELETE FROM DATPHONG_KS WHERE MaDK = @MaDK", conn, tran))
                            {
                                cmdKs.Parameters.AddWithValue("@MaDK", dk.MaDK);
                                cmdKs.ExecuteNonQuery();
                            }
                            using (var cmdNh = new SqlCommand("SET QUOTED_IDENTIFIER ON; DELETE FROM DATBAN_NH WHERE MaDK = @MaDK", conn, tran))
                            {
                                cmdNh.Parameters.AddWithValue("@MaDK", dk.MaDK);
                                cmdNh.ExecuteNonQuery();
                            }
                            tran.Commit();
                        }
                        catch
                        {
                            tran.Rollback();
                            throw;
                        }
                    }

                    var (ksNew, nhNew, sumNew) = AutoCreatePackageServicesForBooking(dk);
                    return (ksNew, nhNew, string.IsNullOrEmpty(sumNew) ? "" : $"đã tạo lại {sumNew} theo gói Tour mới");
                }

                var pkgHotels = GetTourKhachSan(dk.MaTour);
                int ksUpdated = 0;
                int nhUpdated = 0;
                int soBanMoi = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 6.0));

                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using var tran = conn.BeginTransaction();
                    try
                    {
                        // Cập nhật số phòng trên các phiếu KS đang xác nhận của phiếu ĐK
                        var existingDps = new List<(string MaDP, string MaKS, string LoaiPhong)>();
                        using (var qKs = new SqlCommand(
                            "SELECT MaDatPhong, MaKS, ISNULL(LoaiPhong, N'') AS LoaiPhong FROM DATPHONG_KS WHERE MaDK = @MaDK AND ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy') ORDER BY MaDatPhong", conn, tran))
                        {
                            qKs.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            using var r = qKs.ExecuteReader();
                            while (r.Read())
                                existingDps.Add((r["MaDatPhong"].ToString() ?? "", r["MaKS"].ToString() ?? "", r["LoaiPhong"].ToString() ?? ""));
                        }

                        DateTime runningCheckIn = dk.NgayKhoiHanh.Date;
                        foreach (var dp in existingDps)
                        {
                            var matchPkg = pkgHotels.FirstOrDefault(p =>
                                p.MaKS.Equals(dp.MaKS, StringComparison.OrdinalIgnoreCase) &&
                                p.TenLoaiPhong.Equals(dp.LoaiPhong, StringComparison.OrdinalIgnoreCase))
                                ?? pkgHotels.FirstOrDefault(p => p.MaKS.Equals(dp.MaKS, StringComparison.OrdinalIgnoreCase));

                            int khachPhong = Math.Max(1, matchPkg?.SoKhachMoiPhong ?? 2);
                            int soPhongMoi = Math.Max(1, (int)Math.Ceiling((double)dk.SoLuongKhach / khachPhong));
                            int soDemMoi = Math.Max(1, matchPkg?.SoDem ?? Math.Max(1, (dk.NgayKetThuc.Date - dk.NgayKhoiHanh.Date).Days));
                            DateTime ngayNhan = runningCheckIn;
                            DateTime ngayTra = ngayNhan.AddDays(soDemMoi);
                            runningCheckIn = ngayTra;

                            using var updKs = new SqlCommand(@"
                                SET QUOTED_IDENTIFIER ON;
                                UPDATE DATPHONG_KS
                                SET SoLuongPhong = @SoPhong, SoDem = @SoDem, NgayNhan = @NgayNhan, NgayTra = @NgayTra
                                WHERE MaDatPhong = @MaDP", conn, tran);
                            updKs.Parameters.AddWithValue("@SoPhong", soPhongMoi);
                            updKs.Parameters.AddWithValue("@SoDem", soDemMoi);
                            updKs.Parameters.AddWithValue("@NgayNhan", ngayNhan);
                            updKs.Parameters.AddWithValue("@NgayTra", ngayTra);
                            updKs.Parameters.AddWithValue("@MaDP", dp.MaDP);
                            ksUpdated += updKs.ExecuteNonQuery();
                        }

                        // Cập nhật số suất ăn & số bàn trên các phiếu NH đang xác nhận của phiếu ĐK
                        using (var updNh = new SqlCommand(@"
                            SET QUOTED_IDENTIFIER ON;
                            UPDATE DATBAN_NH
                            SET SoSuatAn = @SoSuat, SoLuongBan = @SoBan
                            WHERE MaDK = @MaDK AND ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')", conn, tran))
                        {
                            updNh.Parameters.AddWithValue("@SoSuat", dk.SoLuongKhach);
                            updNh.Parameters.AddWithValue("@SoBan", soBanMoi);
                            updNh.Parameters.AddWithValue("@MaDK", dk.MaDK);
                            nhUpdated = updNh.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }

                if (ksUpdated > 0 || nhUpdated > 0)
                {
                    SyncDatabaseToSqlScript();
                    var parts = new List<string>();
                    if (ksUpdated > 0) parts.Add($"{ksUpdated} phiếu KS");
                    if (nhUpdated > 0) parts.Add($"{nhUpdated} phiếu NH");
                    return (ksUpdated, nhUpdated, $"đồng bộ {string.Join(" & ", parts)}");
                }
                return (0, 0, "");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi SyncPackageServicesForUpdatedBooking: {ex.Message}");
                return (0, 0, "");
            }
        }

        private static string GenerateNextPrefixedCode(SqlConnection conn, SqlTransaction? tran, string table, string idColumn, string prefix, int digits)
        {
            var used = new HashSet<int>();
            using var cmd = new SqlCommand($"SELECT {idColumn} FROM {table}", conn, tran);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                string raw = r[0]?.ToString() ?? "";
                string numStr = new string(raw.Where(char.IsDigit).ToArray());
                if (int.TryParse(numStr, out int n)) used.Add(n);
            }

            int next = 1;
            while (used.Contains(next)) next++;
            return prefix + next.ToString($"D{digits}");
        }
    }
}
