using System;
using System.Globalization;

namespace TourManagerPro.Models
{
    public class KhachHangModel
    {
        public string MaKH { get; set; } = string.Empty;
        public string LoaiKhach { get; set; } = "ca_nhan"; // ca_nhan hoặc doan
        public string HoTen { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public int SoLuongNguoi { get; set; } = 1;

        public string LoaiKhachDisplay => LoaiKhach == "doan" ? "Khách Đoàn / Doanh nghiệp" : "Khách Cá nhân";

        public KhachHangModel() { }

        public KhachHangModel(string maKH, string loaiKhach, string hoTen, string soDienThoai, string email, string diaChi, string tenDoan, int soLuongNguoi)
        {
            MaKH = maKH;
            LoaiKhach = loaiKhach;
            HoTen = hoTen;
            SoDienThoai = soDienThoai;
            Email = email;
            DiaChi = diaChi;
            TenDoan = tenDoan;
            SoLuongNguoi = soLuongNguoi;
        }
    }

    public class DangKyTourModel
    {
        public string MaDK { get; set; } = string.Empty;
        public string MaTour { get; set; } = string.Empty;
        public string TenTour { get; set; } = string.Empty;
        public string MaKH { get; set; } = string.Empty;
        public string LoaiKhach { get; set; } = "ca_nhan";
        public string TenKhach { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NguoiTao { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public DateTime NgayKhoiHanh { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public int SoLuongKhach { get; set; } = 1;
        public decimal DonGia { get; set; }
        public decimal TongTien { get; set; }
        public decimal TienCoc { get; set; }
        public decimal ConLai => TongTien - TienCoc;
        public string TrangThai { get; set; } = "Đã đặt cọc";

        private string _phuongThucThanhToan = "Tiền mặt";
        public string PhuongThucThanhToan
        {
            get => _phuongThucThanhToan;
            set
            {
                string s = (value ?? "").Trim().ToLower();
                _phuongThucThanhToan = (string.IsNullOrEmpty(s) || s.Contains("tiền mặt") || s.Contains("tien mat"))
                    ? "Tiền mặt"
                    : "Chuyển khoản";
            }
        }

        private string _loaiPhuongTien = "Xe du lịch (4 - 5 chỗ)";
        public string LoaiPhuongTien
        {
            get => string.IsNullOrWhiteSpace(_loaiPhuongTien) ? "Xe du lịch (4 - 5 chỗ)" : _loaiPhuongTien;
            set => _loaiPhuongTien = string.IsNullOrWhiteSpace(value) ? "Xe du lịch (4 - 5 chỗ)" : value.Trim();
        }

        public decimal ChiPhiPhuongTien { get; set; } = 0m;

        public static readonly string[] DanhSachPhuongTien =
        {
            "Xe du lịch (4 - 5 chỗ)",
            "Xe du lịch (7 chỗ)",
            "Xe du lịch (16 chỗ)",
            "Xe du lịch (29 - 35 chỗ)",
            "Xe du lịch (45 - 47 chỗ)"
        };

        public static string GoiYPhuongTienTheoSoKhach(int soKhach)
        {
            if (soKhach <= 4) return DanhSachPhuongTien[0];
            if (soKhach <= 6) return DanhSachPhuongTien[1];
            if (soKhach <= 15) return DanhSachPhuongTien[2];
            if (soKhach <= 34) return DanhSachPhuongTien[3];
            return DanhSachPhuongTien[4];
        }

        public static decimal GetDonGiaPhuongTienNgay(string? loaiPhuongTien) => (loaiPhuongTien ?? "").Trim() switch
        {
            "Xe du lịch (4 - 5 chỗ)" => 1_200_000m,
            "Xe du lịch (7 chỗ)" => 1_500_000m,
            "Xe du lịch (16 chỗ)" => 2_200_000m,
            "Xe du lịch (29 - 35 chỗ)" => 3_500_000m,
            "Xe du lịch (45 - 47 chỗ)" => 4_500_000m,
            _ => 2_200_000m
        };

        public static decimal TinhChiPhiPhuongTien(string? loaiPhuongTien, DateTime ngayKhoiHanh, DateTime ngayKetThuc)
        {
            int soNgay = Math.Max(1, (ngayKetThuc.Date - ngayKhoiHanh.Date).Days + 1);
            return GetDonGiaPhuongTienNgay(loaiPhuongTien) * soNgay;
        }

        /// <summary>
        /// Phân bổ chi phí xe cố định của gói Tour có sẵn theo tỷ lệ số khách (Hướng A: tránh lỗ ảo cho phiếu khách lẻ ghép đoàn).
        /// </summary>
        public static decimal TinhChiPhiPhuongTienPhanBo(TourModel tour, int soKhach)
        {
            if (tour == null || soKhach <= 0) return 0m;
            int soNgay = Math.Max(1, tour.SoNgay);
            int stdGuests = Math.Max(1, tour.SoKhachTieuChuanEffective);
            decimal xeMoiNgay = tour.ChiPhiXeNgay > 0 ? tour.ChiPhiXeNgay : GetDonGiaPhuongTienNgay(tour.LoaiPhuongTienMacDinh);
            decimal tongXeTour = xeMoiNgay * soNgay;
            return Math.Round((tongXeTour / stdGuests) * soKhach, 0, MidpointRounding.AwayFromZero);
        }

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public string DonGiaFormatted => DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongTienFormatted => TongTien.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TienCocFormatted => TienCoc.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ConLaiFormatted => ConLai.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiPhuongTienFormatted => ChiPhiPhuongTien.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string NgayKhoiHanhFormatted => NgayKhoiHanh.ToString("dd/MM/yyyy");
        public string NgayKetThucFormatted => NgayKetThuc.ToString("dd/MM/yyyy");
        public string DisplayCombo => $"[{MaDK}] {TenDoan} — {TenTour} ({NgayKhoiHanhFormatted}–{NgayKetThucFormatted})";

        public string TrangThaiDisplay
        {
            get
            {
                string s = (TrangThai ?? "").Trim().ToLower();
                if (s == "da_coc" || s.Contains("đặt cọc") || s.Contains("dat coc"))
                    return "Đã đặt cọc";
                if (s == "da_thanh_toan" || s == "hoan_thanh" || s.Contains("thanh toán") || s.Contains("thanh toan") || s.Contains("hoàn thành") || s.Contains("hoan thanh"))
                    return "Đã thanh toán đủ";
                if (s == "da_huy" || s.Contains("hủy") || s.Contains("huy"))
                    return "Đã hủy";
                return string.IsNullOrWhiteSpace(TrangThai) ? "Đã đặt cọc" : TrangThai;
            }
        }

        public string TrangThaiBgColor => TrangThaiDisplay switch
        {
            "Đã đặt cọc" => "#FEF3C7",       // Vàng cam ấm
            "Đã thanh toán đủ" => "#DCFCE7", // Xanh lục nhạt
            "Đã hủy" => "#FEE2E2",          // Đỏ nhạt
            _ => "#E0F2FE"
        };

        public string TrangThaiTextColor => TrangThaiDisplay switch
        {
            "Đã đặt cọc" => "#D97706",       // Cam hổ phách
            "Đã thanh toán đủ" => "#059669", // Xanh lục đậm
            "Đã hủy" => "#DC2626",          // Đỏ đậm
            _ => "#0284C7"
        };
    }
}
