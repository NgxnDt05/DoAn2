using System;
using System.Collections.Generic;
using System.Globalization;

namespace TourManagerPro.Models
{
    // ================= 1. HƯỚNG DẪN VIÊN & PHÂN CÔNG =================
    public class HuongDanVienModel
    {
        public string MaHDV { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string SoTheHDV { get; set; } = string.Empty;
        public string NgonNgu { get; set; } = "Tiếng Việt";
        public int KinhNghiemNam { get; set; } = 1;
        public decimal ThuLaoNgay { get; set; }
        public string TrangThai { get; set; } = "san_sang";

        public string ThuLaoNgayFormatted => ThuLaoNgay.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/ngày";
        public string DisplayCombo => $"{HoTen} ({MaHDV} • {ThuLaoNgay:#,##0} đ/ngày)";
        public string KinhNghiemDisplay => $"{KinhNghiemNam} năm";
        public string TrangThaiDisplay => TrangThai switch
        {
            "san_sang" => "Sẵn sàng nhận tour",
            "dang_di_tour" => "Đang dẫn đoàn",
            "nghi_phep" => "Nghỉ phép",
            _ => TrangThai
        };

        public string TrangThaiBgColor => TrangThai switch
        {
            "san_sang" => "#DCFCE7",
            "dang_di_tour" => "#FEF3C7",
            "nghi_phep" => "#F1F5F9",
            _ => "#E0F2FE"
        };

        public string TrangThaiTextColor => TrangThai switch
        {
            "san_sang" => "#059669",
            "dang_di_tour" => "#D97706",
            "nghi_phep" => "#64748B",
            _ => "#0284C7"
        };
    }

    public class PhanCongHdvModel
    {
        public string MaPhanCong { get; set; } = string.Empty;
        public string MaDK { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string MaHDV { get; set; } = string.Empty;
        public string TenHDV { get; set; } = string.Empty;
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public string VaiTro { get; set; } = "Trưởng đoàn";
        public decimal ThuLaoDuKien { get; set; }

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public string NgayBatDauFormatted => NgayBatDau.ToString("dd/MM/yyyy");
        public string NgayKetThucFormatted => NgayKetThuc.ToString("dd/MM/yyyy");
        public string ThuLaoFormatted => ThuLaoDuKien.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        public string VaiTroDisplay
        {
            get
            {
                string v = (VaiTro ?? "").Trim().ToLower();
                if (v == "thuyet_minh_vien" || v == "thuyetminhvien" || v.Contains("thuyết minh") || v.Contains("thuyet minh"))
                    return "Thuyết minh viên";
                return "Trưởng đoàn";
            }
        }

        public string VaiTroBgColor => VaiTroDisplay == "Thuyết minh viên" ? "#F3E8FF" : "#E0F2FE";
        public string VaiTroTextColor => VaiTroDisplay == "Thuyết minh viên" ? "#7C3AED" : "#0369A1";
    }

    // ================= 2. KHÁCH SẠN & ĐẶT PHÒNG =================
    public class LoaiPhongKsModel
    {
        public string MaLoaiPhong { get; set; } = string.Empty;
        public string MaKS { get; set; } = string.Empty;
        public string TenLoaiPhong { get; set; } = string.Empty;
        public decimal GiaDem { get; set; }
        public string GhiChu { get; set; } = string.Empty;
        public int ThuTu { get; set; } = 1;

        public string GiaDemFormatted => GiaDem.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/đêm";
        public string DisplayCombo => string.IsNullOrWhiteSpace(GhiChu)
            ? $"{TenLoaiPhong} — {GiaDemFormatted}"
            : $"{TenLoaiPhong} — {GiaDemFormatted} ({GhiChu})";
    }

    public class KhachSanModel
    {
        public string MaKS { get; set; } = string.Empty;
        public string TenKS { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public int HangSao { get; set; } = 3;
        public decimal GiaPhongDon { get; set; }
        public decimal GiaPhongDoi { get; set; }
        public decimal GiaPhongVIP { get; set; }
        public List<LoaiPhongKsModel> DanhSachLoaiPhong { get; set; } = new();

        public string HangSaoDisplay => new string('★', HangSao);
        public string DisplayCombo => $"{TenKS} ({HangSao}★)";
        public string GiaPhongDonFormatted => GiaPhongDon.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string GiaPhongDoiFormatted => GiaPhongDoi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string GiaPhongVIPFormatted => GiaPhongVIP.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
    }

