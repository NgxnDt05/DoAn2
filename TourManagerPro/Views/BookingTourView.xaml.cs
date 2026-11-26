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
    public partial class BookingTourView : UserControl
    {
        private readonly List<DangKyTourModel> _danhSachDangKy = new();
        private readonly List<TourModel> _danhSachTour = new();
        private DangKyTourModel? _selectedBooking = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;

        public BookingTourView()
        {
            InitializeComponent();
            InitializeDataSources();
            LoadData();
            RegisterEvents();
            ResetForm(xoaChon: true, showToast: false);
            _isInitialized = true;
        }

        private void InitializeDataSources()
        {
            cboLoaiKhach.ItemsSource = new[] { "Khách cá nhân", "Đoàn / Doanh nghiệp" };
            cboLoaiKhach.SelectedIndex = 0;

            cboPhuongThuc.ItemsSource = new[] { "Tiền mặt", "Chuyển khoản" };
            cboPhuongThuc.SelectedIndex = 0;

            cboTrangThai.ItemsSource = new[] { "Đã đặt cọc", "Đã thanh toán đủ", "Đã hủy" };
            cboTrangThai.SelectedIndex = 0;

            cboLocTrangThai.ItemsSource = new[] { "Tất cả trạng thái", "Đã đặt cọc", "Đã thanh toán đủ", "Đã hủy" };
            cboLocTrangThai.SelectedIndex = 0;

            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(4);
            txtSoLuongKhach.Text = "2";
        }

        private void LoadData()
        {
            _danhSachTour.Clear();
            _danhSachTour.AddRange(_dbService.GetAllTours());
            cboTour.ItemsSource = _danhSachTour;
            cboTour.DisplayMemberPath = "TenTour";
            if (_danhSachTour.Count > 0) cboTour.SelectedIndex = 0;

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour());
            HienThiDanhSach();
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm(xoaChon: true, showToast: true);

            btnCuonXuongBang.Click += (s, e) => scrollViewerMain.ScrollToBottom();
            btnCuonLenForm.Click += (s, e) => scrollViewerMain.ScrollToTop();

            cboTour.SelectionChanged += (s, e) => TinhToanChiPhi();
            txtSoLuongKhach.TextChanged += (s, e) => TinhToanChiPhi();
            txtTienCoc.TextChanged += (s, e) => TinhToanConLai();

            cboLoaiKhach.SelectionChanged += (s, e) =>
            {
                txtTenDoan.IsEnabled = cboLoaiKhach.SelectedIndex == 1;
                if (cboLoaiKhach.SelectedIndex == 0) txtTenDoan.Clear();
            };

            dgvDanhSach.SelectionChanged += DgvDanhSach_SelectionChanged;
            txtTimKiem.TextChanged += (s, e) => HienThiDanhSach();
            cboLocTrangThai.SelectionChanged += (s, e) => HienThiDanhSach();

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    string? currentMaTour = (cboTour.SelectedItem as TourModel)?.MaTour;
                    _danhSachTour.Clear();
                    _danhSachTour.AddRange(_dbService.GetAllTours(syncStatuses: false));
                    cboTour.ItemsSource = null;
                    cboTour.ItemsSource = _danhSachTour;
                    cboTour.DisplayMemberPath = "TenTour";
                    var match = _danhSachTour.FirstOrDefault(x => x.MaTour == currentMaTour) ?? _danhSachTour.FirstOrDefault();
                    if (match != null) cboTour.SelectedItem = match;
                }
            };
        }

        private void TinhToanChiPhi()
        {
            if (cboTour.SelectedItem is TourModel tour)
            {
                txtDonGia.Text = tour.DonGia.ToString("#,##0");
                if (int.TryParse(txtSoLuongKhach.Text.Trim(), out int sl) && sl > 0)
                {
                    decimal tongTien = tour.DonGia * sl;
                    txtTongTien.Text = tongTien.ToString("#,##0");
                    if (string.IsNullOrWhiteSpace(txtTienCoc.Text))
                    {
                        decimal cocGoiY = Math.Round(tongTien * 0.3m, 0);
                        txtTienCoc.Text = cocGoiY.ToString("#,##0");
                    }
                    TinhToanConLai();
                }
            }
        }

        private void TinhToanConLai()
        {
            string rawTong = txtTongTien.Text.Replace(",", "").Replace(".", "").Trim();
            string rawCoc = txtTienCoc.Text.Replace(",", "").Replace(".", "").Trim();

            if (decimal.TryParse(rawTong, out decimal tong) && decimal.TryParse(rawCoc, out decimal coc))
            {
                decimal conLai = tong - coc;
                txtConLai.Text = conLai >= 0 ? conLai.ToString("#,##0") : "0";
            }
        }

        private void HienThiDanhSach()
        {
            string kw = txtTimKiem.Text.Trim().ToLower();
            string status = cboLocTrangThai.SelectedItem?.ToString() ?? "Tất cả trạng thái";

            var filtered = _danhSachDangKy.Where(d =>
                (string.IsNullOrEmpty(kw) || 
                 d.MaDK.ToLower().Contains(kw) || 
                 d.TenKhach.ToLower().Contains(kw) || 
                 d.TenDoan.ToLower().Contains(kw) || 
                 d.TenTour.ToLower().Contains(kw) ||
                 d.SoDienThoai.ToLower().Contains(kw) ||
                 d.Email.ToLower().Contains(kw)) &&
                (status == "Tất cả trạng thái" || d.TrangThaiDisplay == status || d.TrangThai == status)
            ).ToList();

            dgvDanhSach.ItemsSource = null;
            dgvDanhSach.ItemsSource = filtered;
            lblTongBanGhi.Text = $"Số phiếu: {filtered.Count}";
        }

        private void DgvDanhSach_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgvDanhSach.SelectedItem is DangKyTourModel item)
            {
                _selectedBooking = item;
                FillForm(item);
            }
        }

        private void FillForm(DangKyTourModel dk)
        {
            txtMaDK.Text = dk.MaDK;
            txtMaDK.IsReadOnly = true;

            var t = _danhSachTour.FirstOrDefault(x => x.MaTour == dk.MaTour);
            if (t != null) cboTour.SelectedItem = t;

            txtHoTenKhach.Text = dk.TenKhach;
            txtSoDienThoai.Text = dk.SoDienThoai;
            txtEmail.Text = dk.Email;
            txtTenDoan.Text = dk.TenDoan;
            cboLoaiKhach.SelectedIndex = string.IsNullOrEmpty(dk.TenDoan) ? 0 : 1;

            dpNgayKhoiHanh.SelectedDate = dk.NgayKhoiHanh;
            dpNgayKetThuc.SelectedDate = dk.NgayKetThuc;
            txtSoLuongKhach.Text = dk.SoLuongKhach.ToString();
            txtDonGia.Text = dk.DonGia.ToString("#,##0");
            txtTongTien.Text = dk.TongTien.ToString("#,##0");
            txtTienCoc.Text = dk.TienCoc.ToString("#,##0");
            txtConLai.Text = dk.ConLai.ToString("#,##0");

            cboPhuongThuc.SelectedItem = dk.PhuongThucThanhToan;
            cboTrangThai.SelectedItem = dk.TrangThaiDisplay;
            txtGhiChu.Text = dk.GhiChu == "không có" ? "" : dk.GhiChu;

            lblModeHint.Text = $"Chế độ: Đang xem phiếu đặt [{dk.MaDK}] của [{dk.TenDoan}] - Bấm Cập nhật để lưu";
        }

        private void ResetForm(bool xoaChon, bool showToast = true)
        {
            if (xoaChon)
            {
                _selectedBooking = null;
                dgvDanhSach.UnselectAll();
            }

            txtMaDK.IsReadOnly = false;
            txtMaDK.Text = GenerateNewMaDK();
            txtHoTenKhach.Clear();
            txtSoDienThoai.Clear();
            txtEmail.Clear();
            txtTenDoan.Clear();
            cboLoaiKhach.SelectedIndex = 0;

            if (_danhSachTour.Count > 0) cboTour.SelectedIndex = 0;
            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(4);
            txtSoLuongKhach.Text = "4";
            cboPhuongThuc.SelectedIndex = 0;
            cboTrangThai.SelectedIndex = 0;
            txtGhiChu.Clear();

            TinhToanChiPhi();
            lblModeHint.Text = "Chế độ: Đang lập phiếu đăng ký mới (Chọn tour và nhập khách)";
            txtHoTenKhach.Focus();

            if (showToast) ShowToast("Đã làm mới form đăng ký tour!", isError: false);
        }

        private string GenerateNewMaDK()
        {
            int maxId = 0;
            foreach (var d in _danhSachDangKy)
            {
                string digits = new string(d.MaDK.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            int next = maxId > 0 ? maxId + 1 : 2026005;
            return $"DK{next}";
        }

        private bool ValidateInputs(out decimal tongTien, out decimal tienCoc, out int soKhach, bool isUpdate = false)
        {
            tongTien = 0; tienCoc = 0; soKhach = 0;

            if (string.IsNullOrWhiteSpace(txtMaDK.Text))
            {
                TriggerShake();
                ShowToast("Lỗi: Mã phiếu đăng ký không được rỗng!", isError: true);
                txtMaDK.Focus(); return false;
            }

            if (cboTour.SelectedItem is not TourModel)
            {
                TriggerShake();
                ShowToast("Lỗi: Vui lòng chọn tour du lịch muốn đặt!", isError: true);
                cboTour.Focus(); return false;
            }

            if (string.IsNullOrWhiteSpace(txtHoTenKhach.Text) || txtHoTenKhach.Text.Trim().Length < 3)
            {
                TriggerShake();
                ShowToast("Lỗi: Họ tên khách đại diện phải có ít nhất 3 ký tự!", isError: true);
                txtHoTenKhach.Focus(); return false;
            }

            if (string.IsNullOrWhiteSpace(txtSoDienThoai.Text) || txtSoDienThoai.Text.Trim().Length < 8)
            {
                TriggerShake();
                ShowToast("Lỗi: Số điện thoại liên hệ không hợp lệ!", isError: true);
                txtSoDienThoai.Focus(); return false;
            }

            if (!int.TryParse(txtSoLuongKhach.Text.Trim(), out soKhach) || soKhach <= 0)
            {
                TriggerShake();
                ShowToast("Lỗi: Số lượng khách phải là số nguyên dương!", isError: true);
                txtSoLuongKhach.Focus(); return false;
            }

            if (!ValidationHelper.ValidateDateRange(
                    dpNgayKhoiHanh.SelectedDate,
                    dpNgayKetThuc.SelectedDate,
                    "ngày khởi hành",
                    "ngày kết thúc",
                    isUpdate ? _selectedBooking?.NgayKhoiHanh : null,
                    isUpdate ? _selectedBooking?.NgayKetThuc : null,
                    out string dateErr,
                    out bool focusEndDate))
            {
                TriggerShake();
                ShowToast(dateErr, isError: true);
                if (focusEndDate) dpNgayKetThuc.Focus(); else dpNgayKhoiHanh.Focus();
                return false;
            }

            string rawTong = txtTongTien.Text.Replace(",", "").Replace(".", "").Trim();
            string rawCoc = txtTienCoc.Text.Replace(",", "").Replace(".", "").Trim();

            if (!decimal.TryParse(rawTong, out tongTien) || tongTien <= 0)
            {
                TriggerShake();
                ShowToast("Lỗi: Tổng tiền tour không hợp lệ!", isError: true);
                return false;
            }

            if (!decimal.TryParse(rawCoc, out tienCoc) || tienCoc < (tongTien * 0.3m))
            {
                TriggerShake();
                ShowToast($"Lỗi tiền cọc: Tiền cọc phải tối thiểu 30% tổng tiền (tối thiểu {tongTien * 0.3m:#,##0} đ)!", isError: true);
                txtTienCoc.Focus(); return false;
            }

            return true;
        }

        private void TriggerShake()
        {
            var anim = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(350) };
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-8, KeyTime.FromPercent(0.2)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromPercent(0.4)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-5, KeyTime.FromPercent(0.6)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(5, KeyTime.FromPercent(0.8)));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
            cardShakeTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        }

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
            }
            else
            {
                pnlToast.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ECFDF5"));
                pnlToast.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                toastMessage.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#065F46"));
                toastIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
            }

            var slideAnim = new DoubleAnimation(-25, 0, TimeSpan.FromMilliseconds(220));
            var fadeAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            toastTransform.BeginAnimation(TranslateTransform.YProperty, slideAnim);
            pnlToast.BeginAnimation(OpacityProperty, fadeAnim);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
                fadeOut.Completed += (s2, e2) => pnlToast.Visibility = Visibility.Collapsed;
                pnlToast.BeginAnimation(OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBooking != null)
            {
                ResetForm(xoaChon: true, showToast: false);
                ShowToast("Đã chuyển sang chế độ Lập phiếu mới!", isError: false);
                return;
            }

            if (!ValidateInputs(out decimal tongTien, out decimal tienCoc, out int soKhach, isUpdate: false)) return;

            string maDK = txtMaDK.Text.Trim();
            if (_danhSachDangKy.Any(x => x.MaDK.Equals(maDK, StringComparison.OrdinalIgnoreCase)))
            {
                TriggerShake();
                ShowToast($"Lỗi: Mã phiếu [{maDK}] đã tồn tại trong CSDL!", isError: true);
                return;
            }

            var tour = (TourModel)cboTour.SelectedItem;

            // 1. Thêm khách hàng vào CSDL nếu chưa có
            string maKH = "KH" + DateTime.Now.ToString("fff");
            string loaiKhach = cboLoaiKhach.SelectedIndex == 1 ? "doan" : "ca_nhan";
            string tenDoan = cboLoaiKhach.SelectedIndex == 1 && !string.IsNullOrWhiteSpace(txtTenDoan.Text) ? txtTenDoan.Text.Trim() : txtHoTenKhach.Text.Trim();

            var kh = new KhachHangModel(maKH, loaiKhach, txtHoTenKhach.Text.Trim(), txtSoDienThoai.Text.Trim(), txtEmail.Text.Trim(), "Bạc Liêu", tenDoan, soKhach);
            _dbService.AddKhachHang(kh);

            // 2. Thêm phiếu đăng ký tour vào CSDL
            var newBooking = new DangKyTourModel
            {
                MaDK = maDK,
                MaTour = tour.MaTour,
                TenTour = tour.TenTour,
                MaKH = maKH,
                TenKhach = kh.HoTen,
                TenDoan = tenDoan,
                SoDienThoai = kh.SoDienThoai,
                Email = kh.Email,
                NgayKhoiHanh = dpNgayKhoiHanh.SelectedDate!.Value,
                NgayKetThuc = dpNgayKetThuc.SelectedDate!.Value,
                SoLuongKhach = soKhach,
                DonGia = tour.DonGia,
                TongTien = tongTien,
                TienCoc = tienCoc,
                TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đã đặt cọc",
                PhuongThucThanhToan = cboPhuongThuc.SelectedItem?.ToString() ?? "Tiền mặt",
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (ok, msg) = _dbService.AddDangKyTour(newBooking);
            if (ok)
            {
                _dbService.SyncTourStatus(newBooking.MaTour);
                _danhSachDangKy.Insert(0, newBooking);
                HienThiDanhSach();
                ResetForm(xoaChon: true, showToast: false);
                ShowToast($"Lập phiếu đặt tour [{newBooking.MaDK}] thành công vào SQL Server!", isError: false);
            }
            else
            {
                TriggerShake();
                ShowToast($"Lỗi CSDL: {msg}", isError: true);
            }
        }

        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBooking == null)
            {
                TriggerShake();
                ShowToast("Vui lòng click chọn 1 phiếu đăng ký trên bảng để cập nhật!", isError: true);
                return;
            }

            if (!ValidateInputs(out decimal tongTien, out decimal tienCoc, out int soKhach, isUpdate: true)) return;

            string oldMaTour = _selectedBooking.MaTour;
            var tour = (TourModel)cboTour.SelectedItem;
            var updated = new DangKyTourModel
            {
                MaDK = _selectedBooking.MaDK,
                MaTour = tour.MaTour,
                TenTour = tour.TenTour,
                MaKH = _selectedBooking.MaKH,
                TenKhach = txtHoTenKhach.Text.Trim(),
                SoDienThoai = txtSoDienThoai.Text.Trim(),
                Email = txtEmail.Text.Trim(),
                TenDoan = cboLoaiKhach.SelectedIndex == 1 && !string.IsNullOrWhiteSpace(txtTenDoan.Text) ? txtTenDoan.Text.Trim() : txtHoTenKhach.Text.Trim(),
                NgayKhoiHanh = dpNgayKhoiHanh.SelectedDate!.Value,
                NgayKetThuc = dpNgayKetThuc.SelectedDate!.Value,
                SoLuongKhach = soKhach,
                DonGia = tour.DonGia,
                TongTien = tongTien,
                TienCoc = tienCoc,
                TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đã đặt cọc",
                PhuongThucThanhToan = cboPhuongThuc.SelectedItem?.ToString() ?? "Tiền mặt",
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (ok, msg) = _dbService.UpdateDangKyTour(updated);
            if (ok)
            {
                _selectedBooking.MaTour = updated.MaTour;
                _selectedBooking.TenTour = updated.TenTour;
                _selectedBooking.TenKhach = updated.TenKhach;
                _selectedBooking.SoDienThoai = updated.SoDienThoai;
                _selectedBooking.Email = updated.Email;
                _selectedBooking.TenDoan = updated.TenDoan;
                _selectedBooking.NgayKhoiHanh = updated.NgayKhoiHanh;
                _selectedBooking.NgayKetThuc = updated.NgayKetThuc;
                _selectedBooking.SoLuongKhach = updated.SoLuongKhach;
                _selectedBooking.DonGia = updated.DonGia;
                _selectedBooking.TongTien = updated.TongTien;
                _selectedBooking.TienCoc = updated.TienCoc;
                _selectedBooking.TrangThai = updated.TrangThai;
                _selectedBooking.PhuongThucThanhToan = updated.PhuongThucThanhToan;
                _selectedBooking.GhiChu = updated.GhiChu;

                _dbService.SyncTourStatus(updated.MaTour);
                if (!string.Equals(oldMaTour, updated.MaTour, StringComparison.OrdinalIgnoreCase))
                {
                    _dbService.SyncTourStatus(oldMaTour);
                }

                HienThiDanhSach();
                ShowToast($"Cập nhật phiếu đặt [{_selectedBooking.MaDK}] thành công vào SQL Server!", isError: false);
            }
            else
            {
                TriggerShake();
                ShowToast($"Lỗi cập nhật phiếu đặt: {msg}", isError: true);
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBooking == null)
            {
                TriggerShake();
                ShowToast("Vui lòng click chọn phiếu cần hủy!", isError: true);
                return;
            }

            var res = MessageBox.Show($"Bạn có chắc chắn muốn hủy phiếu đặt tour [{_selectedBooking.MaDK}] của [{_selectedBooking.TenDoan}]?", "Xác nhận hủy phiếu", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                _dbService.DeleteDangKyTour(_selectedBooking.MaDK);
                _selectedBooking.TrangThai = "Đã hủy";
                _dbService.SyncTourStatus(_selectedBooking.MaTour);
                HienThiDanhSach();
                ResetForm(xoaChon: true, showToast: false);
                ShowToast("Đã hủy phiếu đặt tour thành công!", isError: false);
            }
        }
    }
}
