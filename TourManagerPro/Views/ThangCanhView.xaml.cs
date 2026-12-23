using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class ThangCanhView : UserControl
    {
        private readonly List<TourModel> _danhSachTour = new();
        private readonly List<DiaDiemThamQuanModel> _danhSachDiaDiem = new();
        private readonly List<TourDiaDiemModel> _danhSachLoTrinh = new();
        private TourDiaDiemModel? _selectedLoTrinh = null;
        private DiaDiemThamQuanModel? _selectedDiaDiem = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;
        private bool _isFillingLoTrinh = false;

        public ThangCanhView()
        {
            InitializeComponent();
            InitSources();
            ApplyRolePermissions();
            LoadData();
            RegisterEvents();
            ResetForm();
            ResetDiaDiemForm();
            _isInitialized = true;
        }

        private void ApplyRolePermissions()
        {
            string role = UserSession.CurrentUser?.VaiTro ?? "Admin";
            bool canEdit = role is "Admin" or "DieuHanh" or "KinhDoanh";
            if (!canEdit)
            {
                btnThemLoTrinh.Visibility = Visibility.Collapsed;
                btnXoaLoTrinh.Visibility = Visibility.Collapsed;
                btnThemDD.Visibility = Visibility.Collapsed;
                btnCapNhatDD.Visibility = Visibility.Collapsed;
                btnXoaDD.Visibility = Visibility.Collapsed;
                btnChonAnhDD.Visibility = Visibility.Collapsed;
                lblModeHintDiaDiem.Text = "Chế độ chỉ xem danh mục thắng cảnh & di tích (liên hệ Admin/Điều hành để chỉnh sửa).";
            }
        }

        private void InitSources()
        {
            cboChuDe.ItemsSource = new[]
            {
                "Lịch sử & Di sản",
                "Cảnh quan & Năng lượng xanh",
                "Văn hóa Khmer",
                "Âm nhạc & Nghệ thuật",
                "Tâm linh & Hành hương",
                "Tâm linh & Tôn giáo",
                "Văn hóa & Tôn giáo",
                "Thiên nhiên & Sinh thái"
            };
            cboChuDe.SelectedIndex = 0;
        }

        private void LoadData()
        {
            LoadToursDropdown();
            LoadDiaDiemCatalog();
            LoadLoTrinh((cboLocTour.SelectedItem as TourModel)?.MaTour ?? "");
        }

        private void LoadToursDropdown()
        {
            string? selectedTourId = (cboTour.SelectedItem as TourModel)?.MaTour;
            string? selectedFilterTourId = (cboLocTour.SelectedItem as TourModel)?.MaTour;

            _danhSachTour.Clear();
            _danhSachTour.AddRange(_dbService.GetAllTours(syncStatuses: false));
            cboTour.ItemsSource = null;
            cboTour.ItemsSource = _danhSachTour;
            cboTour.DisplayMemberPath = "TenTour";
            var matchedTour = _danhSachTour.FirstOrDefault(t => t.MaTour == selectedTourId) ?? _danhSachTour.FirstOrDefault();
            if (matchedTour != null) cboTour.SelectedItem = matchedTour;

            var filterList = new List<TourModel>
            {
                new TourModel("", "-- Tất cả các chương trình tour --", "", 0, DateTime.Today, 0, "", "")
            };
            filterList.AddRange(_danhSachTour);
            cboLocTour.ItemsSource = null;
            cboLocTour.ItemsSource = filterList;
            cboLocTour.DisplayMemberPath = "TenTour";
            var matchedFilter = filterList.FirstOrDefault(t => t.MaTour == selectedFilterTourId) ?? filterList.FirstOrDefault();
            if (matchedFilter != null) cboLocTour.SelectedItem = matchedFilter;
        }

        private void LoadDiaDiemCatalog()
        {
            string? selectedDdId = (cboDiaDiem.SelectedItem as DiaDiemThamQuanModel)?.MaDiaDiem;

            _danhSachDiaDiem.Clear();
            _danhSachDiaDiem.AddRange(_dbService.GetAllDiaDiemThamQuan());

            cboDiaDiem.ItemsSource = null;
            cboDiaDiem.ItemsSource = _danhSachDiaDiem;
            cboDiaDiem.DisplayMemberPath = "TenDiaDiem";
            var matchedDd = _danhSachDiaDiem.FirstOrDefault(d => d.MaDiaDiem == selectedDdId) ?? _danhSachDiaDiem.FirstOrDefault();
            if (matchedDd != null) cboDiaDiem.SelectedItem = matchedDd;

            HienThiDanhSachDiaDiem();
        }

        private void HienThiDanhSachDiaDiem()
        {
            string kw = txtTimKiemDiaDiem.Text.Trim().ToLower();
            var filtered = _danhSachDiaDiem.Where(d =>
                string.IsNullOrEmpty(kw) ||
                d.MaDiaDiem.ToLower().Contains(kw) ||
                d.TenDiaDiem.ToLower().Contains(kw) ||
                d.ChuDe.ToLower().Contains(kw) ||
                d.MoTa.ToLower().Contains(kw)
            ).ToList();

            dgvDanhSachDiaDiem.ItemsSource = null;
            dgvDanhSachDiaDiem.ItemsSource = filtered;
            lblTongDiaDiem.Text = $"Tổng: {filtered.Count} địa điểm";
        }

        private void LoadLoTrinh(string maTour)
        {
            _danhSachLoTrinh.Clear();
            _danhSachLoTrinh.AddRange(_dbService.GetLoTrinhTour(maTour));
            dgvLoTrinh.ItemsSource = null;
            dgvLoTrinh.ItemsSource = _danhSachLoTrinh;
        }

        private void RegisterEvents()
        {
            // Chuyển đổi 2 Sub-Tabs (Phương án A)
            tabLoTrinh.Checked += (s, e) => SwitchSubTab(isLoTrinh: true);
            tabDiaDiem.Checked += (s, e) => SwitchSubTab(isLoTrinh: false);

            // Tab 1: Điều phối lộ trình tour
            btnThemLoTrinh.Click += BtnThemLoTrinh_Click;
            btnXoaLoTrinh.Click += BtnXoaLoTrinh_Click;
            btnLamMoi.Click += (s, e) => ResetForm();

            cboTour.SelectionChanged += (s, e) =>
            {
                if (_isFillingLoTrinh) return;
                _selectedLoTrinh = null;
                dgvLoTrinh.SelectedItem = null;
                CapNhatThuTuTuDong();
            };

            cboDiaDiem.SelectionChanged += (s, e) =>
            {
                if (cboDiaDiem.SelectedItem is DiaDiemThamQuanModel dd)
                {
                    txtGiaVe.Text = dd.GiaVe == 0 ? "Miễn phí vé" : dd.GiaVe.ToString("#,##0") + " đ";
                    if (!_isFillingLoTrinh && _selectedLoTrinh != null &&
                        !_selectedLoTrinh.MaDiaDiem.Equals(dd.MaDiaDiem, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedLoTrinh = null;
                        dgvLoTrinh.SelectedItem = null;
                        CapNhatThuTuTuDong();
                    }
                }
            };

            cboLocTour.SelectionChanged += (s, e) =>
            {
                if (cboLocTour.SelectedItem is TourModel t)
                {
                    LoadLoTrinh(t.MaTour);
                }
            };

            dgvLoTrinh.SelectionChanged += (s, e) =>
            {
                if (dgvLoTrinh.SelectedItem is TourDiaDiemModel lt)
                {
                    _isFillingLoTrinh = true;
                    try
                    {
                        _selectedLoTrinh = lt;
                        var t = _danhSachTour.FirstOrDefault(x => x.MaTour == lt.MaTour);
                        if (t != null) cboTour.SelectedItem = t;

                        var dd = _danhSachDiaDiem.FirstOrDefault(x => x.MaDiaDiem == lt.MaDiaDiem);
                        if (dd != null) cboDiaDiem.SelectedItem = dd;

                        txtThuTu.Text = lt.ThuTuThamQuan.ToString();
                        txtGiaVe.Text = lt.GiaVe == 0 ? "Miễn phí vé" : lt.GiaVe.ToString("#,##0") + " đ";
                        txtGhiChu.Text = lt.GhiChu == "không có" ? "" : lt.GhiChu;
                    }
                    finally
                    {
                        _isFillingLoTrinh = false;
                    }
                }
            };

            // Tab 2: Quản lý danh mục thắng cảnh & di tích
            btnThemDD.Click += BtnThemDD_Click;
            btnCapNhatDD.Click += BtnCapNhatDD_Click;
            btnXoaDD.Click += BtnXoaDD_Click;
            btnLamMoiDD.Click += (s, e) => ResetDiaDiemForm();
            btnChonAnhDD.Click += BtnChonAnhDD_Click;
            txtTimKiemDiaDiem.TextChanged += (s, e) => HienThiDanhSachDiaDiem();

            dgvDanhSachDiaDiem.SelectionChanged += (s, e) =>
            {
                if (dgvDanhSachDiaDiem.SelectedItem is DiaDiemThamQuanModel dd)
                {
                    _selectedDiaDiem = dd;
                    FillDiaDiemForm(dd);
                }
            };

            Loaded += (s, e) =>
            {
                ScrollDataGridToLeft(dgvLoTrinh);
                ScrollDataGridToLeft(dgvDanhSachDiaDiem);
            };

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    LoadToursDropdown();
                    LoadDiaDiemCatalog();
                    LoadLoTrinh((cboLocTour.SelectedItem as TourModel)?.MaTour ?? "");
                }
            };
        }

        private static void ScrollDataGridToLeft(DataGrid grid)
        {
            if (VisualTreeHelper.GetChildrenCount(grid) > 0 &&
                VisualTreeHelper.GetChild(grid, 0) is Decorator border &&
                border.Child is ScrollViewer sv)
            {
                sv.ScrollToLeftEnd();
            }
        }

        private void SwitchSubTab(bool isLoTrinh)
        {
            if (pnlTabLoTrinh == null || pnlTabDiaDiem == null) return;
            pnlTabLoTrinh.Visibility = isLoTrinh ? Visibility.Visible : Visibility.Collapsed;
            pnlTabDiaDiem.Visibility = isLoTrinh ? Visibility.Collapsed : Visibility.Visible;
            scrollViewerMain.ScrollToTop();
            ScrollDataGridToLeft(isLoTrinh ? dgvLoTrinh : dgvDanhSachDiaDiem);
        }

        // ================= TAB 1 HANDLERS: LỘ TRÌNH TOUR =================
        private void CapNhatThuTuTuDong()
        {
            if (cboTour.SelectedItem is TourModel tour)
            {
                txtThuTu.Text = _dbService.GetNextThuTuThamQuan(tour.MaTour).ToString();
            }
            else
            {
                txtThuTu.Text = "1";
            }
        }

        private void ResetForm(bool resetTourSelection = true)
        {
            _isFillingLoTrinh = true;
            try
            {
                _selectedLoTrinh = null;
                if (resetTourSelection && cboTour.Items.Count > 0) cboTour.SelectedIndex = 0;
                if (cboDiaDiem.Items.Count > 0) cboDiaDiem.SelectedIndex = 0;
                if (cboDiaDiem.SelectedItem is DiaDiemThamQuanModel dd)
                {
                    txtGiaVe.Text = dd.GiaVe == 0 ? "Miễn phí vé" : dd.GiaVe.ToString("#,##0") + " đ";
                }
                txtGhiChu.Text = "";
                dgvLoTrinh.SelectedItem = null;
                CapNhatThuTuTuDong();
            }
            finally
            {
                _isFillingLoTrinh = false;
            }
        }

        private void BtnThemLoTrinh_Click(object sender, RoutedEventArgs e)
        {
            if (cboTour.SelectedItem is not TourModel tour)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng chọn Chương trình Tour!", isError: true);
                return;
            }

            if (cboDiaDiem.SelectedItem is not DiaDiemThamQuanModel diaDiem)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng chọn Điểm thắng cảnh / di tích!", isError: true);
                return;
            }

            if (!int.TryParse(txtThuTu.Text.Trim(), out int thuTu) || thuTu <= 0)
            {
                TriggerShakeAnimation();
                ShowToast("Thứ tự tham quan phải là số nguyên dương (1, 2, 3...)!", isError: true);
                txtThuTu.Focus();
                return;
            }

            var existingRoutes = _dbService.GetLoTrinhTour(tour.MaTour);
            var trungThuTu = existingRoutes.FirstOrDefault(x =>
                x.ThuTuThamQuan == thuTu &&
                !x.MaDiaDiem.Equals(diaDiem.MaDiaDiem, StringComparison.OrdinalIgnoreCase));
            if (trungThuTu != null)
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi: Thứ tự tham quan số {thuTu} đã tồn tại trong Tour [{tour.MaTour}] (điểm '{trungThuTu.TenDiaDiem}')!", isError: true);
                txtThuTu.Focus();
                txtThuTu.SelectAll();
                return;
            }

            var model = new TourDiaDiemModel
            {
                MaTour = tour.MaTour,
                MaDiaDiem = diaDiem.MaDiaDiem,
                TenDiaDiem = diaDiem.TenDiaDiem,
                ThuTuThamQuan = thuTu,
                GiaVe = diaDiem.GiaVe,
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (success, message) = _dbService.AddTourDiaDiem(model);
            if (success)
            {
                ShowToast($"Đã lưu điểm '{model.TenDiaDiem}' (thứ tự {model.ThuTuThamQuan}) vào lộ trình tour [{tour.MaTour}]!");
                string filterMaTour = (cboLocTour.SelectedItem as TourModel)?.MaTour ?? "";
                LoadLoTrinh(filterMaTour);
                ResetForm(resetTourSelection: false);
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi khi lưu lộ trình: {message}", isError: true);
            }
        }

        private void BtnXoaLoTrinh_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedLoTrinh == null)
            {
                ShowToast("Vui lòng chọn một điểm dừng chân từ bảng lộ trình để xóa!", isError: true);
                return;
            }

            var res = MessageBox.Show($"Bạn có chắc chắn muốn xóa điểm '{_selectedLoTrinh.TenDiaDiem}' khỏi lộ trình Tour [{_selectedLoTrinh.MaTour}]?",
                "Xác nhận xóa lộ trình", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (res == MessageBoxResult.Yes)
            {
                bool success = _dbService.DeleteTourDiaDiem(_selectedLoTrinh.MaTour, _selectedLoTrinh.MaDiaDiem);
                if (success)
                {
                    ShowToast($"Đã xóa điểm '{_selectedLoTrinh.TenDiaDiem}' khỏi lộ trình tour!");
                    string filterMaTour = (cboLocTour.SelectedItem as TourModel)?.MaTour ?? "";
                    LoadLoTrinh(filterMaTour);
                    ResetForm();
                }
                else
                {
                    ShowToast("Không thể xóa bản ghi lộ trình này trong CSDL!", isError: true);
                }
            }
        }

        // ================= TAB 2 HANDLERS: QUẢN LÝ ĐỊA ĐIỂM THAM QUAN =================
        private string GenerateNewMaDiaDiem()
        {
            int maxId = 0;
            foreach (var d in _danhSachDiaDiem)
            {
                string digits = new string(d.MaDiaDiem.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            return $"DD{(maxId + 1):D3}";
        }

        private void FillDiaDiemForm(DiaDiemThamQuanModel dd)
        {
            txtMaDiaDiem.Text = dd.MaDiaDiem;
            txtMaDiaDiem.IsReadOnly = true;
            txtTenDiaDiem.Text = dd.TenDiaDiem;
            txtGiaVeDiaDiem.Text = dd.GiaVe.ToString("#,##0");
            txtMoTaDiaDiem.Text = dd.MoTa == "không có" ? "" : dd.MoTa;
            txtHinhAnhDD.Text = dd.HinhAnh ?? "";
            imgPreviewDD.Source = ImageAssetHelper.LoadBitmapSafe(dd.HinhAnh, decodePixelWidth: 200);

            // Khớp chủ đề trong ComboBox
            string chuDe = (dd.ChuDe ?? "").Trim();
            object? matched = null;
            foreach (var item in cboChuDe.Items)
            {
                if (item is string s && string.Equals(s, chuDe, StringComparison.OrdinalIgnoreCase))
                {
                    matched = item;
                    break;
                }
            }
            cboChuDe.SelectedItem = matched ?? (cboChuDe.Items.Count > 0 ? cboChuDe.Items[0] : null);
            lblModeHintDiaDiem.Text = $"Chế độ: Đang chỉnh sửa [{dd.MaDiaDiem} - {dd.TenDiaDiem}] - Bấm Cập nhật để lưu";
        }

        private void ResetDiaDiemForm()
        {
            _selectedDiaDiem = null;
            dgvDanhSachDiaDiem.UnselectAll();
            txtMaDiaDiem.IsReadOnly = false;
            txtMaDiaDiem.Text = GenerateNewMaDiaDiem();
            txtTenDiaDiem.Clear();
            if (cboChuDe.Items.Count > 0) cboChuDe.SelectedIndex = 0;
            txtGiaVeDiaDiem.Text = "0";
            txtMoTaDiaDiem.Clear();
            txtHinhAnhDD.Clear();
            imgPreviewDD.Source = null;
            lblModeHintDiaDiem.Text = "Chế độ: Đang thêm mới thắng cảnh / di tích (Tên yêu cầu ít nhất 10 ký tự)";
        }

        private void BtnChonAnhDD_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Chọn hình ảnh minh họa cho địa điểm tham quan",
                Filter = "Tệp hình ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string prefix = string.IsNullOrWhiteSpace(txtMaDiaDiem.Text) ? "place" : txtMaDiaDiem.Text.Trim();
                    string savedFile = ImageAssetHelper.ImportImageToPlacesFolder(dlg.FileName, prefix);
                    txtHinhAnhDD.Text = savedFile;
                    imgPreviewDD.Source = ImageAssetHelper.LoadBitmapSafe(savedFile, decodePixelWidth: 200);
                    ShowToast($"Đã nạp ảnh minh họa '{savedFile}'! Bấm Thêm mới hoặc Cập nhật để lưu.");
                }
                catch (Exception ex)
                {
                    ShowToast($"Không thể nạp ảnh: {ex.Message}", isError: true);
                }
            }
        }

        private bool ValidateDiaDiemInputs(out decimal giaVe)
        {
            giaVe = 0;

            string maDD = txtMaDiaDiem.Text.Trim();
            if (string.IsNullOrWhiteSpace(maDD) || maDD.Contains(" "))
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Mã địa điểm không được rỗng hoặc chứa khoảng trắng (vd: DD009)!", isError: true);
                txtMaDiaDiem.Focus();
                return false;
            }

            string tenDD = txtTenDiaDiem.Text.Trim();
            if (string.IsNullOrWhiteSpace(tenDD) || tenDD.Length < 10)
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi nhập liệu: Tên thắng cảnh / di tích phải có ít nhất 10 ký tự (hiện tại {tenDD.Length} ký tự)!", isError: true);
                txtTenDiaDiem.Focus();
                return false;
            }

            if (cboChuDe.SelectedItem == null)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Vui lòng chọn Chủ đề cho thắng cảnh / di tích!", isError: true);
                cboChuDe.Focus();
                return false;
            }

            string rawGia = txtGiaVeDiaDiem.Text.Trim().Replace(",", "").Replace(".", "").Replace(" ", "").Replace("đ", "");
            if (!decimal.TryParse(rawGia, out giaVe) || giaVe < 0)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Giá vé phải là số hợp lệ từ 0 trở lên (nhập 0 nếu miễn phí vé)!", isError: true);
                txtGiaVeDiaDiem.Focus();
                return false;
            }

            return true;
        }

        private void BtnThemDD_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDiaDiem != null)
            {
                ResetDiaDiemForm();
                ShowToast("Đã chuyển sang chế độ Thêm mới địa điểm tham quan!");
                return;
            }

            if (!ValidateDiaDiemInputs(out decimal giaVe)) return;

            string maDD = txtMaDiaDiem.Text.Trim();
            if (_danhSachDiaDiem.Any(d => d.MaDiaDiem.Equals(maDD, StringComparison.OrdinalIgnoreCase)))
            {
                TriggerShakeAnimation();
                ShowToast($"Mã địa điểm [{maDD}] đã tồn tại! Vui lòng chọn mã khác.", isError: true);
                txtMaDiaDiem.Focus();
                return;
            }

            var model = new DiaDiemThamQuanModel
            {
                MaDiaDiem = maDD,
                TenDiaDiem = txtTenDiaDiem.Text.Trim(),
                ChuDe = cboChuDe.SelectedItem?.ToString() ?? "Lịch sử & Di sản",
                GiaVe = giaVe,
                MoTa = string.IsNullOrWhiteSpace(txtMoTaDiaDiem.Text) ? "không có" : txtMoTaDiaDiem.Text.Trim(),
                HinhAnh = txtHinhAnhDD.Text.Trim()
            };

            var (ok, msg) = _dbService.AddDiaDiemThamQuan(model);
            if (ok)
            {
                LoadDiaDiemCatalog();
                ResetDiaDiemForm();
                ShowToast($"Thêm mới địa điểm [{model.MaDiaDiem} - {model.TenDiaDiem}] thành công vào SQL Server!");
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi thêm địa điểm: {msg}", isError: true);
            }
        }

        private void BtnCapNhatDD_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDiaDiem == null)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng click chọn 1 địa điểm trong danh mục bên dưới để cập nhật!", isError: true);
                return;
            }

            if (!ValidateDiaDiemInputs(out decimal giaVe)) return;

            var updated = new DiaDiemThamQuanModel
            {
                MaDiaDiem = _selectedDiaDiem.MaDiaDiem,
                TenDiaDiem = txtTenDiaDiem.Text.Trim(),
                DiaChi = _selectedDiaDiem.DiaChi,
                ChuDe = cboChuDe.SelectedItem?.ToString() ?? _selectedDiaDiem.ChuDe,
                GiaVe = giaVe,
                MoTa = string.IsNullOrWhiteSpace(txtMoTaDiaDiem.Text) ? "không có" : txtMoTaDiaDiem.Text.Trim(),
                HinhAnh = txtHinhAnhDD.Text.Trim()
            };

            var (ok, msg) = _dbService.UpdateDiaDiemThamQuan(updated);
            if (ok)
            {
                LoadDiaDiemCatalog();
                LoadLoTrinh((cboLocTour.SelectedItem as TourModel)?.MaTour ?? "");
                ResetDiaDiemForm();
                ShowToast($"Cập nhật địa điểm [{updated.MaDiaDiem} - {updated.TenDiaDiem}] thành công!");
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi cập nhật địa điểm: {msg}", isError: true);
            }
        }

        private void BtnXoaDD_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDiaDiem == null)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng click chọn 1 địa điểm trong danh mục bên dưới để xóa!", isError: true);
                return;
            }

            var res = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa địa điểm [{_selectedDiaDiem.MaDiaDiem} - {_selectedDiaDiem.TenDiaDiem}] khỏi danh mục?",
                "Xác nhận xóa địa điểm",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (res == MessageBoxResult.Yes)
            {
                string deletedName = _selectedDiaDiem.TenDiaDiem;
                var (ok, msg) = _dbService.DeleteDiaDiemThamQuan(_selectedDiaDiem.MaDiaDiem);
                if (ok)
                {
                    LoadDiaDiemCatalog();
                    ResetDiaDiemForm();
                    ShowToast($"Đã xóa địa điểm '{deletedName}' thành công!");
                }
                else
                {
                    TriggerShakeAnimation();
                    ShowToast(msg, isError: true);
                }
            }
        }

        // ================= ANIMATION & TOAST =================
        private void TriggerShakeAnimation()
        {
            var anim = new DoubleAnimationUsingKeyFrames();
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(50))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(100))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-4, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300))));

            var targetTransform = pnlTabDiaDiem.Visibility == Visibility.Visible
                ? cardShakeDiaDiemTransform
                : cardShakeTransform;
            targetTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void ShowToast(string message, bool isError = false)
        {
            _toastTimer?.Stop();

            toastMessage.Text = message;
            if (isError)
            {
                pnlToast.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF2F2"));
                pnlToast.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                toastMessage.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
                toastIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                toastIcon.Data = (Geometry)FindResource("IconAlertCircle");
            }
            else
            {
                pnlToast.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECFDF5"));
                pnlToast.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                toastMessage.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#065F46"));
                toastIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#059669"));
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
