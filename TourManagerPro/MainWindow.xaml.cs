using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TourManagerPro.Models;
using TourManagerPro.Services;
using TourManagerPro.Views;

namespace TourManagerPro
{
    public partial class MainWindow : Window
    {
        private bool _isSidebarCollapsed = false;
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

            bool allowDangKyKhach = role is "Admin" or "DieuHanh" or "KinhDoanh" or "KeToan";
            bool allowQuanLyTour = role is "Admin" or "DieuHanh" or "KinhDoanh";
            bool allowHdv = role is "Admin" or "DieuHanh" or "HuongDanVien";
            bool allowKsNh = role is "Admin" or "DieuHanh" or "KeToan";
            bool allowThangCanh = role is "Admin" or "DieuHanh" or "KinhDoanh" or "HuongDanVien";
            bool allowBaoCao = role is "Admin" or "KeToan";

            btnMenuDangKyKhach.Visibility = allowDangKyKhach ? Visibility.Visible : Visibility.Collapsed;
            btnMenuTour.Visibility = allowQuanLyTour ? Visibility.Visible : Visibility.Collapsed;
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

            // Placeholder Search
            txtGlobalSearch.GotFocus += (s, e) =>
            {
                if (txtGlobalSearch.Text.Contains("Tìm kiếm nhanh"))
                {
                    txtGlobalSearch.Text = "";
                }
            };
            txtGlobalSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtGlobalSearch.Text))
                {
                    txtGlobalSearch.Text = "Tìm kiếm nhanh tour, khách...";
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

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
