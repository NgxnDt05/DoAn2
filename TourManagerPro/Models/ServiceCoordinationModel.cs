using System;

namespace TourManagerPro.Models
{
    public class ServiceCoordinationModel
    {
        public string MaPhieu { get; set; } = string.Empty;
        public string LoaiDichVu { get; set; } = string.Empty;
        public string TenDoiTac { get; set; } = string.Empty;
        public string TourLienKet { get; set; } = string.Empty;
        public string QuyMo { get; set; } = string.Empty;
        public DateTime NgayThucHien { get; set; } = DateTime.Today;
        public string TrangThai { get; set; } = string.Empty;
        public string StatusColor { get; set; } = "#10B981";

        public string NgayFormatted => NgayThucHien.ToString("dd/MM/yyyy");
        public string DoiTacVaDoan => string.IsNullOrWhiteSpace(TourLienKet) ? TenDoiTac : $"{TenDoiTac} ({TourLienKet})";

        public string LoaiBgColor => LoaiDichVu switch
        {
            "Khách sạn" => "#E0F2FE",
            "Nhà hàng" => "#FEF3C7",
            "Phương tiện" or "Thuê xe" => "#DCFCE7",
            "Hướng dẫn viên" => "#F3E8FF",
            _ => "#F1F5F9"
        };

        public string LoaiTextColor => LoaiDichVu switch
        {
            "Khách sạn" => "#0369A1",
            "Nhà hàng" => "#B45309",
            "Phương tiện" or "Thuê xe" => "#047857",
            "Hướng dẫn viên" => "#7C3AED",
            _ => "#475569"
        };

        public string TrangThaiBgColor
        {
            get
            {
                string s = (TrangThai ?? "").Trim().ToLower();
                if (s.Contains("hủy") || s.Contains("huy")) return "#FEE2E2";
                if (s.Contains("phân công") || s.Contains("trực")) return "#F3E8FF";
                return "#DCFCE7";
            }
        }

        public string TrangThaiTextColor
        {
            get
            {
                string s = (TrangThai ?? "").Trim().ToLower();
                if (s.Contains("hủy") || s.Contains("huy")) return "#DC2626";
                if (s.Contains("phân công") || s.Contains("trực")) return "#7C3AED";
                return "#059669";
            }
        }

        public ServiceCoordinationModel() { }

        public ServiceCoordinationModel(string loaiDichVu, string tenDoiTac, string tourLienKet, string quyMo, string trangThai, string statusColor)
        {
            LoaiDichVu = loaiDichVu;
            TenDoiTac = tenDoiTac;
            TourLienKet = tourLienKet;
            QuyMo = quyMo;
            TrangThai = trangThai;
            StatusColor = statusColor;
        }
    }
}
