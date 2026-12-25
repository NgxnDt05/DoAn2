using System;
using System.Globalization;

namespace TourManagerPro.Models
{
    public class TourModel
    {
        public string MaTour { get; set; } = string.Empty;
        public string TenTour { get; set; } = string.Empty;
        public string PhanLoai { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public DateTime NgayKhoiHanh { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public int SoCho { get; set; }
        public int SoChoDaDangKy { get; set; }
        public int SoNgay { get; set; } = 2;
        public int SoDem { get; set; } = 1;
        public int SoKhachTieuChuan { get; set; }
        public string MaHDVMacDinh { get; set; } = string.Empty;
        public decimal ThuLaoHdvNgay { get; set; } = 700_000m;
        public string LoaiPhuongTienMacDinh { get; set; } = "Xe du lịch (29 - 35 chỗ)";
        public decimal ChiPhiXeNgay { get; set; } = 3_500_000m;
        public decimal TyLeLoiNhuan { get; set; } = 25m;
        public string TrangThai { get; set; } = string.Empty;

        private string _ghiChu = "không có";
        public string GhiChu
        {
            get => string.IsNullOrWhiteSpace(_ghiChu) ? "không có" : _ghiChu;
            set => _ghiChu = string.IsNullOrWhiteSpace(value) ? "không có" : value.Trim();
        }

        // Thuộc tính hiển thị đẹp mắt trên DataGrid
        public string DonGiaFormatted => DonGia <= 0
            ? "Chưa định giá"
            : DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string NgayKhoiHanhFormatted => NgayKhoiHanh.ToString("dd/MM/yyyy");
        public string NgayKetThucFormatted => NgayKetThuc.ToString("dd/MM/yyyy");
        public string TienDoChoDisplay => $"{SoChoDaDangKy}/{SoCho}";
        public double TyLeLapDay => SoCho > 0 ? Math.Min(100d, (double)SoChoDaDangKy / SoCho * 100d) : 0d;
        public int SoKhachTieuChuanEffective => SoKhachTieuChuan > 0 ? SoKhachTieuChuan : Math.Max(1, (int)Math.Ceiling(SoCho * 0.7));
        public string ThoiLuongDisplay => $"{Math.Max(1, SoNgay)} ngày {Math.Max(0, SoDem)} đêm";
        public string DisplayCombo => $"{MaTour} — {TenTour} ({DonGiaFormatted})";

        // Màu sắc Badge trạng thái theo chuẩn yêu cầu giao diện
        public string TrangThaiBgColor
        {
            get
            {
                string s = TrangThai.Trim().ToLower();
                if (s.Contains("ngưng") || s.Contains("ngung"))
                    return "#EDE9FE"; // Tím nhạt: Đã ngưng nhận khách
                if (s.Contains("đủ chỗ") || s.Contains("du cho") || s.Contains("het cho") || s.Contains("hết chỗ"))
                    return "#FEF3C7"; // Vàng cam báo hiệu số lượng vé đã đủ
                if (s.Contains("sẵn sàng") || s.Contains("san sang"))
                    return "#E0F2FE"; // Màu xanh dương
                if (s.Contains("hoàn thành") || s.Contains("hoan thanh"))
                    return "#F1F5F9"; // Xám khói
                if (s.Contains("hủy") || s.Contains("huy"))
                    return "#FEE2E2"; // Màu đỏ
                return "#DCFCE7"; // Đang nhận khách (Xanh lục giữ nguyên)
            }
        }

        public string TrangThaiTextColor
        {
            get
            {
                string s = TrangThai.Trim().ToLower();
                if (s.Contains("ngưng") || s.Contains("ngung"))
                    return "#7C3AED"; // Tím đậm: Đã ngưng nhận khách
                if (s.Contains("đủ chỗ") || s.Contains("du cho") || s.Contains("het cho") || s.Contains("hết chỗ"))
                    return "#D97706"; // Vàng cam đậm
                if (s.Contains("sẵn sàng") || s.Contains("san sang"))
                    return "#0284C7"; // Xanh dương đậm
                if (s.Contains("hoàn thành") || s.Contains("hoan thanh"))
                    return "#64748B"; // Xám khói đậm
                if (s.Contains("hủy") || s.Contains("huy"))
                    return "#DC2626"; // Đỏ đậm
                return "#059669"; // Xanh lục đậm
            }
        }

        /// <summary>
        /// Tính toán trạng thái tự động cho Tour dựa trên ngày hiện tại và số lượng khách đăng ký hợp lệ.
        /// Giữ nguyên trạng thái "Đã hủy", "Đã hoàn thành", và "Đã ngưng nhận khách" (chỉ lên "Đã hoàn thành" khi tới ngày kết thúc).
        /// </summary>
        public static string ComputeAutoStatus(
            string currentStatus,
            int soKhachDaDangKy,
            int soChoToiDa,
            DateTime ngayKhoiHanh,
            DateTime ngayKetThuc)
        {
            string s = (currentStatus ?? "").Trim().ToLower();

            if (s == "da_huy" || s.Contains("hủy") || s.Contains("huy"))
                return "Đã hủy";

            DateTime today = DateTime.Today;
            DateTime start = ngayKhoiHanh.Date;
            DateTime end = ngayKetThuc.Date < start ? start : ngayKetThuc.Date;

            if (s.Contains("ngưng") || s.Contains("ngung"))
                return end <= today ? "Đã hoàn thành" : "Đã ngưng nhận khách";

            if (s == "hoan_thanh" || s.Contains("hoàn thành") || s.Contains("hoan thanh"))
                return "Đã hoàn thành";

            if (end <= today)
                return "Đã hoàn thành";

            if (start <= today)
                return "Đã ngưng nhận khách";

            if (soChoToiDa > 0 && soKhachDaDangKy >= soChoToiDa)
                return "Đã đủ chỗ";

            if (soKhachDaDangKy > 0)
                return "Đang nhận khách";

            return "Sẵn sàng nhận khách";
        }

        public TourModel() { }

        public TourModel(string maTour, string tenTour, string phanLoai, decimal donGia, DateTime ngayKhoiHanh, int soCho, string trangThai, string ghiChu, DateTime? ngayKetThuc = null, int soChoDaDangKy = 0)
        {
            MaTour = maTour;
            TenTour = tenTour;
            PhanLoai = phanLoai;
            DonGia = donGia;
            NgayKhoiHanh = ngayKhoiHanh;
            NgayKetThuc = ngayKetThuc ?? ngayKhoiHanh.AddDays(1);
            SoCho = soCho;
            SoChoDaDangKy = soChoDaDangKy;
            TrangThai = trangThai;
            GhiChu = ghiChu;
        }
    }
}
