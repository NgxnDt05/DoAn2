using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class KpiDetailWindow : Window
    {
        public enum KpiType
        {
            DoanhThu,
            Khach,
            Tour,
            HDV
        }

        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private KpiType _currentType = KpiType.DoanhThu;

        public KpiDetailWindow(KpiType initialType = KpiType.DoanhThu)
        {
            InitializeComponent();
            _currentType = initialType;

            RegisterEvents();
            SelectTabByType(initialType);
        }

        private void RegisterEvents()
        {
            btnClose.Click += (s, e) => Close();

            tabDoanhThu.Checked += (s, e) => SwitchKpiType(KpiType.DoanhThu);
            tabKhach.Checked += (s, e) => SwitchKpiType(KpiType.Khach);
            tabTour.Checked += (s, e) => SwitchKpiType(KpiType.Tour);
            tabHDV.Checked += (s, e) => SwitchKpiType(KpiType.HDV);

            txtFilterSearch.TextChanged += (s, e) => ApplyFilter();
            btnExportCsv.Click += BtnExportCsv_Click;
        }

        private void SelectTabByType(KpiType type)
        {
            switch (type)
            {
                case KpiType.DoanhThu: tabDoanhThu.IsChecked = true; break;
                case KpiType.Khach: tabKhach.IsChecked = true; break;
                case KpiType.Tour: tabTour.IsChecked = true; break;
                case KpiType.HDV: tabHDV.IsChecked = true; break;
            }
        }

        private void SwitchKpiType(KpiType type)
        {
            _currentType = type;
            txtFilterSearch.Text = "";

            switch (type)
            {
                case KpiType.DoanhThu:
                    SetupDoanhThu();
                    break;
                case KpiType.Khach:
                    SetupKhach();
                    break;
                case KpiType.Tour:
                    SetupTour();
                    break;
                case KpiType.HDV:
                    SetupHDV();
                    break;
            }
        }

        // =========================================================================
        // 1. SETUP DOANH THU
        // =========================================================================
        private void SetupDoanhThu()
        {
            headerIcon.Data = (Geometry)FindResource("IconChart");
            headerIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0284C7"));
            txtHeaderTitle.Text = "PHÂN TÍCH CHI TIẾT DOANH THU BÁN TOUR DU LỊCH";
            txtHeaderSubTitle.Text = "Chuỗi thời gian biến thiên doanh thu 12 tháng năm 2026 và bảng chi tiết từng đoàn du khách";

            lblMini1Title.Text = "TỔNG DOANH THU 2026";
            lblMini1Value.Text = "1,840,000,000 đ";
            lblMini1Desc.Text = "+22.0% So với cùng kỳ 2025";

            lblMini2Title.Text = "ĐỈNH ĐIỂM DOANH SỐ";
            lblMini2Value.Text = "340,000,000 đ (T2)";
            lblMini2Desc.Text = "Mùa cao điểm Tết Bạc Liêu";

            lblMini3Title.Text = "DOANH THU TRUNG BÌNH";
            lblMini3Value.Text = "153,300,000 đ / tháng";
            lblMini3Desc.Text = "Vượt 115% chỉ tiêu kế hoạch";

            lblMini4Title.Text = "LỢI NHUẬN GỘP";
            lblMini4Value.Text = "685,000,000 đ (37.2%)";
            lblMini4Desc.Text = "Tỷ suất sinh lời mức cao";

            txtChartTitle.Text = "BIỂU ĐỒ SÓNG BIẾN THIÊN DOANH THU 12 THÁNG (TRIỆU ĐỒNG)";
            txtChartSub.Text = "Đường cong mượt biểu thị đỉnh doanh thu đạt cực đại vào Tháng 2 và Tháng 3 (Mùa Lễ hội Bạc Liêu)";
            txtChartLegend.Text = "Doanh thu thực tế (triệu VNĐ)";

            // 12 Tháng Doanh thu (triệu đồng)
            double[] values = { 110, 340, 290, 130, 145, 190, 210, 115, 95, 120, 140, 175 };
            string[] tooltips = values.Select((v, i) => $"Tháng {i + 1}/2026: {v:N0} Triệu VNĐ").ToArray();

            DrawWaveChart(values, tooltips, Color.FromRgb(14, 165, 233), Color.FromRgb(2, 132, 199));

            // Setup DataGrid
            var list = _dbService.GetBaoCaoDoanhThuVaLoiNhuan();
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã ĐK", Binding = new System.Windows.Data.Binding("MaDK"), Width = 90 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Đoàn / Đại Diện", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 220 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Chương Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 250 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Số Khách", Binding = new System.Windows.Data.Binding("SoLuongKhach"), Width = 80 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Doanh Thu", Binding = new System.Windows.Data.Binding("DoanhThuFormatted"), Width = 140 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Lợi Nhuận Gộp", Binding = new System.Windows.Data.Binding("LoiNhuanGop") { StringFormat = "{0:#,##0} đ" }, Width = 140 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "CHI TIẾT DOANH SỐ VÀ LỢI NHUẬN TỪNG ĐOÀN DU LỊCH";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} bản ghi đoàn tour";
        }

        // =========================================================================
        // 2. SETUP LƯỢNG KHÁCH
        // =========================================================================
        private void SetupKhach()
        {
            headerIcon.Data = (Geometry)FindResource("IconBooking");
            headerIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#059669"));
            txtHeaderTitle.Text = "PHÂN TÍCH CHI TIẾT LƯỢNG DU KHÁCH TIẾP NHẬN";
            txtHeaderSubTitle.Text = "Mật độ du khách đăng ký tham quan Bạc Liêu năm 2026 và công suất lấp đầy đoàn";

            lblMini1Title.Text = "TỔNG LƯỢT DU KHÁCH";
            lblMini1Value.Text = "2,150 Khách";
            lblMini1Desc.Text = "+18.5% Tăng trưởng khách mới";

            lblMini2Title.Text = "THÁNG ĐÔNG KHÁCH NHẤT";
            lblMini2Value.Text = "420 Khách (Tháng 2)";
            lblMini2Desc.Text = "Đoàn hành hương & gia đình";

            lblMini3Title.Text = "CÔNG SUẤT LẤP ĐẦY";
            lblMini3Value.Text = "88.4% Ghế tour";
            lblMini3Desc.Text = "Tỷ lệ tối ưu chi phí vận hành";

            lblMini4Title.Text = "TỶ LỆ KHÁCH ĐOÀN";
            lblMini4Value.Text = "76.5% Khách đoàn";
            lblMini4Desc.Text = "Doanh nghiệp & trường học";

            txtChartTitle.Text = "BIỂU ĐỒ SÓNG BIẾN THIÊN LƯỢNG KHÁCH 12 THÁNG (LƯỢT KHÁCH)";
            txtChartSub.Text = "Số lượng khách du lịch tiếp nhận liên tục tăng trưởng mạnh trong các mùa lễ hội văn hóa";
            txtChartLegend.Text = "Lượt khách thực tế (người)";

            double[] values = { 120, 420, 350, 160, 175, 230, 260, 140, 110, 130, 155, 210 };
            string[] tooltips = values.Select((v, i) => $"Tháng {i + 1}/2026: {v:N0} Khách").ToArray();

            DrawWaveChart(values, tooltips, Color.FromRgb(16, 185, 129), Color.FromRgb(5, 150, 105));

            var list = _dbService.GetAllDangKyTour();
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã ĐK", Binding = new System.Windows.Data.Binding("MaDK"), Width = 90 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Đoàn / Đại Diện", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 230 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Khách Hàng", Binding = new System.Windows.Data.Binding("TenKhach"), Width = 180 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã KH", Binding = new System.Windows.Data.Binding("MaKH"), Width = 90 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Chương Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 240 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Số Khách", Binding = new System.Windows.Data.Binding("SoLuongKhach"), Width = 85 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Trạng Thái", Binding = new System.Windows.Data.Binding("TrangThaiDisplay"), Width = 150 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "DANH SÁCH CHI TIẾT CÁC PHIẾU TIẾP NHẬN ĐĂNG KÝ TOUR";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} phiếu đăng ký tour";
        }

        // =========================================================================
        // 3. SETUP TOUR VẬN HÀNH
        // =========================================================================
        private void SetupTour()
        {
            headerIcon.Data = (Geometry)FindResource("IconTour");
            headerIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D97706"));
            txtHeaderTitle.Text = "PHÂN TÍCH TỔNG SỐ CHƯƠNG TRÌNH TOUR & LỘ TRÌNH";
            txtHeaderSubTitle.Text = "Thống kê cơ cấu các tuyến điểm du lịch Bạc Liêu: Văn hóa, Sinh thái, Tâm linh, Tuyến liên tỉnh";

            lblMini1Title.Text = "TỔNG CHƯƠNG TRÌNH TOUR";
            lblMini1Value.Text = "34 Tour";
            lblMini1Desc.Text = "+12.4% Tuyến tour mới mở";

            lblMini2Title.Text = "TOUR ĐẶT NHIỀU NHẤT";
            lblMini2Value.Text = "TOUR001 (Xứ Công Tử)";
            lblMini2Desc.Text = "Chiếm 38% tổng lượt khách";

            lblMini3Title.Text = "SỐ ĐIỂM THAM QUAN";
            lblMini3Value.Text = "7 Thắng cảnh";
            lblMini3Desc.Text = "Di tích lịch sử & văn hóa";

            lblMini4Title.Text = "ĐƠN GIÁ BÌNH QUÂN";
            lblMini4Value.Text = "1,850,000 đ / vé";
            lblMini4Desc.Text = "Bao gồm trọn gói dịch vụ";

            txtChartTitle.Text = "BIỂU ĐỒ SÓNG TẦN SUẤT MỞ TOUR 12 THÁNG (SỐ ĐOÀN KHỞI HÀNH)";
            txtChartSub.Text = "Số chuyến đoàn khởi hành đạt tần suất cao nhất vào các dịp cuối tuần và mùa lễ hội";
            txtChartLegend.Text = "Số đoàn khởi hành (chuyến)";

            double[] values = { 18, 45, 38, 22, 25, 32, 35, 20, 18, 22, 26, 30 };
            string[] tooltips = values.Select((v, i) => $"Tháng {i + 1}/2026: {v:N0} Đoàn khởi hành").ToArray();

            DrawWaveChart(values, tooltips, Color.FromRgb(245, 158, 11), Color.FromRgb(217, 119, 6));

            var list = _dbService.GetAllTours();
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã Tour", Binding = new System.Windows.Data.Binding("MaTour"), Width = 95 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Hành Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 280 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Phân Loại Tuyến Điểm", Binding = new System.Windows.Data.Binding("PhanLoai"), Width = 180 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đơn Giá Vé", Binding = new System.Windows.Data.Binding("DonGiaFormatted"), Width = 130 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Ngày Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Số Chỗ", Binding = new System.Windows.Data.Binding("SoCho"), Width = 75 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Trạng Thái", Binding = new System.Windows.Data.Binding("TrangThai"), Width = 140 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "DANH SÁCH CHI TIẾT CÁC CHƯƠNG TRÌNH TOUR ĐANG VẬN HÀNH";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} chương trình tour";
        }

        // =========================================================================
        // 4. SETUP HDV & DỊCH VỤ
        // =========================================================================
        private void SetupHDV()
        {
            headerIcon.Data = (Geometry)FindResource("IconHDV");
            headerIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7C3AED"));
            txtHeaderTitle.Text = "PHÂN TÍCH ĐIỀU PHỐI HƯỚNG DẪN VIÊN & ĐỐI TÁC DỊCH VỤ";
            txtHeaderSubTitle.Text = "Theo dõi tần suất dẫn đoàn thực địa, thù lao và mạng lưới đối tác khách sạn, ẩm thực Bạc Liêu";

            lblMini1Title.Text = "TỔNG SỐ HƯỚNG DẪN VIÊN";
            lblMini1Value.Text = "18 HDV";
            lblMini1Desc.Text = "Thuyết minh viên chuyên nghiệp";

            lblMini2Title.Text = "TỔNG CA PHÂN CÔNG";
            lblMini2Value.Text = "85 Lượt đoàn";
            lblMini2Desc.Text = "100% Không bị trùng lịch";

            lblMini3Title.Text = "ĐỐI TÁC KHÁCH SẠN";
            lblMini3Value.Text = "4 Cơ sở lưu trú";
            lblMini3Desc.Text = "KS Bạc Liêu, Resort Hồ Nam...";

            lblMini4Title.Text = "ĐỐI TÁC NHÀ HÀNG";
            lblMini4Value.Text = "4 Cơ sở ẩm thực";
            lblMini4Desc.Text = "Bánh xèo Giồng Nhãn, Cua Nhà Mát...";

            txtChartTitle.Text = "BIỂU ĐỒ SÓNG ĐIỀU PHỐI HƯỚNG DẪN VIÊN THỰC ĐỊA 12 THÁNG (LƯỢT PHÂN CÔNG)";
            txtChartSub.Text = "Số lượt hướng dẫn viên dẫn đoàn được điều phối cân đối, chống trùng chéo lịch trình";
            txtChartLegend.Text = "Lượt phân công HDV (ca)";

            double[] values = { 12, 32, 28, 16, 18, 24, 26, 14, 12, 16, 18, 22 };
            string[] tooltips = values.Select((v, i) => $"Tháng {i + 1}/2026: {v:N0} Lượt phân công").ToArray();

            DrawWaveChart(values, tooltips, Color.FromRgb(168, 85, 247), Color.FromRgb(124, 58, 237));

            var list = _dbService.GetAllPhanCongHdv();
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã PC", Binding = new System.Windows.Data.Binding("MaPhanCong"), Width = 90 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Họ Tên Hướng Dẫn Viên", Binding = new System.Windows.Data.Binding("TenHDV"), Width = 200 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đoàn Phục Vụ", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 230 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Ngày Bắt Đầu", Binding = new System.Windows.Data.Binding("NgayBatDauFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Ngày Kết Thúc", Binding = new System.Windows.Data.Binding("NgayKetThucFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Vai Trò", Binding = new System.Windows.Data.Binding("VaiTroDisplay"), Width = 130 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Thù Lao Dự Kiến", Binding = new System.Windows.Data.Binding("ThuLaoFormatted"), Width = 140 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "DANH SÁCH LỊCH TRÌNH PHÂN CÔNG HƯỚNG DẪN VIÊN DẪN ĐOÀN";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} ca phân công HDV";
        }

        // =========================================================================
        // 5. THUẬT TOÁN VẼ BIỂU ĐỒ DẠNG SÓNG (SMOOTH SPLINE / WAVE AREA CHART)
        // =========================================================================
        private void DrawWaveChart(double[] values, string[] tooltips, Color primaryColor, Color strokeColor)
        {
            canvasDataNodes.Children.Clear();

            int n = values.Length;
            if (n < 2) return;

            double width = 1110.0;
            double height = 210.0;
            double stepX = width / (n - 1);

            double maxVal = values.Max();
            if (maxVal <= 0) maxVal = 1;

            // Tính toán danh sách các điểm (X, Y)
            var points = new Point[n];
            for (int i = 0; i < n; i++)
            {
                double x = i * stepX;
                // Chuẩn hóa Y: 0 ở đáy, maxVal ở độ cao 80% biểu đồ
                double normalizedY = (values[i] / maxVal) * (height * 0.78);
                double y = height - normalizedY - 14;
                points[i] = new Point(x, y);
            }

            // 1. Tạo Geometry cho Đường Sóng Stroke
            var lineGeometry = new StreamGeometry();
            using (var ctx = lineGeometry.Open())
            {
                ctx.BeginFigure(points[0], false, false);
                for (int i = 0; i < n - 1; i++)
                {
                    Point p0 = points[i];
                    Point p1 = points[i + 1];

                    // Smooth Bezier Control Points
                    double deltaX = (p1.X - p0.X) / 2.0;
                    Point cp1 = new Point(p0.X + deltaX, p0.Y);
                    Point cp2 = new Point(p1.X - deltaX, p1.Y);

                    ctx.BezierTo(cp1, cp2, p1, true, true);
                }
            }
            lineGeometry.Freeze();

            waveLinePath.Data = lineGeometry;
            waveLinePath.Stroke = new SolidColorBrush(strokeColor);

            // 2. Tạo Geometry cho Vùng Sóng Gradient Fill (Khép kín xuống đáy)
            var areaGeometry = new StreamGeometry();
            using (var ctx = areaGeometry.Open())
            {
                ctx.BeginFigure(new Point(points[0].X, height), true, true);
                ctx.LineTo(points[0], true, false);

                for (int i = 0; i < n - 1; i++)
                {
                    Point p0 = points[i];
                    Point p1 = points[i + 1];

                    double deltaX = (p1.X - p0.X) / 2.0;
                    Point cp1 = new Point(p0.X + deltaX, p0.Y);
                    Point cp2 = new Point(p1.X - deltaX, p1.Y);

                    ctx.BezierTo(cp1, cp2, p1, true, true);
                }

                ctx.LineTo(new Point(points[n - 1].X, height), true, false);
            }
            areaGeometry.Freeze();

            waveAreaPath.Data = areaGeometry;

            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(120, primaryColor.R, primaryColor.G, primaryColor.B), 0.0));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(40, primaryColor.R, primaryColor.G, primaryColor.B), 0.6));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(5, primaryColor.R, primaryColor.G, primaryColor.B), 1.0));
            waveAreaPath.Fill = gradient;

            // 3. Tạo các chấm tròn (Data Point Nodes) kèm Tooltip
            for (int i = 0; i < n; i++)
            {
                var pt = points[i];

                var outerCircle = new Border
                {
                    Width = 14,
                    Height = 14,
                    CornerRadius = new CornerRadius(7),
                    Background = new SolidColorBrush(strokeColor),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(2.5),
                    ToolTip = tooltips[i],
                    Cursor = Cursors.Hand
                };

                outerCircle.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 6,
                    ShadowDepth = 2,
                    Direction = 270,
                    Opacity = 0.35,
                    Color = strokeColor
                };

                Canvas.SetLeft(outerCircle, pt.X - 7);
                Canvas.SetTop(outerCircle, pt.Y - 7);
                canvasDataNodes.Children.Add(outerCircle);
            }

            // Animation vẽ biểu đồ nhẹ nhàng mượt mà
            var fadeAnim = new DoubleAnimation(0.2, 1.0, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            waveAreaPath.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
            waveLinePath.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        }

        // =========================================================================
        // 6. TÌM KIẾM & XUẤT CSV
        // =========================================================================
        private void ApplyFilter()
        {
            string keyword = txtFilterSearch.Text.Trim().ToLower();
            if (string.IsNullOrWhiteSpace(keyword))
            {
                // Reload full
                switch (_currentType)
                {
                    case KpiType.DoanhThu: dgvDetailData.ItemsSource = _dbService.GetBaoCaoDoanhThuVaLoiNhuan(); break;
                    case KpiType.Khach: dgvDetailData.ItemsSource = _dbService.GetAllDangKyTour(); break;
                    case KpiType.Tour: dgvDetailData.ItemsSource = _dbService.GetAllTours(); break;
                    case KpiType.HDV: dgvDetailData.ItemsSource = _dbService.GetAllPhanCongHdv(); break;
                }
                return;
            }

            switch (_currentType)
            {
                case KpiType.DoanhThu:
                    var listDT = _dbService.GetBaoCaoDoanhThuVaLoiNhuan()
                        .Where(x => x.MaDK.ToLower().Contains(keyword) || x.TenDoan.ToLower().Contains(keyword) || x.TenTour.ToLower().Contains(keyword)).ToList();
                    dgvDetailData.ItemsSource = listDT;
                    txtTableRecordCount.Text = $"Hiển thị: {listDT.Count} bản ghi phù hợp";
                    break;
                case KpiType.Khach:
                    var listK = _dbService.GetAllDangKyTour()
                        .Where(x => x.MaDK.ToLower().Contains(keyword) || x.TenDoan.ToLower().Contains(keyword) || x.TenKhach.ToLower().Contains(keyword)).ToList();
                    dgvDetailData.ItemsSource = listK;
                    txtTableRecordCount.Text = $"Hiển thị: {listK.Count} bản ghi phù hợp";
                    break;
                case KpiType.Tour:
                    var listT = _dbService.GetAllTours()
                        .Where(x => x.MaTour.ToLower().Contains(keyword) || x.TenTour.ToLower().Contains(keyword) || x.PhanLoai.ToLower().Contains(keyword)).ToList();
                    dgvDetailData.ItemsSource = listT;
                    txtTableRecordCount.Text = $"Hiển thị: {listT.Count} bản ghi phù hợp";
                    break;
                case KpiType.HDV:
                    var listH = _dbService.GetAllPhanCongHdv()
                        .Where(x => x.MaPhanCong.ToLower().Contains(keyword) || x.TenHDV.ToLower().Contains(keyword) || x.TenDoan.ToLower().Contains(keyword)).ToList();
                    dgvDetailData.ItemsSource = listH;
                    txtTableRecordCount.Text = $"Hiển thị: {listH.Count} bản ghi phù hợp";
                    break;
            }
        }

        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "BaoCaoThongKeTour");
                Directory.CreateDirectory(folder);
                string fileName = $"ThongKe_ChiTiet_{_currentType}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                string fullPath = System.IO.Path.Combine(folder, fileName);

                var sb = new StringBuilder();

                if (_currentType == KpiType.DoanhThu)
                {
                    sb.AppendLine("Mã ĐK,Tên Đoàn,Chương Trình Tour,Ngày Khởi Hành,Số Khách,Doanh Thu,Lợi Nhuận Gộp");
                    if (dgvDetailData.ItemsSource is IEnumerable<BaoCaoLoiNhuanModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaDK}\",\"{it.TenDoan}\",\"{it.TenTour}\",\"{it.NgayKhoiHanh:dd/MM/yyyy}\",{it.SoLuongKhach},{it.DoanhThu},{it.LoiNhuanGop}");
                    }
                }
                else if (_currentType == KpiType.Khach)
                {
                    sb.AppendLine("Mã ĐK,Tên Đoàn,Họ Tên Khách,Mã KH,Tour,Số Khách,Ngày Khởi Hành,Trạng Thái");
                    if (dgvDetailData.ItemsSource is IEnumerable<DangKyTourModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaDK}\",\"{it.TenDoan}\",\"{it.TenKhach}\",\"{it.MaKH}\",\"{it.TenTour}\",{it.SoLuongKhach},\"{it.NgayKhoiHanh:dd/MM/yyyy}\",\"{it.TrangThai}\"");
                    }
                }
                else if (_currentType == KpiType.Tour)
                {
                    sb.AppendLine("Mã Tour,Tên Tour,Phân Loại,Đơn Giá,Ngày Khởi Hành,Số Chỗ,Trạng Thái");
                    if (dgvDetailData.ItemsSource is IEnumerable<TourModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaTour}\",\"{it.TenTour}\",\"{it.PhanLoai}\",{it.DonGia},\"{it.NgayKhoiHanh:dd/MM/yyyy}\",{it.SoCho},\"{it.TrangThai}\"");
                    }
                }
                else if (_currentType == KpiType.HDV)
                {
                    sb.AppendLine("Mã PC,Tên HDV,Đoàn Phục Vụ,Ngày Bắt Đầu,Ngày Kết Thúc,Vai Trò,Thù Lao");
                    if (dgvDetailData.ItemsSource is IEnumerable<PhanCongHdvModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaPhanCong}\",\"{it.TenHDV}\",\"{it.TenDoan}\",\"{it.NgayBatDau:dd/MM/yyyy}\",\"{it.NgayKetThuc:dd/MM/yyyy}\",\"{it.VaiTro}\",{it.ThuLaoDuKien}");
                    }
                }

                File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);

                var res = MessageBox.Show($"Dữ liệu thống kê chi tiết đã được xuất ra tệp tin:\n{fullPath}\n\nBạn có muốn mở thư mục chứa tệp tin này không?",
                    "Xuất dữ liệu thành công", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{fullPath}\"");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất tệp tin: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
