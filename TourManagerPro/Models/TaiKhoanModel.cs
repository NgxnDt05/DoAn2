using System;
using System.Linq;

namespace TourManagerPro.Models
{
    public class TaiKhoanModel
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string VaiTro { get; set; } = "DieuHanh";
        public bool TrangThai { get; set; } = true;
        public DateTime NgayTao { get; set; }

        public string EmailDisplay => !string.IsNullOrWhiteSpace(Email)
            ? Email
            : $"{TenDangNhap}@baclieutour.vn";

        public string VaiTroDisplay => VaiTro switch
        {
            "Admin" => "Quản trị viên",
            "DieuHanh" => "Điều hành tour",
            "KeToan" => "Kế toán",
            "KinhDoanh" => "Kinh doanh",
            "HuongDanVien" => "Hướng dẫn viên",
            _ => VaiTro
        };

        public string VaiTroBgColor => VaiTro switch
        {
            "Admin" => "#1D4ED8",
            "DieuHanh" => "#047857",
            "KeToan" => "#6D28D9",
            "KinhDoanh" => "#B45309",
            _ => "#334155"
        };

        public string VaiTroTextColor => "#FFFFFF";

        public string Initials
        {
            get
            {
                var words = (HoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length >= 2)
                {
                    return (words[^2][0].ToString() + words[^1][0].ToString()).ToUpper();
                }
                if (words.Length == 1 && words[0].Length >= 2)
                {
                    return words[0].Substring(0, 2).ToUpper();
                }
                string fallback = string.IsNullOrWhiteSpace(TenDangNhap) ? "AD" : TenDangNhap;
                return fallback.Length >= 2 ? fallback.Substring(0, 2).ToUpper() : fallback.ToUpper();
            }
        }
    }
}
