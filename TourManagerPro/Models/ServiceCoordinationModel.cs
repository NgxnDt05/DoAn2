using System;

namespace TourManagerPro.Models
{
    public class ServiceCoordinationModel
    {
        public string LoaiDichVu { get; set; } = string.Empty;
        public string TenDoiTac { get; set; } = string.Empty;
        public string TourLienKet { get; set; } = string.Empty;
        public string QuyMo { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public string StatusColor { get; set; } = "#10B981";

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