    public class DatPhongKsModel
    {
        public string MaDatPhong { get; set; } = string.Empty;
        public string MaDK { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string MaKS { get; set; } = string.Empty;
        public string TenKS { get; set; } = string.Empty;
        public string LoaiPhong { get; set; } = "Đôi Standard";
        public int SoLuongPhong { get; set; } = 1;
        public int SoDem { get; set; } = 1;
        public DateTime NgayNhan { get; set; }
        public DateTime NgayTra { get; set; }
        public decimal DonGia { get; set; }
        public decimal TongChiPhi => SoLuongPhong * SoDem * DonGia;
        public string TrangThai { get; set; } = "Đã xác nhận";

        public string NgayNhanFormatted => NgayNhan.ToString("dd/MM/yyyy");
        public string NgayTraFormatted => NgayTra.ToString("dd/MM/yyyy");
        public string DonGiaFormatted => DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongChiPhiFormatted => TongChiPhi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        public string TrangThaiDisplay => ServiceStatusHelper.ToConfirmOrCancelDisplay(TrangThai);
        public string TrangThaiBgColor => ServiceStatusHelper.GetBgColor(TrangThaiDisplay);
        public string TrangThaiTextColor => ServiceStatusHelper.GetTextColor(TrangThaiDisplay);
    }

    internal static class ServiceStatusHelper
    {
        public static string ToConfirmOrCancelDisplay(string? status)
        {
            string s = (status ?? "").Trim().ToLower();
            if (s == "da_huy" || s.Contains("hủy") || s.Contains("huy"))
                return "Đã hủy";
            return "Đã xác nhận";
        }

        public static string GetBgColor(string displayStatus) => displayStatus == "Đã hủy" ? "#FEE2E2" : "#DCFCE7";
        public static string GetTextColor(string displayStatus) => displayStatus == "Đã hủy" ? "#DC2626" : "#059669";
    }

    // ================= 3. NHÀ HÀNG & ĐẶT BÀN =================
    public class NhaHangModel
    {
        public string MaNH { get; set; } = string.Empty;
        public string TenNH { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DacSan { get; set; } = string.Empty;
        public decimal GiaSuatAn { get; set; }

        public string GiaSuatAnFormatted => GiaSuatAn.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/suất";
    }

    public class DatBanNhModel
    {
        public string MaDatBan { get; set; } = string.Empty;
        public string MaDK { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string MaNH { get; set; } = string.Empty;
        public string TenNH { get; set; } = string.Empty;
        public int SoLuongBan { get; set; } = 1;
        public int SoSuatAn { get; set; } = 1;
        public string BuaAn { get; set; } = "Trưa";
        public DateTime NgayAn { get; set; }
        public decimal DonGiaSuat { get; set; }
        public decimal TongChiPhi => SoSuatAn * DonGiaSuat;
        public string TrangThai { get; set; } = "Đã xác nhận";

        public string NgayAnFormatted => NgayAn.ToString("dd/MM/yyyy");
        public string DonGiaSuatFormatted => DonGiaSuat.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongChiPhiFormatted => TongChiPhi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        public string TrangThaiDisplay => ServiceStatusHelper.ToConfirmOrCancelDisplay(TrangThai);
        public string TrangThaiBgColor => ServiceStatusHelper.GetBgColor(TrangThaiDisplay);
        public string TrangThaiTextColor => ServiceStatusHelper.GetTextColor(TrangThaiDisplay);
    }

    // ================= 3b. ĐỐI TÁC XE & THUÊ XE DU LỊCH =================
    public class DoiTacXeModel
    {
        public string MaNhaXe { get; set; } = string.Empty;
        public string TenNhaXe { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string LoaiXe { get; set; } = string.Empty;
        public string BienSoXe { get; set; } = string.Empty;
        public int SoChoNgoi { get; set; } = 29;
        public decimal GiaThueNgay { get; set; }

        public string GiaThueNgayFormatted => GiaThueNgay.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/ngày";
        public string DisplayCombo => $"{TenNhaXe} — {LoaiXe} ({SoChoNgoi} chỗ)";
    }

