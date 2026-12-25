using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using TourManagerPro.Models;
using TourManagerPro.Services;
using TourManagerPro.Views;

namespace TourManagerPro
{
    public partial class MainWindow : Window
    {
        private sealed record GlobalSearchItem(string Category, string TargetKey, string Title, string Subtitle, string BadgeBg, string BadgeFg);
        private const string GlobalSearchPlaceholder = "Tìm kiếm nhanh tour, khách...";
        private bool _isSidebarCollapsed = false;
        private string? _lastBackupFilePath;
        private readonly Dictionary<string, UserControl> _viewCache = new();
        private readonly DatabaseService _dbService = DatabaseService.Instance;

        public bool IsLogoutRequested { get; private set; } = false;

        public MainWindow()
        {
            InitializeComponent();
            ApplyCurrentUserSession();
            ApplyRolePermissions();
            RegisterEvents();

            // Mở đầu vào màn hình Dashboard Tổng quan điều hành
            NavigateTo("Dashboard", "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new DashboardView());
        }

        private void ApplyCurrentUserSession()
        {
            var user = UserSession.CurrentUser ?? new TaiKhoanModel
            {
                TenDangNhap = "admin",
                HoTen = "Admin Điều Hành",
                Email = "admin@baclieutour.vn",
                SoDienThoai = "0912.000.111",
                VaiTro = "Admin"
            };

            lblAvatarInitials.Text = user.Initials;
            lblUserFullName.Text = user.HoTen;
            lblUserRole.Text = user.VaiTroDisplay;
            badgeUserRole.Background = CreateBrush(user.VaiTroBgColor);
            lblUserEmail.Text = user.EmailDisplay;

            lblProfileAvatar.Text = user.Initials;
            lblProfileHoTen.Text = user.HoTen;
            lblProfileRole.Text = user.VaiTroDisplay;
            badgeProfileRole.Background = CreateBrush(user.VaiTroBgColor);
            lblProfileUsername.Text = $"@{user.TenDangNhap}";
            lblProfileEmail.Text = user.EmailDisplay;
            lblProfilePhone.Text = string.IsNullOrWhiteSpace(user.SoDienThoai) ? "Chưa cập nhật" : user.SoDienThoai;
        }

        private void ApplyRolePermissions()
        {
            string role = UserSession.CurrentUser?.VaiTro ?? "Admin";

            bool allowDangKyKhach = role is "Admin" or "NhanVien" or "KeToan";
            bool allowQuanLyTour = role is "Admin" or "NhanVien";
            bool allowChiTietTour = role is "Admin" or "NhanVien" or "HuongDanVien";
            bool allowHdv = role is "Admin" or "NhanVien" or "HuongDanVien";
            bool allowKsNh = role is "Admin" or "NhanVien";
            bool allowThangCanh = role is "Admin" or "NhanVien" or "HuongDanVien";
            bool allowBaoCao = role is "Admin" or "KeToan";

            btnMenuDangKyKhach.Visibility = allowDangKyKhach ? Visibility.Visible : Visibility.Collapsed;
            btnMenuTour.Visibility = allowQuanLyTour ? Visibility.Visible : Visibility.Collapsed;
            btnMenuChiTietTour.Visibility = allowChiTietTour ? Visibility.Visible : Visibility.Collapsed;
            btnMenuHDV.Visibility = allowHdv ? Visibility.Visible : Visibility.Collapsed;
            btnMenuKhachSan.Visibility = allowKsNh ? Visibility.Visible : Visibility.Collapsed;
            btnMenuNhaHang.Visibility = allowKsNh ? Visibility.Visible : Visibility.Collapsed;
            btnMenuThangCanh.Visibility = allowThangCanh ? Visibility.Visible : Visibility.Collapsed;
            btnMenuBaoCao.Visibility = allowBaoCao ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RegisterEvents()
        {
            // Toggle Sidebar Collapse / Expand
            btnToggleSidebar.Click += (s, e) => ToggleSidebar();

            // 1. Dashboard
            btnMenuDashboard.Click += (s, e) =>
                NavigateTo("Dashboard", "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new DashboardView());

            // 2. Nhận đăng ký tour của khách (Cá nhân / Đoàn)
            btnMenuDangKyKhach.Click += (s, e) =>
                NavigateTo("BookingTour", "TIẾP NHẬN ĐĂNG KÝ TOUR CỦA KHÁCH HÀNG (CÁ NHÂN / ĐOÀN)", "Nghiệp vụ > Đăng ký tour & khách", () => new BookingTourView());

            // 3. Quản lý các Tour du lịch
            btnMenuTour.Click += (s, e) =>
                NavigateTo("TourRegistration", "QUẢN LÝ CÁC TOUR DU LỊCH", "Hệ thống > Quản lý các Tour du lịch", () => new TourRegistrationView());

            // 3b. Chi Tiết Tour (Gói dịch vụ, Chiết tính giá vé & Brochure PDF)
            btnMenuChiTietTour.Click += (s, e) =>
                NavigateTo("TourDetail", "CHI TIẾT GÓI TOUR & CHIẾT TÍNH GIÁ VÉ", "Hệ thống > Chi Tiết Tour", () => new TourDetailView());

            // 4. Phân công hướng dẫn viên du lịch (Kèm trigger chống trùng lịch)
            btnMenuHDV.Click += (s, e) =>
                NavigateTo("HDV", "HƯỚNG DẪN VIÊN & PHÂN CÔNG DẪN ĐOÀN THỰC ĐỊA", "Nghiệp vụ > Phân công hướng dẫn viên", () => new HuongDanVienView());

            // 5. Đặt phòng khách sạn
            btnMenuKhachSan.Click += (s, e) =>
                NavigateTo("KhachSan", "ĐẶT PHÒNG KHÁCH SẠN VÀ KHU NGHỈ DƯỠNG BẠC LIÊU", "Dịch vụ liên kết > Khách sạn & Lưu trú", () => new KhachSanView());

            // 6. Đặt bàn nhà hàng
            btnMenuNhaHang.Click += (s, e) =>
                NavigateTo("NhaHang", "ĐẶT BÀN & ẨM THỰC ĐẶC SẢN BẠC LIÊU", "Dịch vụ liên kết > Nhà hàng ẩm thực", () => new NhaHangView());

            // 7. Tham quan các di tích thắng cảnh & lộ trình
            btnMenuThangCanh.Click += (s, e) =>
                NavigateTo("ThangCanh", "LỘ TRÌNH THAM QUAN THẮNG CẢNH & DI TÍCH BẠC LIÊU", "Khám phá > Danh lam thắng cảnh", () => new ThangCanhView());

            // 8. Lập báo biểu doanh thu & lợi nhuận gộp
            btnMenuBaoCao.Click += (s, e) =>
                NavigateTo("BaoCao", "BÁO BIỂU THỐNG KÊ DOANH THU & PHÂN TÍCH LỢI NHUẬN GỘP", "Báo cáo thống kê > Doanh thu & Lợi nhuận", () => new BaoCaoView());

            // Global Quick Search (liên kết xuyên các phân hệ được phân quyền)
            txtGlobalSearch.GotFocus += (s, e) =>
            {
                if (txtGlobalSearch.Text == GlobalSearchPlaceholder)
                {
                    txtGlobalSearch.Text = "";
                }
            };
            txtGlobalSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtGlobalSearch.Text))
                {
                    txtGlobalSearch.Text = GlobalSearchPlaceholder;
                }
            };
            txtGlobalSearch.TextChanged += (s, e) => RunGlobalSearch();
            txtGlobalSearch.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    popupGlobalSearch.IsOpen = false;
                }
                else if (e.Key == Key.Enter && lstGlobalSearchResults.Items.Count > 0)
                {
                    if (lstGlobalSearchResults.Items[0] is GlobalSearchItem first)
                    {
                        NavigateFromGlobalSearch(first);
                    }
                }
            };
            lstGlobalSearchResults.SelectionChanged += (s, e) =>
            {
                if (lstGlobalSearchResults.SelectedItem is GlobalSearchItem item)
                {
                    NavigateFromGlobalSearch(item);
                }
            };

