using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class HuongDanVienView : UserControl
    {
        private readonly List<PhanCongHdvModel> _danhSachPhanCong = new();
        private readonly List<HuongDanVienModel> _danhSachHdv = new();
        private readonly List<DangKyTourModel> _danhSachDangKy = new();
        private PhanCongHdvModel? _selectedPC = null;
        private HuongDanVienModel? _selectedHdv = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;
        private bool _isFillingForm = false;

        public HuongDanVienView()
        {
            InitializeComponent();
            InitSources();
            ApplyRolePermissions();
            LoadData();
            RegisterEvents();
            ResetForm();
            ResetHdvForm();
            _isInitialized = true;
        }

        private void InitSources()
        {
            cboVaiTro.ItemsSource = new[] { "Trưởng đoàn", "Thuyết minh viên" };
            cboVaiTro.SelectedIndex = 0;
            dpNgayBatDau.SelectedDate = DateTime.Today.AddDays(2);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(3);

            cboNgonNguHDV.ItemsSource = new[]
            {
                "Tiếng Việt",
                "Tiếng Việt, Tiếng Anh",
                "Tiếng Việt, Tiếng Khmer",
                "Tiếng Việt, Tiếng Hoa",
                "Tiếng Việt, Tiếng Anh, Tiếng Khmer"
            };
            cboNgonNguHDV.SelectedIndex = 0;

            cboTrangThaiHDV.ItemsSource = new[] { "Sẵn sàng nhận tour", "Nghỉ phép" };
            cboTrangThaiHDV.SelectedIndex = 0;
        }

        private void ApplyRolePermissions()
        {
            string role = UserSession.CurrentUser?.VaiTro ?? "Admin";
            bool canManage = role is "Admin" or "NhanVien";
            if (!canManage)
            {
                tabQuanLyHdv.Visibility = Visibility.Collapsed;
                pnlTabQuanLyHdv.Visibility = Visibility.Collapsed;
                pnlPhanCongActions.Visibility = Visibility.Collapsed;
                lblModeHint.Text = "Chế độ chỉ xem lịch trình phân công hướng dẫn viên.";
            }
        }

        private void LoadData()
        {
            LoadHdvCatalog();
            LoadBookingsDropdown();
            LoadPhanCongGrid();
        }

        private void LoadHdvCatalog()
        {
            string? selectedMaHdv = (cboHDV.SelectedItem as HuongDanVienModel)?.MaHDV;
            _danhSachHdv.Clear();
            _danhSachHdv.AddRange(_dbService.GetAllHuongDanVien());

            bool prevFilling = _isFillingForm;
            _isFillingForm = true;
            try
            {
                cboHDV.ItemsSource = null;
                cboHDV.ItemsSource = _danhSachHdv;
                cboHDV.DisplayMemberPath = "DisplayCombo";
                var match = _danhSachHdv.FirstOrDefault(x => x.MaHDV == selectedMaHdv) ?? _danhSachHdv.FirstOrDefault();
                if (match != null) cboHDV.SelectedItem = match;
            }
            finally
            {
                _isFillingForm = prevFilling;
            }

            HienThiDanhSachHdv();
        }

        private void LoadBookingsDropdown()
        {
            string? selectedMaDK = (cboDangKyTour.SelectedItem as DangKyTourModel)?.MaDK;
            _danhSachDangKy.Clear();
            // Ưu tiên đoàn sắp khởi hành lên đầu, loại trừ đoàn Đã hủy
            var bookings = _dbService.GetAllDangKyTour()
                .Where(d => d.TrangThaiDisplay != "Đã hủy")
                .OrderByDescending(d => d.NgayKhoiHanh >= DateTime.Today)
                .ThenBy(d => d.NgayKhoiHanh)
                .ToList();
            _danhSachDangKy.AddRange(bookings);

            bool prevFilling = _isFillingForm;
            _isFillingForm = true;
            try
            {
                cboDangKyTour.ItemsSource = null;
                cboDangKyTour.ItemsSource = _danhSachDangKy;
                cboDangKyTour.DisplayMemberPath = "DisplayCombo";
                var match = _danhSachDangKy.FirstOrDefault(x => x.MaDK == selectedMaDK) ?? _danhSachDangKy.FirstOrDefault();
                if (match != null) cboDangKyTour.SelectedItem = match;
            }
            finally
            {
                _isFillingForm = prevFilling;
            }
        }

        private void LoadPhanCongGrid()
        {
            _danhSachPhanCong.Clear();
            _danhSachPhanCong.AddRange(_dbService.GetAllPhanCongHdv());
            HienThiDanhSachPhanCong();
            UpdateTeamSummaryForSelectedBooking();
        }

        private void HienThiDanhSachPhanCong()
        {
            string kw = txtTimKiemPC?.Text?.Trim().ToLowerInvariant() ?? "";
            var filtered = _danhSachPhanCong.Where(pc =>
                string.IsNullOrEmpty(kw) ||
                pc.MaPhanCong.ToLowerInvariant().Contains(kw) ||
                pc.MaDK.ToLowerInvariant().Contains(kw) ||
                pc.TenDoan.ToLowerInvariant().Contains(kw) ||
                pc.TenHDV.ToLowerInvariant().Contains(kw) ||
                pc.VaiTroDisplay.ToLowerInvariant().Contains(kw)
            ).ToList();

            dgvPhanCong.ItemsSource = null;
            dgvPhanCong.ItemsSource = filtered;
            lblTongPhanCong.Text = $"Tổng: {filtered.Count} lượt";
        }

        private void HienThiDanhSachHdv()
        {
            string kw = txtTimKiemHdv?.Text?.Trim().ToLowerInvariant() ?? "";
            var filtered = _danhSachHdv.Where(h =>
                string.IsNullOrEmpty(kw) ||
                h.MaHDV.ToLowerInvariant().Contains(kw) ||
                h.HoTen.ToLowerInvariant().Contains(kw) ||
                h.SoDienThoai.ToLowerInvariant().Contains(kw) ||
                h.SoTheHDV.ToLowerInvariant().Contains(kw) ||
                h.NgonNgu.ToLowerInvariant().Contains(kw)
            ).ToList();

            dgvDanhSachHdv.ItemsSource = null;
            dgvDanhSachHdv.ItemsSource = filtered;
            lblTongHdv.Text = $"Tổng: {filtered.Count} HDV";
        }

        private void RegisterEvents()
        {
            // Chuyển đổi 2 Sub-tabs
            tabPhanCong.Checked += (s, e) => SwitchSubTab(isPhanCong: true);
            tabQuanLyHdv.Checked += (s, e) => SwitchSubTab(isPhanCong: false);

            // ================= TAB 1 EVENTS =================
            btnThem.Click += BtnThem_Click;
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm(preserveSelectedBooking: false);
            txtTimKiemPC.TextChanged += (s, e) => HienThiDanhSachPhanCong();

            cboHDV.SelectionChanged += (s, e) => { if (!_isFillingForm) TinhThuLao(); };
            dpNgayBatDau.SelectedDateChanged += (s, e) => { if (!_isFillingForm) TinhThuLao(); };
            dpNgayKetThuc.SelectedDateChanged += (s, e) => { if (!_isFillingForm) TinhThuLao(); };

            cboDangKyTour.SelectionChanged += (s, e) =>
            {
                if (_isFillingForm) return;
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    // Nếu đang chọn 1 dòng phân công cũ nhưng người dùng đổi sang đoàn Tour khác -> tự tách sang chế độ thêm mới cho đoàn đó
                    if (_selectedPC != null && !dk.MaDK.Equals(_selectedPC.MaDK, StringComparison.OrdinalIgnoreCase))
                    {
                        _isFillingForm = true;
                        try
                        {
                            _selectedPC = null;
                            dgvPhanCong.UnselectAll();
                            txtMaPhanCong.IsReadOnly = false;
                            txtMaPhanCong.Text = GenerateNewMaPC();
                            lblModeHint.Text = $"Đang phân công HDV mới cho đoàn [{dk.MaDK}] — {dk.TenDoan}.";
                        }
                        finally
                        {
                            _isFillingForm = false;
                        }
                    }

                    dpNgayBatDau.SelectedDate = dk.NgayKhoiHanh;
                    dpNgayKetThuc.SelectedDate = dk.NgayKetThuc;
                    UpdateTeamSummaryForSelectedBooking(autoSuggestNextGuideAndRole: _selectedPC == null);
                }
            };

            dgvPhanCong.SelectionChanged += (s, e) =>
            {
                if (dgvPhanCong.SelectedItem is PhanCongHdvModel pc)
                {
                    _isFillingForm = true;
                    try
                    {
                        _selectedPC = pc;
                        txtMaPhanCong.Text = pc.MaPhanCong;
                        txtMaPhanCong.IsReadOnly = true;
                        var dk = _danhSachDangKy.FirstOrDefault(x => x.MaDK == pc.MaDK);
                        if (dk != null) cboDangKyTour.SelectedItem = dk;
                        var h = _danhSachHdv.FirstOrDefault(x => x.MaHDV == pc.MaHDV);
                        if (h != null) cboHDV.SelectedItem = h;
                        dpNgayBatDau.SelectedDate = pc.NgayBatDau;
                        dpNgayKetThuc.SelectedDate = pc.NgayKetThuc;
                        cboVaiTro.SelectedItem = pc.VaiTroDisplay;
                        txtThuLao.Text = pc.ThuLaoDuKien.ToString("#,##0");
                        txtGhiChu.Text = pc.GhiChu == "không có" ? "" : pc.GhiChu;
                        lblModeHint.Text = $"Đang chọn [{pc.MaPhanCong}] ({pc.TenHDV} - {pc.VaiTroDisplay}). Bấm Cập nhật để sửa, hoặc chọn HDV khác + Thuyết minh viên rồi bấm Xác nhận phân công để thêm người thứ 2!";
                    }
                    finally
                    {
                        _isFillingForm = false;
                    }
                    UpdateTeamSummaryForSelectedBooking(autoSuggestNextGuideAndRole: false);
                }
            };

            // ================= TAB 2 EVENTS (CRUD HDV) =================
            btnThemHdv.Click += BtnThemHdv_Click;
            btnCapNhatHdv.Click += BtnCapNhatHdv_Click;
            btnXoaHdv.Click += BtnXoaHdv_Click;
            btnLamMoiHdv.Click += (s, e) => ResetHdvForm();
            txtTimKiemHdv.TextChanged += (s, e) => HienThiDanhSachHdv();

            // Chặn nhập chữ / ký tự đặc biệt vào ô SĐT HDV (đúng 10 chữ số)
            txtSoDienThoaiHDV.PreviewTextInput += (s, e) =>
            {
                e.Handled = string.IsNullOrEmpty(e.Text) || !e.Text.All(char.IsDigit);
            };
            txtSoDienThoaiHDV.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Space) e.Handled = true;
            };
            DataObject.AddPastingHandler(txtSoDienThoaiHDV, (s, e) =>
            {
                if (e.DataObject.GetDataPresent(typeof(string)))
                {
                    string pasted = (string)e.DataObject.GetData(typeof(string));
                    if (string.IsNullOrEmpty(pasted) || !pasted.All(char.IsDigit))
                        e.CancelCommand();
                }
                else
                {
                    e.CancelCommand();
                }
            });

            dgvDanhSachHdv.SelectionChanged += (s, e) =>
            {
                if (dgvDanhSachHdv.SelectedItem is HuongDanVienModel hdv)
                {
                    _selectedHdv = hdv;
                    FillHdvForm(hdv);
                }
            };

            Loaded += (s, e) =>
            {
                ScrollGridToLeft(dgvPhanCong);
                ScrollGridToLeft(dgvDanhSachHdv);
            };

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    RefreshDataOnNavigate();
                }
            };
        }

        private static void ScrollGridToLeft(DataGrid grid)
        {
            if (VisualTreeHelper.GetChildrenCount(grid) > 0 &&
                VisualTreeHelper.GetChild(grid, 0) is Decorator border &&
                border.Child is ScrollViewer sv)
            {
                sv.ScrollToLeftEnd();
            }
        }

        private void SwitchSubTab(bool isPhanCong)
        {
            if (pnlTabPhanCong == null || pnlTabQuanLyHdv == null) return;
            pnlTabPhanCong.Visibility = isPhanCong ? Visibility.Visible : Visibility.Collapsed;
            pnlTabQuanLyHdv.Visibility = isPhanCong ? Visibility.Collapsed : Visibility.Visible;
            scrollViewerMain.ScrollToTop();
            ScrollGridToLeft(isPhanCong ? dgvPhanCong : dgvDanhSachHdv);
        }

        private void RefreshDataOnNavigate()
        {
            LoadHdvCatalog();
            LoadBookingsDropdown();
            LoadPhanCongGrid();

            if (_selectedPC != null && !_danhSachPhanCong.Any(x => x.MaPhanCong == _selectedPC.MaPhanCong))
            {
                ResetForm();
            }
            if (_selectedHdv != null && !_danhSachHdv.Any(x => x.MaHDV == _selectedHdv.MaHDV))
            {
                ResetHdvForm();
            }
        }

        /// <summary>
        /// Hiển thị đội ngũ HDV hiện đã phân công cho đoàn đang chọn; tự gợi ý vai trò Thuyết minh viên & HDV chưa gán nếu đoàn đã có Trưởng đoàn.
        /// </summary>
        private bool IsHdvBusyOnOtherTour(string maHdv, DangKyTourModel targetDk)
        {
            var bookingByCode = _danhSachDangKy.ToDictionary(b => b.MaDK, StringComparer.OrdinalIgnoreCase);
            foreach (var pc in _danhSachPhanCong)
            {
                if (!pc.MaHDV.Equals(maHdv, StringComparison.OrdinalIgnoreCase)) continue;
                if (pc.MaDK.Equals(targetDk.MaDK, StringComparison.OrdinalIgnoreCase)) return true;

                bool datesOverlap = targetDk.NgayKhoiHanh.Date <= pc.NgayKetThuc.Date
                                 && targetDk.NgayKetThuc.Date >= pc.NgayBatDau.Date;
                if (!datesOverlap) continue;

                // Cho phép ghép khách cùng 1 chuyến Tour có chung ngày khởi hành & kết thúc
                if (bookingByCode.TryGetValue(pc.MaDK, out var otherDk)
                    && otherDk.MaTour.Equals(targetDk.MaTour, StringComparison.OrdinalIgnoreCase)
                    && otherDk.NgayKhoiHanh.Date == targetDk.NgayKhoiHanh.Date
                    && otherDk.NgayKetThuc.Date == targetDk.NgayKetThuc.Date)
                {
                    continue;
                }
                return true;
            }
            return false;
        }

        private void UpdateTeamSummaryForSelectedBooking(bool autoSuggestNextGuideAndRole = false)
        {
            if (cboDangKyTour.SelectedItem is not DangKyTourModel dk)
            {
                lblTeamSummary.Text = "Chưa chọn đoàn du lịch.";
                return;
            }

            var assigned = _danhSachPhanCong
                .Where(x => x.MaDK.Equals(dk.MaDK, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (assigned.Count == 0)
            {
                pnlTeamSummary.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
                pnlTeamSummary.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");
                lblTeamSummary.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                lblTeamSummary.Text = $"Đoàn [{dk.MaDK}] chưa phân công HDV nào — Gợi ý chọn vai trò 'Trưởng đoàn' trước.";

                if (autoSuggestNextGuideAndRole)
                {
                    _isFillingForm = true;
                    try
                    {
                        cboVaiTro.SelectedItem = "Trưởng đoàn";
                        // Tự gợi ý HDV rảnh lịch trong ngày khởi hành của đoàn (tránh chọn mặc định HDV001 đang bận tour khác)
                        var freeHdv = _danhSachHdv.FirstOrDefault(h =>
                            !h.TrangThai.Contains("nghi", StringComparison.OrdinalIgnoreCase) &&
                            !IsHdvBusyOnOtherTour(h.MaHDV, dk));
                        if (freeHdv != null)
                            cboHDV.SelectedItem = freeHdv;
                    }
                    finally
                    {
                        _isFillingForm = false;
                    }
                    TinhThuLao();
                }
                return;
            }

            bool hasLeader = assigned.Any(x => x.VaiTroDisplay == "Trưởng đoàn");
            var assignedIds = new HashSet<string>(assigned.Select(x => x.MaHDV), StringComparer.OrdinalIgnoreCase);
            string summaryText = string.Join("  •  ", assigned.Select(x => $"{x.TenHDV} ({x.VaiTroDisplay})"));

            pnlTeamSummary.SetResourceReference(Border.BackgroundProperty, "BadgeInfoBgBrush");
            pnlTeamSummary.SetResourceReference(Border.BorderBrushProperty, "BadgeInfoBorderBrush");
            lblTeamSummary.SetResourceReference(TextBlock.ForegroundProperty, "BadgeInfoTextBrush");
            lblTeamSummary.Text = $"👥 Đoàn [{dk.MaDK}] đã phân công ({assigned.Count} HDV): {summaryText}" +
                                  (hasLeader ? " — Có thể thêm HDV khác vai trò 'Thuyết minh viên'!" : "");

            if (autoSuggestNextGuideAndRole)
            {
                _isFillingForm = true;
                try
                {
                    if (hasLeader)
                        cboVaiTro.SelectedItem = "Thuyết minh viên";

                    var nextFreeHdv = _danhSachHdv.FirstOrDefault(h =>
                        !assignedIds.Contains(h.MaHDV) &&
                        !h.TrangThai.Contains("nghi", StringComparison.OrdinalIgnoreCase) &&
                        !IsHdvBusyOnOtherTour(h.MaHDV, dk));
                    if (nextFreeHdv != null)
                        cboHDV.SelectedItem = nextFreeHdv;
                }
                finally
                {
                    _isFillingForm = false;
                }
                TinhThuLao();
            }
        }

        private void TinhThuLao()
        {
            if (cboHDV.SelectedItem is HuongDanVienModel hdv && dpNgayBatDau.SelectedDate.HasValue && dpNgayKetThuc.SelectedDate.HasValue)
            {
                int soNgay = (int)(dpNgayKetThuc.SelectedDate.Value.Date - dpNgayBatDau.SelectedDate.Value.Date).TotalDays + 1;
                if (soNgay <= 0) soNgay = 1;
                decimal thuLao = hdv.ThuLaoNgay * soNgay;
                txtThuLao.Text = thuLao.ToString("#,##0");
            }
        }

        private string GenerateNewMaPC()
        {
            int maxId = 0;
            foreach (var pc in _danhSachPhanCong)
            {
                string digits = new string(pc.MaPhanCong.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            return $"PC{(maxId > 0 ? maxId + 1 : 1):D3}";
        }

        private void ResetForm(bool preserveSelectedBooking = false)
        {
            string? keepMaDK = preserveSelectedBooking ? (cboDangKyTour.SelectedItem as DangKyTourModel)?.MaDK : null;

            _isFillingForm = true;
            try
            {
                _selectedPC = null;
                dgvPhanCong.UnselectAll();
                txtMaPhanCong.IsReadOnly = false;
                txtMaPhanCong.Text = GenerateNewMaPC();

                if (_danhSachDangKy.Count > 0)
                {
                    var matchDk = !string.IsNullOrEmpty(keepMaDK)
                        ? _danhSachDangKy.FirstOrDefault(x => x.MaDK == keepMaDK)
                        : null;
                    cboDangKyTour.SelectedItem = matchDk ?? _danhSachDangKy[0];
                    if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                    {
                        dpNgayBatDau.SelectedDate = dk.NgayKhoiHanh;
                        dpNgayKetThuc.SelectedDate = dk.NgayKetThuc;
                    }
                }
                if (_danhSachHdv.Count > 0) cboHDV.SelectedIndex = 0;
                txtGhiChu.Clear();
                lblModeHint.Text = "Gợi ý: Có thể phân công nhiều HDV cho cùng 1 đoàn (1 Trưởng đoàn + Thuyết minh viên)";
            }
            finally
            {
                _isFillingForm = false;
            }

            UpdateTeamSummaryForSelectedBooking(autoSuggestNextGuideAndRole: true);
            TinhThuLao();
        }

        private bool ValidatePhanCongInputs(out DangKyTourModel dk, out HuongDanVienModel hdv, out decimal thuLao, bool isUpdate)
        {
            dk = null!; hdv = null!; thuLao = 0;

            if (string.IsNullOrWhiteSpace(txtMaPhanCong.Text))
            {
                TriggerShake(isHdvTab: false);
                ShowToast("Vui lòng nhập mã phân công!", isError: true);
                return false;
            }

            if (cboDangKyTour.SelectedItem is not DangKyTourModel selDk || cboHDV.SelectedItem is not HuongDanVienModel selHdv)
            {
                TriggerShake(isHdvTab: false);
                ShowToast("Vui lòng chọn đoàn tour và hướng dẫn viên!", isError: true);
                return false;
            }

            if (selDk.TrangThaiDisplay == "Đã hủy")
            {
                TriggerShake(isHdvTab: false);
                ShowToast($"Đoàn [{selDk.MaDK}] đã bị hủy, không thể phân công hướng dẫn viên!", isError: true);
                return false;
            }

            if (selHdv.TrangThai.Contains("nghi", StringComparison.OrdinalIgnoreCase))
            {
                TriggerShake(isHdvTab: false);
                ShowToast($"HDV [{selHdv.HoTen}] đang ở trạng thái Nghỉ phép, vui lòng chọn HDV khác!", isError: true);
                return false;
            }

            if (!ValidationHelper.ValidateDateRange(
                    dpNgayBatDau.SelectedDate,
                    dpNgayKetThuc.SelectedDate,
                    "ngày bắt đầu phân công",
                    "ngày kết thúc phân công",
                    isUpdate ? _selectedPC?.NgayBatDau : null,
                    isUpdate ? _selectedPC?.NgayKetThuc : null,
                    out string dateErr,
                    out _))
            {
                TriggerShake(isHdvTab: false);
                ShowToast(dateErr, isError: true);
                return false;
            }

            DateTime startDate = dpNgayBatDau.SelectedDate!.Value.Date;
            DateTime endDate = dpNgayKetThuc.SelectedDate!.Value.Date;
            if (startDate < selDk.NgayKhoiHanh.Date || endDate > selDk.NgayKetThuc.Date)
            {
                TriggerShake(isHdvTab: false);
                ShowToast($"Ngày phân công ({startDate:dd/MM/yyyy} – {endDate:dd/MM/yyyy}) phải nằm trong lịch Tour của đoàn ({selDk.NgayKhoiHanhFormatted} – {selDk.NgayKetThucFormatted})!", isError: true);
                return false;
            }

            string raw = txtThuLao.Text.Replace(",", "").Replace(".", "").Trim();
            if (!decimal.TryParse(raw, out thuLao) || thuLao < 0)
            {
                TriggerShake(isHdvTab: false);
                ShowToast("Thù lao dự kiến phải là số không âm hợp lệ!", isError: true);
                return false;
            }

            dk = selDk;
            hdv = selHdv;
            return true;
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            // Hỗ trợ thông minh: nếu đang chọn 1 dòng phân công cũ nhưng người dùng đã đổi sang đoàn khác, HDV khác hoặc vai trò khác
            // -> tự tách sang chế độ thêm mới và lưu luôn ngay lần bấm đầu tiên!
            if (_selectedPC != null)
            {
                var currentHdv = cboHDV.SelectedItem as HuongDanVienModel;
                var currentDk = cboDangKyTour.SelectedItem as DangKyTourModel;
                string currentRole = cboVaiTro.SelectedItem?.ToString() ?? "";

                bool changedSelection =
                    (currentHdv != null && !currentHdv.MaHDV.Equals(_selectedPC.MaHDV, StringComparison.OrdinalIgnoreCase)) ||
                    (currentDk != null && !currentDk.MaDK.Equals(_selectedPC.MaDK, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(currentRole) && !currentRole.Equals(_selectedPC.VaiTroDisplay, StringComparison.OrdinalIgnoreCase));

                if (changedSelection)
                {
                    _selectedPC = null;
                    dgvPhanCong.UnselectAll();
                    txtMaPhanCong.IsReadOnly = false;
                    txtMaPhanCong.Text = GenerateNewMaPC();
                }
                else
                {
                    ResetForm(preserveSelectedBooking: true);
                    ShowToast("Đã chuyển sang chế độ phân công thêm HDV mới cho đoàn!", isError: false);
                    return;
                }
            }

            if (!ValidatePhanCongInputs(out var dk, out var hdv, out decimal thuLao, isUpdate: false))
                return;

            string maPC = txtMaPhanCong.Text.Trim();
            if (_danhSachPhanCong.Any(x => x.MaPhanCong.Equals(maPC, StringComparison.OrdinalIgnoreCase)))
            {
                maPC = GenerateNewMaPC();
                txtMaPhanCong.Text = maPC;
            }

            var pc = new PhanCongHdvModel
            {
                MaPhanCong = maPC,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaHDV = hdv.MaHDV,
                TenHDV = hdv.HoTen,
                NgayBatDau = dpNgayBatDau.SelectedDate!.Value.Date,
                NgayKetThuc = dpNgayKetThuc.SelectedDate!.Value.Date,
                VaiTro = cboVaiTro.SelectedItem?.ToString() ?? "Trưởng đoàn",
                ThuLaoDuKien = thuLao,
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (ok, msg) = _dbService.AddPhanCongHdv(pc);
            if (ok)
            {
                // Đảm bảo ô tìm kiếm không ẩn mất dòng vừa mới phân công
                if (!string.IsNullOrWhiteSpace(txtTimKiemPC.Text))
                {
                    txtTimKiemPC.Clear();
                }

                LoadHdvCatalog();
                LoadPhanCongGrid();
                ResetForm(preserveSelectedBooking: true);

                // Cuộn bảng tới đúng dòng vừa thêm để người dùng nhìn thấy ngay lập tức
                var newlyAdded = _danhSachPhanCong.FirstOrDefault(x => x.MaPhanCong.Equals(maPC, StringComparison.OrdinalIgnoreCase));
                if (newlyAdded != null)
                {
                    dgvPhanCong.UpdateLayout();
                    dgvPhanCong.ScrollIntoView(newlyAdded);
                }

                ShowToast(msg, isError: false);
            }
            else
            {
                TriggerShake(isHdvTab: false);
                ShowToast($"LỖI PHÂN CÔNG: {msg}", isError: true);
            }
        }

        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedPC == null)
            {
                TriggerShake(isHdvTab: false);
                ShowToast("Vui lòng click chọn 1 bản ghi phân công trên bảng để cập nhật!", isError: true);
                return;
            }

            if (!ValidatePhanCongInputs(out var dk, out var hdv, out decimal thuLao, isUpdate: true))
                return;

            var updated = new PhanCongHdvModel
            {
                MaPhanCong = _selectedPC.MaPhanCong,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaHDV = hdv.MaHDV,
                TenHDV = hdv.HoTen,
                NgayBatDau = dpNgayBatDau.SelectedDate!.Value.Date,
                NgayKetThuc = dpNgayKetThuc.SelectedDate!.Value.Date,
                VaiTro = cboVaiTro.SelectedItem?.ToString() ?? "Trưởng đoàn",
                ThuLaoDuKien = thuLao,
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (ok, msg) = _dbService.UpdatePhanCongHdv(updated);
            if (ok)
            {
                LoadHdvCatalog();
                LoadPhanCongGrid();
                ResetForm(preserveSelectedBooking: true);
                ShowToast(msg, isError: false);
            }
            else
            {
                TriggerShake(isHdvTab: false);
                ShowToast($"LỖI CẬP NHẬT: {msg}", isError: true);
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedPC == null)
            {
                TriggerShake(isHdvTab: false);
                ShowToast("Vui lòng chọn bản ghi phân công cần xóa trên bảng!", isError: true);
                return;
            }

            if (MessageBox.Show($"Xác nhận xóa phân công [{_selectedPC.MaPhanCong}] của HDV [{_selectedPC.TenHDV}]?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                if (!_dbService.DeletePhanCongHdv(_selectedPC.MaPhanCong))
                {
                    TriggerShake(isHdvTab: false);
                    ShowToast("Không thể xóa phân công trong CSDL SQL Server!", isError: true);
                    return;
                }
                LoadHdvCatalog();
                LoadPhanCongGrid();
                ResetForm(preserveSelectedBooking: true);
                ShowToast("Đã xóa phân công thành công!", isError: false);
            }
        }

        // ================= TAB 2 HANDLERS: QUẢN LÝ DANH SÁCH HDV =================
        private string GenerateNewMaHdv()
        {
            int maxId = 0;
            foreach (var h in _danhSachHdv)
            {
                string digits = new string(h.MaHDV.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            return $"HDV{(maxId + 1):D3}";
        }

        private string GenerateNewSoTheHdv()
        {
            int maxId = 0;
            foreach (var h in _danhSachHdv)
            {
                string digits = new string(h.SoTheHDV.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            return $"HDV-BL-{(maxId + 1):D3}";
        }

        private void FillHdvForm(HuongDanVienModel hdv)
        {
            txtMaHDV.Text = hdv.MaHDV;
            txtMaHDV.IsReadOnly = true;
            txtSoTheHDV.Text = hdv.SoTheHDV;
            txtHoTenHDV.Text = hdv.HoTen;
            txtSoDienThoaiHDV.Text = hdv.SoDienThoai;
            cboNgonNguHDV.Text = hdv.NgonNgu;
            txtKinhNghiemHDV.Text = hdv.KinhNghiemNam.ToString();
            txtThuLaoNgayHDV.Text = hdv.ThuLaoNgay.ToString("#,##0");
            cboTrangThaiHDV.SelectedItem = hdv.TrangThai == "nghi_phep" ? "Nghỉ phép" : "Sẵn sàng nhận tour";
            lblModeHintHdv.Text = $"Chế độ: Đang chỉnh sửa hồ sơ [{hdv.MaHDV} - {hdv.HoTen}] — Bấm Cập nhật để lưu";
        }

        private void ResetHdvForm()
        {
            _selectedHdv = null;
            dgvDanhSachHdv.UnselectAll();
            txtMaHDV.IsReadOnly = false;
            txtMaHDV.Text = GenerateNewMaHdv();
            txtSoTheHDV.Text = GenerateNewSoTheHdv();
            txtHoTenHDV.Clear();
            txtSoDienThoaiHDV.Clear();
            cboNgonNguHDV.SelectedIndex = 0;
            txtKinhNghiemHDV.Text = "2";
            txtThuLaoNgayHDV.Text = "650,000";
            cboTrangThaiHDV.SelectedIndex = 0;
            lblModeHintHdv.Text = "Chế độ: Đang thêm mới Hướng dẫn viên (Nhập thông tin rồi bấm Thêm mới HDV)";
        }

        private bool ValidateHdvInputs(out int kinhNghiem, out decimal thuLaoNgay)
        {
            kinhNghiem = 0; thuLaoNgay = 0;

            string ma = txtMaHDV.Text.Trim();
            if (string.IsNullOrWhiteSpace(ma) || ma.Contains(' '))
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Mã HDV không được trống hoặc chứa khoảng trắng (vd: HDV005)!", isError: true);
                txtMaHDV.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtSoTheHDV.Text) || txtSoTheHDV.Text.Trim().Length < 4)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Số thẻ HDV phải có ít nhất 4 ký tự (vd: HDV-BL-005)!", isError: true);
                txtSoTheHDV.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtHoTenHDV.Text) || txtHoTenHDV.Text.Trim().Length < 3)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Họ tên hướng dẫn viên phải có ít nhất 3 ký tự!", isError: true);
                txtHoTenHDV.Focus();
                return false;
            }

            if (!ValidationHelper.IsValidPhoneNumber(txtSoDienThoaiHDV.Text.Trim()))
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Số điện thoại HDV bắt buộc gồm đúng 10 chữ số!", isError: true);
                txtSoDienThoaiHDV.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(cboNgonNguHDV.Text))
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Vui lòng nhập hoặc chọn Ngôn ngữ thuyết minh!", isError: true);
                cboNgonNguHDV.Focus();
                return false;
            }

            if (!int.TryParse(txtKinhNghiemHDV.Text.Trim(), out kinhNghiem) || kinhNghiem < 0 || kinhNghiem > 50)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Số năm kinh nghiệm phải là số nguyên từ 0 đến 50!", isError: true);
                txtKinhNghiemHDV.Focus();
                return false;
            }

            string rawLuong = txtThuLaoNgayHDV.Text.Replace(",", "").Replace(".", "").Replace("đ", "").Trim();
            if (!decimal.TryParse(rawLuong, out thuLaoNgay) || thuLaoNgay <= 0)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Thù lao/ngày phải là số tiền dương hợp lệ (vd: 650000)!", isError: true);
                txtThuLaoNgayHDV.Focus();
                return false;
            }

            return true;
        }

        private void BtnThemHdv_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHdv != null)
            {
                ResetHdvForm();
                ShowToast("Đã chuyển sang chế độ Thêm mới Hướng dẫn viên!", isError: false);
                return;
            }

            if (!ValidateHdvInputs(out int kinhNghiem, out decimal thuLaoNgay)) return;

            string dbStatus = string.Equals(cboTrangThaiHDV.SelectedItem?.ToString(), "Nghỉ phép", StringComparison.OrdinalIgnoreCase)
                ? "nghi_phep" : "san_sang";

            var model = new HuongDanVienModel
            {
                MaHDV = txtMaHDV.Text.Trim(),
                HoTen = txtHoTenHDV.Text.Trim(),
                SoDienThoai = txtSoDienThoaiHDV.Text.Trim(),
                SoTheHDV = txtSoTheHDV.Text.Trim(),
                NgonNgu = cboNgonNguHDV.Text.Trim(),
                KinhNghiemNam = kinhNghiem,
                ThuLaoNgay = thuLaoNgay,
                TrangThai = dbStatus
            };

            var (ok, msg) = _dbService.AddHuongDanVien(model);
            if (ok)
            {
                LoadHdvCatalog();
                ResetHdvForm();
                ShowToast(msg, isError: false);
            }
            else
            {
                TriggerShake(isHdvTab: true);
                ShowToast(msg, isError: true);
            }
        }

        private void BtnCapNhatHdv_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHdv == null)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Vui lòng click chọn 1 Hướng dẫn viên trong danh sách để cập nhật!", isError: true);
                return;
            }

            if (!ValidateHdvInputs(out int kinhNghiem, out decimal thuLaoNgay)) return;

            string dbStatus = string.Equals(cboTrangThaiHDV.SelectedItem?.ToString(), "Nghỉ phép", StringComparison.OrdinalIgnoreCase)
                ? "nghi_phep" : "san_sang";

            var updated = new HuongDanVienModel
            {
                MaHDV = _selectedHdv.MaHDV,
                HoTen = txtHoTenHDV.Text.Trim(),
                SoDienThoai = txtSoDienThoaiHDV.Text.Trim(),
                SoTheHDV = txtSoTheHDV.Text.Trim(),
                NgonNgu = cboNgonNguHDV.Text.Trim(),
                KinhNghiemNam = kinhNghiem,
                ThuLaoNgay = thuLaoNgay,
                TrangThai = dbStatus
            };

            var (ok, msg) = _dbService.UpdateHuongDanVien(updated);
            if (ok)
            {
                LoadHdvCatalog();
                LoadPhanCongGrid();
                ResetHdvForm();
                ShowToast(msg, isError: false);
            }
            else
            {
                TriggerShake(isHdvTab: true);
                ShowToast(msg, isError: true);
            }
        }

        private void BtnXoaHdv_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedHdv == null)
            {
                TriggerShake(isHdvTab: true);
                ShowToast("Vui lòng click chọn 1 Hướng dẫn viên cần xóa trong danh sách!", isError: true);
                return;
            }

            var res = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa Hướng dẫn viên [{_selectedHdv.MaHDV} - {_selectedHdv.HoTen}] khỏi hệ thống?",
                "Xác nhận xóa Hướng dẫn viên",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (res == MessageBoxResult.Yes)
            {
                var (ok, msg) = _dbService.DeleteHuongDanVien(_selectedHdv.MaHDV);
                if (ok)
                {
                    LoadHdvCatalog();
                    ResetHdvForm();
                    ShowToast(msg, isError: false);
                }
                else
                {
                    TriggerShake(isHdvTab: true);
                    ShowToast(msg, isError: true);
                }
            }
        }

        // ================= ANIMATION & TOAST =================
        private void TriggerShake(bool isHdvTab)
        {
            var anim = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(350) };
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-8, KeyTime.FromPercent(0.2)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromPercent(0.4)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-5, KeyTime.FromPercent(0.6)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(5, KeyTime.FromPercent(0.8)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));

            var target = isHdvTab ? cardShakeHdvTransform : cardShakeTransform;
            target.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void ShowToast(string msg, bool isError)
        {
            _toastTimer?.Stop();
            toastMessage.Text = msg;
            pnlToast.Visibility = Visibility.Visible;
            if (isError)
            {
                pnlToast.Background = CreateBrush("#FEF2F2");
                pnlToast.BorderBrush = CreateBrush("#EF4444");
                toastMessage.Foreground = CreateBrush("#991B1B");
                toastIcon.Fill = CreateBrush("#EF4444");
            }
            else
            {
                pnlToast.Background = CreateBrush("#ECFDF5");
                pnlToast.BorderBrush = CreateBrush("#10B981");
                toastMessage.Foreground = CreateBrush("#065F46");
                toastIcon.Fill = CreateBrush("#10B981");
            }

            var slide = new DoubleAnimation(-25, 0, TimeSpan.FromMilliseconds(220));
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            toastTransform.BeginAnimation(TranslateTransform.YProperty, slide);
            pnlToast.BeginAnimation(OpacityProperty, fade);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
                fadeOut.Completed += (s2, e2) => pnlToast.Visibility = Visibility.Collapsed;
                pnlToast.BeginAnimation(OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