    public class DatXeTourModel
    {
        public string MaDatXe { get; set; } = string.Empty;
        public string MaDK { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public int SoLuongKhach { get; set; }
        public string MaNhaXe { get; set; } = string.Empty;
        public string TenNhaXe { get; set; } = string.Empty;
        public string LoaiXe { get; set; } = string.Empty;
        public string BienSoXe { get; set; } = string.Empty;
        public int SoChoNgoi { get; set; }
        public DateTime NgayDon { get; set; }
        public DateTime NgayTra { get; set; }
        public int SoLuongXe { get; set; } = 1;
        public decimal DonGia { get; set; }
        public decimal TongChiPhi => SoLuongXe * DonGia;
        public string TrangThai { get; set; } = "Đã xác nhận";

        public string NgayDonFormatted => NgayDon.ToString("dd/MM/yyyy");
        public string NgayTraFormatted => NgayTra.ToString("dd/MM/yyyy");
        public string DonGiaFormatted => DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongChiPhiFormatted => TongChiPhi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string XeDetailDisplay => string.IsNullOrWhiteSpace(BienSoXe) ? LoaiXe : $"{LoaiXe} ({BienSoXe})";

        public string TrangThaiDisplay => ServiceStatusHelper.ToConfirmOrCancelDisplay(TrangThai);
        public string TrangThaiBgColor => ServiceStatusHelper.GetBgColor(TrangThaiDisplay);
        public string TrangThaiTextColor => ServiceStatusHelper.GetTextColor(TrangThaiDisplay);
    }

    // ================= 4. THẮNG CẢNH & DI TÍCH =================
    public class DiaDiemThamQuanModel
    {
        public string MaDiaDiem { get; set; } = string.Empty;
        public string TenDiaDiem { get; set; } = string.Empty;
        public string DiaChi { get; set; } = "Tỉnh Bạc Liêu";

        private string _moTa = "không có";
        public string MoTa
        {
            get => string.IsNullOrWhiteSpace(_moTa) ? "không có" : _moTa;
            set => _moTa = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public decimal GiaVe { get; set; }
        public string ChuDe { get; set; } = string.Empty;
        public string HinhAnh { get; set; } = string.Empty;

        public string GiaVeFormatted => GiaVe == 0 ? "0 đ (Miễn phí)" : GiaVe.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/vé";
        public string? HinhAnhFullPath => Helpers.ImageAssetHelper.ResolvePlaceImagePath(HinhAnh);
    }

    public class TourDiaDiemModel
    {
        public string MaTour { get; set; } = string.Empty;
        public string MaDiaDiem { get; set; } = string.Empty;
        public string TenDiaDiem { get; set; } = string.Empty;
        public int ThuTuThamQuan { get; set; }
        public decimal GiaVe { get; set; }
        public string MoTa { get; set; } = string.Empty;
        public string HinhAnh { get; set; } = string.Empty;

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public string GiaVeFormatted => GiaVe <= 0 ? "0 đ (Miễn phí)" : GiaVe.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string? HinhAnhFullPath => Helpers.ImageAssetHelper.ResolvePlaceImagePath(HinhAnh);
    }

    // ================= 4b. ĐỊNH MỨC GÓI TOUR CHUẨN (TOUR_KHACHSAN, TOUR_NHAHANG, CHIẾT TÍNH GIÁ) =================
    public class TourKhachSanModel
    {
        public string MaTourKS { get; set; } = string.Empty;
        public string MaTour { get; set; } = string.Empty;
        public string MaKS { get; set; } = string.Empty;
        public string TenKS { get; set; } = string.Empty;
        public int HangSao { get; set; } = 3;
        public string DiaChiKS { get; set; } = string.Empty;
        public string MaLoaiPhong { get; set; } = string.Empty;
        public string TenLoaiPhong { get; set; } = string.Empty;
        public decimal DonGiaDem { get; set; }
        public int SoDem { get; set; } = 1;
        public int SoKhachMoiPhong { get; set; } = 2;

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public decimal TongTienPhong => DonGiaDem * SoDem;
        public decimal ChiPhiMoiKhach => SoKhachMoiPhong > 0
            ? Math.Round(TongTienPhong / SoKhachMoiPhong, 0, MidpointRounding.AwayFromZero)
            : TongTienPhong;

        public string HangSaoDisplay => new string('★', Math.Clamp(HangSao, 1, 5));
        public string DonGiaDemFormatted => DonGiaDem.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/đêm";
        public string ChiPhiMoiKhachFormatted => ChiPhiMoiKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/khách";
        public string QuyCachDisplay => $"{TenLoaiPhong} • {SoDem} đêm • {SoKhachMoiPhong} khách/phòng";
    }

