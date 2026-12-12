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
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class BaoCaoView : UserControl
    {
        private readonly List<BaoCaoLoiNhuanModel> _allBaoCao = new();
        private readonly List<BaoCaoLoiNhuanModel> _filteredBaoCao = new();
        private readonly List<BaoCaoTheoTourModel> _summaryByTour = new();
        private readonly DatabaseService _dbService = DatabaseService.Instance;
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

            cboLocHieuQua.ItemsSource = new[]
            {
                "Tất cả trạng thái",
                "Đoàn có lãi (>= 0)",
                "Đoàn đang lỗ (< 0)",
                "Còn công nợ (> 0)",
                "Chỉ đoàn đã hủy"
            };
            cboLocHieuQua.SelectedIndex = 0;
        }

        private void InitDates()
        {
            _isSyncingFilters = true;
            try
            {
                dpTuNgay.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
                dpDenNgay.SelectedDate = new DateTime(DateTime.Today.Year, 12, 31);
                rdoKyNamNay.IsChecked = true;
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

            // Include cancelled & completed tour toggles
            chkBaoGomDaHuy.Checked += (s, e) => { if (!_isSyncingFilters) LoadBaoCaoFromDb(); };
            chkBaoGomDaHuy.Unchecked += (s, e) => { if (!_isSyncingFilters) LoadBaoCaoFromDb(); };
            chkChiTourHoanThanh.Checked += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };
            chkChiTourHoanThanh.Unchecked += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };

            // Client-side filters
            cboLocPhanLoai.SelectionChanged += (s, e) => { if (!_isSyncingFilters) ApplyClientFiltersAndRefreshUi(); };
            cboLocHieuQua.SelectionChanged += CboLocHieuQua_SelectionChanged;
            txtTimKiem.TextChanged += (s, e) => ApplyClientFiltersAndRefreshUi();

            // Sub-tabs
            tabChiTietDoan.Checked += (s, e) => SwitchSubTab(isDoanTab: true);
            tabHieuQuaTour.Checked += (s, e) => SwitchSubTab(isDoanTab: false);

            // Drill-down on row double click
            dgvBaoCao.MouseDoubleClick += (s, e) =>
            {
                if (e.OriginalSource is DependencyObject dep &&
                    FindAncestor<DataGridRow>(dep) != null)
                {
                    OpenDetailForSelectedRow();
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

        private void SwitchSubTab(bool isDoanTab)
        {
            if (pnlTabDoan == null || pnlTabTour == null) return;
            pnlTabDoan.Visibility = isDoanTab ? Visibility.Visible : Visibility.Collapsed;
            pnlTabTour.Visibility = isDoanTab ? Visibility.Collapsed : Visibility.Visible;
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
                decimal loiNhuan = _filteredBaoCao.Sum(x => x.LoiNhuanGop);
                ShowToast($"Lập báo biểu thành công! {_filteredBaoCao.Count} đoàn - Lợi nhuận: {FormatCurrency(loiNhuan)}");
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

            query = selectedEff switch
            {
                "Đoàn có lãi (>= 0)" => query.Where(x => x.LoiNhuanGop >= 0),
                "Đoàn đang lỗ (< 0)" => query.Where(x => x.LoiNhuanGop < 0),
                "Còn công nợ (> 0)" => query.Where(x => x.ConLai > 0),
                "Chỉ đoàn đã hủy" => query.Where(x => x.IsDaHuy),
                _ => query
            };

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(x =>
                    x.MaDK.ToLowerInvariant().Contains(keyword) ||
                    x.TenDoan.ToLowerInvariant().Contains(keyword) ||
                    x.TenTour.ToLowerInvariant().Contains(keyword) ||
                    x.PhanLoai.ToLowerInvariant().Contains(keyword));
            }

            _filteredBaoCao.Clear();
            _filteredBaoCao.AddRange(query);

            dgvBaoCao.ItemsSource = null;
            dgvBaoCao.ItemsSource = _filteredBaoCao;

            UpdateKpiAndBreakdown();
            BuildTourEfficiencySummary();
        }

        private void UpdateKpiAndBreakdown()
        {
            int soDoan = _filteredBaoCao.Count;
            int tongKhach = _filteredBaoCao.Sum(x => x.SoLuongKhach);
            decimal tongDoanhThu = _filteredBaoCao.Sum(x => x.DoanhThu);
            decimal tongDaThu = _filteredBaoCao.Sum(x => x.DaThu);
            decimal tongConLai = _filteredBaoCao.Sum(x => x.ConLai);
            decimal tongChiPhi = _filteredBaoCao.Sum(x => x.TongChiPhi);
            decimal loiNhuanGop = tongDoanhThu - tongChiPhi;
            decimal tySuat = tongDoanhThu > 0 ? (loiNhuanGop / tongDoanhThu) * 100m : 0m;
            decimal tyTrongCp = tongDoanhThu > 0 ? (tongChiPhi / tongDoanhThu) * 100m : 0m;

            lblTongBanGhi.Text = $"Hiển thị: {soDoan} đoàn du lịch";
            lblTongDoanhThu.Text = FormatCurrency(tongDoanhThu);
            lblSoDoanTour.Text = $"{soDoan} đoàn • {tongKhach} lượt khách";

            lblTongDaThu.Text = FormatCurrency(tongDaThu);
            lblTongConLai.Text = $"Còn phải thu: {FormatCurrency(tongConLai)}";
            lblTongConLai.Foreground = CreateBrush(tongConLai > 0 ? "#D97706" : "#059669");

            lblTongChiPhi.Text = FormatCurrency(tongChiPhi);
            lblTyTrongChiPhi.Text = $"Chiếm {tyTrongCp:F1}% doanh thu";

            lblLoiNhuanGop.Text = FormatCurrency(loiNhuanGop);
            lblTySuatLoiNhuan.Text = $"Tỷ suất lợi nhuận: {tySuat:F1}%";
            Brush profitBrush = CreateBrush(loiNhuanGop < 0 ? "#DC2626" : "#059669");
            lblLoiNhuanGop.Foreground = profitBrush;
            lblTySuatLoiNhuan.Foreground = profitBrush;

            // Cost breakdown bars (5 categories)
            decimal costKs = _filteredBaoCao.Sum(x => x.ChiPhiKhachSan);
            decimal costNh = _filteredBaoCao.Sum(x => x.ChiPhiNhaHang);
            decimal costXe = _filteredBaoCao.Sum(x => x.ChiPhiXe);
            decimal costHdv = _filteredBaoCao.Sum(x => x.ChiPhiHDV);
            decimal costVe = _filteredBaoCao.Sum(x => x.ChiPhiVeThamQuan);

            UpdateCostBar(costKs, tongChiPhi, lblCostKs, lblPctKs, pbCostKs);
            UpdateCostBar(costNh, tongChiPhi, lblCostNh, lblPctNh, pbCostNh);
            UpdateCostBar(costXe, tongChiPhi, lblCostXe, lblPctXe, pbCostXe);
            UpdateCostBar(costHdv, tongChiPhi, lblCostHdv, lblPctHdv, pbCostHdv);
            UpdateCostBar(costVe, tongChiPhi, lblCostVe, lblPctVe, pbCostVe);

            // Footer summary strip
            lblSumKhach.Text = $"{tongKhach} khách";
            lblSumDoanhThu.Text = $"Doanh thu: {FormatCurrency(tongDoanhThu)}";
            lblSumDaThu.Text = $"Đã thu: {FormatCurrency(tongDaThu)}";
            lblSumConLai.Text = $"Còn lại: {FormatCurrency(tongConLai)}";
            lblSumChiPhi.Text = $"Chi phí: {FormatCurrency(tongChiPhi)}";
            lblSumLoiNhuan.Text = $"Lợi nhuận: {FormatCurrency(loiNhuanGop)}";
            lblSumTySuat.Text = $"({tySuat:F1}%)";
            lblSumLoiNhuan.Foreground = profitBrush;
            lblSumTySuat.Foreground = profitBrush;
        }

        private static void UpdateCostBar(decimal amount, decimal totalCost, TextBlock lblValue, TextBlock lblPct, ProgressBar bar)
        {
            double pct = totalCost > 0 ? (double)(amount / totalCost * 100m) : 0d;
            lblValue.Text = FormatCurrency(amount);
            lblPct.Text = $"{pct:F1}%";
            bar.Value = Math.Clamp(pct, 0d, 100d);
        }

        private void BuildTourEfficiencySummary()
        {
            decimal totalRevenue = _filteredBaoCao.Sum(x => x.DoanhThu);
            _summaryByTour.Clear();
            _summaryByTour.AddRange(
                _filteredBaoCao
                    .GroupBy(x => new { x.MaTour, x.TenTour, x.PhanLoai })
                    .Select(g =>
                    {
                        decimal dt = g.Sum(x => x.DoanhThu);
                        return new BaoCaoTheoTourModel
                        {
                            MaTour = g.Key.MaTour,
                            TenTour = g.Key.TenTour,
                            PhanLoai = g.Key.PhanLoai,
                            SoDoan = g.Count(),
                            TongKhach = g.Sum(x => x.SoLuongKhach),
                            DoanhThu = dt,
                            DaThu = g.Sum(x => x.DaThu),
                            ConLai = g.Sum(x => x.ConLai),
                            TongChiPhi = g.Sum(x => x.TongChiPhi),
                            LoiNhuanGop = g.Sum(x => x.LoiNhuanGop),
                            TyTrongDoanhThu = totalRevenue > 0 ? (double)(dt / totalRevenue * 100m) : 0d
                        };
                    })
                    .OrderByDescending(x => x.LoiNhuanGop));

            dgvBaoCaoTheoTour.ItemsSource = null;
            dgvBaoCaoTheoTour.ItemsSource = _summaryByTour;
            lblTongTourCount.Text = $"Hiển thị: {_summaryByTour.Count} chương trình Tour";
        }

        private void OpenDetailForSelectedRow()
        {
            if (dgvBaoCao.SelectedItem is not BaoCaoLoiNhuanModel row)
            {
                ShowToast("Vui lòng chọn một đoàn du lịch trong bảng để xem bảng kê chi tiết!", isError: true);
                return;
            }

            var details = _dbService.GetChiTietChiPhiDoan(row.MaDK, row.MaTour, row.SoLuongKhach);

            lblModalTitle.Text = $"BẢNG KÊ CHI TIẾT CHI PHÍ ĐOÀN [{row.MaDK}] — {row.TenDoan}";
            lblModalSub.Text = $"Tour: {row.TenTour} ({row.PhanLoai}) | Khởi hành: {row.NgayKhoiHanhFormatted} - {row.NgayKetThucFormatted} | {row.SoLuongKhach} khách | Trạng thái: {row.TrangThaiDangKy}";

            lblModalDoanhThu.Text = row.DoanhThuFormatted;
            lblModalDaThu.Text = row.DaThuFormatted;
            lblModalConLai.Text = $"Còn lại: {row.ConLaiFormatted}";
            lblModalChiPhi.Text = row.TongChiPhiFormatted;
            lblModalLoiNhuan.Text = $"{row.LoiNhuanGopFormatted} ({row.TySuatFormatted})";
            lblModalLoiNhuan.Foreground = CreateBrush(row.LoiNhuanTextColor);

            dgvChiTietDichVu.ItemsSource = null;
            dgvChiTietDichVu.ItemsSource = details;

            pnlModalChiTiet.Visibility = Visibility.Visible;
        }

        private void BtnXuatBaoCao_Click(object sender, RoutedEventArgs e)
        {
            if (_filteredBaoCao.Count == 0)
            {
                ShowToast("Không có dữ liệu báo cáo để xuất!", isError: true);
                return;
            }

            try
            {
                string defaultFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "BaoCaoTourBacLieu");
                Directory.CreateDirectory(defaultFolder);

                var dlg = new SaveFileDialog
                {
                    InitialDirectory = defaultFolder,
                    FileName = $"BaoCao_DoanhThu_LoiNhuan_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                    Filter = "CSV (Excel tiếng Việt) (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    Title = "Chọn nơi lưu tệp báo cáo CSV"
                };

                if (dlg.ShowDialog() != true) return;

                var sb = new StringBuilder();
                sb.AppendLine("Mã ĐK,Tên Đoàn / Đại Diện,Chương Trình Tour,Phân Loại Tour,Ngày Khởi Hành,Ngày Kết Thúc,Số Khách,Trạng Thái ĐK,Doanh Thu,Đã Thu,Còn Lại (Nợ),Chi Phí Khách Sạn,Chi Phí Nhà Hàng,Thù Lao HDV,Chi Phí Xe,Chi Phí Vé Thắng Cảnh,Tổng Chi Phí,Lợi Nhuận Gộp,Tỷ Suất (%)");

                foreach (var row in _filteredBaoCao)
                {
                    sb.AppendLine(string.Join(",",
                        CsvEscape(row.MaDK),
                        CsvEscape(row.TenDoan),
                        CsvEscape(row.TenTour),
                        CsvEscape(row.PhanLoai),
                        CsvEscape(row.NgayKhoiHanhFormatted),
                        CsvEscape(row.NgayKetThucFormatted),
                        row.SoLuongKhach,
                        CsvEscape(row.TrangThaiDangKy),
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
                        row.TySuatLoiNhuan.ToString("F1", CultureInfo.InvariantCulture)));
                }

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

                sb.AppendLine(string.Join(",",
                    CsvEscape("TỔNG CỘNG"),
                    CsvEscape($"{_filteredBaoCao.Count} đoàn"),
                    CsvEscape(""),
                    CsvEscape(""),
                    CsvEscape(""),
                    CsvEscape(""),
                    _filteredBaoCao.Sum(x => x.SoLuongKhach),
                    CsvEscape(""),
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
                    sumTs.ToString("F1", CultureInfo.InvariantCulture)));

                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

                ShowToast($"Đã xuất báo cáo CSV (UTF-8 BOM) thành công: {Path.GetFileName(dlg.FileName)}!");

                var res = MessageBox.Show($"Báo cáo đã được xuất thành công (chuẩn font Excel tiếng Việt):\n{dlg.FileName}\n\nBạn có muốn mở thư mục chứa tệp tin này không?",
                    "Xuất báo cáo thành công", MessageBoxButton.YesNo, MessageBoxImage.Information);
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

        private void BtnInBaoCao_Click(object sender, RoutedEventArgs e)
        {
            if (_filteredBaoCao.Count == 0)
            {
                ShowToast("Không có dữ liệu báo cáo để in hoặc xuất PDF!", isError: true);
                return;
            }

            try
            {
                var printDlg = new PrintDialog();
                if (printDlg.ShowDialog() != true) return;

                FlowDocument doc = BuildPrintDocument(printDlg.PrintableAreaWidth, printDlg.PrintableAreaHeight);
                printDlg.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, $"BaoCao_DoanhThu_LoiNhuan_{DateTime.Now:yyyyMMdd_HHmm}");
                ShowToast("Đã gửi báo biểu tới máy in / trình xuất PDF thành công!");
            }
            catch (Exception ex)
            {
                ShowToast($"Lỗi khi in báo biểu: {ex.Message}", isError: true);
            }
        }

        private FlowDocument BuildPrintDocument(double pageWidth, double pageHeight)
        {
            var doc = new FlowDocument
            {
                PageWidth = pageWidth,
                PageHeight = pageHeight,
                PagePadding = new Thickness(32),
                ColumnWidth = pageWidth,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 10
            };

            string tuStr = dpTuNgay.SelectedDate?.ToString("dd/MM/yyyy") ?? "Đầu kỳ";
            string denStr = dpDenNgay.SelectedDate?.ToString("dd/MM/yyyy") ?? "Hiện tại";

            doc.Blocks.Add(new Paragraph(new Run("HỆ THỐNG QUẢN LÝ & ĐIỀU HÀNH TOUR DU LỊCH BẠC LIÊU")
            {
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.DimGray
            })
            { Margin = new Thickness(0, 0, 0, 2) });

            doc.Blocks.Add(new Paragraph(new Run("BÁO BIỂU DOANH THU, CÔNG NỢ & LỢI NHUẬN GỘP")
            {
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = CreateBrush("#0F172A")
            })
            { Margin = new Thickness(0, 0, 0, 4) });

            doc.Blocks.Add(new Paragraph(new Run($"Kỳ báo cáo: {tuStr} – {denStr}  |  Ngày lập: {DateTime.Now:dd/MM/yyyy HH:mm}  |  Bao gồm đoàn hủy: {(chkBaoGomDaHuy.IsChecked == true ? "Có" : "Không")}")
            {
                FontSize = 10,
                Foreground = Brushes.Gray
            })
            { Margin = new Thickness(0, 0, 0, 12) });

            decimal sumDt = _filteredBaoCao.Sum(x => x.DoanhThu);
            decimal sumDaThu = _filteredBaoCao.Sum(x => x.DaThu);
            decimal sumConLai = _filteredBaoCao.Sum(x => x.ConLai);
            decimal sumCp = _filteredBaoCao.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;

            doc.Blocks.Add(new Paragraph(new Run(
                $"Tổng đoàn: {_filteredBaoCao.Count}   •   Tổng khách: {_filteredBaoCao.Sum(x => x.SoLuongKhach)}   •   " +
                $"Doanh thu: {FormatCurrency(sumDt)}   •   Đã thu: {FormatCurrency(sumDaThu)}   •   Còn nợ: {FormatCurrency(sumConLai)}   •   " +
                $"Chi phí: {FormatCurrency(sumCp)}   •   Lợi nhuận: {FormatCurrency(sumLn)} ({sumTs:F1}%)")
            {
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = CreateBrush("#1E293B")
            })
            { Margin = new Thickness(0, 0, 0, 14) });

            var table = new Table { CellSpacing = 0, BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0.5) };
            double usableWidth = Math.Max(640, pageWidth - 72);
            double[] weights = { 62, 130, 155, 65, 42, 84, 78, 78, 84, 86, 48 };
            double weightSum = weights.Sum();
            foreach (double w in weights)
            {
                table.Columns.Add(new TableColumn { Width = new GridLength(usableWidth * (w / weightSum)) });
            }

            var headerGroup = new TableRowGroup();
            var headerRow = new TableRow { Background = CreateBrush("#1E293B") };
            string[] headers = { "Mã ĐK", "Tên Đoàn", "Chương Trình Tour", "Khởi Hành", "Khách", "Doanh Thu", "Đã Thu", "Còn Nợ", "Tổng Chi Phí", "Lợi Nhuận", "Tỷ Suất" };
            foreach (string h in headers)
            {
                headerRow.Cells.Add(CreatePrintCell(h, FontWeights.Bold, Brushes.White, TextAlignment.Center));
            }
            headerGroup.Rows.Add(headerRow);
            table.RowGroups.Add(headerGroup);

            var bodyGroup = new TableRowGroup();
            bool alt = false;
            foreach (var r in _filteredBaoCao)
            {
                var row = new TableRow { Background = alt ? CreateBrush("#F8FAFC") : Brushes.White };
                alt = !alt;
                Brush lnColor = CreateBrush(r.LoiNhuanTextColor);

                row.Cells.Add(CreatePrintCell(r.MaDK, FontWeights.Bold, Brushes.Black, TextAlignment.Center));
                row.Cells.Add(CreatePrintCell(r.TenDoan, FontWeights.Normal, Brushes.Black, TextAlignment.Left));
                row.Cells.Add(CreatePrintCell(r.TenTour, FontWeights.Normal, Brushes.Black, TextAlignment.Left));
                row.Cells.Add(CreatePrintCell(r.NgayKhoiHanhFormatted, FontWeights.Normal, Brushes.Black, TextAlignment.Center));
                row.Cells.Add(CreatePrintCell(r.SoLuongKhach.ToString(), FontWeights.Normal, Brushes.Black, TextAlignment.Center));
                row.Cells.Add(CreatePrintCell(r.DoanhThuFormatted, FontWeights.SemiBold, CreateBrush("#0284C7"), TextAlignment.Right));
                row.Cells.Add(CreatePrintCell(r.DaThuFormatted, FontWeights.Normal, CreateBrush("#7C3AED"), TextAlignment.Right));
                row.Cells.Add(CreatePrintCell(r.ConLaiFormatted, FontWeights.Normal, CreateBrush(r.ConLaiTextColor), TextAlignment.Right));
                row.Cells.Add(CreatePrintCell(r.TongChiPhiFormatted, FontWeights.SemiBold, CreateBrush("#D97706"), TextAlignment.Right));
                row.Cells.Add(CreatePrintCell(r.LoiNhuanGopFormatted, FontWeights.Bold, lnColor, TextAlignment.Right));
                row.Cells.Add(CreatePrintCell(r.TySuatFormatted, FontWeights.Bold, lnColor, TextAlignment.Center));
                bodyGroup.Rows.Add(row);
            }

            var totalRow = new TableRow { Background = CreateBrush("#E2E8F0") };
            totalRow.Cells.Add(CreatePrintCell("TỔNG", FontWeights.Bold, Brushes.Black, TextAlignment.Center));
            totalRow.Cells.Add(CreatePrintCell($"{_filteredBaoCao.Count} đoàn", FontWeights.Bold, Brushes.Black, TextAlignment.Left));
            totalRow.Cells.Add(CreatePrintCell("", FontWeights.Bold, Brushes.Black, TextAlignment.Left));
            totalRow.Cells.Add(CreatePrintCell("", FontWeights.Bold, Brushes.Black, TextAlignment.Center));
            totalRow.Cells.Add(CreatePrintCell(_filteredBaoCao.Sum(x => x.SoLuongKhach).ToString(), FontWeights.Bold, Brushes.Black, TextAlignment.Center));
            totalRow.Cells.Add(CreatePrintCell(FormatCurrency(sumDt), FontWeights.Bold, CreateBrush("#0284C7"), TextAlignment.Right));
            totalRow.Cells.Add(CreatePrintCell(FormatCurrency(sumDaThu), FontWeights.Bold, CreateBrush("#7C3AED"), TextAlignment.Right));
            totalRow.Cells.Add(CreatePrintCell(FormatCurrency(sumConLai), FontWeights.Bold, CreateBrush("#D97706"), TextAlignment.Right));
            totalRow.Cells.Add(CreatePrintCell(FormatCurrency(sumCp), FontWeights.Bold, CreateBrush("#D97706"), TextAlignment.Right));
            totalRow.Cells.Add(CreatePrintCell(FormatCurrency(sumLn), FontWeights.Bold, CreateBrush(sumLn < 0 ? "#DC2626" : "#059669"), TextAlignment.Right));
            totalRow.Cells.Add(CreatePrintCell($"{sumTs:F1}%", FontWeights.Bold, CreateBrush(sumLn < 0 ? "#DC2626" : "#059669"), TextAlignment.Center));
            bodyGroup.Rows.Add(totalRow);

            table.RowGroups.Add(bodyGroup);
            doc.Blocks.Add(table);

            doc.Blocks.Add(new Paragraph(new Run("\nNgười lập biểu\n(Ký, ghi rõ họ tên)")
            {
                FontSize = 10,
                FontStyle = FontStyles.Italic
            })
            {
                TextAlignment = TextAlignment.Right,
                Margin = new Thickness(0, 18, 40, 0)
            });

            return doc;
        }

        private static TableCell CreatePrintCell(string text, FontWeight weight, Brush foreground, TextAlignment align)
        {
            var p = new Paragraph(new Run(text) { FontWeight = weight, Foreground = foreground, FontSize = 9 })
            {
                TextAlignment = align,
                Margin = new Thickness(4, 5, 4, 5)
            };
            return new TableCell(p)
            {
                BorderBrush = CreateBrush("#CBD5E1"),
                BorderThickness = new Thickness(0.5)
            };
        }

        private static string CsvEscape(string? value)
        {
            string s = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{s}\"";
        }

        private static string FormatCurrency(decimal amount)
            => amount.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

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
