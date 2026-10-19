using System;
using System.Collections.Generic;
using System.Windows.Controls;
using TourManagerPro.Models;

namespace TourManagerPro.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
            LoadMockData();
        }

        private void LoadMockData()
        {
            // Danh sách Tour Bạc Liêu sắp khởi hành
            var tourList = new List<TourModel>
            {
                new("BL-001", "Tour Nhà Công Tử Bạc Liêu - Cánh Đồng Điện Gió - Quán Âm Phật Đài", 
                    "Tour Văn hóa", 750000m, DateTime.Now.AddDays(2), 35, "Đang nhận khách", "Điểm đến tiêu biểu"),
                new("BL-002", "Hành Hương Tâm Linh: Nhà Thờ Tắc Sậy (Cha Diệp) - Chùa Ghôsitaram", 
                    "Tour Tâm linh", 650000m, DateTime.Now.AddDays(3), 45, "Sẵn sàng", "Hành hương Nam Bộ"),
                new("BL-003", "Sinh Thái: Vườn Chim Bạc Liêu - Rừng Ngập Mặn Nhà Mát", 
                    "Tour Sinh thái", 1250000m, DateTime.Now.AddDays(5), 25, "Đang nhận khách", "Trải nghiệm thiên nhiên"),
                new("BL-004", "Di Sản Đờn Ca Tài Tử: Khu Lưu Niệm Cao Văn Lầu - Tháp Cổ Vĩnh Hưng", 
                    "Tour Văn hóa", 850000m, DateTime.Now.AddDays(7), 30, "Đã đủ chỗ", "Di sản UNESCO"),
                new("BL-005", "Liên Tuyến Nghỉ Dưỡng: Bạc Liêu - Cà Mau Đất Mũi (2N1Đ)", 
                    "Tour Liên tỉnh", 2850000m, DateTime.Now.AddDays(10), 20, "Sẵn sàng", "Nghỉ dưỡng cao cấp")
            };
            dgvTourSapKhoiHanh.ItemsSource = tourList;

            // Bảng Điều phối Dịch vụ liên kết tại Bạc Liêu
            var serviceList = new List<ServiceCoordinationModel>
            {
                new("Khách sạn", "Khách Sạn Bạc Liêu 4★", "BL-005", "20 phòng", "Đã xác nhận", "#10B981"),
                new("Nhà hàng", "Ẩm Thực Giồng Nhãn", "BL-001", "35 suất", "Đã xác nhận", "#10B981"),
                new("Xe du lịch", "Xe Universe 45 Chỗ BLU", "BL-002", "01 xe", "Sẵn sàng", "#0EA5E9"),
                new("Vé thắng cảnh", "Khu Điện Gió Bạc Liêu", "BL-001", "35 vé", "Đã thanh toán", "#10B981"),
                new("Hướng dẫn viên", "HDV Trần Quốc Toàn", "BL-001", "Trưởng đoàn", "Đang trực", "#8B5CF6")
            };
            dgvDieuPhoiDichVu.ItemsSource = serviceList;
        }
    }
}
