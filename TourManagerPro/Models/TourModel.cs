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
        public int SoCho { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public string GhiChu { get; set; } = string.Empty;

        // Thuộc tính hiển thị đẹp mắt trên DataGrid
        public string DonGiaFormatted => DonGia.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        public string NgayKhoiHanhFormatted => NgayKhoiHanh.ToString("dd/MM/yyyy");

        public TourModel() { }

        public TourModel(string maTour, string tenTour, string phanLoai, decimal donGia, DateTime ngayKhoiHanh, int soCho, string trangThai, string ghiChu)
        {
            MaTour = maTour;
            TenTour = tenTour;
            PhanLoai = phanLoai;
            DonGia = donGia;
            NgayKhoiHanh = ngayKhoiHanh;
            SoCho = soCho;
            TrangThai = trangThai;
            GhiChu = ghiChu;
        }
    }
}
