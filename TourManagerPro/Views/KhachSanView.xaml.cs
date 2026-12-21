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
    public partial class KhachSanView : UserControl
    {
        private readonly List<DatPhongKsModel> _danhSachDatPhong = new();
        private readonly List<KhachSanModel> _danhSachKhachSan = new();
        private readonly List<DangKyTourModel> _danhSachDangKy = new();
        private DatPhongKsModel? _selectedDP = null;
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;
        private bool _isFillingForm = false;

        public KhachSanView()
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
            cboTrangThai.ItemsSource = new[] { "Đã xác nhận", "Đã hủy" };
            cboTrangThai.SelectedIndex = 0;

            dpNgayNhan.SelectedDate = DateTime.Today.AddDays(2);
            dpNgayTra.SelectedDate = DateTime.Today.AddDays(3);
            txtSoPhong.Text = "8";
            txtSoDem.Text = "1";
        }

        private void LoadData()
        {
            _danhSachKhachSan.Clear();
            _danhSachKhachSan.AddRange(_dbService.GetAllKhachSan());
            cboKhachSan.ItemsSource = _danhSachKhachSan;
            cboKhachSan.DisplayMemberPath = "DisplayCombo";
            if (_danhSachKhachSan.Count > 0)
            {
                cboKhachSan.SelectedIndex = 0;
                LoadLoaiPhongTheoKhachSan(_danhSachKhachSan[0]);
            }

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour()
                .Where(d => d.TrangThaiDisplay != "Đã hủy")
                .OrderByDescending(d => d.NgayKhoiHanh >= DateTime.Today)
                .ThenBy(d => d.NgayKhoiHanh));
            cboDangKyTour.ItemsSource = _danhSachDangKy;
            cboDangKyTour.DisplayMemberPath = "DisplayCombo";
            if (_danhSachDangKy.Count > 0) cboDangKyTour.SelectedIndex = 0;

            _danhSachDatPhong.Clear();
            _danhSachDatPhong.AddRange(_dbService.GetAllDatPhongKs());
            dgvDatPhong.ItemsSource = null;
            dgvDatPhong.ItemsSource = _danhSachDatPhong;
        }

        private void LoadLoaiPhongTheoKhachSan(KhachSanModel? ks, string? preferredLoaiPhong = null, decimal? fallbackGia = null)
        {
            var rooms = ks?.DanhSachLoaiPhong != null
                ? new List<LoaiPhongKsModel>(ks.DanhSachLoaiPhong)
                : new List<LoaiPhongKsModel>();

            LoaiPhongKsModel? matched = null;
            if (!string.IsNullOrWhiteSpace(preferredLoaiPhong))
            {
                matched = rooms.FirstOrDefault(r => string.Equals(r.TenLoaiPhong, preferredLoaiPhong.Trim(), StringComparison.OrdinalIgnoreCase));
                if (matched == null && ks != null)
                {
                    matched = new LoaiPhongKsModel
                    {
                        MaKS = ks.MaKS,
                        TenLoaiPhong = preferredLoaiPhong.Trim(),
                        GiaDem = fallbackGia ?? ks.GiaPhongDoi,
                        ThuTu = rooms.Count + 1
                    };
                    rooms.Add(matched);
                }
            }

            cboLoaiPhong.ItemsSource = null;
            cboLoaiPhong.ItemsSource = rooms;
            cboLoaiPhong.DisplayMemberPath = "DisplayCombo";

            if (matched != null)
            {
                cboLoaiPhong.SelectedItem = matched;
            }
            else if (rooms.Count > 0)
            {
                cboLoaiPhong.SelectedIndex = 0;
            }
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm();

            cboKhachSan.SelectionChanged += (s, e) =>
            {
                if (_isFillingForm) return;
                LoadLoaiPhongTheoKhachSan(cboKhachSan.SelectedItem as KhachSanModel);
                CapNhatDonGiaTuLoaiPhong();
            };
            cboLoaiPhong.SelectionChanged += (s, e) =>
            {
                if (_isFillingForm) return;
                CapNhatDonGiaTuLoaiPhong();
            };
            txtSoPhong.TextChanged += (s, e) => TinhChiPhi();
            txtSoDem.TextChanged += (s, e) => TinhChiPhi();
            txtDonGia.TextChanged += (s, e) => TinhChiPhi();

            dpNgayNhan.SelectedDateChanged += (s, e) => CapNhatSoDemTheoNgay();
            dpNgayTra.SelectedDateChanged += (s, e) => CapNhatSoDemTheoNgay();

            cboDangKyTour.SelectionChanged += (s, e) =>
            {
                if (_isFillingForm) return;
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    dpNgayNhan.SelectedDate = dk.NgayKhoiHanh;
                    dpNgayTra.SelectedDate = dk.NgayKetThuc.Date > dk.NgayKhoiHanh.Date ? dk.NgayKetThuc : dk.NgayKhoiHanh.AddDays(1);
                    txtSoPhong.Text = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 2.0)).ToString();
                }
            };

            dgvDatPhong.SelectionChanged += (s, e) =>
            {
                if (dgvDatPhong.SelectedItem is DatPhongKsModel dp)
                {
                    _isFillingForm = true;
                    try
                    {
                        _selectedDP = dp;
                        txtMaDatPhong.Text = dp.MaDatPhong;
                        txtMaDatPhong.IsReadOnly = true;
                        var dk = _danhSachDangKy.FirstOrDefault(x => x.MaDK == dp.MaDK);
                        if (dk != null) cboDangKyTour.SelectedItem = dk;
                        var ks = _danhSachKhachSan.FirstOrDefault(x => x.MaKS == dp.MaKS);
                        if (ks != null)
                        {
                            cboKhachSan.SelectedItem = ks;
                            LoadLoaiPhongTheoKhachSan(ks, dp.LoaiPhong, dp.DonGia);
                        }
                        txtSoPhong.Text = dp.SoLuongPhong.ToString();
                        txtSoDem.Text = dp.SoDem.ToString();
                        dpNgayNhan.SelectedDate = dp.NgayNhan;
                        dpNgayTra.SelectedDate = dp.NgayTra;
                        txtDonGia.Text = dp.DonGia.ToString("#,##0");
                        txtTongChiPhi.Text = dp.TongChiPhi.ToString("#,##0") + " đ";
                        cboTrangThai.SelectedItem = dp.TrangThaiDisplay;
                        lblModeHint.Text = $"Chế độ: Đang chọn [{dp.MaDatPhong}] - Thay đổi trạng thái hoặc thông tin rồi bấm Cập nhật";
                    }
                    finally
                    {
                        _isFillingForm = false;
                    }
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
            string? selectedMaKS = (cboKhachSan.SelectedItem as KhachSanModel)?.MaKS;
            string? selectedLoaiPhong = (cboLoaiPhong.SelectedItem as LoaiPhongKsModel)?.TenLoaiPhong;

            _isFillingForm = true;
            try
            {
                _danhSachKhachSan.Clear();
                _danhSachKhachSan.AddRange(_dbService.GetAllKhachSan());
                cboKhachSan.ItemsSource = null;
                cboKhachSan.ItemsSource = _danhSachKhachSan;
                cboKhachSan.DisplayMemberPath = "DisplayCombo";
                var matchKs = _danhSachKhachSan.FirstOrDefault(x => x.MaKS == selectedMaKS) ?? _danhSachKhachSan.FirstOrDefault();
                if (matchKs != null)
                {
                    cboKhachSan.SelectedItem = matchKs;
                    LoadLoaiPhongTheoKhachSan(matchKs, selectedLoaiPhong, _selectedDP?.DonGia);
                }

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

                _danhSachDatPhong.Clear();
                _danhSachDatPhong.AddRange(_dbService.GetAllDatPhongKs());
                dgvDatPhong.ItemsSource = null;
                dgvDatPhong.ItemsSource = _danhSachDatPhong;
            }
            finally
            {
                _isFillingForm = false;
            }

            if (_selectedDP != null && !_danhSachDatPhong.Any(x => x.MaDatPhong == _selectedDP.MaDatPhong))
            {
                ResetForm();
            }
        }

        private void CapNhatSoDemTheoNgay()
        {
            if (_isFillingForm) return;
            if (dpNgayNhan.SelectedDate.HasValue && dpNgayTra.SelectedDate.HasValue)
            {
                int days = (dpNgayTra.SelectedDate.Value.Date - dpNgayNhan.SelectedDate.Value.Date).Days;
                if (days > 0)
                {
                    txtSoDem.Text = days.ToString();
                }
            }
        }

        private void CapNhatDonGiaTuLoaiPhong()
        {
            if (cboLoaiPhong.SelectedItem is LoaiPhongKsModel room)
            {
                txtDonGia.Text = room.GiaDem.ToString("#,##0");
            }
            else if (cboKhachSan.SelectedItem is KhachSanModel ks)
            {
                txtDonGia.Text = ks.GiaPhongDoi.ToString("#,##0");
            }
            TinhChiPhi();
        }

        private void TinhChiPhi()
        {
            string rawGia = txtDonGia.Text.Replace(",", "").Replace(".", "").Trim();
            decimal.TryParse(rawGia, out decimal gia);
            int.TryParse(txtSoPhong.Text.Trim(), out int phong);
            int.TryParse(txtSoDem.Text.Trim(), out int dem);

            if (phong > 0 && dem > 0 && gia >= 0)
            {
                decimal tong = phong * dem * gia;
                txtTongChiPhi.Text = tong.ToString("#,##0") + " đ";
            }
            else
            {
                txtTongChiPhi.Text = "0 đ";
            }
        }

        private void ResetForm()
        {
            _isFillingForm = true;
            try
            {
                _selectedDP = null;
                dgvDatPhong.UnselectAll();
                txtMaDatPhong.IsReadOnly = false;
                txtMaDatPhong.Text = GenerateNewMaDP();
                if (_danhSachDangKy.Count > 0) cboDangKyTour.SelectedIndex = 0;
                if (_danhSachKhachSan.Count > 0)
                {
                    cboKhachSan.SelectedIndex = 0;
                    LoadLoaiPhongTheoKhachSan(_danhSachKhachSan[0]);
                }
                cboTrangThai.SelectedIndex = 0;
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    dpNgayNhan.SelectedDate = dk.NgayKhoiHanh;
                    DateTime tra = dk.NgayKetThuc.Date > dk.NgayKhoiHanh.Date ? dk.NgayKetThuc : dk.NgayKhoiHanh.AddDays(1);
                    dpNgayTra.SelectedDate = tra;
                    int days = (tra.Date - dk.NgayKhoiHanh.Date).Days;
                    txtSoDem.Text = Math.Max(1, days).ToString();
                    txtSoPhong.Text = Math.Max(1, (int)Math.Ceiling(dk.SoLuongKhach / 2.0)).ToString();
                }
                else
                {
                    txtSoDem.Text = "1";
                    txtSoPhong.Text = "2";
                }
            }
            finally
            {
                _isFillingForm = false;
            }

            CapNhatDonGiaTuLoaiPhong();
            lblModeHint.Text = "Tự động tính chi phí lưu trú = Số phòng × Số đêm × Đơn giá";
        }

        private string GenerateNewMaDP()
        {
            int maxId = 0;
            foreach (var dp in _danhSachDatPhong)
            {
                string digits = new string(dp.MaDatPhong.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int val) && val > maxId) maxId = val;
            }
            return $"DP{(maxId > 0 ? maxId + 1 : 1):D3}";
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

        private void ShowToast(string msg, bool isError)
        {
            _toastTimer?.Stop();
            toastMessage.Text = msg;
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

            var slide = new DoubleAnimation(-25, 0, TimeSpan.FromMilliseconds(220));
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            toastTransform.BeginAnimation(TranslateTransform.YProperty, slide);
            pnlToast.BeginAnimation(OpacityProperty, fade);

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

        private bool ValidateBookingInputs(out DangKyTourModel dk, out KhachSanModel ks, out int phong, out int dem, out DateTime ngayNhan, out DateTime ngayTra, out decimal donGia, bool isUpdate = false)
        {
            dk = null!; ks = null!; phong = 0; dem = 0; ngayNhan = DateTime.Today; ngayTra = DateTime.Today; donGia = 0;

            if (string.IsNullOrWhiteSpace(txtMaDatPhong.Text))
            {
                TriggerShake();
                ShowToast("Vui lòng nhập mã đặt phòng!", isError: true);
                return false;
            }

            if (cboDangKyTour.SelectedItem is not DangKyTourModel selectedDk || cboKhachSan.SelectedItem is not KhachSanModel selectedKs)
            {
                TriggerShake();
                ShowToast("Vui lòng chọn đoàn tour và khách sạn đối tác!", isError: true);
                return false;
            }

            if (!int.TryParse(txtSoPhong.Text.Trim(), out phong) || phong <= 0)
            {
                TriggerShake();
                ShowToast("Số lượng phòng phải là số nguyên dương!", isError: true);
                return false;
            }

            if (!int.TryParse(txtSoDem.Text.Trim(), out dem) || dem <= 0)
            {
                TriggerShake();
                ShowToast("Số đêm lưu trú phải là số nguyên dương!", isError: true);
                return false;
            }

            if (!ValidationHelper.ValidateDateRange(
                    dpNgayNhan.SelectedDate,
                    dpNgayTra.SelectedDate,
                    "ngày nhận phòng",
                    "ngày trả phòng",
                    isUpdate ? _selectedDP?.NgayNhan : null,
                    isUpdate ? _selectedDP?.NgayTra : null,
                    out string dateErr,
                    out bool focusEndDate))
            {
                TriggerShake();
                ShowToast(dateErr, isError: true);
                if (focusEndDate) dpNgayTra.Focus(); else dpNgayNhan.Focus();
                return false;
            }

            ngayNhan = dpNgayNhan.SelectedDate!.Value;
            ngayTra = dpNgayTra.SelectedDate!.Value;

            if (ngayTra.Date <= ngayNhan.Date)
            {
                TriggerShake();
                ShowToast("Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm!", isError: true);
                dpNgayTra.Focus();
                return false;
            }

            int actualNights = (ngayTra.Date - ngayNhan.Date).Days;
            if (dem != actualNights)
            {
                TriggerShake();
                ShowToast($"Số đêm lưu trú ({dem}) phải khớp với khoảng Ngày nhận → Ngày trả ({actualNights} đêm)!", isError: true);
                txtSoDem.Text = actualNights.ToString();
                txtSoDem.Focus();
                return false;
            }

            string stChon = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận";
            if (selectedDk.TrangThaiDisplay == "Đã hủy" && stChon != "Đã hủy")
            {
                TriggerShake();
                ShowToast($"Đoàn [{selectedDk.MaDK}] đã ở trạng thái 'Đã hủy', không thể xác nhận đặt phòng mới!", isError: true);
                return false;
            }

            if (!isUpdate && (ngayNhan.Date < selectedDk.NgayKhoiHanh.Date || ngayTra.Date > selectedDk.NgayKetThuc.Date))
            {
                TriggerShake();
                ShowToast($"Ngày lưu trú ({ngayNhan:dd/MM/yyyy} → {ngayTra:dd/MM/yyyy}) phải nằm trong lịch Tour của đoàn ({selectedDk.NgayKhoiHanhFormatted} – {selectedDk.NgayKetThucFormatted})!", isError: true);
                dpNgayNhan.Focus();
                return false;
            }

            dk = selectedDk;
            ks = selectedKs;
            string rawGia = txtDonGia.Text.Replace(",", "").Replace(".", "").Trim();
            if (!decimal.TryParse(rawGia, out donGia) || donGia < 0)
            {
                TriggerShake();
                ShowToast("Đơn giá phòng/đêm phải là số không âm hợp lệ!", isError: true);
                txtDonGia.Focus();
                return false;
            }
            return true;
        }

        private void RefreshGrid()
        {
            dgvDatPhong.ItemsSource = null;
            dgvDatPhong.ItemsSource = _danhSachDatPhong;
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDP != null)
            {
                ResetForm();
                ShowToast("Đã chuyển sang chế độ Thêm mới phiếu đặt phòng!", isError: false);
                return;
            }

            if (!ValidateBookingInputs(out var dk, out var ks, out int phong, out int dem, out var ngayNhan, out var ngayTra, out decimal donGia, isUpdate: false))
                return;

            string maDP = txtMaDatPhong.Text.Trim();
            if (_danhSachDatPhong.Any(x => x.MaDatPhong.Equals(maDP, StringComparison.OrdinalIgnoreCase)))
            {
                TriggerShake();
                ShowToast($"Mã đặt phòng [{maDP}] đã tồn tại! Hãy bấm 'Cập nhật' để sửa hoặc 'Làm mới' để tạo mã mới.", isError: true);
                return;
            }

            var dp = new DatPhongKsModel
            {
                MaDatPhong = maDP,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaKS = ks.MaKS,
                TenKS = ks.TenKS,
                LoaiPhong = (cboLoaiPhong.SelectedItem as LoaiPhongKsModel)?.TenLoaiPhong ?? "Standard",
                SoLuongPhong = phong,
                SoDem = dem,
                NgayNhan = ngayNhan,
                NgayTra = ngayTra,
                DonGia = donGia,
                TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận"
            };

            var (ok, msg) = _dbService.AddDatPhongKs(dp);
            if (ok)
            {
                _danhSachDatPhong.Insert(0, dp);
                RefreshGrid();
                ResetForm();
                ShowToast($"Đặt {phong} phòng tại [{ks.TenKS}] cho đoàn [{dk.TenDoan}] thành công!", isError: false);
            }
            else
            {
                TriggerShake();
                ShowToast($"Lỗi đặt phòng: {msg}", isError: true);
            }
        }

        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDP == null)
            {
                TriggerShake();
                ShowToast("Vui lòng chọn 1 dòng đặt phòng trên bảng để cập nhật trạng thái hoặc thông tin!", isError: true);
                return;
            }

            if (!ValidateBookingInputs(out var dk, out var ks, out int phong, out int dem, out var ngayNhan, out var ngayTra, out decimal donGia, isUpdate: true))
                return;

            string trangThaiMoi = cboTrangThai.SelectedItem?.ToString() ?? "Đã xác nhận";
            var updated = new DatPhongKsModel
            {
                MaDatPhong = _selectedDP.MaDatPhong,
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaKS = ks.MaKS,
                TenKS = ks.TenKS,
                LoaiPhong = (cboLoaiPhong.SelectedItem as LoaiPhongKsModel)?.TenLoaiPhong ?? "Standard",
                SoLuongPhong = phong,
                SoDem = dem,
                NgayNhan = ngayNhan,
                NgayTra = ngayTra,
                DonGia = donGia,
                TrangThai = trangThaiMoi
            };

            var (ok, msg) = _dbService.UpdateDatPhongKs(updated);
            if (ok)
            {
                _selectedDP.MaDK = updated.MaDK;
                _selectedDP.TenDoan = updated.TenDoan;
                _selectedDP.MaKS = updated.MaKS;
                _selectedDP.TenKS = updated.TenKS;
                _selectedDP.LoaiPhong = updated.LoaiPhong;
                _selectedDP.SoLuongPhong = updated.SoLuongPhong;
                _selectedDP.SoDem = updated.SoDem;
                _selectedDP.NgayNhan = updated.NgayNhan;
                _selectedDP.NgayTra = updated.NgayTra;
                _selectedDP.DonGia = updated.DonGia;
                _selectedDP.TrangThai = updated.TrangThai;

                RefreshGrid();
                ResetForm();
                ShowToast($"Đã cập nhật đặt phòng [{updated.MaDatPhong}] (Trạng thái: {updated.TrangThaiDisplay})!", isError: false);
            }
            else
            {
                TriggerShake();
                ShowToast($"Lỗi cập nhật đặt phòng: {msg}", isError: true);
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDP == null)
            {
                TriggerShake();
                ShowToast("Vui lòng chọn bản ghi đặt phòng cần xóa!", isError: true);
                return;
            }

            if (MessageBox.Show($"Xác nhận xóa vĩnh viễn đặt phòng [{_selectedDP.MaDatPhong}]?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                if (_dbService.DeleteDatPhongKs(_selectedDP.MaDatPhong))
                {
                    _danhSachDatPhong.Remove(_selectedDP);
                    RefreshGrid();
                    ResetForm();
                    ShowToast("Đã xóa bản ghi đặt phòng thành công!", isError: false);
                }
                else
                {
                    TriggerShake();
                    ShowToast("Không thể xóa bản ghi đặt phòng trong CSDL!", isError: true);
                }
            }
        }
    }
}
