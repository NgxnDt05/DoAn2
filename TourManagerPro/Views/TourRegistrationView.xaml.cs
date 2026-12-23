using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class TourRegistrationView : UserControl
    {
        private readonly List<TourModel> _danhSachTour = new();
        private TourModel? _selectedTour = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;

        public TourRegistrationView()
        {
            InitializeComponent();
            InitializeDataSources();
            LoadDataFromDatabase(syncStatuses: true);
            RegisterEvents();
            HienThiDanhSach();
            ResetForm(xoaChon: true, showToast: false);
            _isInitialized = true;
        }

        private void InitializeDataSources()
        {
            // Danh mục phân loại tuyến điểm Bạc Liêu
            cboPhanLoai.ItemsSource = new[]
            {
                "Tour Văn hóa - Lịch sử",
                "Tour Sinh thái - Rừng ngập mặn",
                "Tour Tâm linh - Hành hương",
                "Tour 1 Ngày (Nội tỉnh Bạc Liêu)",
                "Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)"
            };
            cboPhanLoai.SelectedIndex = 0;

            // Danh mục mùa du lịch Bạc Liêu
            cboMuaDuLich.ItemsSource = TourModel.DanhSachMuaDuLich;
            cboMuaDuLich.SelectedIndex = 0;

            var seasonFilterList = new List<string> { "Tất cả mùa" };
            seasonFilterList.AddRange(TourModel.DanhSachMuaDuLich);
            cboLocMua.ItemsSource = seasonFilterList;
            cboLocMua.SelectedIndex = 0;

            // Danh mục trạng thái tiếp nhận tour ("Đã ngưng nhận khách" nằm ngay trên "Đã hủy")
            var listTrangThai = new[]
            {
                "Sẵn sàng nhận khách",
                "Đang nhận khách",
                "Đã đủ chỗ",
                "Đã hoàn thành",
                "Đã ngưng nhận khách",
                "Đã hủy"
            };
            cboTrangThai.ItemsSource = listTrangThai;
            cboTrangThai.SelectedIndex = 0; // Mặc định cho tour mới: Sẵn sàng nhận khách

            // Bộ lọc trạng thái trên toolbar
            var filterList = new List<string> { "Tất cả trạng thái" };
            filterList.AddRange(listTrangThai);
            cboLocTrangThai.ItemsSource = filterList;
            cboLocTrangThai.SelectedIndex = 0;

            // Mặc định ngày khởi hành là 3 ngày sau hôm nay, ngày kết thúc là 4 ngày sau hôm nay
            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(4);
        }

        /// <summary>
        /// Nạp dữ liệu trực tiếp từ SQL Server (tự động đồng bộ trạng thái lần đầu hoặc khi dữ liệu thay đổi)
        /// </summary>
        private void LoadDataFromDatabase(bool syncStatuses = true)
        {
            _danhSachTour.Clear();
            var data = _dbService.GetAllTours(syncStatuses);
            _danhSachTour.AddRange(data);
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm(xoaChon: true, showToast: true);

            // Nút cuộn nhanh điều hướng lên / xuống toàn trang
            btnCuonXuongBang.Click += (s, e) => scrollViewerMain.ScrollToBottom();
            btnCuonLenForm.Click += (s, e) => scrollViewerMain.ScrollToTop();

            dgvDanhSach.SelectionChanged += DgvDanhSach_SelectionChanged;
            txtTimKiem.TextChanged += (s, e) => HienThiDanhSach();
            cboLocMua.SelectionChanged += (s, e) => HienThiDanhSach();
            cboLocTrangThai.SelectionChanged += (s, e) => HienThiDanhSach();
            Loaded += (s, e) => GetDataGridScrollViewer(dgvDanhSach)?.ScrollToLeftEnd();

            dpNgayKhoiHanh.SelectedDateChanged += (s, e) =>
            {
                if (_selectedTour == null && dpNgayKhoiHanh.SelectedDate.HasValue)
                {
                    if (!dpNgayKetThuc.SelectedDate.HasValue || dpNgayKetThuc.SelectedDate.Value.Date < dpNgayKhoiHanh.SelectedDate.Value.Date)
                    {
                        dpNgayKetThuc.SelectedDate = dpNgayKhoiHanh.SelectedDate.Value.Date.AddDays(1);
                    }
                }
            };

            // Khi chuyển từ tab Đăng ký tour quay lại tab Tour -> tải lại số liệu mới nhất từ SQL Server
            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    string? selectedId = _selectedTour?.MaTour;
                    LoadDataFromDatabase(syncStatuses: false);
                    HienThiDanhSach();
                    if (!string.IsNullOrEmpty(selectedId))
                    {
                        var match = _danhSachTour.FirstOrDefault(t => t.MaTour == selectedId);
                        if (match != null)
                        {
                            dgvDanhSach.SelectedItem = match;
                        }
                    }
                }
            };
        }

        private static ScrollViewer? GetDataGridScrollViewer(DataGrid grid)
        {
            if (VisualTreeHelper.GetChildrenCount(grid) == 0) return null;
            if (VisualTreeHelper.GetChild(grid, 0) is Decorator border)
            {
                return border.Child as ScrollViewer;
            }
            return null;
        }

        private void HienThiDanhSach()
        {
            string keyword = txtTimKiem.Text.Trim().ToLower();
            string selectedSeason = cboLocMua.SelectedItem?.ToString() ?? "Tất cả mùa";
            string selectedStatus = cboLocTrangThai.SelectedItem?.ToString() ?? "Tất cả trạng thái";

            var filtered = _danhSachTour.Where(t =>
                (string.IsNullOrEmpty(keyword) || 
                 t.MaTour.ToLower().Contains(keyword) || 
                 t.TenTour.ToLower().Contains(keyword) ||
                 t.PhanLoai.ToLower().Contains(keyword) ||
                 t.MuaDuLich.ToLower().Contains(keyword) ||
                 t.DiemNhanMua.ToLower().Contains(keyword)) &&
                (selectedSeason == "Tất cả mùa" || string.Equals(t.MuaDuLich, selectedSeason, StringComparison.OrdinalIgnoreCase)) &&
                (selectedStatus == "Tất cả trạng thái" || t.TrangThai == selectedStatus)
            ).ToList();

            dgvDanhSach.ItemsSource = null;
            dgvDanhSach.ItemsSource = filtered;

            // Cập nhật tiêu đề đếm số tour hiện tại
            lblTongBanGhi.Text = $"Số Tour hiện tại: {filtered.Count} tour";
        }

        public void PrepareNewTourForSeason(string season)
        {
            LoadDataFromDatabase(syncStatuses: false);
            HienThiDanhSach();
            ResetForm(xoaChon: true, showToast: false);
            SelectMatchingComboItem(cboMuaDuLich, season, "Quanh năm");
            scrollViewerMain.ScrollToTop();
            ShowToast($"Đã sẵn sàng tạo Tour mới cho [{cboMuaDuLich.SelectedItem}]!", isError: false);
        }

        private void DgvDanhSach_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgvDanhSach.SelectedItem is TourModel tour)
            {
                _selectedTour = tour;
                FillForm(tour);
            }
        }

        private static void SelectMatchingComboItem(ComboBox comboBox, string value, string fallback)
        {
            string target = (value ?? "").Trim();
            foreach (var item in comboBox.Items)
            {
                if (item is string s && string.Equals(s, target, StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedItem = item;
                    return;
                }
            }
            foreach (var item in comboBox.Items)
            {
                if (item is string s && !string.IsNullOrEmpty(target) &&
                    (s.Contains(target, StringComparison.OrdinalIgnoreCase) || target.Contains(s, StringComparison.OrdinalIgnoreCase)))
                {
                    comboBox.SelectedItem = item;
                    return;
                }
            }
            comboBox.SelectedItem = fallback;
            if (comboBox.SelectedItem == null && comboBox.Items.Count > 0)
            {
                comboBox.SelectedIndex = 0;
            }
        }

        private void FillForm(TourModel tour)
        {
            txtMaTour.Text = tour.MaTour;
            txtTenTour.Text = tour.TenTour;
            SelectMatchingComboItem(cboPhanLoai, tour.PhanLoai, "Tour Văn hóa - Lịch sử");
            SelectMatchingComboItem(cboMuaDuLich, tour.MuaDuLich, "Quanh năm");
            txtDieuChinhGiaMua.Text = tour.DieuChinhGiaMua.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            txtDonGia.Text = tour.DonGia.ToString("#,##0");
            dpNgayKhoiHanh.SelectedDate = tour.NgayKhoiHanh;
            dpNgayKetThuc.SelectedDate = tour.NgayKetThuc;
            txtSoCho.Text = tour.SoCho.ToString();
            SelectMatchingComboItem(cboTrangThai, tour.TrangThai, "Sẵn sàng nhận khách");
            txtDiemNhanMua.Text = tour.DiemNhanMua == "không có" ? "" : tour.DiemNhanMua;
            txtGhiChu.Text = tour.GhiChu == "không có" ? "" : tour.GhiChu;

            // Khóa mã tour khi xem chi tiết/cập nhật
            txtMaTour.IsReadOnly = true;
            lblModeHint.Text = $"Chế độ: Đang xem & chỉnh sửa Tour [{tour.MaTour}] - Bấm Cập nhật để lưu";
        }

        private void ResetForm(bool xoaChon, bool showToast = true)
        {
            if (xoaChon)
            {
                _selectedTour = null;
                dgvDanhSach.UnselectAll();
            }

            txtMaTour.IsReadOnly = false;
            // Tự động sinh mã tour mặc định theo định dạng TOUR(số tour)
            txtMaTour.Text = GenerateNewMaTour();
            txtTenTour.Clear();
            cboPhanLoai.SelectedIndex = 0;
            cboMuaDuLich.SelectedIndex = 0;
            txtDieuChinhGiaMua.Text = "0";
            txtDonGia.Clear();
            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(4);
            txtSoCho.Text = "35";
            cboTrangThai.SelectedItem = "Sẵn sàng nhận khách";
            txtDiemNhanMua.Clear();
            txtGhiChu.Clear();

            lblModeHint.Text = "Chế độ: Đang thêm mới tour (Nhập thông tin rồi bấm Thêm mới)";
            txtTenTour.Focus();

            if (showToast)
            {
                ShowToast("Đã làm mới form dữ liệu, sẵn sàng thêm tour mới!", isError: false);
            }
        }

        /// <summary>
        /// Tự động sinh mã Tour dạng TOUR(số tour) khớp chuẩn với CSDL
        /// </summary>
        private string GenerateNewMaTour()
        {
            int maxNumber = 0;
            foreach (var t in _danhSachTour)
            {
                // Trích xuất số lớn nhất từ các mã tour (vd: TOUR001 -> 1, TOUR004 -> 4)
                string digits = new string(t.MaTour.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxNumber)
                {
                    maxNumber = val;
                }
            }
            int nextNumber = maxNumber + 1;
            return $"TOUR{nextNumber:D3}";
        }

        /// <summary>
        /// Bắt lỗi (Validation) chi tiết dữ liệu nhập vào (Phương án 1: chặn ngày quá khứ khi thêm mới; khi cập nhật cho phép giữ nguyên ngày cũ)
        /// </summary>
        private bool ValidateFormInputs(out decimal donGia, out int soCho, out decimal dieuChinhGiaMua, bool isUpdate = false)
        {
            donGia = 0;
            soCho = 0;
            dieuChinhGiaMua = 0;

            // 1. Kiểm tra Mã Tour
            string maTour = txtMaTour.Text.Trim();
            if (string.IsNullOrWhiteSpace(maTour))
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Mã Tour không được để trống!", isError: true);
                txtMaTour.Focus();
                return false;
            }

            if (maTour.Contains(" "))
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Mã Tour không được chứa khoảng trắng (ví dụ: TOUR005)!", isError: true);
                txtMaTour.Focus();
                return false;
            }

            // 2. Kiểm tra Tên Tour
            string tenTour = txtTenTour.Text.Trim();
            if (string.IsNullOrWhiteSpace(tenTour) || tenTour.Length < 5)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Tên Tour hành trình phải có ít nhất 5 ký tự!", isError: true);
                txtTenTour.Focus();
                return false;
            }

            // 3. Kiểm tra Phân Loại
            if (cboPhanLoai.SelectedItem == null)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Vui lòng chọn phân loại tuyến điểm tour!", isError: true);
                cboPhanLoai.Focus();
                return false;
            }

            // 4. Kiểm tra Đơn Giá
            string rawGia = txtDonGia.Text.Trim().Replace(",", "").Replace(".", "").Replace(" ", "").Replace("đ", "");
            if (!decimal.TryParse(rawGia, out donGia) || donGia <= 0)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Đơn giá tour phải là số tiền dương hợp lệ (ví dụ: 1850000)!", isError: true);
                txtDonGia.Focus();
                return false;
            }

            // 5. Kiểm tra Số Chỗ
            if (!int.TryParse(txtSoCho.Text.Trim(), out soCho) || soCho <= 0 || soCho > 120)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Số chỗ phải là số nguyên dương từ 1 đến 120 khách!", isError: true);
                txtSoCho.Focus();
                return false;
            }

            // 6. Kiểm tra Ngày Khởi Hành & Ngày Kết Thúc theo Phương án 1 (Thêm mới chặn quá khứ; Cập nhật cho phép giữ nguyên ngày gốc)
            if (!ValidationHelper.ValidateDateRange(
                    dpNgayKhoiHanh.SelectedDate,
                    dpNgayKetThuc.SelectedDate,
                    "ngày khởi hành",
                    "ngày kết thúc",
                    isUpdate ? _selectedTour?.NgayKhoiHanh : null,
                    isUpdate ? _selectedTour?.NgayKetThuc : null,
                    out string dateError,
                    out bool focusEndDate))
            {
                TriggerShakeAnimation();
                ShowToast(dateError, isError: true);
                if (focusEndDate) dpNgayKetThuc.Focus(); else dpNgayKhoiHanh.Focus();
                return false;
            }

            // 7. Kiểm tra Trạng Thái
            if (cboTrangThai.SelectedItem == null)
            {
                TriggerShakeAnimation();
                ShowToast("Lỗi nhập liệu: Vui lòng chọn trạng thái tiếp nhận của tour!", isError: true);
                cboTrangThai.Focus();
                return false;
            }

            // 8. Kiểm tra % Điều chỉnh giá theo mùa (-50% đến +100%)
            string rawSeasonAdj = (txtDieuChinhGiaMua.Text ?? "").Trim().Replace("%", "").Replace(",", ".");
            if (!string.IsNullOrWhiteSpace(rawSeasonAdj))
            {
                if (!decimal.TryParse(rawSeasonAdj, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out dieuChinhGiaMua)
                    || dieuChinhGiaMua < -50m || dieuChinhGiaMua > 100m)
                {
                    TriggerShakeAnimation();
                    ShowToast("Lỗi nhập liệu: % Điều chỉnh giá theo mùa phải nằm trong khoảng -50% đến +100%!", isError: true);
                    txtDieuChinhGiaMua.Focus();
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Hiệu ứng rung lắc (Shake Animation) khi người dùng nhập sai/thiếu thông tin
        /// </summary>
        private void TriggerShakeAnimation()
        {
            var shakeAnim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(350)
            };

            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-9, KeyTime.FromPercent(0.15)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(9, KeyTime.FromPercent(0.30)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-7, KeyTime.FromPercent(0.45)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(7, KeyTime.FromPercent(0.60)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-4, KeyTime.FromPercent(0.75)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(4, KeyTime.FromPercent(0.90)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));

            cardShakeTransform.BeginAnimation(TranslateTransform.XProperty, shakeAnim);
        }

        /// <summary>
        /// Hiển thị thông báo Toast Notification động (Slide-In 60fps & Tự Fade-Out sau 3.2s)
        /// </summary>
        private void ShowToast(string message, bool isError)
        {
            _toastTimer?.Stop();

            toastMessage.Text = message;
            pnlToast.Visibility = Visibility.Visible;

            if (isError)
            {
                pnlToast.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF2F2"));
                pnlToast.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                toastMessage.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
                toastIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                if (TryFindResource("IconAlertCircle") is Geometry alertGeom)
                {
                    toastIcon.Data = alertGeom;
                }
            }
            else
            {
                pnlToast.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECFDF5"));
                pnlToast.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                toastMessage.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#065F46"));
                toastIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                if (TryFindResource("IconCheckCircle") is Geometry checkGeom)
                {
                    toastIcon.Data = checkGeom;
                }
            }

            // Animation Slide-down & Fade-in
            var slideAnim = new DoubleAnimation(-25, 0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));

            toastTransform.BeginAnimation(TranslateTransform.YProperty, slideAnim);
            pnlToast.BeginAnimation(OpacityProperty, fadeAnim);

            // Tự động mờ dần sau 3.2 giây
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOutAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
                var slideUpAnim = new DoubleAnimation(0, -20, TimeSpan.FromMilliseconds(250));
                fadeOutAnim.Completed += (s2, e2) => pnlToast.Visibility = Visibility.Collapsed;

                pnlToast.BeginAnimation(OpacityProperty, fadeOutAnim);
                toastTransform.BeginAnimation(TranslateTransform.YProperty, slideUpAnim);
            };
            _toastTimer.Start();
        }

        /// <summary>
        /// Nút THÊM MỚI TOUR
        /// </summary>
        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            // Nếu người dùng đang chọn 1 dòng mà bấm Thêm mới -> tự động chuyển sang chế độ Thêm mới
            if (_selectedTour != null)
            {
                ResetForm(xoaChon: true, showToast: false);
                ShowToast("Đã chuyển sang chế độ Thêm mới tour. Hãy điền thông tin và bấm Thêm mới!", isError: false);
                return;
            }

            if (!ValidateFormInputs(out decimal donGia, out int soCho, out decimal dieuChinhGiaMua, isUpdate: false)) return;

            string maTour = txtMaTour.Text.Trim();

            // Kiểm tra trùng mã tour trong danh sách
            if (_danhSachTour.Any(t => t.MaTour.Equals(maTour, StringComparison.OrdinalIgnoreCase)))
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi: Mã tour [{maTour}] đã tồn tại trong hệ thống! Vui lòng chọn mã khác.", isError: true);
                txtMaTour.Focus();
                return;
            }

            string ghiChuThem = txtGhiChu.Text.Trim();
            if (string.IsNullOrWhiteSpace(ghiChuThem)) ghiChuThem = "không có";
            string diemNhanThem = txtDiemNhanMua.Text.Trim();
            if (string.IsNullOrWhiteSpace(diemNhanThem)) diemNhanThem = "không có";

            DateTime ngayBatDau = dpNgayKhoiHanh.SelectedDate!.Value.Date;
            DateTime ngayKetThuc = dpNgayKetThuc.SelectedDate!.Value.Date;
            string selectedTrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Sẵn sàng nhận khách";
            // Nếu giữ trạng thái mặc định "Sẵn sàng nhận khách", tự đồng bộ theo ngày (vd: bắt đầu = hôm nay -> Đã ngưng nhận khách, kết thúc = hôm nay -> Đã hoàn thành)
            string trangThaiBanDau = selectedTrangThai == "Sẵn sàng nhận khách"
                ? TourModel.ComputeAutoStatus(selectedTrangThai, 0, soCho, ngayBatDau, ngayKetThuc)
                : selectedTrangThai;

            var newTour = new TourModel(
                maTour,
                txtTenTour.Text.Trim(),
                cboPhanLoai.SelectedItem?.ToString() ?? "",
                donGia,
                ngayBatDau,
                soCho,
                trangThaiBanDau,
                ghiChuThem,
                ngayKetThuc,
                0
            )
            {
                MuaDuLich = cboMuaDuLich.SelectedItem?.ToString() ?? "Quanh năm",
                DiemNhanMua = diemNhanThem,
                DieuChinhGiaMua = dieuChinhGiaMua
            };

            // Lưu trực tiếp vào CSDL SQL Server
            var (savedToDb, dbMsg) = _dbService.AddTour(newTour);

            if (savedToDb)
            {
                _danhSachTour.Insert(0, newTour);
                HienThiDanhSach();
                ResetForm(xoaChon: true, showToast: false);
                ShowToast($"Thêm mới Tour [{newTour.MaTour}] ({newTour.TrangThai}) thành công vào CSDL SQL Server!", isError: false);
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi lưu CSDL SQL Server: {dbMsg}", isError: true);
            }
        }

        /// <summary>
        /// Nút CẬP NHẬT / CHỈNH SỬA TOUR (Đồng bộ chuẩn giống form Đăng ký tour của khách)
        /// </summary>
        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTour == null)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng click chọn một Tour trên bảng danh sách bên dưới để cập nhật!", isError: true);
                return;
            }

            if (!ValidateFormInputs(out decimal donGia, out int soCho, out decimal dieuChinhGiaMua, isUpdate: true)) return;

            if (soCho < _selectedTour.SoChoDaDangKy)
            {
                TriggerShakeAnimation();
                ShowToast($"Không thể giảm số chỗ ({soCho}) thấp hơn số khách đã đăng ký ({_selectedTour.SoChoDaDangKy} khách)!", isError: true);
                txtSoCho.Focus();
                return;
            }

            DateTime ngayBatDauMoi = dpNgayKhoiHanh.SelectedDate!.Value.Date;
            DateTime ngayKetThucMoi = dpNgayKetThuc.SelectedDate!.Value.Date;
            string chosenStatus = cboTrangThai.SelectedItem?.ToString() ?? _selectedTour.TrangThai;

            // Nếu người dùng chủ động đổi trạng thái trên ComboBox -> tôn trọng lựa chọn thủ công.
            // Nếu giữ nguyên ComboBox và đổi ngày/số chỗ -> tự động tính lại theo số đăng ký và ngày mới (trừ Đã hủy).
            string finalStatus;
            if (!string.Equals(chosenStatus, _selectedTour.TrangThai, StringComparison.Ordinal))
            {
                finalStatus = chosenStatus;
            }
            else
            {
                bool reopenedFromPast = _selectedTour.NgayKhoiHanh.Date <= DateTime.Today && ngayBatDauMoi > DateTime.Today;
                string baseStatus = reopenedFromPast && chosenStatus != "Đã hủy" ? "Sẵn sàng nhận khách" : chosenStatus;
                finalStatus = TourModel.ComputeAutoStatus(baseStatus, _selectedTour.SoChoDaDangKy, soCho, ngayBatDauMoi, ngayKetThucMoi);
            }

            string ghiChuSua = txtGhiChu.Text.Trim();
            if (string.IsNullOrWhiteSpace(ghiChuSua)) ghiChuSua = "không có";
            string diemNhanSua = txtDiemNhanMua.Text.Trim();
            if (string.IsNullOrWhiteSpace(diemNhanSua)) diemNhanSua = "không có";

            var updated = new TourModel(
                _selectedTour.MaTour,
                txtTenTour.Text.Trim(),
                cboPhanLoai.SelectedItem?.ToString() ?? "",
                donGia,
                ngayBatDauMoi,
                soCho,
                finalStatus,
                ghiChuSua,
                ngayKetThucMoi,
                _selectedTour.SoChoDaDangKy
            )
            {
                MuaDuLich = cboMuaDuLich.SelectedItem?.ToString() ?? "Quanh năm",
                DiemNhanMua = diemNhanSua,
                DieuChinhGiaMua = dieuChinhGiaMua
            };

            var (ok, msg) = _dbService.UpdateTour(updated);
            if (ok)
            {
                _selectedTour.TenTour = updated.TenTour;
                _selectedTour.PhanLoai = updated.PhanLoai;
                _selectedTour.DonGia = updated.DonGia;
                _selectedTour.NgayKhoiHanh = updated.NgayKhoiHanh;
                _selectedTour.NgayKetThuc = updated.NgayKetThuc;
                _selectedTour.SoCho = updated.SoCho;
                _selectedTour.TrangThai = updated.TrangThai;
                _selectedTour.GhiChu = updated.GhiChu;
                _selectedTour.MuaDuLich = updated.MuaDuLich;
                _selectedTour.DiemNhanMua = updated.DiemNhanMua;
                _selectedTour.DieuChinhGiaMua = updated.DieuChinhGiaMua;

                cboTrangThai.SelectedItem = updated.TrangThai;
                HienThiDanhSach();
                ShowToast($"Cập nhật thông tin Tour [{_selectedTour.MaTour}] ({_selectedTour.TrangThai}) thành công vào SQL Server!", isError: false);
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi cập nhật Tour: {msg}", isError: true);
            }
        }

        /// <summary>
        /// Nút XÓA TOUR DU LỊCH
        /// </summary>
        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTour == null)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng click chọn một Tour trên bảng để thực hiện xóa!", isError: true);
                return;
            }

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa Tour [{_selectedTour.MaTour} - {_selectedTour.TenTour}] khỏi hệ thống và CSDL SQL Server?", 
                "Xác nhận xóa tour", 
                MessageBoxButton.YesNo, 
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                string deletedCode = _selectedTour.MaTour;
                var (deletedFromDb, delMsg) = _dbService.DeleteTour(deletedCode);

                if (deletedFromDb)
                {
                    _danhSachTour.Remove(_selectedTour);
                    _selectedTour = null;
                    HienThiDanhSach();
                    ResetForm(xoaChon: true, showToast: false);
                    ShowToast($"Đã xóa hoàn toàn Tour [{deletedCode}] khỏi CSDL SQL Server!", isError: false);
                }
                else
                {
                    TriggerShakeAnimation();
                    ShowToast(delMsg, isError: true);
                }
            }
        }
    }
}
