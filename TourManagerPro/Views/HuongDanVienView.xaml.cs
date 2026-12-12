using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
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
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private DispatcherTimer? _toastTimer;
        private bool _isInitialized = false;

        public HuongDanVienView()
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
            cboVaiTro.ItemsSource = new[] { "Trưởng đoàn", "Thuyết minh viên" };
            cboVaiTro.SelectedIndex = 0;
            dpNgayBatDau.SelectedDate = DateTime.Today.AddDays(2);
            dpNgayKetThuc.SelectedDate = DateTime.Today.AddDays(3);
        }

        private void LoadData()
        {
            _danhSachHdv.Clear();
            _danhSachHdv.AddRange(_dbService.GetAllHuongDanVien());
            cboHDV.ItemsSource = _danhSachHdv;
            cboHDV.DisplayMemberPath = "HoTen";
            if (_danhSachHdv.Count > 0) cboHDV.SelectedIndex = 0;

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour());
            cboDangKyTour.ItemsSource = _danhSachDangKy;
            cboDangKyTour.DisplayMemberPath = "TenDoan";
            if (_danhSachDangKy.Count > 0) cboDangKyTour.SelectedIndex = 0;

            _danhSachPhanCong.Clear();
            _danhSachPhanCong.AddRange(_dbService.GetAllPhanCongHdv());
            dgvPhanCong.ItemsSource = null;
            dgvPhanCong.ItemsSource = _danhSachPhanCong;
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm();

            cboHDV.SelectionChanged += (s, e) => TinhThuLao();
            dpNgayBatDau.SelectedDateChanged += (s, e) => TinhThuLao();
            dpNgayKetThuc.SelectedDateChanged += (s, e) => TinhThuLao();

            cboDangKyTour.SelectionChanged += (s, e) =>
            {
                if (cboDangKyTour.SelectedItem is DangKyTourModel dk)
                {
                    dpNgayBatDau.SelectedDate = dk.NgayKhoiHanh;
                    dpNgayKetThuc.SelectedDate = dk.NgayKetThuc;
                }
            };

            dgvPhanCong.SelectionChanged += (s, e) =>
            {
                if (dgvPhanCong.SelectedItem is PhanCongHdvModel pc)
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
                }
            };

            Loaded += (s, e) =>
            {
                if (VisualTreeHelper.GetChildrenCount(dgvPhanCong) > 0 &&
                    VisualTreeHelper.GetChild(dgvPhanCong, 0) is Decorator border &&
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
            string? selectedMaHdv = (cboHDV.SelectedItem as HuongDanVienModel)?.MaHDV;

            _danhSachHdv.Clear();
            _danhSachHdv.AddRange(_dbService.GetAllHuongDanVien());
            cboHDV.ItemsSource = null;
            cboHDV.ItemsSource = _danhSachHdv;
            cboHDV.DisplayMemberPath = "HoTen";
            var matchHdv = _danhSachHdv.FirstOrDefault(x => x.MaHDV == selectedMaHdv) ?? _danhSachHdv.FirstOrDefault();
            if (matchHdv != null) cboHDV.SelectedItem = matchHdv;

            _danhSachDangKy.Clear();
            _danhSachDangKy.AddRange(_dbService.GetAllDangKyTour());
            cboDangKyTour.ItemsSource = null;
            cboDangKyTour.ItemsSource = _danhSachDangKy;
            cboDangKyTour.DisplayMemberPath = "TenDoan";
            var matchDk = _danhSachDangKy.FirstOrDefault(x => x.MaDK == selectedMaDK) ?? _danhSachDangKy.FirstOrDefault();
            if (matchDk != null) cboDangKyTour.SelectedItem = matchDk;

            _danhSachPhanCong.Clear();
            _danhSachPhanCong.AddRange(_dbService.GetAllPhanCongHdv());
            dgvPhanCong.ItemsSource = null;
            dgvPhanCong.ItemsSource = _danhSachPhanCong;

            if (_selectedPC != null && !_danhSachPhanCong.Any(x => x.MaPhanCong == _selectedPC.MaPhanCong))
            {
                ResetForm();
            }
        }

        private void TinhThuLao()
        {
            if (cboHDV.SelectedItem is HuongDanVienModel hdv && dpNgayBatDau.SelectedDate.HasValue && dpNgayKetThuc.SelectedDate.HasValue)
            {
                int soNgay = (int)(dpNgayKetThuc.SelectedDate.Value - dpNgayBatDau.SelectedDate.Value).TotalDays + 1;
                if (soNgay <= 0) soNgay = 1;
                decimal thuLao = hdv.ThuLaoNgay * soNgay;
                txtThuLao.Text = thuLao.ToString("#,##0");
            }
        }

        private void ResetForm()
        {
            _selectedPC = null;
            dgvPhanCong.UnselectAll();
            txtMaPhanCong.IsReadOnly = false;
            txtMaPhanCong.Text = $"PC{_danhSachPhanCong.Count + 1:D3}";
            if (_danhSachDangKy.Count > 0) cboDangKyTour.SelectedIndex = 0;
            if (_danhSachHdv.Count > 0) cboHDV.SelectedIndex = 0;
            txtGhiChu.Clear();
            TinhThuLao();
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

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMaPhanCong.Text))
            {
                TriggerShake();
                ShowToast("Vui lòng nhập mã phân công!", isError: true);
                return;
            }

            if (cboDangKyTour.SelectedItem is not DangKyTourModel dk || cboHDV.SelectedItem is not HuongDanVienModel hdv)
            {
                TriggerShake();
                ShowToast("Vui lòng chọn đoàn tour và hướng dẫn viên!", isError: true);
                return;
            }

            if (dpNgayBatDau.SelectedDate == null || dpNgayKetThuc.SelectedDate == null || dpNgayKetThuc.SelectedDate < dpNgayBatDau.SelectedDate)
            {
                TriggerShake();
                ShowToast("Ngày kết thúc phân công phải lớn hơn hoặc bằng ngày bắt đầu!", isError: true);
                return;
            }

            string raw = txtThuLao.Text.Replace(",", "").Replace(".", "").Trim();
            decimal.TryParse(raw, out decimal thuLao);

            var pc = new PhanCongHdvModel
            {
                MaPhanCong = txtMaPhanCong.Text.Trim(),
                MaDK = dk.MaDK,
                TenDoan = dk.TenDoan,
                MaHDV = hdv.MaHDV,
                TenHDV = hdv.HoTen,
                NgayBatDau = dpNgayBatDau.SelectedDate.Value,
                NgayKetThuc = dpNgayKetThuc.SelectedDate.Value,
                VaiTro = cboVaiTro.SelectedItem?.ToString() ?? "Trưởng đoàn",
                ThuLaoDuKien = thuLao,
                GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text.Trim()) ? "không có" : txtGhiChu.Text.Trim()
            };

            var (ok, msg) = _dbService.AddPhanCongHdv(pc);
            if (ok)
            {
                _danhSachPhanCong.Insert(0, pc);
                dgvPhanCong.ItemsSource = null;
                dgvPhanCong.ItemsSource = _danhSachPhanCong;
                ResetForm();
                ShowToast($"Phân công HDV [{hdv.HoTen}] dẫn đoàn [{dk.TenDoan}] thành công!", isError: false);
            }
            else
            {
                TriggerShake();
                ShowToast($"LỖI PHÂN CÔNG: {msg}", isError: true);
            }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedPC == null)
            {
                TriggerShake();
                ShowToast("Vui lòng chọn bản ghi phân công cần xóa trên bảng!", isError: true);
                return;
            }

            if (MessageBox.Show($"Xác nhận xóa phân công [{_selectedPC.MaPhanCong}]?", "Xác nhận", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                if (!_dbService.DeletePhanCongHdv(_selectedPC.MaPhanCong))
                {
                    TriggerShake();
                    ShowToast("Không thể xóa phân công trong CSDL SQL Server!", isError: true);
                    return;
                }
                _danhSachPhanCong.Remove(_selectedPC);
                dgvPhanCong.ItemsSource = null;
                dgvPhanCong.ItemsSource = _danhSachPhanCong;
                ResetForm();
                ShowToast("Đã xóa phân công thành công!", isError: false);
            }
        }
    }
}
