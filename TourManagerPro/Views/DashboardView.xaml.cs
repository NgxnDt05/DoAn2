using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly DatabaseService _dbService = DatabaseService.Instance;

        public DashboardView()
        {
            InitializeComponent();
            RegisterEvents();
            LoadDashboardData();
        }

        private void RegisterEvents()
        {
            // Sự kiện Click vào 4 Thẻ KPI để mở Cửa sổ Phân tích Sóng chi tiết (Phương án B)
            cardKpiTour.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.Tour);
            cardKpiKhach.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.Khach);
            cardKpiDoanhThu.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.DoanhThu);
            cardKpiHDV.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.HDV);
        }

        private void OpenKpiDetail(KpiDetailWindow.KpiType type)
        {
            var win = new KpiDetailWindow(type);
            var parent = Window.GetWindow(this);
            if (parent != null)
            {
                win.Owner = parent;
            }
            win.ShowDialog();
        }

        private void LoadDashboardData()
        {
            // 1. Tải danh sách Tour thực tế từ SQL Server
            var dbTours = _dbService.GetAllTours();
            dgvTourSapKhoiHanh.ItemsSource = dbTours.Take(5).ToList();

            // 2. Bảng Điều phối Dịch vụ liên kết tại Bạc Liêu
            var serviceList = new List<ServiceCoordinationModel>
            {
                new("Khách sạn", "Khách Sạn Bạc Liêu 4★", "TOUR001", "20 phòng", "Đã xác nhận", "#10B981"),
                new("Nhà hàng", "Ẩm Thực Giồng Nhãn", "TOUR001", "35 suất", "Đã xác nhận", "#10B981"),
                new("Xe du lịch", "Xe Universe 45 Chỗ Phương Trang", "TOUR002", "01 xe", "Sẵn sàng", "#0EA5E9"),
                new("Vé thắng cảnh", "Khu Điện Gió Bạc Liêu", "TOUR001", "35 vé", "Đã thanh toán", "#10B981"),
                new("Hướng dẫn viên", "HDV Lê Minh Triết", "TOUR001", "Trưởng đoàn", "Đang trực", "#8B5CF6")
            };
            dgvDieuPhoiDichVu.ItemsSource = serviceList;
        }
    }
}
