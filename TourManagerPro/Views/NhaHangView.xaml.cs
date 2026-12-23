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
    public partial class NhaHangView : UserControl
    {
        private readonly List<DatBanNhModel> _danhSachDatBan = new();
        private readonly List<NhaHangModel> _danhSachNhaHang = new();
        private readonly List<DangKyTourModel> _danhSachDangKy = new();
        private DatBanNhModel? _selectedDatBan = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;
        private bool _isFillingForm = false;

        public NhaHangView()
        {
            InitializeComponent();
            InitSources();
            LoadData();
            RegisterEvents();
            ResetForm();
            _isInitialized = true;
        }

        private void InitSources()
        {
            cboBuaAn.ItemsSource = new[] { "Trưa", "Tối", "Sáng", "Tiệc Gala", "Tiệc tối giao lưu ẩm thực" };
            cboBuaAn.SelectedIndex = 0;

            cboTrangThai.ItemsSource = new[] { "Đã xác nhận", "Đã hủy" };
            cboTrangThai.SelectedIndex = 0;

            dpNgayAn.SelectedDate = DateTime.Today.AddDays(2);
            txtSoBan.Text = "5";
            txtSoSuat.Text = "30";
        }

        private void LoadData()
        {
            _danhSachNhaHang.Clear();
            _danhSachNhaHang.AddRange(_dbService.GetAllNhaHang());
            cboNhaHang.ItemsSource = _danhSachNhaHang;
            cboNhaHang.DisplayMemberPath = "TenNH";
            if (_danhSachNhaHang.Count > 0) cboNhaHang.SelectedIndex = 0;

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour()
                .Where(d => d.TrangThaiDisplay != "Đã hủy")
                .OrderByDescending(d => d.NgayKhoiHanh >= DateTime.Today)
                .ThenBy(d => d.NgayKhoiHanh));
            cboDangKyTour.ItemsSource = _danhSachDangKy;
            cboDangKyTour.DisplayMemberPath = "DisplayCombo";
            if (_danhSachDangKy.Count > 0) cboDangKyTour.SelectedIndex = 0;

            _danhSachDatBan.Clear();
            _danhSachDatBan.AddRange(_dbService.GetAllDatBanNh());
            dgvDatBan.ItemsSource = null;
            dgvDatBan.ItemsSource = _danhSachDatBan;
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm();

            cboNhaHang.SelectionChanged += (s, e) => { if (!_isFillingForm) TinhChiPhi(refreshDonGiaFromRestaurant: true); };
            txtSoSuat.TextChanged += (s, e) => { if (!_isFillingForm) TinhChiPhi(refreshDonGiaFromRestaurant: false); };

            cboDangKyTour.SelectionChanged += (s, e) =>
            {
                if (_isFillingForm) return;
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    dpNgayAn.SelectedDate = dk.NgayKhoiHanh;
                    txtSoSuat.Text = dk.SoLuongKhach.ToString();
                    txtSoBan.Text = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 6.0)).ToString();
                }
            };

            dgvDatBan.SelectionChanged += (s, e) =>
            {
                if (dgvDatBan.SelectedItem is DatBanNhModel db)
                {
                    _isFillingForm = true;
                    try
                    {
                        _selectedDatBan = db;
                        txtMaDatBan.Text = db.MaDatBan;
                        txtMaDatBan.IsReadOnly = true;
                        var dk = _danhSachDangKy.FirstOrDefault(x => x.MaDK == db.MaDK);
                        if (dk != null) cboDangKyTour.SelectedItem = dk;
                        var nh = _danhSachNhaHang.FirstOrDefault(x => x.MaNH == db.MaNH);
                        if (nh != null) cboNhaHang.SelectedItem = nh;
                        cboBuaAn.SelectedItem = cboBuaAn.Items.Cast<string>().FirstOrDefault(
                            x => x.Equals(db.BuaAn, StringComparison.OrdinalIgnoreCase)) ?? "Trưa";
                        txtSoBan.Text = db.SoLuongBan.ToString();
                        txtSoSuat.Text = db.SoSuatAn.ToString();
                        dpNgayAn.SelectedDate = db.NgayAn;
                        txtDonGia.Text = db.DonGiaSuat.ToString("#,##0");
                        txtTongChiPhi.Text = db.TongChiPhi.ToString("#,##0");
                        cboTrangThai.SelectedItem = db.TrangThaiDisplay;
                        lblModeHint.Text = $"Chế độ: Đang chọn [{db.MaDatBan}] - Thay đổi trạng thái hoặc thông tin rồi bấm Cập nhật";
                    }
                    finally
                    {
                        _isFillingForm = false;
                    }
                }
            };

            Loaded += (s, e) =>
            {
                if (VisualTreeHelper.GetChildrenCount(dgvDatBan) > 0 &&
                    VisualTreeHelper.GetChild(dgvDatBan, 0) is Decorator border &&
                    border.Child is ScrollViewer sv)
                {
                    sv.ScrollToLeftEnd();
                }
            };

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    RefreshDataOnNavigate();
                }
            };
        }

        private void RefreshDataOnNavigate()
        {
            string? selectedMaDK = (cboDangKyTour.SelectedItem as DangKyTourModel)?.MaDK;
            string? selectedMaNH = (cboNhaHang.SelectedItem as NhaHangModel)?.MaNH;

            _danhSachNhaHang.Clear();
            _danhSachNhaHang.AddRange(_dbService.GetAllNhaHang());
            cboNhaHang.ItemsSource = null;
            cboNhaHang.ItemsSource = _danhSachNhaHang;
            cboNhaHang.DisplayMemberPath = "TenNH";
            var matchNh = _danhSachNhaHang.FirstOrDefault(x => x.MaNH == selectedMaNH) ?? _danhSachNhaHang.FirstOrDefault();
            if (matchNh != null) cboNhaHang.SelectedItem = matchNh;

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour()
                .Where(d => d.TrangThaiDisplay != "Đã hủy")
                .OrderByDescending(d => d.NgayKhoiHanh >= DateTime.Today)
                .ThenBy(d => d.NgayKhoiHanh));
            cboDangKyTour.ItemsSource = null;
            cboDangKyTour.ItemsSource = _danhSachDangKy;
            cboDangKyTour.DisplayMemberPath = "DisplayCombo";
            var matchDk = _danhSachDangKy.FirstOrDefault(x => x.MaDK == selectedMaDK) ?? _danhSachDangKy.FirstOrDefault();
            if (matchDk != null) cboDangKyTour.SelectedItem = matchDk;

            _danhSachDatBan.Clear();
            _danhSachDatBan.AddRange(_dbService.GetAllDatBanNh());
            dgvDatBan.ItemsSource = null;
            dgvDatBan.ItemsSource = _danhSachDatBan;

            if (_selectedDatBan != null && !_danhSachDatBan.Any(x => x.MaDatBan == _selectedDatBan.MaDatBan))
            {
                ResetForm();
            }
        }

        private void TinhChiPhi(bool refreshDonGiaFromRestaurant = true)
        {
            if (cboNhaHang.SelectedItem is NhaHangModel nh)
            {
                decimal donGia;
                if (refreshDonGiaFromRestaurant || string.IsNullOrWhiteSpace(txtDonGia.Text))
                {
                    donGia = nh.GiaSuatAn;
                    txtDonGia.Text = donGia.ToString("#,##0");
                }
                else
                {
                    string rawGia = txtDonGia.Text.Replace(",", "").Replace(".", "").Trim();
                    donGia = decimal.TryParse(rawGia, out decimal g) && g >= 0 ? g : nh.GiaSuatAn;
                }

                if (int.TryParse(txtSoSuat.Text.Trim(), out int soSuat) && soSuat > 0)
                {
                    decimal tongChiPhi = soSuat * donGia;
                    txtTongChiPhi.Text = tongChiPhi.ToString("#,##0");
                }
                else
                {
                    txtTongChiPhi.Text = "0";
                }
            }
        }

        private void ResetForm()
        {
            _isFillingForm = true;
            try
            {
                _selectedDatBan = null;
                txtMaDatBan.IsReadOnly = false;
                txtMaDatBan.Text = SinhMaDatBanTuDong();
                if (cboDangKyTour.Items.Count > 0) cboDangKyTour.SelectedIndex = 0;
                if (cboNhaHang.Items.Count > 0) cboNhaHang.SelectedIndex = 0;
                cboBuaAn.SelectedIndex = 0;
                cboTrangThai.SelectedIndex = 0;
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    dpNgayAn.SelectedDate = dk.NgayKhoiHanh;
                    txtSoSuat.Text = dk.SoLuongKhach.ToString();
                    txtSoBan.Text = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 6.0)).ToString();
                }
                else
                {
                    dpNgayAn.SelectedDate = DateTime.Today.AddDays(2);
                    txtSoBan.Text = "5";
                    txtSoSuat.Text = "30";
                }
                dgvDatBan.SelectedItem = null;
            }
            finally
            {
                _isFillingForm = false;
            }
            TinhChiPhi(refreshDonGiaFromRestaurant: true);
            lblModeHint.Text = "Chi phí ẩm thực được tự động tính = Số suất ăn × Đơn giá suất";
        }

        private string SinhMaDatBanTuDong()
        {
            int maxId = 0;
            foreach (var item in _danhSachDatBan)
            {
                if (item.MaDatBan.StartsWith("DB", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(item.MaDatBan.Substring(2), out int num))
                    {
                        if (num > maxId) maxId = num;
                    }
                }
            }
            return $"DB{(maxId + 1):D3}";
        }

        private bool ValidateBookingInputs(out DangKyTourModel dk, out NhaHangModel nh, out int soBan, out int soSuat, out DateTime ngayAn, bool isUpdate)
        {
            dk = null!; nh = null!; soBan = 0; soSuat = 0; ngayAn = DateTime.Today;

            if (string.IsNullOrWhiteSpace(txtMaDatBan.Text))
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng nhập hoặc kiểm tra Mã đặt bàn!", isError: true);
                txtMaDatBan.Focus();
                return false;
            }

            if (cboDangKyTour.SelectedItem is not DangKyTourModel selectedDk)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng chọn Đoàn du lịch phục vụ!", isError: true);
                return false;
            }

            if (cboNhaHang.SelectedItem is not NhaHangModel selectedNh)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng chọn Nhà hàng ẩm thực liên kết!", isError: true);
                return false;
            }

            string stChon = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận";
            if (selectedDk.TrangThaiDisplay == "Đã hủy" && stChon != "Đã hủy")
            {
                TriggerShakeAnimation();
                ShowToast($"Đoàn [{selectedDk.MaDK}] đã ở trạng thái 'Đã hủy', không thể đặt bàn xác nhận cho đoàn này!", isError: true);
                return false;
            }

            if (!ValidationHelper.ValidateDate(dpNgayAn.SelectedDate, "ngày dùng bữa", isUpdate ? _selectedDatBan?.NgayAn : null, out string dateErr))
            {
                TriggerShakeAnimation();
                ShowToast(dateErr, isError: true);
                dpNgayAn.Focus();
                return false;
            }

            DateTime ngayChon = dpNgayAn.SelectedDate!.Value.Date;
            if (!isUpdate && (ngayChon < selectedDk.NgayKhoiHanh.Date || ngayChon > selectedDk.NgayKetThuc.Date))
            {
                TriggerShakeAnimation();
                ShowToast($"Ngày dùng bữa ({ngayChon:dd/MM/yyyy}) phải nằm trong lịch Tour của đoàn ({selectedDk.NgayKhoiHanhFormatted} – {selectedDk.NgayKetThucFormatted})!", isError: true);
                dpNgayAn.Focus();
                return false;
            }

            if (!int.TryParse(txtSoBan.Text.Trim(), out soBan) || soBan <= 0)
            {
                TriggerShakeAnimation();
                ShowToast("Số lượng bàn phải là số nguyên dương hợp lệ!", isError: true);
                txtSoBan.Focus();
                return false;
            }

            if (!int.TryParse(txtSoSuat.Text.Trim(), out soSuat) || soSuat <= 0)
            {
                TriggerShakeAnimation();
                ShowToast("Số suất ăn phải là số nguyên dương hợp lệ!", isError: true);
                txtSoSuat.Focus();
                return false;
            }

            dk = selectedDk;
            nh = selectedNh;
            ngayAn = dpNgayAn.SelectedDate!.Value.Date;
            return true;
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDatBan != null)
            {
                ResetForm();
                ShowToast("Đã chuyển sang chế độ Thêm mới phiếu đặt bàn!");
                return;
            }

            if (!ValidateBookingInputs(out var dk, out var nh, out int soBan, out int soSuat, out var ngayAn, isUpdate: false))
                return;

            string maDB = txtMaDatBan.Text.Trim();
            if (_danhSachDatBan.Any(x => x.MaDatBan.Equals(maDB, StringComparison.OrdinalIgnoreCase)))
            {
                TriggerShakeAnimation();
                ShowToast($"Mã đặt bàn [{maDB}] đã tồn tại! Hãy bấm 'Cập nhật' để sửa hoặc 'Làm mới' để tạo mã mới.", isError: true);
                return;
            }

            string rawGia = txtDonGia.Text.Replace(",", "").Replace(".", "").Trim();
            decimal donGiaSuat = decimal.TryParse(rawGia, out decimal parsedGia) && parsedGia >= 0 ? parsedGia : nh.GiaSuatAn;

            var model = new DatBanNhModel
            {
                MaDatBan = maDB,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaNH = nh.MaNH,
                TenNH = nh.TenNH,
                SoLuongBan = soBan,
                SoSuatAn = soSuat,
                BuaAn = cboBuaAn.SelectedItem?.ToString() ?? "Trưa",
                NgayAn = ngayAn,
                DonGiaSuat = donGiaSuat,
                TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận"
            };

            var (success, message) = _dbService.AddDatBanNh(model);
            if (success)
            {
                ShowToast($"Đặt bàn {model.MaDatBan} tại '{model.TenNH}' thành công! Tổng chi phí: {model.TongChiPhiFormatted}");
                LoadData();
                ResetForm();
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lưu thông tin đặt bàn thất bại: {message}", isError: true);
            }
        }

        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDatBan == null)
            {
                TriggerShakeAnimation();
                ShowToast("Vui lòng chọn 1 dòng đặt bàn trên bảng để cập nhật trạng thái hoặc thông tin!", isError: true);
                return;
            }

            if (!ValidateBookingInputs(out var dk, out var nh, out int soBan, out int soSuat, out var ngayAn, isUpdate: true))
                return;

            string rawGiaUpd = txtDonGia.Text.Replace(",", "").Replace(".", "").Trim();
            decimal donGiaUpd = decimal.TryParse(rawGiaUpd, out decimal parsedUpd) && parsedUpd >= 0 ? parsedUpd : nh.GiaSuatAn;

            var updated = new DatBanNhModel
            {
                MaDatBan = _selectedDatBan.MaDatBan,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaNH = nh.MaNH,
                TenNH = nh.TenNH,
                SoLuongBan = soBan,
                SoSuatAn = soSuat,
                BuaAn = cboBuaAn.SelectedItem?.ToString() ?? "Trưa",
                NgayAn = ngayAn,
                DonGiaSuat = donGiaUpd,
                TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận"
            };

            var (success, message) = _dbService.UpdateDatBanNh(updated);
            if (success)
            {
                ShowToast($"Đã cập nhật đặt bàn [{updated.MaDatBan}] (Trạng thái: {updated.TrangThaiDisplay})!");
                LoadData();
                ResetForm();
            }
            else
            {
                TriggerShakeAnimation();
                ShowToast($"Lỗi cập nhật đặt bàn: {message}", isError: true);
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDatBan == null)
            {
                ShowToast("Vui lòng chọn một bản ghi đặt bàn từ bảng bên dưới để xóa!", isError: true);
                return;
            }

            var res = MessageBox.Show($"Bạn có chắc chắn muốn xóa vĩnh viễn đặt bàn [{_selectedDatBan.MaDatBan}] tại '{_selectedDatBan.TenNH}'?",
                "Xác nhận xóa đặt bàn", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (res == MessageBoxResult.Yes)
            {
                bool success = _dbService.DeleteDatBanNh(_selectedDatBan.MaDatBan);
                if (success)
                {
                    ShowToast($"Đã xóa thành công đặt bàn {_selectedDatBan.MaDatBan}!");
                    LoadData();
                    ResetForm();
                }
                else
                {
                    ShowToast("Không thể xóa bản ghi đặt bàn này trong CSDL!", isError: true);
                }
            }
        }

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

            cardShakeTransform.BeginAnimation(TranslateTransform.XProperty, anim);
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