    public class TourNhaHangModel
    {
        public string MaTourNH { get; set; } = string.Empty;
        public string MaTour { get; set; } = string.Empty;
        public string MaNH { get; set; } = string.Empty;
        public string TenNH { get; set; } = string.Empty;
        public string DiaChiNH { get; set; } = string.Empty;
        public string DacSan { get; set; } = string.Empty;
        public string BuaAn { get; set; } = "Trưa";
        public int SoBuaAn { get; set; } = 1;
        public decimal DonGiaSuat { get; set; }

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        public decimal ChiPhiMoiKhach => SoBuaAn * DonGiaSuat;
        public string DonGiaSuatFormatted => DonGiaSuat.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/suất";
        public string ChiPhiMoiKhachFormatted => ChiPhiMoiKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ/khách";
        public string QuyCachDisplay => $"{SoBuaAn} bữa ({BuaAn}) × {DonGiaSuat:#,##0} đ";
    }

    public class TourCostBreakdownRow
    {
        public string NhomDichVu { get; set; } = string.Empty;
        public string TenDichVu { get; set; } = string.Empty;
        public string QuyCachTinh { get; set; } = string.Empty;
        public decimal DonGiaGoc { get; set; }
        public decimal ChiPhiMoiKhach { get; set; }
        public string GhiChu { get; set; } = string.Empty;

        public string DonGiaGocFormatted => DonGiaGoc <= 0 ? "0 đ" : DonGiaGoc.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiMoiKhachFormatted => ChiPhiMoiKhach <= 0 ? "0 đ" : ChiPhiMoiKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        public string BadgeBg => NhomDichVu switch
        {
            "Khách sạn" => "#E0F2FE",
            "Nhà hàng" => "#FEF3C7",
            "Thắng cảnh" => "#FCE7F3",
            "Hướng dẫn viên" => "#F3E8FF",
            "Phương tiện" => "#DCFCE7",
            _ => "#F1F5F9"
        };

        public string BadgeFg => NhomDichVu switch
        {
            "Khách sạn" => "#0369A1",
            "Nhà hàng" => "#B45309",
            "Thắng cảnh" => "#BE185D",
            "Hướng dẫn viên" => "#7C3AED",
            "Phương tiện" => "#047857",
            _ => "#475569"
        };
    }

