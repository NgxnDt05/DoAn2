using System;
using System.Collections.Generic;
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

        private sealed class MonthlyPointInfo
        {
            public int Month { get; set; }
            public double Value { get; set; }
            public string ShortLabel { get; set; } = string.Empty;
            public string TooltipText { get; set; } = string.Empty;
            public string DetailText { get; set; } = string.Empty;
            public string CompareText { get; set; } = string.Empty;
            public bool IsAboveAverage { get; set; }
        }

        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private KpiType _currentType = KpiType.DoanhThu;
        private bool _isInitializing = true;

        // Cached real SQL data
        private List<BaoCaoLoiNhuanModel> _baoCaoAll = new();
        private List<DangKyTourModel> _bookingsAll = new();
        private List<TourModel> _toursAll = new();
        private List<HuongDanVienModel> _hdvsAll = new();
        private List<PhanCongHdvModel> _phanCongAll = new();
        private List<KhachSanModel> _hotelsAll = new();
        private List<NhaHangModel> _restaurantsAll = new();
        private List<DiaDiemThamQuanModel> _attractionsAll = new();

        // Current chart render state (for pixel-exact responsive redraw on SizeChanged / point click)
        private MonthlyPointInfo[] _currentPoints = Array.Empty<MonthlyPointInfo>();
        private Color _currentStrokeColor = Color.FromRgb(2, 132, 199);
        private Color _currentSoftBgColor = Color.FromRgb(224, 242, 254);
        private Func<double, string> _currentYAxisFormatter = v => v.ToString("N0");
        private Func<double, string> _currentAvgFormatter = v => v.ToString("N1");
        private int _selectedMonthIndex = -1;

        public KpiDetailWindow(KpiType initialType = KpiType.DoanhThu)
        {
            InitializeComponent();
            _currentType = initialType;

            LoadAllRealData();
            InitYearSelector();
            RegisterEvents();

            _isInitializing = false;
            SelectTabByType(initialType);
            SwitchKpiType(initialType);
        }

        private void LoadAllRealData()
        {
            _baoCaoAll = _dbService.GetBaoCaoDoanhThuVaLoiNhuan(null, null, includeCancelled: false);
            _bookingsAll = _dbService.GetAllDangKyTour();
            _toursAll = _dbService.GetAllTours(syncStatuses: true);
            _hdvsAll = _dbService.GetAllHuongDanVien();
            _phanCongAll = _dbService.GetAllPhanCongHdv();
            _hotelsAll = _dbService.GetAllKhachSan();
            _restaurantsAll = _dbService.GetAllNhaHang();
            _attractionsAll = _dbService.GetAllDiaDiemThamQuan();
        }

        private HashSet<string> GetCancelledTourCodes()
            => new HashSet<string>(
                _toursAll.Where(t => string.Equals(t.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase)).Select(t => t.MaTour),
                StringComparer.OrdinalIgnoreCase);

        private HashSet<string> GetActiveBookingCodes()
        {
            var cancelledTours = GetCancelledTourCodes();
            return new HashSet<string>(
                _bookingsAll
                    .Where(d => !string.Equals(d.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase)
                             && !cancelledTours.Contains(d.MaTour))
                    .Select(d => d.MaDK),
                StringComparer.OrdinalIgnoreCase);
        }

        private (int Ready, int Leading, int OnLeave) ComputeHdvStatusBreakdown(HashSet<string> activeBookingCodes)
        {
            DateTime today = DateTime.Today;
            var leadingTodayIds = new HashSet<string>(
                _phanCongAll
                    .Where(p => activeBookingCodes.Contains(p.MaDK) && p.NgayBatDau.Date <= today && today <= p.NgayKetThuc.Date)
                    .Select(p => p.MaHDV),
                StringComparer.OrdinalIgnoreCase);

            int leading = 0, onLeave = 0, ready = 0;
            foreach (var h in _hdvsAll)
            {
                if (leadingTodayIds.Contains(h.MaHDV) || string.Equals(h.TrangThai, "dang_di_tour", StringComparison.OrdinalIgnoreCase))
                    leading++;
                else if (string.Equals(h.TrangThai, "nghi_phep", StringComparison.OrdinalIgnoreCase))
                    onLeave++;
                else
                    ready++;
            }
            return (ready, leading, onLeave);
        }

        private void InitYearSelector()
        {
            var years = new HashSet<int> { DateTime.Today.Year };
            foreach (var b in _baoCaoAll) years.Add(b.NgayKhoiHanh.Year);
            foreach (var d in _bookingsAll) years.Add(d.NgayKhoiHanh.Year);
            foreach (var t in _toursAll) years.Add(t.NgayKhoiHanh.Year);
            foreach (var p in _phanCongAll) years.Add(p.NgayBatDau.Year);

            // Mặc định chọn "Tất cả các năm" để 4 bảng phân tích khớp 100% với 4 thẻ KPI trên Tổng quan điều hành
            var items = new List<string> { "Tất cả các năm" };
            items.AddRange(years.OrderByDescending(y => y).Select(y => $"Năm {y}"));

            cboNamThongKe.ItemsSource = items;
            cboNamThongKe.SelectedIndex = 0;
        }

        private int? GetSelectedYear()
        {
            string s = cboNamThongKe.SelectedItem?.ToString() ?? "";
            if (s.StartsWith("Năm ") && int.TryParse(s.Substring(4), out int y))
                return y;
            return null;
        }

        private string GetSelectedYearLabel()
        {
            int? year = GetSelectedYear();
            return year.HasValue ? $"năm {year.Value}" : "tất cả các năm";
        }

        private void RegisterEvents()
        {
            btnClose.Click += (s, e) => Close();

            tabDoanhThu.Checked += (s, e) => { if (!_isInitializing) SwitchKpiType(KpiType.DoanhThu); };
            tabKhach.Checked += (s, e) => { if (!_isInitializing) SwitchKpiType(KpiType.Khach); };
            tabTour.Checked += (s, e) => { if (!_isInitializing) SwitchKpiType(KpiType.Tour); };
            tabHDV.Checked += (s, e) => { if (!_isInitializing) SwitchKpiType(KpiType.HDV); };

            cboNamThongKe.SelectionChanged += (s, e) =>
            {
                if (!_isInitializing) SwitchKpiType(_currentType);
            };

            chartCanvas.SizeChanged += (s, e) =>
            {
                if (_currentPoints.Length == 12 && chartCanvas.ActualWidth > 100)
                {
                    RenderWaveLineChart();
                }
            };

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
                case KpiType.DoanhThu: SetupDoanhThu(); break;
                case KpiType.Khach: SetupKhach(); break;
                case KpiType.Tour: SetupTour(); break;
                case KpiType.HDV: SetupHDV(); break;
            }
        }

        // =========================================================================
        // 1. DOANH THU & LỢI NHUẬN (100% SQL SERVER THẬT)
        // =========================================================================
        private void SetupDoanhThu()
        {
            int? year = GetSelectedYear();
            string yearLabel = GetSelectedYearLabel();
            var list = _baoCaoAll.Where(x => !year.HasValue || x.NgayKhoiHanh.Year == year.Value).ToList();

            ApplyThemeColors("#0284C7", "#E0F2FE", "IconChart");
            txtHeaderTitle.Text = "PHÂN TÍCH CHI TIẾT DOANH THU & LỢI NHUẬN BÁN TOUR";
            txtHeaderSubTitle.Text = $"Tổng hợp thực tế từ SQL Server ({yearLabel}) — loại trừ đoàn & dịch vụ Đã hủy";

            decimal totalRev = list.Sum(x => x.DoanhThu);
            decimal totalProfit = list.Sum(x => x.LoiNhuanGop);
            decimal totalPaid = list.Sum(x => x.DaThu);
            decimal totalDebt = list.Sum(x => x.ConLai);
            decimal margin = totalRev > 0 ? (totalProfit / totalRev) * 100m : 0m;

            var byMonth = Enumerable.Range(1, 12).Select(m =>
            {
                var rows = list.Where(x => x.NgayKhoiHanh.Month == m).ToList();
                var yrs = rows.Select(r => r.NgayKhoiHanh.Year).Distinct().OrderBy(y => y).ToList();
                return new
                {
                    Month = m,
                    Rev = rows.Sum(r => r.DoanhThu),
                    Profit = rows.Sum(r => r.LoiNhuanGop),
                    Cost = rows.Sum(r => r.TongChiPhi),
                    Paid = rows.Sum(r => r.DaThu),
                    Debt = rows.Sum(r => r.ConLai),
                    Groups = rows.Count,
                    Guests = rows.Sum(r => r.SoLuongKhach),
                    YearTag = yrs.Count > 0 ? string.Join(",", yrs) : ""
                };
            }).ToList();

            var peak = byMonth.OrderByDescending(x => x.Rev).First();
            int activeMonths = byMonth.Count(x => x.Rev > 0);
            decimal avg12 = totalRev / 12m;

            lblMini1Title.Text = $"TỔNG DOANH THU ({yearLabel.ToUpperInvariant()})";
            lblMini1Value.Text = FormatCurrency(totalRev);
            lblMini1Value.Foreground = CreateBrush("#0284C7");
            lblMini1Desc.Text = $"Đã thu: {FormatCurrency(totalPaid)} • Nợ: {FormatCurrency(totalDebt)}";
            lblMini1Desc.Foreground = CreateBrush(totalDebt > 0 ? "#D97706" : "#059669");

            lblMini2Title.Text = "THÁNG DOANH THU CAO NHẤT";
            lblMini2Value.Text = peak.Rev > 0 ? $"{FormatShortMoney((double)peak.Rev)} (Tháng {peak.Month})" : "Chưa có dữ liệu";
            lblMini2Desc.Text = peak.Rev > 0 ? $"{peak.Groups} đoàn • {peak.Guests} khách • LN {FormatShortMoney((double)peak.Profit)}" : "Chưa phát sinh doanh thu";

            lblMini3Title.Text = "TRUNG BÌNH MỖI THÁNG";
            lblMini3Value.Text = $"{FormatShortMoney((double)avg12)} / tháng";
            lblMini3Desc.Text = $"Phát sinh doanh thu tại {activeMonths}/12 tháng";

            lblMini4Title.Text = "LỢI NHUẬN GỘP THỰC TẾ";
            lblMini4Value.Text = FormatCurrency(totalProfit);
            lblMini4Value.Foreground = CreateBrush(totalProfit < 0 ? "#DC2626" : "#059669");
            lblMini4Desc.Text = $"Tỷ suất lợi nhuận: {margin:F1}% ({list.Count} đoàn)";
            lblMini4Desc.Foreground = CreateBrush(totalProfit < 0 ? "#DC2626" : "#059669");

            txtChartTitle.Text = $"BIỂU ĐỒ ĐƯỜNG SÓNG DOANH THU 12 THÁNG ({yearLabel.ToUpperInvariant()})";
            txtChartSub.Text = "Đường sóng mượt hiển thị chính xác từng cột mốc tháng • Nhấp vào điểm bất kỳ để xem chi tiết doanh thu, chi phí và lợi nhuận";
            txtChartLegend.Text = "Doanh thu thực tế (VNĐ)";

            double avgVal = (double)avg12;
            _currentPoints = byMonth.Select(m =>
            {
                double val = (double)m.Rev;
                double share = totalRev > 0 ? (double)(m.Rev / totalRev * 100m) : 0;
                double diffAvg = avgVal > 0 ? ((val - avgVal) / avgVal) * 100.0 : 0;
                string suffix = year.HasValue ? $"/{year.Value}" : (!string.IsNullOrEmpty(m.YearTag) ? $"/{m.YearTag}" : "");
                return new MonthlyPointInfo
                {
                    Month = m.Month,
                    Value = val,
                    ShortLabel = val > 0 ? FormatShortMoney(val) : "",
                    TooltipText = $"Tháng {m.Month}{suffix}\n• Doanh thu: {FormatCurrency(m.Rev)} ({share:F1}% tổng)\n• Chi phí vận hành: {FormatCurrency(m.Cost)}\n• Lợi nhuận gộp: {FormatCurrency(m.Profit)}\n• Quy mô: {m.Groups} đoàn ({m.Guests} khách)\n• Công nợ còn lại: {FormatCurrency(m.Debt)}",
                    DetailText = m.Rev > 0
                        ? $"Doanh thu: {FormatCurrency(m.Rev)} ({share:F1}% tổng)  •  Chi phí: {FormatCurrency(m.Cost)}  •  Lợi nhuận: {FormatCurrency(m.Profit)}  •  {m.Groups} đoàn / {m.Guests} khách"
                        : "Không có đoàn khởi hành phát sinh doanh thu trong tháng này.",
                    CompareText = avgVal > 0 && val > 0 ? $"{(diffAvg >= 0 ? "+" : "")}{diffAvg:F0}% so với TB" : "0% so với TB",
                    IsAboveAverage = val >= avgVal && val > 0
                };
            }).ToArray();

            _currentStrokeColor = Color.FromRgb(2, 132, 199);
            _currentSoftBgColor = Color.FromRgb(224, 242, 254);
            _currentYAxisFormatter = FormatShortMoney;
            _currentAvgFormatter = FormatShortMoney;
            _selectedMonthIndex = peak.Rev > 0 ? peak.Month - 1 : DateTime.Today.Month - 1;
            RenderWaveLineChart();

            // Setup DataGrid
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã ĐK", Binding = new System.Windows.Data.Binding("MaDK"), Width = 92 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Đoàn / Đại Diện", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 195 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Chương Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 220 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Trạng Thái Tour", Binding = new System.Windows.Data.Binding("TrangThaiTour"), Width = 135 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 95 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khách", Binding = new System.Windows.Data.Binding("SoLuongKhach"), Width = 60 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Doanh Thu", Binding = new System.Windows.Data.Binding("DoanhThuFormatted"), Width = 125 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đã Thu", Binding = new System.Windows.Data.Binding("DaThuFormatted"), Width = 115 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Còn Nợ", Binding = new System.Windows.Data.Binding("ConLaiFormatted"), Width = 115 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tổng Chi Phí", Binding = new System.Windows.Data.Binding("TongChiPhiFormatted"), Width = 125 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Lợi Nhuận Gộp", Binding = new System.Windows.Data.Binding("LoiNhuanGopFormatted"), Width = 125 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tỷ Suất", Binding = new System.Windows.Data.Binding("TySuatFormatted"), Width = 75 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "CHI TIẾT DOANH SỐ, CÔNG NỢ, CHI PHÍ VÀ LỢI NHUẬN TỪNG ĐOÀN DU LỊCH";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} đoàn du lịch hoạt động ({yearLabel})";
        }

        // =========================================================================
        // 2. LƯỢNG DU KHÁCH (100% SQL SERVER THẬT)
        // =========================================================================
        private void SetupKhach()
        {
            int? year = GetSelectedYear();
            string yearLabel = GetSelectedYearLabel();
            var cancelledTours = GetCancelledTourCodes();
            var activeBookings = _bookingsAll
                .Where(d => !string.Equals(d.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase)
                         && !cancelledTours.Contains(d.MaTour)
                         && (!year.HasValue || d.NgayKhoiHanh.Year == year.Value))
                .ToList();

            ApplyThemeColors("#059669", "#DCFCE7", "IconBooking");
            txtHeaderTitle.Text = "PHÂN TÍCH CHI TIẾT LƯỢNG DU KHÁCH TIẾP NHẬN";
            txtHeaderSubTitle.Text = $"Biến động lượng khách đặt tour theo tháng ({yearLabel}) và công suất lấp đầy chỗ thực tế";

            int totalGuests = activeBookings.Sum(x => x.SoLuongKhach);
            var toursInScope = _toursAll
                .Where(t => !cancelledTours.Contains(t.MaTour)
                         && (!year.HasValue || t.NgayKhoiHanh.Year == year.Value || activeBookings.Any(b => b.MaTour == t.MaTour)))
                .ToList();
            int totalCapacity = toursInScope.Sum(t => t.SoCho);
            double fillRate = totalCapacity > 0 ? Math.Min(100d, (double)totalGuests / totalCapacity * 100d) : 0d;
            int groupGuests = activeBookings
                .Where(b => !string.IsNullOrWhiteSpace(b.TenDoan) && !string.Equals(b.TenDoan.Trim(), b.TenKhach.Trim(), StringComparison.OrdinalIgnoreCase))
                .Sum(b => b.SoLuongKhach);
            double groupRatio = totalGuests > 0 ? (double)groupGuests / totalGuests * 100d : 0d;

            var byMonth = Enumerable.Range(1, 12).Select(m =>
            {
                var rows = activeBookings.Where(x => x.NgayKhoiHanh.Month == m).ToList();
                var yrs = rows.Select(r => r.NgayKhoiHanh.Year).Distinct().OrderBy(y => y).ToList();
                return new
                {
                    Month = m,
                    Guests = rows.Sum(r => r.SoLuongKhach),
                    Groups = rows.Count,
                    Rev = rows.Sum(r => r.TongTien),
                    Vehicles = string.Join(", ", rows.Select(r => r.LoaiPhuongTien).Distinct().Take(2)),
                    YearTag = yrs.Count > 0 ? string.Join(",", yrs) : ""
                };
            }).ToList();

            var peak = byMonth.OrderByDescending(x => x.Guests).First();
            double avg12 = totalGuests / 12.0;

            lblMini1Title.Text = $"TỔNG LƯỢT DU KHÁCH ({yearLabel.ToUpperInvariant()})";
            lblMini1Value.Text = $"{totalGuests:#,##0} Khách";
            lblMini1Value.Foreground = CreateBrush("#059669");
            lblMini1Desc.Text = $"Trên tổng {activeBookings.Count} đoàn hoạt động";
            lblMini1Desc.Foreground = CreateBrush("#059669");

            lblMini2Title.Text = "THÁNG ĐÔNG KHÁCH NHẤT";
            lblMini2Value.Text = peak.Guests > 0 ? $"{peak.Guests:#,##0} Khách (Tháng {peak.Month})" : "Chưa có dữ liệu";
            lblMini2Desc.Text = peak.Guests > 0 ? $"{peak.Groups} đoàn • Doanh số {FormatShortMoney((double)peak.Rev)}" : "Chưa phát sinh lượt khách";

            lblMini3Title.Text = "CÔNG SUẤT LẤP ĐẦY CHỖ";
            lblMini3Value.Text = $"{fillRate:F1}% ({totalGuests}/{totalCapacity})";
            lblMini3Desc.Text = "Tính trên tổng chỗ các Tour đang hoạt động";

            lblMini4Title.Text = "CƠ CẤU KHÁCH ĐOÀN";
            lblMini4Value.Text = $"{groupRatio:F1}% Khách đoàn";
            lblMini4Value.Foreground = CreateBrush("#0284C7");
            lblMini4Desc.Text = $"{groupGuests} khách đoàn • {totalGuests - groupGuests} khách cá nhân";
            lblMini4Desc.Foreground = CreateBrush("#475569");

            txtChartTitle.Text = $"BIỂU ĐỒ ĐƯỜNG SÓNG LƯỢNG DU KHÁCH 12 THÁNG ({yearLabel.ToUpperInvariant()})";
            txtChartSub.Text = "Đường sóng thể hiện số lượt khách tiếp nhận từng tháng • Nhấp vào mốc tháng để xem chi tiết đoàn & phương tiện";
            txtChartLegend.Text = "Lượt khách thực tế (khách)";

            _currentPoints = byMonth.Select(m =>
            {
                double val = m.Guests;
                double share = totalGuests > 0 ? (double)m.Guests / totalGuests * 100.0 : 0;
                double diffAvg = avg12 > 0 ? ((val - avg12) / avg12) * 100.0 : 0;
                string suffix = year.HasValue ? $"/{year.Value}" : (!string.IsNullOrEmpty(m.YearTag) ? $"/{m.YearTag}" : "");
                return new MonthlyPointInfo
                {
                    Month = m.Month,
                    Value = val,
                    ShortLabel = val > 0 ? $"{m.Guests} kh" : "",
                    TooltipText = $"Tháng {m.Month}{suffix}\n• Lượng khách: {m.Guests:#,##0} khách ({share:F1}% tổng)\n• Số phiếu đăng ký: {m.Groups} đoàn\n• Doanh số: {FormatCurrency(m.Rev)}" +
                                  (string.IsNullOrWhiteSpace(m.Vehicles) ? "" : $"\n• Phương tiện: {m.Vehicles}"),
                    DetailText = m.Guests > 0
                        ? $"Lượng khách: {m.Guests:#,##0} khách ({share:F1}% tổng)  •  {m.Groups} đoàn  •  Doanh số: {FormatCurrency(m.Rev)}" +
                          (string.IsNullOrWhiteSpace(m.Vehicles) ? "" : $"  •  Xe: {m.Vehicles}")
                        : "Không có lượt khách khởi hành trong tháng này.",
                    CompareText = avg12 > 0 && val > 0 ? $"{(diffAvg >= 0 ? "+" : "")}{diffAvg:F0}% so với TB" : "0% so với TB",
                    IsAboveAverage = val >= avg12 && val > 0
                };
            }).ToArray();

            _currentStrokeColor = Color.FromRgb(5, 150, 105);
            _currentSoftBgColor = Color.FromRgb(220, 252, 231);
            _currentYAxisFormatter = v => $"{v:N0} kh";
            _currentAvgFormatter = v => $"{v:F1} kh";
            _selectedMonthIndex = peak.Guests > 0 ? peak.Month - 1 : DateTime.Today.Month - 1;
            RenderWaveLineChart();

            var tableRows = _bookingsAll.Where(d => !year.HasValue || d.NgayKhoiHanh.Year == year.Value).ToList();
            int cancelledRows = tableRows.Count - activeBookings.Count;
            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã ĐK", Binding = new System.Windows.Data.Binding("MaDK"), Width = 95 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Đoàn / Đại Diện", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 210 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khách Hàng", Binding = new System.Windows.Data.Binding("TenKhach"), Width = 165 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Chương Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 230 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Số Khách", Binding = new System.Windows.Data.Binding("SoLuongKhach"), Width = 80 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Phương Tiện", Binding = new System.Windows.Data.Binding("LoaiPhuongTien"), Width = 170 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 100 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Trạng Thái", Binding = new System.Windows.Data.Binding("TrangThaiDisplay"), Width = 135 });

            dgvDetailData.ItemsSource = tableRows;
            txtTableTitle.Text = "DANH SÁCH CHI TIẾT CÁC PHIẾU TIẾP NHẬN ĐĂNG KÝ TOUR";
            txtTableRecordCount.Text = cancelledRows > 0
                ? $"Hiển thị: {tableRows.Count} phiếu ({activeBookings.Count} hoạt động • {cancelledRows} đã hủy) — {yearLabel}"
                : $"Hiển thị: {tableRows.Count} phiếu đăng ký tour ({yearLabel})";
        }

        // =========================================================================
        // 3. TỔNG SỐ TOUR & TẦN SUẤT ĐOÀN KHỞI HÀNH (100% SQL SERVER THẬT)
        // =========================================================================
        private void SetupTour()
        {
            int? year = GetSelectedYear();
            string yearLabel = GetSelectedYearLabel();
            var cancelledTours = GetCancelledTourCodes();
            var activeBookings = _bookingsAll
                .Where(d => !string.Equals(d.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase)
                         && !cancelledTours.Contains(d.MaTour)
                         && (!year.HasValue || d.NgayKhoiHanh.Year == year.Value))
                .ToList();
            var toursInScope = _toursAll
                .Where(t => !year.HasValue || t.NgayKhoiHanh.Year == year.Value || activeBookings.Any(b => b.MaTour == t.MaTour))
                .ToList();

            ApplyThemeColors("#D97706", "#FEF3C7", "IconTour");
            txtHeaderTitle.Text = "PHÂN TÍCH CHƯƠNG TRÌNH TOUR & TẦN SUẤT KHỞI HÀNH";
            txtHeaderSubTitle.Text = $"Thống kê thực tế các chương trình Tour Bạc Liêu và số chuyến đoàn khởi hành ({yearLabel})";

            var topTourGroup = activeBookings
                .GroupBy(b => b.MaTour)
                .Select(g => new { MaTour = g.Key, Guests = g.Sum(x => x.SoLuongKhach) })
                .OrderByDescending(g => g.Guests)
                .FirstOrDefault();
            var topTour = topTourGroup != null
                ? toursInScope.FirstOrDefault(t => t.MaTour == topTourGroup.MaTour)
                : toursInScope.OrderByDescending(t => t.SoChoDaDangKy).FirstOrDefault();
            int topTourGuests = topTourGroup?.Guests ?? topTour?.SoChoDaDangKy ?? 0;

            decimal avgPrice = toursInScope.Count > 0 ? toursInScope.Average(t => t.DonGia) : 0m;
            int openCount = toursInScope.Count(t => t.TrangThai == "Sẵn sàng nhận khách" || t.TrangThai == "Đang nhận khách");
            int fullCount = toursInScope.Count(t => t.TrangThai == "Đã đủ chỗ");
            int doneCount = toursInScope.Count(t => t.TrangThai == "Đã hoàn thành");

            var byMonth = Enumerable.Range(1, 12).Select(m =>
            {
                var rows = activeBookings.Where(x => x.NgayKhoiHanh.Month == m).ToList();
                var yrs = rows.Select(r => r.NgayKhoiHanh.Year).Distinct().OrderBy(y => y).ToList();
                return new
                {
                    Month = m,
                    Trips = rows.Count,
                    Guests = rows.Sum(r => r.SoLuongKhach),
                    TourCodes = string.Join(", ", rows.Select(r => r.MaTour).Distinct()),
                    YearTag = yrs.Count > 0 ? string.Join(",", yrs) : ""
                };
            }).ToList();

            var peak = byMonth.OrderByDescending(x => x.Trips).First();
            double avg12 = activeBookings.Count / 12.0;

            lblMini1Title.Text = year.HasValue ? $"CHƯƠNG TRÌNH TOUR ({yearLabel.ToUpperInvariant()})" : "TỔNG CHƯƠNG TRÌNH TOUR";
            lblMini1Value.Text = $"{toursInScope.Count} Tour";
            lblMini1Value.Foreground = CreateBrush("#D97706");
            lblMini1Desc.Text = $"{openCount} đang mở • {fullCount} đủ chỗ • {doneCount} hoàn thành";
            lblMini1Desc.Foreground = CreateBrush("#475569");

            lblMini2Title.Text = "TOUR ĐƯỢC ĐẶT NHIỀU NHẤT";
            lblMini2Value.Text = topTour != null ? $"{topTour.MaTour} ({topTourGuests} khách)" : "Chưa có";
            lblMini2Desc.Text = topTour?.TenTour ?? "Chưa có lượt đặt";

            lblMini3Title.Text = "ĐIỂM THAM QUAN & THẮNG CẢNH";
            lblMini3Value.Text = $"{_attractionsAll.Count} Điểm đến";
            lblMini3Desc.Text = $"{_attractionsAll.Count(a => a.GiaVe == 0)} miễn phí • {_attractionsAll.Count(a => a.GiaVe > 0)} có vé";

            lblMini4Title.Text = "ĐƠN GIÁ VÉ BÌNH QUÂN";
            lblMini4Value.Text = FormatCurrency(avgPrice);
            lblMini4Value.Foreground = CreateBrush("#059669");
            lblMini4Desc.Text = $"Cao nhất: {FormatCurrency(toursInScope.Count > 0 ? toursInScope.Max(t => t.DonGia) : 0)}";
            lblMini4Desc.Foreground = CreateBrush("#059669");

            txtChartTitle.Text = $"BIỂU ĐỒ ĐƯỜNG SÓNG TẦN SUẤT ĐOÀN KHỞI HÀNH 12 THÁNG ({yearLabel.ToUpperInvariant()})";
            txtChartSub.Text = "Số chuyến đoàn khởi hành theo từng tháng • Nhấp vào mốc tháng để xem danh sách mã Tour khởi hành";
            txtChartLegend.Text = "Số đoàn khởi hành (chuyến)";

            _currentPoints = byMonth.Select(m =>
            {
                double val = m.Trips;
                double diffAvg = avg12 > 0 ? ((val - avg12) / avg12) * 100.0 : 0;
                string suffix = year.HasValue ? $"/{year.Value}" : (!string.IsNullOrEmpty(m.YearTag) ? $"/{m.YearTag}" : "");
                return new MonthlyPointInfo
                {
                    Month = m.Month,
                    Value = val,
                    ShortLabel = val > 0 ? $"{m.Trips} đoàn" : "",
                    TooltipText = $"Tháng {m.Month}{suffix}\n• Số đoàn khởi hành: {m.Trips} chuyến\n• Tổng lượt khách: {m.Guests} khách" +
                                  (string.IsNullOrWhiteSpace(m.TourCodes) ? "" : $"\n• Các mã Tour: {m.TourCodes}"),
                    DetailText = m.Trips > 0
                        ? $"Khởi hành: {m.Trips} chuyến đoàn  •  Tổng khách: {m.Guests} người  •  Mã Tour: {m.TourCodes}"
                        : "Không có chuyến đoàn nào khởi hành trong tháng này.",
                    CompareText = avg12 > 0 && val > 0 ? $"{(diffAvg >= 0 ? "+" : "")}{diffAvg:F0}% so với TB" : "0% so với TB",
                    IsAboveAverage = val >= avg12 && val > 0
                };
            }).ToArray();

            _currentStrokeColor = Color.FromRgb(217, 119, 6);
            _currentSoftBgColor = Color.FromRgb(254, 243, 199);
            _currentYAxisFormatter = v => $"{v:N0} đoàn";
            _currentAvgFormatter = v => $"{v:F1} đoàn";
            _selectedMonthIndex = peak.Trips > 0 ? peak.Month - 1 : DateTime.Today.Month - 1;
            RenderWaveLineChart();

            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã Tour", Binding = new System.Windows.Data.Binding("MaTour"), Width = 95 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Tên Hành Trình Tour", Binding = new System.Windows.Data.Binding("TenTour"), Width = 280 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Phân Loại Tuyến Điểm", Binding = new System.Windows.Data.Binding("PhanLoai"), Width = 185 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đơn Giá Vé", Binding = new System.Windows.Data.Binding("DonGiaFormatted"), Width = 125 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Khởi Hành", Binding = new System.Windows.Data.Binding("NgayKhoiHanhFormatted"), Width = 100 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đã Đặt / Chỗ", Binding = new System.Windows.Data.Binding("TienDoChoDisplay"), Width = 100 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Trạng Thái", Binding = new System.Windows.Data.Binding("TrangThai"), Width = 155 });

            dgvDetailData.ItemsSource = toursInScope;
            txtTableTitle.Text = "DANH SÁCH CHI TIẾT CÁC CHƯƠNG TRÌNH TOUR ĐANG QUẢN LÝ";
            txtTableRecordCount.Text = $"Hiển thị: {toursInScope.Count} chương trình tour ({yearLabel})";
        }

        // =========================================================================
        // 4. HDV & ĐỐI TÁC DỊCH VỤ (100% SQL SERVER THẬT)
        // =========================================================================
        private void SetupHDV()
        {
            int? year = GetSelectedYear();
            string yearLabel = GetSelectedYearLabel();
            var activeBookingCodes = GetActiveBookingCodes();
            var list = _phanCongAll
                .Where(p => activeBookingCodes.Contains(p.MaDK) && (!year.HasValue || p.NgayBatDau.Year == year.Value))
                .ToList();

            ApplyThemeColors("#7C3AED", "#F3E8FF", "IconHDV");
            txtHeaderTitle.Text = "PHÂN TÍCH ĐIỀU PHỐI HƯỚNG DẪN VIÊN & ĐỐI TÁC DỊCH VỤ";
            txtHeaderSubTitle.Text = $"Tần suất dẫn đoàn thực địa ({yearLabel}) và quy mô mạng lưới đối tác lưu trú, ẩm thực Bạc Liêu";

            var (hdvReady, hdvLeading, hdvOnLeave) = ComputeHdvStatusBreakdown(activeBookingCodes);
            decimal totalWage = list.Sum(x => x.ThuLaoDuKien);
            int totalRoomTypes = _hotelsAll.Sum(h => h.DanhSachLoaiPhong.Count);

            var byMonth = Enumerable.Range(1, 12).Select(m =>
            {
                var rows = list.Where(x => x.NgayBatDau.Month == m).ToList();
                var yrs = rows.Select(r => r.NgayBatDau.Year).Distinct().OrderBy(y => y).ToList();
                return new
                {
                    Month = m,
                    Shifts = rows.Count,
                    Wage = rows.Sum(r => r.ThuLaoDuKien),
                    Guides = string.Join(", ", rows.Select(r => r.TenHDV).Distinct()),
                    YearTag = yrs.Count > 0 ? string.Join(",", yrs) : ""
                };
            }).ToList();

            var peak = byMonth.OrderByDescending(x => x.Shifts).First();
            double avg12 = list.Count / 12.0;

            lblMini1Title.Text = "ĐỘI NGŨ HƯỚNG DẪN VIÊN";
            lblMini1Value.Text = $"{_hdvsAll.Count} HDV";
            lblMini1Value.Foreground = CreateBrush("#7C3AED");
            lblMini1Desc.Text = hdvOnLeave > 0
                ? $"{hdvReady} sẵn sàng • {hdvLeading} đang dẫn • {hdvOnLeave} nghỉ phép"
                : $"{hdvReady} sẵn sàng • {hdvLeading} đang dẫn đoàn";
            lblMini1Desc.Foreground = CreateBrush("#059669");

            lblMini2Title.Text = $"TỔNG CA PHÂN CÔNG ({yearLabel.ToUpperInvariant()})";
            lblMini2Value.Text = $"{list.Count} Ca dẫn đoàn";
            lblMini2Desc.Text = $"Tổng thù lao: {FormatCurrency(totalWage)}";

            lblMini3Title.Text = "ĐỐI TÁC KHÁCH SẠN / RESORT";
            lblMini3Value.Text = $"{_hotelsAll.Count} Cơ sở lưu trú";
            lblMini3Desc.Text = $"{totalRoomTypes} hạng phòng & bảng giá riêng";

            lblMini4Title.Text = "ĐỐI TÁC NHÀ HÀNG ẨM THỰC";
            lblMini4Value.Text = $"{_restaurantsAll.Count} Nhà hàng";
            lblMini4Value.Foreground = CreateBrush("#D97706");
            lblMini4Desc.Text = $"Giá TB: {FormatCurrency(_restaurantsAll.Count > 0 ? _restaurantsAll.Average(r => r.GiaSuatAn) : 0)}/suất";
            lblMini4Desc.Foreground = CreateBrush("#475569");

            txtChartTitle.Text = $"BIỂU ĐỒ ĐƯỜNG SÓNG PHÂN CÔNG HDV 12 THÁNG ({yearLabel.ToUpperInvariant()})";
            txtChartSub.Text = "Tần suất phân công hướng dẫn viên theo tháng • Nhấp vào mốc tháng để xem thù lao và danh sách HDV thực địa";
            txtChartLegend.Text = "Lượt phân công HDV (ca)";

            _currentPoints = byMonth.Select(m =>
            {
                double val = m.Shifts;
                double diffAvg = avg12 > 0 ? ((val - avg12) / avg12) * 100.0 : 0;
                string suffix = year.HasValue ? $"/{year.Value}" : (!string.IsNullOrEmpty(m.YearTag) ? $"/{m.YearTag}" : "");
                return new MonthlyPointInfo
                {
                    Month = m.Month,
                    Value = val,
                    ShortLabel = val > 0 ? $"{m.Shifts} ca" : "",
                    TooltipText = $"Tháng {m.Month}{suffix}\n• Số ca phân công: {m.Shifts} ca\n• Tổng thù lao: {FormatCurrency(m.Wage)}" +
                                  (string.IsNullOrWhiteSpace(m.Guides) ? "" : $"\n• HDV phụ trách: {m.Guides}"),
                    DetailText = m.Shifts > 0
                        ? $"Phân công: {m.Shifts} ca  •  Tổng thù lao: {FormatCurrency(m.Wage)}  •  HDV: {m.Guides}"
                        : "Không có lịch phân công hướng dẫn viên trong tháng này.",
                    CompareText = avg12 > 0 && val > 0 ? $"{(diffAvg >= 0 ? "+" : "")}{diffAvg:F0}% so với TB" : "0% so với TB",
                    IsAboveAverage = val >= avg12 && val > 0
                };
            }).ToArray();

            _currentStrokeColor = Color.FromRgb(124, 58, 237);
            _currentSoftBgColor = Color.FromRgb(243, 232, 255);
            _currentYAxisFormatter = v => $"{v:N0} ca";
            _currentAvgFormatter = v => $"{v:F1} ca";
            _selectedMonthIndex = peak.Shifts > 0 ? peak.Month - 1 : DateTime.Today.Month - 1;
            RenderWaveLineChart();

            dgvDetailData.Columns.Clear();
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Mã PC", Binding = new System.Windows.Data.Binding("MaPhanCong"), Width = 90 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Họ Tên Hướng Dẫn Viên", Binding = new System.Windows.Data.Binding("TenHDV"), Width = 200 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Đoàn Phục Vụ", Binding = new System.Windows.Data.Binding("TenDoan"), Width = 230 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Ngày Bắt Đầu", Binding = new System.Windows.Data.Binding("NgayBatDauFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Ngày Kết Thúc", Binding = new System.Windows.Data.Binding("NgayKetThucFormatted"), Width = 110 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Vai Trò", Binding = new System.Windows.Data.Binding("VaiTroDisplay"), Width = 135 });
            dgvDetailData.Columns.Add(new DataGridTextColumn { Header = "Thù Lao Dự Kiến", Binding = new System.Windows.Data.Binding("ThuLaoFormatted"), Width = 140 });

            dgvDetailData.ItemsSource = list;
            txtTableTitle.Text = "DANH SÁCH LỊCH TRÌNH PHÂN CÔNG HƯỚNG DẪN VIÊN DẪN ĐOÀN";
            txtTableRecordCount.Text = $"Hiển thị: {list.Count} ca phân công HDV ({yearLabel})";
        }

        // =========================================================================
        // 5. VẼ BIỂU ĐỒ ĐƯỜNG SÓNG LINE CHÍNH XÁC TỌA ĐỘ (PIXEL-EXACT CANVAS)
        // =========================================================================
        private void RenderWaveLineChart()
        {
            chartCanvas.Children.Clear();
            if (_currentPoints.Length != 12) return;

            double canvasW = chartCanvas.ActualWidth > 100 ? chartCanvas.ActualWidth : 1100;
            double canvasH = chartCanvas.ActualHeight > 100 ? chartCanvas.ActualHeight : 290;

            const double leftPad = 82;
            const double rightPad = 34;
            const double topPad = 32;
            const double bottomPad = 42;

            double plotW = Math.Max(300, canvasW - leftPad - rightPad);
            double plotH = Math.Max(130, canvasH - topPad - bottomPad);
            double plotBottom = topPad + plotH;
            double plotRight = leftPad + plotW;
            double stepX = plotW / 11.0;

            double rawMax = _currentPoints.Max(p => p.Value);
            double niceMax = ComputeNiceMax(rawMax);
            double avgVal = _currentPoints.Average(p => p.Value);
            int peakIdx = 0;
            for (int i = 1; i < 12; i++)
            {
                if (_currentPoints[i].Value > _currentPoints[peakIdx].Value) peakIdx = i;
            }

            double ValueToY(double val) => plotBottom - (Math.Max(0, val) / niceMax) * plotH;

            // 1. Lưới ngang & Nhãn trục tung Y (5 mốc tròn đẹp: 0%, 25%, 50%, 75%, 100%)
            const int yIntervals = 4;
            for (int k = 0; k <= yIntervals; k++)
            {
                double ratio = (double)k / yIntervals;
                double tickVal = niceMax * ratio;
                double y = plotBottom - ratio * plotH;

                bool isDark = ThemeManager.IsDarkMode;
                var hLine = new Line
                {
                    X1 = leftPad,
                    Y1 = y,
                    X2 = plotRight,
                    Y2 = y,
                    Stroke = CreateBrush(k == 0
                        ? (isDark ? "#475569" : "#CBD5E1")
                        : (isDark ? "#334155" : "#E2E8F0")),
                    StrokeThickness = k == 0 ? 1.4 : 1.0,
                    StrokeDashArray = k == 0 ? null : new DoubleCollection { 3, 3 }
                };
                chartCanvas.Children.Add(hLine);

                // Tick mark trên trục Y
                chartCanvas.Children.Add(new Line
                {
                    X1 = leftPad - 5,
                    Y1 = y,
                    X2 = leftPad,
                    Y2 = y,
                    Stroke = CreateBrush(isDark ? "#64748B" : "#94A3B8"),
                    StrokeThickness = 1.2
                });

                var yLabel = new TextBlock
                {
                    Text = k == 0 ? "0" : _currentYAxisFormatter(tickVal),
                    Width = leftPad - 12,
                    TextAlignment = TextAlignment.Right,
                    FontSize = 11,
                    FontWeight = k == 0 ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = CreateBrush(isDark ? "#94A3B8" : "#64748B")
                };
                Canvas.SetLeft(yLabel, 0);
                Canvas.SetTop(yLabel, y - 8);
                chartCanvas.Children.Add(yLabel);
            }

            // Trục tung Y dọc bên trái
            bool isDarkAxis = ThemeManager.IsDarkMode;
            chartCanvas.Children.Add(new Line
            {
                X1 = leftPad,
                Y1 = topPad,
                X2 = leftPad,
                Y2 = plotBottom,
                Stroke = CreateBrush(isDarkAxis ? "#475569" : "#CBD5E1"),
                StrokeThickness = 1.4
            });

            // 2. Đường gióng dọc chính xác cho từng mốc tháng (T1 -> T12) + Nhãn X-Axis căn đúng tâm
            var pts = new Point[12];
            for (int i = 0; i < 12; i++)
            {
                double x = leftPad + i * stepX;
                double y = ValueToY(_currentPoints[i].Value);
                pts[i] = new Point(x, y);

                bool isSelected = i == _selectedMonthIndex;
                bool hasValue = _currentPoints[i].Value > 0;

                // Vertical milestone guide line
                chartCanvas.Children.Add(new Line
                {
                    X1 = x,
                    Y1 = topPad,
                    X2 = x,
                    Y2 = plotBottom,
                    Stroke = isSelected
                        ? new SolidColorBrush(_currentStrokeColor) { Opacity = 0.35 }
                        : CreateBrush(isDarkAxis ? "#283548" : "#F1F5F9"),
                    StrokeThickness = isSelected ? 1.5 : 1.0,
                    StrokeDashArray = isSelected ? new DoubleCollection { 4, 3 } : null
                });

                // X-axis tick mark
                chartCanvas.Children.Add(new Line
                {
                    X1 = x,
                    Y1 = plotBottom,
                    X2 = x,
                    Y2 = plotBottom + 6,
                    Stroke = isSelected ? new SolidColorBrush(_currentStrokeColor) : CreateBrush(isDarkAxis ? "#64748B" : "#94A3B8"),
                    StrokeThickness = isSelected ? 1.8 : 1.2
                });

                // Exact centered Month label (T1 .. T12)
                var monthBorder = new Border
                {
                    Width = 52,
                    Padding = new Thickness(4, 2, 4, 2),
                    CornerRadius = new CornerRadius(6),
                    Background = isSelected ? new SolidColorBrush(_currentSoftBgColor) : Brushes.Transparent,
                    Cursor = Cursors.Hand
                };
                var monthText = new TextBlock
                {
                    Text = $"Thg {i + 1}",
                    TextAlignment = TextAlignment.Center,
                    FontSize = 11.5,
                    FontWeight = (isSelected || hasValue) ? FontWeights.Bold : FontWeights.Medium,
                    Foreground = isSelected
                        ? new SolidColorBrush(_currentStrokeColor)
                        : CreateBrush(hasValue
                            ? (isDarkAxis ? "#F1F5F9" : "#0F172A")
                            : (isDarkAxis ? "#94A3B8" : "#64748B"))
                };
                monthBorder.Child = monthText;
                int capturedIdx = i;
                monthBorder.MouseLeftButtonUp += (s, e) => SelectMilestone(capturedIdx);
                Canvas.SetLeft(monthBorder, x - 26);
                Canvas.SetTop(monthBorder, plotBottom + 10);
                chartCanvas.Children.Add(monthBorder);
            }

            // 3. Đường mức Trung bình năm thực tế (nét đứt + badge giá trị TB)
            if (avgVal > 0)
            {
                double avgY = ValueToY(avgVal);
                chartCanvas.Children.Add(new Line
                {
                    X1 = leftPad,
                    Y1 = avgY,
                    X2 = plotRight,
                    Y2 = avgY,
                    Stroke = CreateBrush("#94A3B8"),
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 6, 4 }
                });

                var avgBadge = new Border
                {
                    Background = CreateBrush(isDarkAxis ? "#1E293B" : "#F1F5F9"),
                    BorderBrush = CreateBrush(isDarkAxis ? "#475569" : "#CBD5E1"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 2, 6, 2),
                    Child = new TextBlock
                    {
                        Text = $"TB: {_currentAvgFormatter(avgVal)}",
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = CreateBrush(isDarkAxis ? "#CBD5E1" : "#475569")
                    }
                };
                avgBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(avgBadge, plotRight - avgBadge.DesiredSize.Width - 2);
                Canvas.SetTop(avgBadge, Math.Max(topPad, avgY - avgBadge.DesiredSize.Height - 4));
                chartCanvas.Children.Add(avgBadge);
            }

            // 4. Vẽ ĐƯỜNG SÓNG LINE MƯỢT (Monotone Horizontal-Tangent Cubic Bezier — KHÔNG vượt quá đáy 0, KHÔNG tô mảng mờ)
            var waveGeometry = new StreamGeometry();
            using (var ctx = waveGeometry.Open())
            {
                ctx.BeginFigure(pts[0], isFilled: false, isClosed: false);
                for (int i = 0; i < 11; i++)
                {
                    Point p0 = pts[i];
                    Point p1 = pts[i + 1];
                    double dx = (p1.X - p0.X) * 0.48;
                    ctx.BezierTo(
                        new Point(p0.X + dx, p0.Y),
                        new Point(p1.X - dx, p1.Y),
                        p1,
                        isStroked: true,
                        isSmoothJoin: true);
                }
            }
            waveGeometry.Freeze();

            var wavePath = new System.Windows.Shapes.Path
            {
                Data = waveGeometry,
                Stroke = new SolidColorBrush(_currentStrokeColor),
                StrokeThickness = 3.0,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 6,
                    ShadowDepth = 2,
                    Direction = 270,
                    Opacity = 0.22,
                    Color = _currentStrokeColor
                }
            };
            chartCanvas.Children.Add(wavePath);

            // 5. Vẽ 12 Cột mốc dữ liệu chính xác + Nhãn giá trị trực tiếp trên các điểm có số liệu
            for (int i = 0; i < 12; i++)
            {
                Point pt = pts[i];
                var info = _currentPoints[i];
                bool hasValue = info.Value > 0;
                bool isPeak = hasValue && i == peakIdx;
                bool isSelected = i == _selectedMonthIndex;
                int capturedIdx = i;

                // Halo vòng sáng cho điểm đỉnh hoặc điểm đang chọn
                if (isSelected || isPeak)
                {
                    var halo = new Ellipse
                    {
                        Width = isSelected ? 24 : 20,
                        Height = isSelected ? 24 : 20,
                        Fill = new SolidColorBrush(_currentStrokeColor) { Opacity = isSelected ? 0.22 : 0.14 },
                        IsHitTestVisible = false
                    };
                    Canvas.SetLeft(halo, pt.X - halo.Width / 2);
                    Canvas.SetTop(halo, pt.Y - halo.Height / 2);
                    chartCanvas.Children.Add(halo);
                }

                // Data point node
                double dotSize = isSelected ? 14 : (hasValue ? 11.5 : 7.5);
                var dot = new Border
                {
                    Width = dotSize,
                    Height = dotSize,
                    CornerRadius = new CornerRadius(dotSize / 2),
                    Background = hasValue || isSelected ? new SolidColorBrush(_currentStrokeColor) : Brushes.White,
                    BorderBrush = hasValue || isSelected ? Brushes.White : CreateBrush("#94A3B8"),
                    BorderThickness = new Thickness(hasValue || isSelected ? 2.5 : 1.8),
                    Cursor = Cursors.Hand,
                    ToolTip = new ToolTip
                    {
                        Content = info.TooltipText,
                        FontSize = 12,
                        Padding = new Thickness(10, 7, 10, 7)
                    }
                };
                dot.MouseLeftButtonUp += (s, e) => SelectMilestone(capturedIdx);
                Canvas.SetLeft(dot, pt.X - dotSize / 2);
                Canvas.SetTop(dot, pt.Y - dotSize / 2);
                chartCanvas.Children.Add(dot);

                // Value label directly above non-zero milestones
                if (hasValue && !string.IsNullOrEmpty(info.ShortLabel))
                {
                    var valPill = new Border
                    {
                        Background = isSelected || isPeak ? new SolidColorBrush(_currentStrokeColor) : new SolidColorBrush(Color.FromArgb(235, 255, 255, 255)),
                        BorderBrush = new SolidColorBrush(_currentStrokeColor) { Opacity = isSelected || isPeak ? 1.0 : 0.45 },
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(6, 2, 6, 2),
                        Cursor = Cursors.Hand,
                        ToolTip = info.TooltipText,
                        Child = new TextBlock
                        {
                            Text = info.ShortLabel,
                            FontSize = 10.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = isSelected || isPeak ? Brushes.White : new SolidColorBrush(_currentStrokeColor)
                        }
                    };
                    valPill.MouseLeftButtonUp += (s, e) => SelectMilestone(capturedIdx);
                    valPill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    double labelX = Math.Clamp(pt.X - valPill.DesiredSize.Width / 2, leftPad, plotRight - valPill.DesiredSize.Width);
                    double labelY = Math.Max(4, pt.Y - dotSize / 2 - valPill.DesiredSize.Height - 5);
                    Canvas.SetLeft(valPill, labelX);
                    Canvas.SetTop(valPill, labelY);
                    chartCanvas.Children.Add(valPill);
                }
            }

            // Animation fade-in mượt mà cho đường sóng
            var fadeAnim = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            wavePath.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

            UpdateSelectedMilestoneStrip();
        }

        private void SelectMilestone(int monthIndex)
        {
            if (monthIndex < 0 || monthIndex >= 12) return;
            _selectedMonthIndex = monthIndex;
            RenderWaveLineChart();
        }

        private void UpdateSelectedMilestoneStrip()
        {
            if (_selectedMonthIndex < 0 || _selectedMonthIndex >= _currentPoints.Length) return;
            var info = _currentPoints[_selectedMonthIndex];
            int? year = GetSelectedYear();
            string suffix = year.HasValue ? $"/{year.Value}" : " (tất cả năm)";

            badgeSelectedMonth.Background = new SolidColorBrush(_currentSoftBgColor);
            lblSelectedMonthTag.Foreground = new SolidColorBrush(_currentStrokeColor);
            lblSelectedMonthTag.Text = $"Tháng {info.Month}{suffix}";
            lblSelectedMonthDetail.Text = info.DetailText;
            lblSelectedMonthCompare.Text = info.CompareText;
            lblSelectedMonthCompare.Foreground = CreateBrush(info.IsAboveAverage ? "#059669" : "#64748B");
        }

        private static double ComputeNiceMax(double rawMax)
        {
            if (rawMax <= 0) return 4;
            double step = rawMax / 4.0;
            double mag = Math.Pow(10, Math.Floor(Math.Log10(step)));
            double norm = step / mag;
            double niceStep = norm <= 1.0 ? 1.0 :
                              norm <= 1.5 ? 1.5 :
                              norm <= 2.0 ? 2.0 :
                              norm <= 2.5 ? 2.5 :
                              norm <= 5.0 ? 5.0 : 10.0;
            return niceStep * mag * 4.0;
        }

        private void ApplyThemeColors(string strokeHex, string softBgHex, string iconResourceKey)
        {
            var strokeBrush = CreateBrush(strokeHex);
            var softBrush = CreateBrush(softBgHex);
            headerIcon.Data = (Geometry)FindResource(iconResourceKey);
            headerIcon.Fill = strokeBrush;
            headerIconBg.Background = softBrush;
            legendLineDot.Background = strokeBrush;
        }

        // =========================================================================
        // 6. TÌM KIẾM & XUẤT CSV (UTF-8 BOM)
        // =========================================================================
        private void ApplyFilter()
        {
            string keyword = txtFilterSearch.Text.Trim().ToLowerInvariant();
            int? year = GetSelectedYear();

            switch (_currentType)
            {
                case KpiType.DoanhThu:
                    var listDT = _baoCaoAll
                        .Where(x => (!year.HasValue || x.NgayKhoiHanh.Year == year.Value) &&
                                    (string.IsNullOrEmpty(keyword) ||
                                     x.MaDK.ToLowerInvariant().Contains(keyword) ||
                                     x.TenDoan.ToLowerInvariant().Contains(keyword) ||
                                     x.TenTour.ToLowerInvariant().Contains(keyword)))
                        .ToList();
                    dgvDetailData.ItemsSource = listDT;
                    txtTableRecordCount.Text = $"Hiển thị: {listDT.Count} đoàn du lịch";
                    break;
                case KpiType.Khach:
                    var listK = _bookingsAll
                        .Where(x => (!year.HasValue || x.NgayKhoiHanh.Year == year.Value) &&
                                    (string.IsNullOrEmpty(keyword) ||
                                     x.MaDK.ToLowerInvariant().Contains(keyword) ||
                                     x.TenDoan.ToLowerInvariant().Contains(keyword) ||
                                     x.TenKhach.ToLowerInvariant().Contains(keyword) ||
                                     x.LoaiPhuongTien.ToLowerInvariant().Contains(keyword)))
                        .ToList();
                    dgvDetailData.ItemsSource = listK;
                    txtTableRecordCount.Text = $"Hiển thị: {listK.Count} phiếu đăng ký tour";
                    break;
                case KpiType.Tour:
                    var activeYearTourCodes = new HashSet<string>(
                        _bookingsAll
                            .Where(b => !string.Equals(b.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase)
                                     && (!year.HasValue || b.NgayKhoiHanh.Year == year.Value))
                            .Select(b => b.MaTour),
                        StringComparer.OrdinalIgnoreCase);
                    var listT = _toursAll
                        .Where(x => (!year.HasValue || x.NgayKhoiHanh.Year == year.Value || activeYearTourCodes.Contains(x.MaTour)) &&
                                    (string.IsNullOrEmpty(keyword) ||
                                     x.MaTour.ToLowerInvariant().Contains(keyword) ||
                                     x.TenTour.ToLowerInvariant().Contains(keyword) ||
                                     x.PhanLoai.ToLowerInvariant().Contains(keyword)))
                        .ToList();
                    dgvDetailData.ItemsSource = listT;
                    txtTableRecordCount.Text = $"Hiển thị: {listT.Count} chương trình tour ({GetSelectedYearLabel()})";
                    break;
                case KpiType.HDV:
                    var activeDkCodes = GetActiveBookingCodes();
                    var listH = _phanCongAll
                        .Where(x => activeDkCodes.Contains(x.MaDK) &&
                                    (!year.HasValue || x.NgayBatDau.Year == year.Value) &&
                                    (string.IsNullOrEmpty(keyword) ||
                                     x.MaPhanCong.ToLowerInvariant().Contains(keyword) ||
                                     x.TenHDV.ToLowerInvariant().Contains(keyword) ||
                                     x.TenDoan.ToLowerInvariant().Contains(keyword)))
                        .ToList();
                    dgvDetailData.ItemsSource = listH;
                    txtTableRecordCount.Text = $"Hiển thị: {listH.Count} ca phân công HDV ({GetSelectedYearLabel()})";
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
                    sb.AppendLine("Mã ĐK,Tên Đoàn,Chương Trình Tour,Trạng Thái Tour,Ngày Khởi Hành,Số Khách,Doanh Thu,Đã Thu,Còn Nợ,Tổng Chi Phí,Lợi Nhuận Gộp,Tỷ Suất (%)");
                    if (dgvDetailData.ItemsSource is IEnumerable<BaoCaoLoiNhuanModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaDK}\",\"{it.TenDoan}\",\"{it.TenTour}\",\"{it.TrangThaiTour}\",\"{it.NgayKhoiHanh:dd/MM/yyyy}\",{it.SoLuongKhach},{it.DoanhThu},{it.DaThu},{it.ConLai},{it.TongChiPhi},{it.LoiNhuanGop},{it.TySuatLoiNhuan:F1}");
                    }
                }
                else if (_currentType == KpiType.Khach)
                {
                    sb.AppendLine("Mã ĐK,Tên Đoàn,Họ Tên Khách,Tour,Số Khách,Loại Phương Tiện,Ngày Khởi Hành,Trạng Thái");
                    if (dgvDetailData.ItemsSource is IEnumerable<DangKyTourModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaDK}\",\"{it.TenDoan}\",\"{it.TenKhach}\",\"{it.TenTour}\",{it.SoLuongKhach},\"{it.LoaiPhuongTien}\",\"{it.NgayKhoiHanh:dd/MM/yyyy}\",\"{it.TrangThaiDisplay}\"");
                    }
                }
                else if (_currentType == KpiType.Tour)
                {
                    sb.AppendLine("Mã Tour,Tên Tour,Phân Loại,Đơn Giá,Ngày Khởi Hành,Đã Đặt/Chỗ,Trạng Thái");
                    if (dgvDetailData.ItemsSource is IEnumerable<TourModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaTour}\",\"{it.TenTour}\",\"{it.PhanLoai}\",{it.DonGia},\"{it.NgayKhoiHanh:dd/MM/yyyy}\",\"{it.TienDoChoDisplay}\",\"{it.TrangThai}\"");
                    }
                }
                else if (_currentType == KpiType.HDV)
                {
                    sb.AppendLine("Mã PC,Tên HDV,Đoàn Phục Vụ,Ngày Bắt Đầu,Ngày Kết Thúc,Vai Trò,Thù Lao");
                    if (dgvDetailData.ItemsSource is IEnumerable<PhanCongHdvModel> items)
                    {
                        foreach (var it in items)
                            sb.AppendLine($"\"{it.MaPhanCong}\",\"{it.TenHDV}\",\"{it.TenDoan}\",\"{it.NgayBatDau:dd/MM/yyyy}\",\"{it.NgayKetThuc:dd/MM/yyyy}\",\"{it.VaiTroDisplay}\",{it.ThuLaoDuKien}");
                    }
                }

                File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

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

        private static string FormatCurrency(decimal amount)
            => amount.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        private static string FormatShortMoney(double amount)
        {
            double abs = Math.Abs(amount);
            string sign = amount < 0 ? "-" : "";
            if (abs >= 1_000_000_000) return $"{sign}{abs / 1_000_000_000.0:0.##} tỷ";
            if (abs >= 1_000_000) return $"{sign}{abs / 1_000_000.0:0.#} tr";
            if (abs >= 1_000) return $"{sign}{abs / 1_000.0:0.#}k";
            return $"{sign}{abs:0} đ";
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
