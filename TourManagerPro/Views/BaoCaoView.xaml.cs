using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class BaoCaoView : UserControl
    {
        private readonly List<BaoCaoLoiNhuanModel> _allBaoCao = new();
        private readonly List<BaoCaoLoiNhuanModel> _filteredBaoCao = new();
        private readonly List<ChiTietChiPhiDichVuItem> _allCostItems = new();
        private readonly List<ChiTietChiPhiDichVuItem> _filteredCostItems = new();
        private readonly List<BaoCaoTheoTourModel> _summaryByTour = new();
        private readonly DatabaseService _dbService = DatabaseService.Instance;

        private BaoCaoLoiNhuanModel? _currentModalBooking;
        private List<ChiTietChiPhiDichVuItem> _currentModalItems = new();

        private DispatcherTimer? _toastTimer;
        private bool _isSyncingFilters = false;
        private bool _isInitialized = false;

        public BaoCaoView()
        {
            InitializeComponent();
            InitSources();
            InitDates();
            RegisterEvents();
            LoadBaoCaoFromDb(showToast: false);
            _isInitialized = true;
        }

        private void InitSources()
        {
            cboLocPhanLoai.ItemsSource = new[] { "Tất cả phân loại" };
            cboLocPhanLoai.SelectedIndex = 0;

            var seasonItems = new List<string> { "Tất cả mùa" };
            seasonItems.AddRange(TourModel.DanhSachMuaDuLich);
            cboLocMua.ItemsSource = seasonItems;
            cboLocMua.SelectedIndex = 0;

            cboLocHieuQua.ItemsSource = new[]
            {
                "Tất cả trạng thái",
                "Đoàn có lãi (>= 0)",
                "Đoàn đang lỗ (< 0)",
                "Còn công nợ (> 0)",
                "Chỉ đoàn đã hủy"
            };
            cboLocHieuQua.SelectedIndex = 0;

            cboLocNhomPhi.ItemsSource = new[]
            {
                "Tất cả (5 hạng mục phí)",
                "Khách sạn",
                "Nhà hàng",
                "Hướng dẫn viên",
                "Phương tiện xe",
                "Vé thắng cảnh"
            };
            cboLocNhomPhi.SelectedIndex = 0;
        }

        private void InitDates()
        {
            _isSyncingFilters = true;
            try
            {
                // Mặc định chọn "Tất cả" để hiển thị trọn vẹn các đoàn hiện có (bao gồm lịch khởi hành cận Tết / đầu năm sau)
                dpTuNgay.SelectedDate = null;
                dpDenNgay.SelectedDate = null;
                rdoKyTatCa.IsChecked = true;
            }
            finally
            {
                _isSyncingFilters = false;
            }
        }

        private void RegisterEvents()
        {
            btnLocBaoCao.Click += (s, e) => LoadBaoCaoFromDb();
            btnXuatBaoCao.Click += BtnXuatBaoCao_Click;
            btnInBaoCao.Click += BtnInBaoCao_Click;
            btnXemChiTietDoan.Click += (s, e) => OpenDetailForSelectedRow();
            btnInChiTietDoan.Click += BtnInChiTietDoan_Click;
            btnDongModalTop.Click += (s, e) => pnlModalChiTiet.Visibility = Visibility.Collapsed;
            btnDongModalBottom.Click += (s, e) => pnlModalChiTiet.Visibility = Visibility.Collapsed;
            pnlModalChiTiet.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == pnlModalChiTiet)
                    pnlModalChiTiet.Visibility = Visibility.Collapsed;
            };

            // Quick period pills
            rdoKyHomNay.Checked += (s, e) => SetQuickPeriod(DateTime.Today, DateTime.Today);
            rdoKyThangNay.Checked += (s, e) =>
            {
                var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                SetQuickPeriod(start, start.AddMonths(1).AddDays(-1));
            };
            rdoKyQuyNay.Checked += (s, e) =>
            {
                int q = (DateTime.Today.Month - 1) / 3;
                var start = new DateTime(DateTime.Today.Year, q * 3 + 1, 1);
                SetQuickPeriod(start, start.AddMonths(3).AddDays(-1));
            };
            rdoKyNamNay.Checked += (s, e) =>
            {
                SetQuickPeriod(new DateTime(DateTime.Today.Year, 1, 1), new DateTime(DateTime.Today.Year, 12, 31));
            };
            rdoKyTatCa.Checked += (s, e) => SetQuickPeriod(null, null);

            // Manual DatePicker edits uncheck quick period pills
            dpTuNgay.SelectedDateChanged += OnManualDateChanged;
            dpDenNgay.SelectedDateChanged += OnManualDateChanged;

            // Include cancelled & completed tour toggles
            chkBaoGomDaHuy.Checked += (s, e) => { if (!_isSyncingFilters) LoadBaoCaoFromDb(); };
            chkBaoGomDaHuy.Unchecked += (s, e) => { if (!_isSyncingFilters) LoadBaoCaoFromDb(); };
            chkChiTourHoanThanh.Checked += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };
            chkChiTourHoanThanh.Unchecked += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };

            // Client-side filters (Tab 1 & global)
            cboLocPhanLoai.SelectionChanged += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };
            cboLocMua.SelectionChanged += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };
            cboLocHieuQua.SelectionChanged += CboLocHieuQua_SelectionChanged;
            txtTimKiem.TextChanged += (s, e) => ApplyClientFiltersAndRefreshUi();

            // Client-side filters inside Tab 2 (Bảng kê chi tiết khoản phí)
            cboLocNhomPhi.SelectionChanged += (s, e) => ApplyCostLedgerFilter();
            txtTimKiemPhi.TextChanged += (s, e) => ApplyCostLedgerFilter();
            chkAnPhiKhongDong.Checked += (s, e) => ApplyCostLedgerFilter();
            chkAnPhiKhongDong.Unchecked += (s, e) => ApplyCostLedgerFilter();

            // Click on 5 Cost Structure cards -> jump to Tab 2 filtered by that cost category
            cardCostKs.MouseLeftButtonUp += (s, e) => JumpToCostLedgerCategory("Khách sạn");
            cardCostNh.MouseLeftButtonUp += (s, e) => JumpToCostLedgerCategory("Nhà hàng");
            cardCostXe.MouseLeftButtonUp += (s, e) => JumpToCostLedgerCategory("Phương tiện xe");
            cardCostHdv.MouseLeftButtonUp += (s, e) => JumpToCostLedgerCategory("Hướng dẫn viên");
            cardCostVe.MouseLeftButtonUp += (s, e) => JumpToCostLedgerCategory("Vé thắng cảnh");

            // 3 Sub-tabs
            tabChiTietDoan.Checked += (s, e) => SwitchSubTab(0);
            tabBangKeChiPhi.Checked += (s, e) => SwitchSubTab(1);
            tabHieuQuaTour.Checked += (s, e) => SwitchSubTab(2);

            // Drill-down on Tab 1 row double click
            dgvBaoCao.MouseDoubleClick += (s, e) =>
            {
                if (e.OriginalSource is DependencyObject dep &&
                    FindAncestor<DataGridRow>(dep) != null)
                {
                    OpenDetailForSelectedRow();
                }
            };

            // Double-click on Tab 2 cost row -> open parent booking detail modal
            dgvBangKeChiPhi.MouseDoubleClick += (s, e) =>
            {
                if (e.OriginalSource is DependencyObject dep &&
                    FindAncestor<DataGridRow>(dep) != null &&
                    dgvBangKeChiPhi.SelectedItem is ChiTietChiPhiDichVuItem costRow)
                {
                    var booking = _filteredBaoCao.FirstOrDefault(x => x.MaDK == costRow.MaDK);
                    if (booking != null) OpenDetailModalForBooking(booking);
                }
            };

            // Double-click on Tab 3 Tour row -> jump to Tab 1 filtered by that Tour
            dgvBaoCaoTheoTour.MouseDoubleClick += (s, e) =>
            {
                if (e.OriginalSource is DependencyObject dep &&
                    FindAncestor<DataGridRow>(dep) != null &&
                    dgvBaoCaoTheoTour.SelectedItem is BaoCaoTheoTourModel tourRow)
                {
                    txtTimKiem.Text = tourRow.TenTour;
                    tabChiTietDoan.IsChecked = true;
                    ShowToast($"Đang lọc các đoàn thuộc Tour [{tourRow.MaTour}] — {tourRow.TenTour}");
                }
            };

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    LoadBaoCaoFromDb(showToast: false);
                }
            };
        }

        private void OnManualDateChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingFilters) return;
            _isSyncingFilters = true;
            try
            {
                rdoKyHomNay.IsChecked = false;
                rdoKyThangNay.IsChecked = false;
                rdoKyQuyNay.IsChecked = false;
                rdoKyNamNay.IsChecked = false;
                rdoKyTatCa.IsChecked = false;
            }
            finally
            {
                _isSyncingFilters = false;
            }
        }

        private void SetQuickPeriod(DateTime? start, DateTime? end)
        {
            if (_isSyncingFilters) return;
            _isSyncingFilters = true;
            try
            {
                dpTuNgay.SelectedDate = start;
                dpDenNgay.SelectedDate = end;
            }
            finally
            {
                _isSyncingFilters = false;
            }
            LoadBaoCaoFromDb();
        }

        private void CboLocHieuQua_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingFilters) return;
            string? selected = cboLocHieuQua.SelectedItem as string;
            if (selected == "Chỉ đoàn đã hủy" && chkBaoGomDaHuy.IsChecked != true)
            {
                _isSyncingFilters = true;
                try
                {
                    chkBaoGomDaHuy.IsChecked = true;
                }
                finally
                {
                    _isSyncingFilters = false;
                }
                LoadBaoCaoFromDb();
                return;
            }

            ApplyClientFiltersAndRefreshUi();
        }

        private void SwitchSubTab(int tabIndex)
        {
            if (pnlTabDoan == null || pnlTabChiTietPhi == null || pnlTabTour == null) return;
            pnlTabDoan.Visibility = tabIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
            pnlTabChiTietPhi.Visibility = tabIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
            pnlTabTour.Visibility = tabIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void JumpToCostLedgerCategory(string category)
        {
            tabBangKeChiPhi.IsChecked = true;
            cboLocNhomPhi.SelectedItem = category;
            ShowToast($"Đang xem bảng kê chi tiết hạng mục: {category}");
        }

        private int GetActiveTabIndex()
        {
            if (tabBangKeChiPhi.IsChecked == true) return 1;
            if (tabHieuQuaTour.IsChecked == true) return 2;
            return 0;
        }

        private void LoadBaoCaoFromDb(bool showToast = true)
        {
            DateTime? tuNgay = dpTuNgay.SelectedDate;
            DateTime? denNgay = dpDenNgay.SelectedDate;

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
            {
                ShowToast("Ngày bắt đầu không được lớn hơn ngày kết thúc!", isError: true);
                return;
            }

            bool includeCancelled = chkBaoGomDaHuy.IsChecked == true;
            _allBaoCao.Clear();
            _allBaoCao.AddRange(_dbService.GetBaoCaoDoanhThuVaLoiNhuan(tuNgay, denNgay, includeCancelled));

            RefreshPhanLoaiDropdown();
            ApplyClientFiltersAndRefreshUi();

            if (showToast)
            {
                int activeCount = _filteredBaoCao.Count(x => !x.IsDaHuy);
                decimal loiNhuan = _filteredBaoCao.Sum(x => x.LoiNhuanGop);
                ShowToast($"Lập báo biểu thành công! {activeCount} đoàn hoạt động • {_allCostItems.Count} khoản phí chi tiết • Lãi: {FormatCurrency(loiNhuan)}");
            }
        }

        private void RefreshPhanLoaiDropdown()
        {
            string? previous = cboLocPhanLoai.SelectedItem as string;
            var categories = new List<string> { "Tất cả phân loại" };
            categories.AddRange(_allBaoCao
                .Select(x => x.PhanLoai?.Trim() ?? "")
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x));

            _isSyncingFilters = true;
            try
            {
                cboLocPhanLoai.ItemsSource = categories;
                if (!string.IsNullOrEmpty(previous) && categories.Contains(previous))
                    cboLocPhanLoai.SelectedItem = previous;
                else
                    cboLocPhanLoai.SelectedIndex = 0;
            }
            finally
            {
                _isSyncingFilters = false;
            }
        }

        private void ApplyClientFiltersAndRefreshUi()
        {
            string selectedCat = cboLocPhanLoai.SelectedItem as string ?? "Tất cả phân loại";
            string selectedSeason = cboLocMua.SelectedItem as string ?? "Tất cả mùa";
            string selectedEff = cboLocHieuQua.SelectedItem as string ?? "Tất cả trạng thái";
            string keyword = txtTimKiem.Text.Trim().ToLowerInvariant();

            IEnumerable<BaoCaoLoiNhuanModel> query = _allBaoCao;

            if (chkChiTourHoanThanh.IsChecked == true)
            {
                query = query.Where(x => x.IsTourHoanThanh);
            }

            if (selectedCat != "Tất cả phân loại")
            {
                query = query.Where(x => string.Equals(x.PhanLoai, selectedCat, StringComparison.OrdinalIgnoreCase));
            }

            if (selectedSeason != "Tất cả mùa")
            {
                query = query.Where(x => string.Equals(x.MuaDuLich, selectedSeason, StringComparison.OrdinalIgnoreCase));
            }

            query = selectedEff switch
            {
                "Đoàn có lãi (>= 0)" => query.Where(x => !x.IsDaHuy && x.LoiNhuanGop >= 0),
                "Đoàn đang lỗ (< 0)" => query.Where(x => !x.IsDaHuy && x.LoiNhuanGop < 0),
                "Còn công nợ (> 0)" => query.Where(x => !x.IsDaHuy && x.ConLai > 0),
                "Chỉ đoàn đã hủy" => query.Where(x => x.IsDaHuy),
                _ => query
            };

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x =>
                    x.MaDK.ToLowerInvariant().Contains(keyword) ||
                    x.TenDoan.ToLowerInvariant().Contains(keyword) ||
                    x.TenTour.ToLowerInvariant().Contains(keyword) ||
                    x.MaTour.ToLowerInvariant().Contains(keyword) ||
                    x.PhanLoai.ToLowerInvariant().Contains(keyword) ||
                    x.MuaDuLich.ToLowerInvariant().Contains(keyword) ||
                    x.TrangThaiTour.ToLowerInvariant().Contains(keyword));
            }

            _filteredBaoCao.Clear();
            _filteredBaoCao.AddRange(query);

            dgvBaoCao.ItemsSource = null;
            dgvBaoCao.ItemsSource = _filteredBaoCao;

            // Nạp bảng kê chi tiết từng khoản phí cho toàn bộ đoàn đang lọc
            _allCostItems.Clear();
            _allCostItems.AddRange(_dbService.GetBangKeChiTietChiPhiTheoDanhSachDoan(_filteredBaoCao));

            UpdateKpiAndBreakdown();
            ApplyCostLedgerFilter();
            BuildTourEfficiencySummary();
        }

        private void UpdateKpiAndBreakdown()
        {
            var activeBookings = _filteredBaoCao.Where(x => !x.IsDaHuy).ToList();
            int activeCount = activeBookings.Count;
            int cancelledCount = _filteredBaoCao.Count - activeCount;
            int activeGuests = activeBookings.Sum(x => x.SoLuongKhach);

            decimal tongDoanhThu = _filteredBaoCao.Sum(x => x.DoanhThu);
            decimal tongDaThu = _filteredBaoCao.Sum(x => x.DaThu);
            decimal tongConLai = _filteredBaoCao.Sum(x => x.ConLai);
            decimal tongChiPhi = _filteredBaoCao.Sum(x => x.TongChiPhi);
            decimal loiNhuanGop = tongDoanhThu - tongChiPhi;
            decimal tySuat = tongDoanhThu > 0 ? (loiNhuanGop / tongDoanhThu) * 100m : 0m;
            decimal tyTrongCp = tongDoanhThu > 0 ? (tongChiPhi / tongDoanhThu) * 100m : 0m;

            decimal thuCk = activeBookings
                .Where(x => x.PhuongThucThanhToan.Contains("Chuyển khoản", StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.DaThu);
            decimal thuTm = tongDaThu - thuCk;

            decimal dtPerGuest = activeGuests > 0 ? tongDoanhThu / activeGuests : 0m;
            decimal cpPerGuest = activeGuests > 0 ? tongChiPhi / activeGuests : 0m;
            decimal lnPerGuest = activeGuests > 0 ? loiNhuanGop / activeGuests : 0m;

            int activeCostItemCount = _allCostItems.Count(x => !x.IsDaHuy);

            lblTongBanGhi.Text = cancelledCount > 0
                ? $"Hiển thị: {activeCount} đoàn hoạt động (+{cancelledCount} đã hủy)"
                : $"Hiển thị: {activeCount} đoàn du lịch";

            // KPI 1
            lblTongDoanhThu.Text = FormatCurrency(tongDoanhThu);
            lblSoDoanTour.Text = cancelledCount > 0
                ? $"{activeCount} đoàn (+{cancelledCount} hủy) • {activeGuests} lượt khách"
                : $"{activeCount} đoàn • {activeGuests} lượt khách";
            lblDoanhThuBinhQuan.Text = $"TB doanh thu: {FormatCurrency(dtPerGuest)} / khách";

            // KPI 2
            lblTongDaThu.Text = FormatCurrency(tongDaThu);
            lblTongConLai.Text = $"Còn phải thu: {FormatCurrency(tongConLai)}";
            lblTongConLai.Foreground = CreateBrush(tongConLai > 0 ? "#D97706" : "#059669");
            lblPhanBoThanhToan.Text = $"CK: {FormatCompactMoney(thuCk)} • TM/Khác: {FormatCompactMoney(thuTm)}";

            // KPI 3
            lblTongChiPhi.Text = FormatCurrency(tongChiPhi);
            lblTyTrongChiPhi.Text = $"Chiếm {tyTrongCp:F1}% doanh thu";
            lblChiPhiBinhQuan.Text = $"TB: {FormatCurrency(cpPerGuest)}/khách • {activeCostItemCount} khoản phí";

            // KPI 4
            lblLoiNhuanGop.Text = FormatCurrency(loiNhuanGop);
            lblTySuatLoiNhuan.Text = $"Tỷ suất lợi nhuận: {tySuat:F1}%";
            lblLoiNhuanBinhQuan.Text = $"TB lãi: {FormatCurrency(lnPerGuest)} / khách";
            Brush profitBrush = CreateBrush(loiNhuanGop < 0 ? "#DC2626" : "#059669");
            lblLoiNhuanGop.Foreground = profitBrush;
            lblTySuatLoiNhuan.Foreground = profitBrush;

            // 5 Cost Breakdown Cards
            decimal costKs = _filteredBaoCao.Sum(x => x.ChiPhiKhachSan);
            decimal costNh = _filteredBaoCao.Sum(x => x.ChiPhiNhaHang);
            decimal costXe = _filteredBaoCao.Sum(x => x.ChiPhiXe);
            decimal costHdv = _filteredBaoCao.Sum(x => x.ChiPhiHDV);
            decimal costVe = _filteredBaoCao.Sum(x => x.ChiPhiVeThamQuan);

            int cntKs = _allCostItems.Count(x => !x.IsDaHuy && x.NhomDichVu == "Khách sạn");
            int cntNh = _allCostItems.Count(x => !x.IsDaHuy && x.NhomDichVu == "Nhà hàng");
            int cntXe = _allCostItems.Count(x => !x.IsDaHuy && x.NhomDichVu.Contains("xe", StringComparison.OrdinalIgnoreCase));
            int cntHdv = _allCostItems.Count(x => !x.IsDaHuy && x.NhomDichVu == "Hướng dẫn viên");
            int cntVe = _allCostItems.Count(x => !x.IsDaHuy && x.NhomDichVu == "Vé thắng cảnh");

            lblTongSoKhoanPhi.Text = $"Tổng: {_allCostItems.Count} dòng bảng kê ({activeCostItemCount} khoản hiệu lực)";

            UpdateCostCard(costKs, tongChiPhi, cntKs, "phiếu", activeGuests, lblCostKs, lblPctKs, lblMetaKs, pbCostKs);
            UpdateCostCard(costNh, tongChiPhi, cntNh, "bữa", activeGuests, lblCostNh, lblPctNh, lblMetaNh, pbCostNh);
            UpdateCostCard(costXe, tongChiPhi, cntXe, "xe", activeGuests, lblCostXe, lblPctXe, lblMetaXe, pbCostXe);
            UpdateCostCard(costHdv, tongChiPhi, cntHdv, "lượt", activeGuests, lblCostHdv, lblPctHdv, lblMetaHdv, pbCostHdv);
            UpdateCostCard(costVe, tongChiPhi, cntVe, "điểm", activeGuests, lblCostVe, lblPctVe, lblMetaVe, pbCostVe);

            // Tab 1 Footer summary strip
            lblSumKhach.Text = $"{activeCount} đoàn • {activeGuests} khách";
            lblSumDoanhThu.Text = $"Doanh thu: {FormatCurrency(tongDoanhThu)}";
            lblSumDaThu.Text = $"Đã thu: {FormatCurrency(tongDaThu)}";
            lblSumConLai.Text = $"Còn lại: {FormatCurrency(tongConLai)}";
            lblSumChiPhi.Text = $"Tổng CP: {FormatCurrency(tongChiPhi)}";
            lblSumLoiNhuan.Text = $"Lợi nhuận: {FormatCurrency(loiNhuanGop)}";
            lblSumTySuat.Text = $"({tySuat:F1}%)";
            lblSumLoiNhuan.Foreground = profitBrush;
            lblSumTySuat.Foreground = profitBrush;
            lblSum5Costs.Text = $"KS: {FormatCurrency(costKs)}  •  NH: {FormatCurrency(costNh)}  •  HDV: {FormatCurrency(costHdv)}  •  Xe: {FormatCurrency(costXe)}  •  Vé TC: {FormatCurrency(costVe)}";
        }

        private static void UpdateCostCard(
            decimal amount,
            decimal totalCost,
            int itemCount,
            string unitWord,
            int activeGuests,
            TextBlock lblValue,
            TextBlock lblPct,
            TextBlock lblMeta,
            ProgressBar bar)
        {
            double pct = totalCost > 0 ? (double)(amount / totalCost * 100m) : 0d;
            decimal perGuest = activeGuests > 0 ? amount / activeGuests : 0m;
            lblValue.Text = FormatCurrency(amount);
            lblPct.Text = $"{pct:F1}%";
            lblMeta.Text = $"{itemCount} {unitWord} • {FormatCurrency(perGuest)}/khách";
            bar.Value = Math.Clamp(pct, 0d, 100d);
        }

        private void ApplyCostLedgerFilter()
        {
            if (dgvBangKeChiPhi == null) return;

            string selectedGroup = cboLocNhomPhi.SelectedItem as string ?? "Tất cả (5 hạng mục phí)";
            string keyword = (txtTimKiemPhi.Text ?? "").Trim().ToLowerInvariant();
            bool hideZero = chkAnPhiKhongDong.IsChecked == true;

            IEnumerable<ChiTietChiPhiDichVuItem> query = _allCostItems;

            if (selectedGroup != "Tất cả (5 hạng mục phí)")
            {
                query = query.Where(x =>
                    string.Equals(x.NhomDichVu, selectedGroup, StringComparison.OrdinalIgnoreCase) ||
                    (selectedGroup == "Phương tiện xe" && x.NhomDichVu.Contains("xe", StringComparison.OrdinalIgnoreCase)));
            }

            if (hideZero)
            {
                query = query.Where(x => x.ThanhTien != 0m);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x =>
                    x.MaDK.ToLowerInvariant().Contains(keyword) ||
                    x.TenDoan.ToLowerInvariant().Contains(keyword) ||
                    x.TenTour.ToLowerInvariant().Contains(keyword) ||
                    x.MaTour.ToLowerInvariant().Contains(keyword) ||
                    x.MaThamChieu.ToLowerInvariant().Contains(keyword) ||
                    x.TenDichVu.ToLowerInvariant().Contains(keyword) ||
                    x.NhomDichVu.ToLowerInvariant().Contains(keyword) ||
                    x.SoLuongQuyCach.ToLowerInvariant().Contains(keyword) ||
                    x.GhiChu.ToLowerInvariant().Contains(keyword));
            }

            _filteredCostItems.Clear();
            _filteredCostItems.AddRange(query);

            dgvBangKeChiPhi.ItemsSource = null;
            dgvBangKeChiPhi.ItemsSource = _filteredCostItems;

            decimal grandFiltered = _filteredCostItems.Sum(x => x.ThanhTien);
            decimal ks = _filteredCostItems.Where(x => x.NhomDichVu == "Khách sạn").Sum(x => x.ThanhTien);
            decimal nh = _filteredCostItems.Where(x => x.NhomDichVu == "Nhà hàng").Sum(x => x.ThanhTien);
            decimal hdv = _filteredCostItems.Where(x => x.NhomDichVu == "Hướng dẫn viên").Sum(x => x.ThanhTien);
            decimal xe = _filteredCostItems.Where(x => x.NhomDichVu.Contains("xe", StringComparison.OrdinalIgnoreCase)).Sum(x => x.ThanhTien);
            decimal ve = _filteredCostItems.Where(x => x.NhomDichVu == "Vé thắng cảnh").Sum(x => x.ThanhTien);

            lblTongKhoanPhiCount.Text = $"Hiển thị: {_filteredCostItems.Count} / {_allCostItems.Count} khoản phí";
            lblSumPhiItemsCount.Text = $"{_filteredCostItems.Count} khoản mục";
            lblSumPhiGrandTotal.Text = $"Tổng tiền: {FormatCurrency(grandFiltered)}";
            lblSumPhiBreakdown.Text = $"KS: {FormatCurrency(ks)} • NH: {FormatCurrency(nh)} • HDV: {FormatCurrency(hdv)} • Xe: {FormatCurrency(xe)} • Vé: {FormatCurrency(ve)}";
        }

        private void BuildTourEfficiencySummary()
        {
            decimal totalRevenue = _filteredBaoCao.Sum(x => x.DoanhThu);
            _summaryByTour.Clear();
            _summaryByTour.AddRange(
                _filteredBaoCao
                    .GroupBy(x => new { x.MaTour, x.TenTour, x.PhanLoai, x.TrangThaiTour })
                    .Select(g =>
                    {
                        var active = g.Where(x => !x.IsDaHuy).ToList();
                        int cancelled = g.Count() - active.Count;
                        decimal dt = g.Sum(x => x.DoanhThu);
                        return new BaoCaoTheoTourModel
                        {
                            MaTour = g.Key.MaTour,
                            TenTour = g.Key.TenTour,
                            PhanLoai = g.Key.PhanLoai,
                            TrangThaiTour = g.Key.TrangThaiTour,
                            SoDoan = active.Count,
                            SoDoanHuy = cancelled,
                            TongKhach = active.Sum(x => x.SoLuongKhach),
                            DoanhThu = dt,
                            DaThu = g.Sum(x => x.DaThu),
                            ConLai = g.Sum(x => x.ConLai),
                            ChiPhiKhachSan = g.Sum(x => x.ChiPhiKhachSan),
                            ChiPhiNhaHang = g.Sum(x => x.ChiPhiNhaHang),
                            ChiPhiHDV = g.Sum(x => x.ChiPhiHDV),
                            ChiPhiXe = g.Sum(x => x.ChiPhiXe),
                            ChiPhiVeThamQuan = g.Sum(x => x.ChiPhiVeThamQuan),
                            TongChiPhi = g.Sum(x => x.TongChiPhi),
                            LoiNhuanGop = g.Sum(x => x.LoiNhuanGop),
                            TyTrongDoanhThu = totalRevenue > 0 ? (double)(dt / totalRevenue * 100m) : 0d
                        };
                    })
                    .OrderByDescending(x => x.LoiNhuanGop));

            dgvBaoCaoTheoTour.ItemsSource = null;
            dgvBaoCaoTheoTour.ItemsSource = _summaryByTour;
            lblTongTourCount.Text = $"Hiển thị: {_summaryByTour.Count} chương trình Tour";

            // Footer summary bar for Tab 3
            int sumDoan = _summaryByTour.Sum(x => x.SoDoan);
            int sumKhach = _summaryByTour.Sum(x => x.TongKhach);
            decimal sumDt = _summaryByTour.Sum(x => x.DoanhThu);
            decimal sumCp = _summaryByTour.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;

            lblTourSumMeta.Text = $"{_summaryByTour.Count} Tour • {sumDoan} đoàn • {sumKhach} khách";
            lblTourSumDoanhThu.Text = $"Doanh thu: {FormatCurrency(sumDt)}";
            lblTourSumChiPhi.Text = $"Tổng CP: {FormatCurrency(sumCp)}";
            lblTourSumLoiNhuan.Text = $"Lợi nhuận: {FormatCurrency(sumLn)} ({sumTs:F1}%)";
            lblTourSumLoiNhuan.Foreground = CreateBrush(sumLn < 0 ? "#DC2626" : "#059669");
        }

        private void OpenDetailForSelectedRow()
        {
            if (GetActiveTabIndex() == 1 && dgvBangKeChiPhi.SelectedItem is ChiTietChiPhiDichVuItem costRow)
            {
                var found = _filteredBaoCao.FirstOrDefault(x => x.MaDK == costRow.MaDK);
                if (found != null)
                {
                    OpenDetailModalForBooking(found);
                    return;
                }
            }

            if (dgvBaoCao.SelectedItem is not BaoCaoLoiNhuanModel row)
            {
                ShowToast("Vui lòng chọn một đoàn du lịch trong bảng để xem bảng kê chi tiết!", isError: true);
                return;
            }

            OpenDetailModalForBooking(row);
        }

        private void OpenDetailModalForBooking(BaoCaoLoiNhuanModel row)
        {
            var details = _dbService.GetChiTietChiPhiDoan(row.MaDK, row.MaTour, row.SoLuongKhach);
            _currentModalBooking = row;
            _currentModalItems = details;

            lblModalTitle.Text = $"BẢNG KÊ CHI TIẾT CHI PHÍ ĐOÀN [{row.MaDK}] — {row.TenDoan}";
            lblModalSub.Text = $"Tour: {row.TenTour} ({row.PhanLoai}) | TT Tour: {row.TrangThaiTour} | {row.NgayKhoiHanhFormatted} → {row.NgayKetThucFormatted} ({row.SoNgay}N) | {row.SoLuongKhach} khách | ĐK: {row.TrangThaiDangKy} ({row.PhuongThucThanhToan})";

            lblModalDoanhThu.Text = row.DoanhThuFormatted;
            lblModalDonGia.Text = $"Đơn giá vé: {row.DonGiaVeFormatted} × {row.SoLuongKhach} khách";
            lblModalDaThu.Text = row.DaThuFormatted;
            lblModalConLai.Text = $"Còn lại: {row.ConLaiFormatted}";
            lblModalChiPhi.Text = row.TongChiPhiFormatted;
            lblModalChiPhiKhach.Text = $"TB: {row.ChiPhiKhachFormatted} / khách ({details.Count} dòng)";
            lblModalLoiNhuan.Text = $"{row.LoiNhuanGopFormatted} ({row.TySuatFormatted})";
            lblModalLoiNhuan.Foreground = CreateBrush(row.LoiNhuanTextColor);
            lblModalLoiNhuanKhach.Text = $"TB lãi: {row.LoiNhuanKhachFormatted} / khách";

            lblModal5Costs.Text = $"🏨 KS: {row.ChiPhiKSFormatted}   |   🍽 NH: {row.ChiPhiNHFormatted}   |   🧭 HDV: {row.ChiPhiHDVFormatted}   |   🚌 Xe: {row.ChiPhiXeFormatted}   |   🎟 Vé TC: {row.ChiPhiVeFormatted}";

            dgvChiTietDichVu.ItemsSource = null;
            dgvChiTietDichVu.ItemsSource = details;

            pnlModalChiTiet.Visibility = Visibility.Visible;
        }

        private void BtnInChiTietDoan_Click(object sender, RoutedEventArgs e)
        {
            if (_currentModalBooking == null) return;
            try
            {
                FlowDocument doc = PdfReportBuilder.BuildSingleBookingCostDetailDocument(_currentModalBooking, _currentModalItems);
                var preview = new PdfPreviewWindow(
                    doc,
                    $"Bảng kê Chi tiết Chi phí Đoàn [{_currentModalBooking.MaDK}] — {_currentModalBooking.TenDoan}",
                    $"BangKe_ChiPhi_{_currentModalBooking.MaDK}_{DateTime.Now:yyyyMMdd_HHmm}")
                {
                    Owner = Window.GetWindow(this)
                };
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                ShowToast($"Lỗi khi dựng PDF chi tiết đoàn: {ex.Message}", isError: true);
            }
        }

        private void BtnXuatBaoCao_Click(object sender, RoutedEventArgs e)
        {
            int activeTab = GetActiveTabIndex();
            bool hasData = activeTab switch
            {
                1 => _filteredCostItems.Count > 0,
                2 => _summaryByTour.Count > 0,
                _ => _filteredBaoCao.Count > 0
            };

            if (!hasData)
            {
                ShowToast("Không có dữ liệu báo cáo ở tab hiện tại để xuất!", isError: true);
                return;
            }

            try
            {
                string defaultFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "BaoCaoTourBacLieu");
                Directory.CreateDirectory(defaultFolder);

                string prefix = activeTab switch
                {
                    1 => "BangKe_ChiTiet_KhoanPhi",
                    2 => "BaoCao_HieuQua_TheoTour",
                    _ => "BaoCao_DoanhThu_LoiNhuan_TheoDoan"
                };

                var dlg = new SaveFileDialog
                {
                    InitialDirectory = defaultFolder,
                    FileName = $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    Filter = "CSV (Excel tiếng Việt) (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    Title = "Chọn nơi lưu tệp báo cáo CSV"
                };

                if (dlg.ShowDialog() != true) return;

                var sb = activeTab switch
                {
                    1 => BuildCostLedgerCsv(),
                    2 => BuildTourEfficiencyCsv(),
                    _ => BuildBookingsCsv()
                };

                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                ShowToast($"Đã xuất CSV (UTF-8 BOM) thành công: {Path.GetFileName(dlg.FileName)}!");

                var res = MessageBox.Show(
                    $"Báo cáo đã được xuất thành công (chuẩn font Excel tiếng Việt):\n{dlg.FileName}\n\nBạn có muốn mở thư mục chứa tệp tin này không?",
                    "Xuất báo cáo thành công",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{dlg.FileName}\"");
                }
            }
            catch (Exception ex)
            {
                ShowToast($"Lỗi khi xuất tệp tin báo cáo: {ex.Message}", isError: true);
            }
        }

        private StringBuilder BuildBookingsCsv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mã ĐK,Tên Đoàn / Đại Diện,Mã Tour,Chương Trình Tour,Phân Loại Tour,Trạng Thái Tour,Ngày Khởi Hành,Ngày Kết Thúc,Số Khách,Trạng Thái ĐK,Phương Thức TT,Đơn Giá Vé,Doanh Thu,Đã Thu,Còn Lại (Nợ),Chi Phí Khách Sạn,Chi Phí Nhà Hàng,Thù Lao HDV,Chi Phí Xe,Chi Phí Vé Thắng Cảnh,Tổng Chi Phí,Lợi Nhuận Gộp,Lợi Nhuận / Khách,Tỷ Suất (%)");

            foreach (var row in _filteredBaoCao)
            {
                sb.AppendLine(string.Join(",",
                    CsvEscape(row.MaDK),
                    CsvEscape(row.TenDoan),
                    CsvEscape(row.MaTour),
                    CsvEscape(row.TenTour),
                    CsvEscape(row.PhanLoai),
                    CsvEscape(row.TrangThaiTour),
                    CsvEscape(row.NgayKhoiHanhFormatted),
                    CsvEscape(row.NgayKetThucFormatted),
                    row.IsDaHuy ? 0 : row.SoLuongKhach,
                    CsvEscape(row.TrangThaiDangKy),
                    CsvEscape(row.PhuongThucThanhToan),
                    row.DonGiaVe.ToString(CultureInfo.InvariantCulture),
                    row.DoanhThu.ToString(CultureInfo.InvariantCulture),
                    row.DaThu.ToString(CultureInfo.InvariantCulture),
                    row.ConLai.ToString(CultureInfo.InvariantCulture),
                    row.ChiPhiKhachSan.ToString(CultureInfo.InvariantCulture),
                    row.ChiPhiNhaHang.ToString(CultureInfo.InvariantCulture),
                    row.ChiPhiHDV.ToString(CultureInfo.InvariantCulture),
                    row.ChiPhiXe.ToString(CultureInfo.InvariantCulture),
                    row.ChiPhiVeThamQuan.ToString(CultureInfo.InvariantCulture),
                    row.TongChiPhi.ToString(CultureInfo.InvariantCulture),
                    row.LoiNhuanGop.ToString(CultureInfo.InvariantCulture),
                    Math.Round(row.LoiNhuanBinhQuanKhach, 0).ToString(CultureInfo.InvariantCulture),
                    row.TySuatLoiNhuan.ToString("F1", CultureInfo.InvariantCulture)));
            }

            var active = _filteredBaoCao.Where(x => !x.IsDaHuy).ToList();
            int sumKhach = active.Sum(x => x.SoLuongKhach);
            decimal sumDt = _filteredBaoCao.Sum(x => x.DoanhThu);
            decimal sumDaThu = _filteredBaoCao.Sum(x => x.DaThu);
            decimal sumConLai = _filteredBaoCao.Sum(x => x.ConLai);
            decimal sumKs = _filteredBaoCao.Sum(x => x.ChiPhiKhachSan);
            decimal sumNh = _filteredBaoCao.Sum(x => x.ChiPhiNhaHang);
            decimal sumHdv = _filteredBaoCao.Sum(x => x.ChiPhiHDV);
            decimal sumXe = _filteredBaoCao.Sum(x => x.ChiPhiXe);
            decimal sumVe = _filteredBaoCao.Sum(x => x.ChiPhiVeThamQuan);
            decimal sumCp = _filteredBaoCao.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;
            decimal avgLn = sumKhach > 0 ? Math.Round(sumLn / sumKhach, 0) : 0m;

            sb.AppendLine(string.Join(",",
                CsvEscape("TỔNG CỘNG"),
                CsvEscape($"{active.Count} đoàn hoạt động"),
                CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""),
                sumKhach,
                CsvEscape(""), CsvEscape(""), CsvEscape(""),
                sumDt.ToString(CultureInfo.InvariantCulture),
                sumDaThu.ToString(CultureInfo.InvariantCulture),
                sumConLai.ToString(CultureInfo.InvariantCulture),
                sumKs.ToString(CultureInfo.InvariantCulture),
                sumNh.ToString(CultureInfo.InvariantCulture),
                sumHdv.ToString(CultureInfo.InvariantCulture),
                sumXe.ToString(CultureInfo.InvariantCulture),
                sumVe.ToString(CultureInfo.InvariantCulture),
                sumCp.ToString(CultureInfo.InvariantCulture),
                sumLn.ToString(CultureInfo.InvariantCulture),
                avgLn.ToString(CultureInfo.InvariantCulture),
                sumTs.ToString("F1", CultureInfo.InvariantCulture)));
            return sb;
        }

        private StringBuilder BuildCostLedgerCsv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Hạng Mục Chi Phí,Mã ĐK,Tên Đoàn,Mã Tour,Chương Trình Tour,Mã Phiếu / ĐĐ,Đối Tác / Nội Dung Khoản Phí,Thời Gian Thực Hiện,Số Lượng / Quy Cách,Đơn Giá,Đơn Vị Tính,Trạng Thái,Thành Tiền,% Tổng Chi Phí,Ghi Chú");

            foreach (var it in _filteredCostItems)
            {
                sb.AppendLine(string.Join(",",
                    CsvEscape(it.NhomDichVu),
                    CsvEscape(it.MaDK),
                    CsvEscape(it.TenDoan),
                    CsvEscape(it.MaTour),
                    CsvEscape(it.TenTour),
                    CsvEscape(it.MaThamChieu),
                    CsvEscape(it.TenDichVu),
                    CsvEscape(it.ThoiGianThucHien),
                    CsvEscape(it.SoLuongQuyCach),
                    it.DonGia.ToString(CultureInfo.InvariantCulture),
                    CsvEscape(it.DonViTinh),
                    CsvEscape(it.TrangThai),
                    it.ThanhTien.ToString(CultureInfo.InvariantCulture),
                    it.TyTrongChiPhi.ToString("F1", CultureInfo.InvariantCulture),
                    CsvEscape(it.GhiChu)));
            }

            decimal grand = _filteredCostItems.Sum(x => x.ThanhTien);
            sb.AppendLine(string.Join(",",
                CsvEscape("TỔNG CỘNG BẢNG KÊ"),
                CsvEscape($"{_filteredCostItems.Count} khoản mục"),
                CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""), CsvEscape(""),
                grand.ToString(CultureInfo.InvariantCulture),
                grand > 0 ? "100.0" : "0.0",
                CsvEscape("")));
            return sb;
        }

        private StringBuilder BuildTourEfficiencyCsv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mã Tour,Chương Trình Tour,Phân Loại,Số Đoàn Hoạt Động,Số Đoàn Hủy,Tổng Khách,Tỷ Trọng DT (%),Doanh Thu,Đã Thu,Còn Lại,Tiền KS,Tiền Nhà Hàng,Thù Lao HDV,Tiền Xe,Vé Thắng Cảnh,Tổng Chi Phí,Lợi Nhuận Gộp,Lợi Nhuận / Khách,Tỷ Suất (%)");

            foreach (var t in _summaryByTour)
            {
                sb.AppendLine(string.Join(",",
                    CsvEscape(t.MaTour),
                    CsvEscape(t.TenTour),
                    CsvEscape(t.PhanLoai),
                    t.SoDoan,
                    t.SoDoanHuy,
                    t.TongKhach,
                    t.TyTrongDoanhThu.ToString("F1", CultureInfo.InvariantCulture),
                    t.DoanhThu.ToString(CultureInfo.InvariantCulture),
                    t.DaThu.ToString(CultureInfo.InvariantCulture),
                    t.ConLai.ToString(CultureInfo.InvariantCulture),
                    t.ChiPhiKhachSan.ToString(CultureInfo.InvariantCulture),
                    t.ChiPhiNhaHang.ToString(CultureInfo.InvariantCulture),
                    t.ChiPhiHDV.ToString(CultureInfo.InvariantCulture),
                    t.ChiPhiXe.ToString(CultureInfo.InvariantCulture),
                    t.ChiPhiVeThamQuan.ToString(CultureInfo.InvariantCulture),
                    t.TongChiPhi.ToString(CultureInfo.InvariantCulture),
                    t.LoiNhuanGop.ToString(CultureInfo.InvariantCulture),
                    Math.Round(t.LoiNhuanBinhQuanKhach, 0).ToString(CultureInfo.InvariantCulture),
                    t.TySuatLoiNhuan.ToString("F1", CultureInfo.InvariantCulture)));
            }

            int sumDoan = _summaryByTour.Sum(x => x.SoDoan);
            int sumHuy = _summaryByTour.Sum(x => x.SoDoanHuy);
            int sumKhach = _summaryByTour.Sum(x => x.TongKhach);
            decimal sumDt = _summaryByTour.Sum(x => x.DoanhThu);
            decimal sumDaThu = _summaryByTour.Sum(x => x.DaThu);
            decimal sumConLai = _summaryByTour.Sum(x => x.ConLai);
            decimal sumKs = _summaryByTour.Sum(x => x.ChiPhiKhachSan);
            decimal sumNh = _summaryByTour.Sum(x => x.ChiPhiNhaHang);
            decimal sumHdv = _summaryByTour.Sum(x => x.ChiPhiHDV);
            decimal sumXe = _summaryByTour.Sum(x => x.ChiPhiXe);
            decimal sumVe = _summaryByTour.Sum(x => x.ChiPhiVeThamQuan);
            decimal sumCp = _summaryByTour.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;
            decimal avgLn = sumKhach > 0 ? Math.Round(sumLn / sumKhach, 0) : 0m;

            sb.AppendLine(string.Join(",",
                CsvEscape("TỔNG CỘNG"),
                CsvEscape($"{_summaryByTour.Count} chương trình Tour"),
                CsvEscape(""),
                sumDoan,
                sumHuy,
                sumKhach,
                sumDt > 0 ? "100.0" : "0.0",
                sumDt.ToString(CultureInfo.InvariantCulture),
                sumDaThu.ToString(CultureInfo.InvariantCulture),
                sumConLai.ToString(CultureInfo.InvariantCulture),
                sumKs.ToString(CultureInfo.InvariantCulture),
                sumNh.ToString(CultureInfo.InvariantCulture),
                sumHdv.ToString(CultureInfo.InvariantCulture),
                sumXe.ToString(CultureInfo.InvariantCulture),
                sumVe.ToString(CultureInfo.InvariantCulture),
                sumCp.ToString(CultureInfo.InvariantCulture),
                sumLn.ToString(CultureInfo.InvariantCulture),
                avgLn.ToString(CultureInfo.InvariantCulture),
                sumTs.ToString("F1", CultureInfo.InvariantCulture)));
            return sb;
        }

        private void BtnInBaoCao_Click(object sender, RoutedEventArgs e)
        {
            int activeTab = GetActiveTabIndex();
            bool hasData = activeTab switch
            {
                1 => _filteredCostItems.Count > 0,
                2 => _summaryByTour.Count > 0,
                _ => _filteredBaoCao.Count > 0
            };

            if (!hasData)
            {
                ShowToast("Không có dữ liệu báo cáo ở tab hiện tại để xem trước hoặc in PDF!", isError: true);
                return;
            }

            try
            {
                string filterSubtitle = BuildFilterSubtitle(activeTab);
                FlowDocument doc;
                string previewTitle;
                string jobName;

                if (activeTab == 1)
                {
                    int activeGuests = _filteredBaoCao.Where(x => !x.IsDaHuy).Sum(x => x.SoLuongKhach);
                    decimal totalRev = _filteredBaoCao.Sum(x => x.DoanhThu);
                    doc = PdfReportBuilder.BuildDetailedCostLedgerDocument(_filteredCostItems, totalRev, activeGuests, filterSubtitle);
                    previewTitle = "Xem trước PDF — Bảng kê Chi tiết từng Khoản Phí Vận hành";
                    jobName = $"BangKe_ChiTiet_ChiPhi_{DateTime.Now:yyyyMMdd_HHmm}";
                }
                else if (activeTab == 2)
                {
                    doc = PdfReportBuilder.BuildTourEfficiencyReportDocument(_summaryByTour, filterSubtitle);
                    previewTitle = "Xem trước PDF — Báo biểu Hiệu quả Kinh doanh theo Chương trình Tour";
                    jobName = $"BaoCao_HieuQua_Tour_{DateTime.Now:yyyyMMdd_HHmm}";
                }
                else
                {
                    doc = PdfReportBuilder.BuildFullFinancialReportDocument(_filteredBaoCao, _allCostItems, filterSubtitle);
                    previewTitle = "Xem trước PDF — Báo biểu Doanh thu & Bảng kê Chi tiết Chi phí";
                    jobName = $"BaoCao_TongHop_ChiPhi_{DateTime.Now:yyyyMMdd_HHmm}";
                }

                var preview = new PdfPreviewWindow(doc, previewTitle, jobName)
                {
                    Owner = Window.GetWindow(this)
                };
                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                ShowToast($"Lỗi khi tạo bản xem trước PDF: {ex.Message}", isError: true);
            }
        }

        private string BuildFilterSubtitle(int activeTab)
        {
            string tuStr = dpTuNgay.SelectedDate?.ToString("dd/MM/yyyy") ?? "Tất cả";
            string denStr = dpDenNgay.SelectedDate?.ToString("dd/MM/yyyy") ?? "Tất cả";
            string ky = (dpTuNgay.SelectedDate == null && dpDenNgay.SelectedDate == null)
                ? "Tất cả thời gian"
                : $"{tuStr} – {denStr}";

            var parts = new List<string> { $"Kỳ: {ky}" };
            if (chkChiTourHoanThanh.IsChecked == true) parts.Add("Chỉ Tour Đã hoàn thành");
            if (chkBaoGomDaHuy.IsChecked == true) parts.Add("Bao gồm đoàn hủy");

            string cat = cboLocPhanLoai.SelectedItem as string ?? "";
            if (!string.IsNullOrEmpty(cat) && cat != "Tất cả phân loại") parts.Add($"Loại: {cat}");

            if (activeTab == 1)
            {
                string nhomPhi = cboLocNhomPhi.SelectedItem as string ?? "";
                if (!string.IsNullOrEmpty(nhomPhi) && nhomPhi != "Tất cả (5 hạng mục phí)") parts.Add($"Hạng mục: {nhomPhi}");
                if (chkAnPhiKhongDong.IsChecked == true) parts.Add("Ẩn khoản 0 đ");
            }

            return string.Join("  •  ", parts);
        }

        private static string CsvEscape(string? value)
        {
            string s = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{s}\"";
        }

        private static string FormatCurrency(decimal amount)
            => amount.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        private static string FormatCompactMoney(decimal amount)
        {
            if (Math.Abs(amount) >= 1_000_000m)
                return $"{amount / 1_000_000m:F1}tr";
            return FormatCurrency(amount);
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));

        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T match) return match;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void ShowToast(string message, bool isError = false)
        {
            _toastTimer?.Stop();

            toastMessage.Text = message;
            if (isError)
            {
                pnlToast.Background = CreateBrush("#FEF2F2");
                pnlToast.BorderBrush = CreateBrush("#EF4444");
                toastMessage.Foreground = CreateBrush("#991B1B");
                toastIcon.Fill = CreateBrush("#DC2626");
                toastIcon.Data = (Geometry)FindResource("IconAlertCircle");
            }
            else
            {
                pnlToast.Background = CreateBrush("#ECFDF5");
                pnlToast.BorderBrush = CreateBrush("#10B981");
                toastMessage.Foreground = CreateBrush("#065F46");
                toastIcon.Fill = CreateBrush("#059669");
                toastIcon.Data = (Geometry)FindResource("IconCheckCircle");
            }

            pnlToast.Visibility = Visibility.Visible;

            var slideIn = new DoubleAnimation(-20, 0, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));

            toastTransform.BeginAnimation(TranslateTransform.YProperty, slideIn);
            pnlToast.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300));
                fadeOut.Completed += (s2, e2) => pnlToast.Visibility = Visibility.Collapsed;
                pnlToast.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }
    }
}