    // ================= 5. BÁO CÁO DOANH THU & LỢI NHUẬN GỘP =================
    public class BaoCaoLoiNhuanModel
    {
        public string MaDK { get; set; } = string.Empty;
        public string MaTour { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string TenTour { get; set; } = string.Empty;
        public string PhanLoai { get; set; } = string.Empty;
        public string MuaDuLich { get; set; } = "Quanh năm";
        public string TrangThaiTour { get; set; } = string.Empty;
        public DateTime NgayKhoiHanh { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public int SoLuongKhach { get; set; }
        public decimal DonGiaVe { get; set; }
        public string PhuongThucThanhToan { get; set; } = "Chuyển khoản";
        public string LoaiPhuongTien { get; set; } = string.Empty;
        public string NguoiTao { get; set; } = string.Empty;
        public string TrangThaiDangKy { get; set; } = string.Empty;
        public decimal DoanhThu { get; set; }
        public decimal DaThu { get; set; }
        public decimal ConLai { get; set; }
        public decimal ChiPhiKhachSan { get; set; }
        public decimal ChiPhiNhaHang { get; set; }
        public decimal ChiPhiHDV { get; set; }
        public decimal ChiPhiXe { get; set; }
        public decimal ChiPhiVeThamQuan { get; set; }
        public decimal TongChiPhi { get; set; }
        public decimal LoiNhuanGop { get; set; }

        public int SoNgay => Math.Max(1, (NgayKetThuc.Date - NgayKhoiHanh.Date).Days + 1);
        public decimal TySuatLoiNhuan => DoanhThu > 0 ? (LoiNhuanGop / DoanhThu) * 100m : 0m;
        public decimal ChiPhiBinhQuanKhach => (!IsDaHuy && SoLuongKhach > 0) ? TongChiPhi / SoLuongKhach : 0m;
        public decimal LoiNhuanBinhQuanKhach => (!IsDaHuy && SoLuongKhach > 0) ? LoiNhuanGop / SoLuongKhach : 0m;
        public bool IsLoVon => LoiNhuanGop < 0;
        public bool IsTourHoanThanh => (TrangThaiTour ?? "").Contains("hoàn thành", StringComparison.OrdinalIgnoreCase);
        public bool IsDaHuy
        {
            get
            {
                string s = (TrangThaiDangKy ?? "").Trim().ToLower();
                return s == "da_huy" || s.Contains("hủy") || s.Contains("huy");
            }
        }

        public string NgayKhoiHanhFormatted => NgayKhoiHanh.ToString("dd/MM/yyyy");
        public string NgayKetThucFormatted => NgayKetThuc.ToString("dd/MM/yyyy");
        public string DonGiaVeFormatted => DonGiaVe.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string DoanhThuFormatted => DoanhThu.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string DaThuFormatted => DaThu.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ConLaiFormatted => ConLai.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiKSFormatted => ChiPhiKhachSan.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiNHFormatted => ChiPhiNhaHang.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiHDVFormatted => ChiPhiHDV.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiXeFormatted => ChiPhiXe.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiVeFormatted => ChiPhiVeThamQuan.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongChiPhiFormatted => TongChiPhi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string LoiNhuanGopFormatted => LoiNhuanGop.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string LoiNhuanKhachFormatted => IsDaHuy ? "0 đ" : LoiNhuanBinhQuanKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiKhachFormatted => IsDaHuy ? "0 đ" : ChiPhiBinhQuanKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TySuatFormatted => $"{TySuatLoiNhuan:F1}%";

        public string LoiNhuanTextColor => IsLoVon ? "#DC2626" : "#059669";
        public string ConLaiTextColor => ConLai > 0 ? "#D97706" : "#64748B";

        public string TrangThaiBgColor
        {
            get
            {
                if (IsDaHuy) return "#FEE2E2";
                if (TrangThaiDangKy.Contains("thanh toán đủ", StringComparison.OrdinalIgnoreCase)) return "#DCFCE7";
                if (TrangThaiDangKy.Contains("đặt cọc", StringComparison.OrdinalIgnoreCase)) return "#FEF3C7";
                return "#E0F2FE";
            }
        }

        public string TrangThaiTextColor
        {
            get
            {
                if (IsDaHuy) return "#DC2626";
                if (TrangThaiDangKy.Contains("thanh toán đủ", StringComparison.OrdinalIgnoreCase)) return "#059669";
                if (TrangThaiDangKy.Contains("đặt cọc", StringComparison.OrdinalIgnoreCase)) return "#D97706";
                return "#0284C7";
            }
        }

        public string TrangThaiTourBgColor
        {
            get
            {
                string st = (TrangThaiTour ?? "").ToLower();
                if (st.Contains("hoàn thành")) return "#DCFCE7";
                if (st.Contains("hủy")) return "#FEE2E2";
                if (st.Contains("ngưng")) return "#FEF3C7";
                if (st.Contains("đủ chỗ")) return "#EDE9FE";
                if (st.Contains("đang nhận")) return "#E0F2FE";
                return "#F0FDFA";
            }
        }

        public string TrangThaiTourTextColor
        {
            get
            {
                string st = (TrangThaiTour ?? "").ToLower();
                if (st.Contains("hoàn thành")) return "#047857";
                if (st.Contains("hủy")) return "#DC2626";
                if (st.Contains("ngưng")) return "#B45309";
                if (st.Contains("đủ chỗ")) return "#6D28D9";
                if (st.Contains("đang nhận")) return "#0369A1";
                return "#0F766E";
            }
        }
    }

    public class BaoCaoTheoTourModel
    {
        public string MaTour { get; set; } = string.Empty;
        public string TenTour { get; set; } = string.Empty;
        public string PhanLoai { get; set; } = string.Empty;
        public string MuaDuLich { get; set; } = "Quanh năm";
        public string TrangThaiTour { get; set; } = string.Empty;
        public int SoDoan { get; set; }
        public int SoDoanHuy { get; set; }
        public int TongKhach { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal DaThu { get; set; }
        public decimal ConLai { get; set; }
        public decimal ChiPhiKhachSan { get; set; }
        public decimal ChiPhiNhaHang { get; set; }
        public decimal ChiPhiHDV { get; set; }
        public decimal ChiPhiXe { get; set; }
        public decimal ChiPhiVeThamQuan { get; set; }
        public decimal TongChiPhi { get; set; }
        public decimal LoiNhuanGop { get; set; }
        public double TyTrongDoanhThu { get; set; }

        public decimal TySuatLoiNhuan => DoanhThu > 0 ? (LoiNhuanGop / DoanhThu) * 100m : 0m;
        public decimal LoiNhuanBinhQuanKhach => TongKhach > 0 ? LoiNhuanGop / TongKhach : 0m;
        public bool IsLoVon => LoiNhuanGop < 0;

        public string SoDoanDisplay => SoDoanHuy > 0 ? $"{SoDoan} (+{SoDoanHuy} hủy)" : SoDoan.ToString();
        public string DoanhThuFormatted => DoanhThu.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string DaThuFormatted => DaThu.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ConLaiFormatted => ConLai.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiKSFormatted => ChiPhiKhachSan.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiNHFormatted => ChiPhiNhaHang.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiHDVFormatted => ChiPhiHDV.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiXeFormatted => ChiPhiXe.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string ChiPhiVeFormatted => ChiPhiVeThamQuan.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TongChiPhiFormatted => TongChiPhi.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string LoiNhuanGopFormatted => LoiNhuanGop.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string LoiNhuanKhachFormatted => LoiNhuanBinhQuanKhach.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TySuatFormatted => $"{TySuatLoiNhuan:F1}%";
        public string TyTrongFormatted => $"{TyTrongDoanhThu:F1}%";
        public string LoiNhuanTextColor => IsLoVon ? "#DC2626" : "#059669";
    }

    public class ChiTietChiPhiDichVuItem
    {
        public string MaDK { get; set; } = string.Empty;
        public string TenDoan { get; set; } = string.Empty;
        public string MaTour { get; set; } = string.Empty;
        public string TenTour { get; set; } = string.Empty;
        public DateTime NgayKhoiHanh { get; set; }
        public string NhomDichVu { get; set; } = string.Empty;
        public string MaThamChieu { get; set; } = string.Empty;
        public string TenDichVu { get; set; } = string.Empty;
        public string ThoiGianThucHien { get; set; } = string.Empty;
        public string SoLuongQuyCach { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public string DonViTinh { get; set; } = string.Empty;
        public string ChiTiet { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public decimal ThanhTien { get; set; }
        public double TyTrongChiPhi { get; set; }
        public string GhiChu { get; set; } = string.Empty;

        public string DoanVaTourDisplay => string.IsNullOrWhiteSpace(TenTour) ? TenDoan : $"{TenDoan} ({MaTour})";
        public string DonGiaFormatted => DonGia == 0 && NhomDichVu == "Vé thắng cảnh"
            ? "Miễn phí (0 đ)"
            : (string.IsNullOrWhiteSpace(DonViTinh)
                ? DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ"
                : $"{DonGia.ToString("#,##0", CultureInfo.InvariantCulture)} đ/{DonViTinh}");
        public string ThanhTienFormatted => ThanhTien.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string TyTrongFormatted => $"{TyTrongChiPhi:F1}%";
        public bool IsDaHuy => string.Equals(TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase);

        public string NhomBgColor => NhomDichVu switch
        {
            "Khách sạn" => "#E0F2FE",
            "Nhà hàng" => "#FEF3C7",
            "Hướng dẫn viên" => "#F3E8FF",
            "Phương tiện xe" or "Vận chuyển xe" => "#DCFCE7",
            _ => "#FCE7F3"
        };
        public string NhomTextColor => NhomDichVu switch
        {
            "Khách sạn" => "#0369A1",
            "Nhà hàng" => "#B45309",
            "Hướng dẫn viên" => "#7C3AED",
            "Phương tiện xe" or "Vận chuyển xe" => "#047857",
            _ => "#BE185D"
        };
        public string TrangThaiBgColor => TrangThai switch
        {
            "Đã hủy" => "#FEE2E2",
            "Điều chỉnh chốt giá" => "#FEF3C7",
            _ => "#DCFCE7"
        };
        public string TrangThaiTextColor => TrangThai switch
        {
            "Đã hủy" => "#DC2626",
            "Điều chỉnh chốt giá" => "#B45309",
            _ => "#059669"
        };
    }
}