            // Profile & Change Password Modal
            btnUserProfile.Click += (s, e) => OpenProfileModal();
            btnCloseProfileModal.Click += (s, e) => pnlProfileModal.Visibility = Visibility.Collapsed;
            pnlProfileModal.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == pnlProfileModal)
                    pnlProfileModal.Visibility = Visibility.Collapsed;
            };
            btnSaveNewPassword.Click += BtnSaveNewPassword_Click;
            btnModalLogout.Click += (s, e) => PerformLogout();

            // Logout Event
            btnDangXuat.Click += (s, e) => PerformLogout();

            // Settings Modal (Backup CSDL & Giao diện Sáng / Tối)
            btnSettings.Click += (s, e) => OpenSettingsModal();
            btnCloseSettingsTop.Click += (s, e) => pnlSettingsModal.Visibility = Visibility.Collapsed;
            btnCloseSettingsModal.Click += (s, e) => pnlSettingsModal.Visibility = Visibility.Collapsed;
            pnlSettingsModal.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == pnlSettingsModal)
                    pnlSettingsModal.Visibility = Visibility.Collapsed;
            };
            btnThemeLight.Click += (s, e) =>
            {
                ThemeManager.ApplyTheme(isDark: false, savePreference: true);
                UpdateThemeToggleVisuals();
            };
            btnThemeDark.Click += (s, e) =>
            {
                ThemeManager.ApplyTheme(isDark: true, savePreference: true);
                UpdateThemeToggleVisuals();
            };
            btnBackupDatabase.Click += BtnBackupDatabase_Click;
            btnOpenBackupFolder.Click += BtnOpenBackupFolder_Click;
        }

        private void OpenSettingsModal()
        {
            UpdateThemeToggleVisuals();
            pnlBackupStatus.Visibility = Visibility.Collapsed;
            btnOpenBackupFolder.Visibility = Visibility.Collapsed;
            pnlSettingsModal.Visibility = Visibility.Visible;
        }

        private void UpdateThemeToggleVisuals()
        {
            bool isDark = ThemeManager.IsDarkMode;
            lblCurrentThemeTag.Text = isDark ? "Đang dùng: Chế độ Tối" : "Đang dùng: Chế độ Sáng";

            var activeBg = CreateBrush(isDark ? "#1E293B" : "#FFFFFF");
            var activeBorder = CreateBrush(isDark ? "#38BDF8" : "#0EA5E9");
            var activeFg = CreateBrush(isDark ? "#F8FAFC" : "#0F172A");
            var inactiveFg = CreateBrush(isDark ? "#94A3B8" : "#64748B");

            if (isDark)
            {
                btnThemeDark.Background = activeBg;
                btnThemeDark.BorderBrush = activeBorder;
                btnThemeDark.BorderThickness = new Thickness(1.2);
                btnThemeDark.Foreground = activeFg;

                btnThemeLight.Background = Brushes.Transparent;
                btnThemeLight.BorderBrush = Brushes.Transparent;
                btnThemeLight.BorderThickness = new Thickness(0);
                btnThemeLight.Foreground = inactiveFg;
            }
            else
            {
                btnThemeLight.Background = activeBg;
                btnThemeLight.BorderBrush = activeBorder;
                btnThemeLight.BorderThickness = new Thickness(1.2);
                btnThemeLight.Foreground = activeFg;

                btnThemeDark.Background = Brushes.Transparent;
                btnThemeDark.BorderBrush = Brushes.Transparent;
                btnThemeDark.BorderThickness = new Thickness(0);
                btnThemeDark.Foreground = inactiveFg;
            }
        }

        private void BtnBackupDatabase_Click(object sender, RoutedEventArgs e)
        {
            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "BackupTourBacLieu");

            try
            {
                Directory.CreateDirectory(defaultDir);
            }
            catch
            {
                defaultDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }

            var dlg = new SaveFileDialog
            {
                Title = "Chọn vị trí lưu bản sao lưu CSDL QL_TOUR_BAC_LIEU",
                InitialDirectory = defaultDir,
                FileName = $"QL_TOUR_BAC_LIEU_{DateTime.Now:yyyyMMdd_HHmmss}.sql",
                Filter = "Kịch bản SQL đầy đủ (*.sql)|*.sql|Bản sao lưu SQL Server (*.bak)|*.bak",
                DefaultExt = ".sql",
                AddExtension = true,
                OverwritePrompt = true
            };

            if (dlg.ShowDialog(this) != true)
                return;

            btnBackupDatabase.IsEnabled = false;
            try
            {
                var (success, message, savedPath) = _dbService.BackupDatabase(dlg.FileName);
                _lastBackupFilePath = success ? savedPath : null;
                ShowBackupStatus(
                    success ? $"{message}\nTệp: {Path.GetFileName(savedPath)}" : message,
                    isError: !success);
            }
            finally
            {
                btnBackupDatabase.IsEnabled = true;
            }
        }

        private void ShowBackupStatus(string message, bool isError)
        {
            lblBackupStatus.Text = message;
            if (isError)
            {
                pnlBackupStatus.Background = CreateBrush("#FEF2F2");
                pnlBackupStatus.BorderBrush = CreateBrush("#FCA5A5");
                lblBackupStatus.Foreground = CreateBrush("#991B1B");
                btnOpenBackupFolder.Visibility = Visibility.Collapsed;
            }
            else
            {
                pnlBackupStatus.Background = CreateBrush("#ECFDF5");
                pnlBackupStatus.BorderBrush = CreateBrush("#10B981");
                lblBackupStatus.Foreground = CreateBrush("#065F46");
                btnOpenBackupFolder.Visibility = string.IsNullOrEmpty(_lastBackupFilePath)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
            pnlBackupStatus.Visibility = Visibility.Visible;
        }

        private void BtnOpenBackupFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_lastBackupFilePath)) return;
            try
            {
                if (File.Exists(_lastBackupFilePath))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_lastBackupFilePath}\"")
                    {
                        UseShellExecute = true
                    });
                }
                else
                {
                    string? dir = Path.GetDirectoryName(_lastBackupFilePath);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"")
                        {
                            UseShellExecute = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                ShowBackupStatus($"Không thể mở thư mục: {ex.Message}", isError: true);
            }
        }

        private void OpenProfileModal()
        {
            pwdOldPass.Password = "";
            pwdNewPass.Password = "";
            pwdConfirmPass.Password = "";
            pnlProfileMsg.Visibility = Visibility.Collapsed;
            pnlProfileModal.Visibility = Visibility.Visible;
        }

        private void BtnSaveNewPassword_Click(object sender, RoutedEventArgs e)
        {
            var user = UserSession.CurrentUser;
            if (user == null)
            {
                ShowProfileMessage("Không xác định được phiên đăng nhập hiện tại!", isError: true);
                return;
            }

            string oldPass = pwdOldPass.Password;
            string newPass = pwdNewPass.Password;
            string confirmPass = pwdConfirmPass.Password;

            if (string.IsNullOrEmpty(oldPass) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confirmPass))
            {
                ShowProfileMessage("Vui lòng nhập đầy đủ Mật khẩu hiện tại, Mật khẩu mới và Xác nhận!", isError: true);
                return;
            }

            if (newPass.Length < 6)
            {
                ShowProfileMessage("Mật khẩu mới phải có ít nhất 6 ký tự!", isError: true);
                return;
            }

            if (newPass != confirmPass)
            {
                ShowProfileMessage("Mật khẩu xác nhận không khớp với mật khẩu mới!", isError: true);
                return;
            }

            var (success, message) = _dbService.ChangePassword(user.TenDangNhap, oldPass, newPass);
            if (success)
            {
                pwdOldPass.Password = "";
                pwdNewPass.Password = "";
                pwdConfirmPass.Password = "";
                ShowProfileMessage(message, isError: false);
            }
            else
            {
                ShowProfileMessage(message, isError: true);
            }
        }

        private void ShowProfileMessage(string message, bool isError)
        {
            lblProfileMsg.Text = message;
            if (isError)
            {
                pnlProfileMsg.Background = CreateBrush("#FEF2F2");
                pnlProfileMsg.BorderBrush = CreateBrush("#FCA5A5");
                lblProfileMsg.Foreground = CreateBrush("#991B1B");
            }
            else
            {
                pnlProfileMsg.Background = CreateBrush("#ECFDF5");
                pnlProfileMsg.BorderBrush = CreateBrush("#10B981");
                lblProfileMsg.Foreground = CreateBrush("#065F46");
            }
            pnlProfileMsg.Visibility = Visibility.Visible;
        }

        private void PerformLogout()
        {
            string hoTen = UserSession.CurrentUser?.HoTen ?? "tài khoản hiện tại";
            var result = MessageBox.Show(
                $"Bạn có muốn đăng xuất tài khoản '{hoTen}' để quay lại màn hình đăng nhập?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                IsLogoutRequested = true;
                Close();
            }
        }

        /// <summary>
        /// Hiệu ứng chuyển động mượt mà (Page Transition): Fade-in kết hợp Slide-up trong 0.25s
        /// </summary>
        private void NavigateTo(string viewKey, string screenTitle, string breadcrumb, Func<UserControl> viewFactory)
        {
            lblCurrentScreenTitle.Text = screenTitle;
            lblBreadcrumb.Text = breadcrumb;

            if (!_viewCache.TryGetValue(viewKey, out UserControl? targetView))
            {
                targetView = viewFactory();
                _viewCache[viewKey] = targetView;
            }
            else if (targetView is DashboardView cachedDash)
            {
                cachedDash.RefreshData();
            }

            ucMainContentPresenter.Content = targetView;

            // Thực thi Storyboard chuyển cảnh mượt mà 60fps
            var fadeAnimation = new DoubleAnimation(0.0, 1.0, TimeSpan.FromSeconds(0.25));
            var slideAnimation = new DoubleAnimation(18.0, 0.0, TimeSpan.FromSeconds(0.25))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            ucMainContentPresenter.BeginAnimation(OpacityProperty, fadeAnimation);
            ContentSlide.BeginAnimation(TranslateTransform.YProperty, slideAnimation);
        }

        /// <summary>
        /// Hiệu ứng thu gọn / mở rộng Sidebar từ 250px về 65px (CubicEase Animation)
        /// </summary>
        private void ToggleSidebar()
        {
            _isSidebarCollapsed = !_isSidebarCollapsed;

            double targetWidth = _isSidebarCollapsed ? 65 : 250;
            var widthAnimation = new DoubleAnimation(targetWidth, TimeSpan.FromSeconds(0.25))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };

            sidebarBorder.BeginAnimation(WidthProperty, widthAnimation);
            colSidebar.Width = new GridLength(targetWidth);

            // Ẩn / hiện chữ để không bị vỡ layout khi co hẹp 65px
            pnlBrandText.Visibility = _isSidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
            pnlUserInfo.Visibility = _isSidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;

            if (btnDangXuat.Template.FindName("txtLogout", btnDangXuat) is TextBlock txtLogout)
            {
                txtLogout.Visibility = _isSidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
            }

            // Khi Sidebar thu gọn về 65px, xếp nút Cài đặt xuống dưới nút Đăng xuất để không bị ép bề ngang
            if (_isSidebarCollapsed)
            {
                Grid.SetRow(btnSettings, 1);
                Grid.SetColumn(btnSettings, 0);
                btnSettings.Width = double.NaN;
                btnSettings.Margin = new Thickness(0, 8, 0, 0);
            }
            else
            {
                Grid.SetRow(btnSettings, 0);
                Grid.SetColumn(btnSettings, 1);
                btnSettings.Width = 36;
                btnSettings.Margin = new Thickness(8, 0, 0, 0);
            }

            foreach (var child in pnlMenuContainer.Children)
            {
                if (child is RadioButton rb)
                {
                    if (rb.Template.FindName("MenuText", rb) is TextBlock tb)
                    {
                        tb.Visibility = _isSidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
                    }
                }
            }
        }

        private void RunGlobalSearch()
        {
            string kw = (txtGlobalSearch.Text ?? "").Trim();
            if (string.IsNullOrEmpty(kw) || kw == GlobalSearchPlaceholder)
            {
                popupGlobalSearch.IsOpen = false;
                return;
            }

            string low = kw.ToLowerInvariant();
            var hits = new List<GlobalSearchItem>();

            if (btnMenuDangKyKhach.Visibility == Visibility.Visible)
            {
                foreach (var dk in _dbService.GetAllDangKyTour()
                    .Where(x => x.MaDK.ToLowerInvariant().Contains(low) ||
                                x.TenDoan.ToLowerInvariant().Contains(low) ||
                                x.TenKhach.ToLowerInvariant().Contains(low) ||
                                x.SoDienThoai.ToLowerInvariant().Contains(low) ||
                                x.LoaiPhuongTien.ToLowerInvariant().Contains(low))
                    .Take(4))
                {
                    hits.Add(new GlobalSearchItem("Phiếu ĐK", "BookingTour", $"{dk.MaDK} — {dk.TenDoan}", $"{dk.SoLuongKhach} khách • {dk.LoaiPhuongTien} • {dk.TrangThaiDisplay}", "#DCFCE7", "#059669"));
                }
            }

            if (btnMenuTour.Visibility == Visibility.Visible)
            {
                foreach (var t in _dbService.GetAllTours(syncStatuses: false)
                    .Where(x => x.MaTour.ToLowerInvariant().Contains(low) ||
                                x.TenTour.ToLowerInvariant().Contains(low) ||
                                x.PhanLoai.ToLowerInvariant().Contains(low))
                    .Take(3))
                {
                    hits.Add(new GlobalSearchItem("Tour", "TourRegistration", $"{t.MaTour} — {t.TenTour}", $"{t.DonGiaFormatted} • {t.TrangThai}", "#E0F2FE", "#0369A1"));
                }
            }

            if (btnMenuHDV.Visibility == Visibility.Visible)
            {
                foreach (var h in _dbService.GetAllHuongDanVien()
                    .Where(x => x.MaHDV.ToLowerInvariant().Contains(low) || x.HoTen.ToLowerInvariant().Contains(low))
                    .Take(2))
                {
                    hits.Add(new GlobalSearchItem("HDV", "HDV", $"{h.MaHDV} — {h.HoTen}", $"{h.NgonNgu} • {h.TrangThaiDisplay}", "#F3E8FF", "#7C3AED"));
                }
            }

            if (btnMenuKhachSan.Visibility == Visibility.Visible)
            {
                foreach (var ks in _dbService.GetAllKhachSan()
                    .Where(x => x.TenKS.ToLowerInvariant().Contains(low) || x.DiaChi.ToLowerInvariant().Contains(low))
                    .Take(2))
                {
                    hits.Add(new GlobalSearchItem("Khách sạn", "KhachSan", ks.DisplayCombo, $"{ks.DanhSachLoaiPhong.Count} hạng phòng • {ks.DiaChi}", "#E0F2FE", "#0284C7"));
                }
            }

            if (btnMenuNhaHang.Visibility == Visibility.Visible)
            {
                foreach (var nh in _dbService.GetAllNhaHang()
                    .Where(x => x.TenNH.ToLowerInvariant().Contains(low) || x.DacSan.ToLowerInvariant().Contains(low))
                    .Take(2))
                {
                    hits.Add(new GlobalSearchItem("Nhà hàng", "NhaHang", nh.TenNH, $"{nh.GiaSuatAnFormatted} • {nh.DiaChi}", "#FEF3C7", "#B45309"));
                }
            }

            if (btnMenuThangCanh.Visibility == Visibility.Visible)
            {
                foreach (var dd in _dbService.GetAllDiaDiemThamQuan()
                    .Where(x => x.TenDiaDiem.ToLowerInvariant().Contains(low) || x.ChuDe.ToLowerInvariant().Contains(low))
                    .Take(2))
                {
                    hits.Add(new GlobalSearchItem("Thắng cảnh", "ThangCanh", dd.TenDiaDiem, $"{dd.GiaVeFormatted} • {dd.ChuDe}", "#FCE7F3", "#BE185D"));
                }
            }

            lstGlobalSearchResults.ItemsSource = hits;
            lblGlobalSearchEmpty.Visibility = hits.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            lstGlobalSearchResults.Visibility = hits.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            popupGlobalSearch.IsOpen = true;
        }

        private void NavigateFromGlobalSearch(GlobalSearchItem item)
        {
            popupGlobalSearch.IsOpen = false;
            lstGlobalSearchResults.SelectedItem = null;

            switch (item.TargetKey)
            {
                case "BookingTour":
                    btnMenuDangKyKhach.IsChecked = true;
                    NavigateTo("BookingTour", "TIẾP NHẬN ĐĂNG KÝ TOUR CỦA KHÁCH HÀNG (CÁ NHÂN / ĐOÀN)", "Nghiệp vụ > Đăng ký tour & khách", () => new BookingTourView());
                    break;
                case "TourRegistration":
                    btnMenuTour.IsChecked = true;
                    NavigateTo("TourRegistration", "QUẢN LÝ CÁC TOUR DU LỊCH", "Hệ thống > Quản lý các Tour du lịch", () => new TourRegistrationView());
                    break;
                case "HDV":
                    btnMenuHDV.IsChecked = true;
                    NavigateTo("HDV", "HƯỚNG DẪN VIÊN & PHÂN CÔNG DẪN ĐOÀN THỰC ĐỊA", "Nghiệp vụ > Phân công hướng dẫn viên", () => new HuongDanVienView());
                    break;
                case "KhachSan":
                    btnMenuKhachSan.IsChecked = true;
                    NavigateTo("KhachSan", "ĐẶT PHÒNG KHÁCH SẠN VÀ KHU NGHỈ DƯỠNG BẠC LIÊU", "Dịch vụ liên kết > Khách sạn & Lưu trú", () => new KhachSanView());
                    break;
                case "NhaHang":
                    btnMenuNhaHang.IsChecked = true;
                    NavigateTo("NhaHang", "ĐẶT BÀN & ẨM THỰC ĐẶC SẢN BẠC LIÊU", "Dịch vụ liên kết > Nhà hàng ẩm thực", () => new NhaHangView());
                    break;
                case "ThangCanh":
                    btnMenuThangCanh.IsChecked = true;
                    NavigateTo("ThangCanh", "LỘ TRÌNH THAM QUAN THẮNG CẢNH & DI TÍCH BẠC LIÊU", "Khám phá > Danh lam thắng cảnh", () => new ThangCanhView());
                    break;
            }
        }

        public void OpenTourDetail(string maTour)
        {
            btnMenuChiTietTour.IsChecked = true;
            NavigateTo("TourDetail", "CHI TIẾT GÓI TOUR & CHIẾT TÍNH GIÁ VÉ", "Hệ thống > Chi Tiết Tour", () => new TourDetailView());
            if (_viewCache.TryGetValue("TourDetail", out var view) && view is TourDetailView detailView)
            {
                detailView.SelectTourByCode(maTour);
            }
        }

        public void OpenBookingForTour(string maTour)
        {
            if (btnMenuDangKyKhach.Visibility != Visibility.Visible) return;
            btnMenuDangKyKhach.IsChecked = true;
            NavigateTo("BookingTour", "TIẾP NHẬN ĐĂNG KÝ TOUR CỦA KHÁCH HÀNG (CÁ NHÂN / ĐOÀN)", "Nghiệp vụ > Đăng ký tour & khách", () => new BookingTourView());
            if (_viewCache.TryGetValue("BookingTour", out var view) && view is BookingTourView bookingView)
            {
                bookingView.SelectTourForNewBooking(maTour);
            }
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
