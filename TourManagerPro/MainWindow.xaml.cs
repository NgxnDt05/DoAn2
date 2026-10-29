using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TourManagerPro.Models;
using TourManagerPro.Views;

namespace TourManagerPro
{
    public partial class MainWindow : Window
    {
        private bool _isSidebarCollapsed = false;
        private readonly Dictionary<string, UserControl> _viewCache = new();
        private readonly UserModel _currentUser;

        public MainWindow() : this(new UserModel { FullName = "Admin Điều Hành", Email = "admin@baclieu.travel", Role = "Admin" })
        {
        }

        public MainWindow(UserModel currentUser)
        {
            _currentUser = currentUser;
            InitializeComponent();
            ApplyUserRole();
            RegisterEvents();

            // Mở đầu vào màn hình Dashboard Tổng quan điều hành
            NavigateTo("Dashboard", "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new DashboardView());
        }

        private void ApplyUserRole()
        {
            if (FindName("txtAvatarInitials") is TextBlock txtAvatar)
            {
                txtAvatar.Text = _currentUser.Initials;
            }
            if (FindName("txtDisplayName") is TextBlock txtName)
            {
                txtName.Text = _currentUser.FullName;
            }
            if (FindName("txtUserRole") is TextBlock txtRole)
            {
                txtRole.Text = _currentUser.RoleDisplayName;
            }

            if (_currentUser.Role != "Admin")
            {
                btnMenuBaoCao.ToolTip = "Phân hệ chỉ dành cho Quản Trị Viên (Admin)";
            }
        }

        private void RegisterEvents()
        {
            // Toggle Sidebar Collapse / Expand
            btnToggleSidebar.Click += (s, e) => ToggleSidebar();

            // Navigation Menu Events
            btnMenuDashboard.Click += (s, e) =>
                NavigateTo("Dashboard", "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new DashboardView());

            btnMenuDangKyTour.Click += (s, e) =>
                NavigateTo("TourRegistration", "ĐĂNG KÝ & QUẢN LÝ TOUR DU LỊCH", "Hệ thống > Đăng ký Tour & Khách", () => new TourRegistrationView());

            btnMenuHDV.Click += (s, e) =>
                NavigateTo("HDV", "HƯỚNG DẪN VIÊN & PHÂN CÔNG THỰC ĐỊA", "Nghiệp vụ > Quản lý hướng dẫn viên", CreateHDVModule);

            btnMenuKhachSan.Click += (s, e) =>
                NavigateTo("KhachSan", "ĐẶT PHÒNG KHÁCH SẠN VÀ KHU NGHỈ DƯỠNG BẠC LIÊU", "Dịch vụ liên kết > Khách sạn", CreateKhachSanModule);

            btnMenuNhaHang.Click += (s, e) =>
                NavigateTo("NhaHang", "ĐẶT BÀN & ẨM THỰC ĐẶC SẢN BẠC LIÊU", "Dịch vụ liên kết > Nhà hàng ẩm thực", CreateNhaHangModule);

            btnMenuThangCanh.Click += (s, e) =>
                NavigateTo("ThangCanh", "DANH LAM THẮNG CẢNH & DI TÍCH LỊCH SỬ BẠC LIÊU", "Khám phá > Danh lam thắng cảnh", CreateThangCanhModule);

            btnMenuBaoCao.Click += (s, e) =>
            {
                if (_currentUser.Role != "Admin")
                {
                    MessageBox.Show(
                        $"Tài khoản [{_currentUser.FullName}] thuộc nhóm Nhân Viên Điều Hành.\n\nPhân hệ [Báo Biểu Thống Kê Doanh Thu] chỉ được phép truy cập bởi Quản Trị Viên (Admin).",
                        "Giới hạn quyền truy cập",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    btnMenuDashboard.IsChecked = true;
                    NavigateTo("Dashboard", "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new DashboardView());
                    return;
                }
                NavigateTo("BaoCao", "BÁO BIỂU THỐNG KÊ DOANH THU & HIỆU SUẤT", "Báo cáo thống kê > Doanh thu", CreateBaoCaoModule);
            };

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

            // Logout Event
            btnDangXuat.Click += (s, e) =>
            {
                var result = MessageBox.Show(
                    $"Bạn có muốn kết thúc phiên làm việc của tài khoản [{_currentUser.FullName}] và đăng xuất khỏi hệ thống?",
                    "Xác nhận đăng xuất",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.Yes)
                {
                    var loginWin = new Views.LoginWindow();
                    loginWin.Show();
                    this.Close();
                }
            };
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

            foreach (var child in pnlMenuContainer.Children)
            {
                if (child is RadioButton rb)
                {
                    // Khi thu nhỏ sidebar, ẩn chữ trên button, chỉ hiển thị icon căn giữa
                    if (rb.Template.FindName("MenuText", rb) is TextBlock tb)
                    {
                        tb.Visibility = _isSidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
                    }
                }
            }
        }

        // ================= DỮ LIỆU CÁC PHÂN HỆ MỞ RỘNG BẠC LIÊU =================

        private UserControl CreateHDVModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã HDV");
            dt.Columns.Add("Họ và Tên");
            dt.Columns.Add("Điện Thoại");
            dt.Columns.Add("Ngoại Ngữ");
            dt.Columns.Add("Tour Đang Phụ Trách");
            dt.Columns.Add("Trạng Thái");

            dt.Rows.Add("HDV-01", "Trần Quốc Toàn", "0918.234.567", "Tiếng Anh, Hoa", "BL-001 (Nhà Công Tử - Điện Gió)", "Đang dẫn đoàn");
            dt.Rows.Add("HDV-02", "Nguyễn Mỹ Duyên", "0945.789.123", "Tiếng Anh, Khmer", "BL-002 (Nhà Thờ Cha Diệp - Chùa Ghôsitaram)", "Đang dẫn đoàn");
            dt.Rows.Add("HDV-03", "Lê Hoàng Kha", "0903.456.789", "Tiếng Anh", "BL-004 (Đờn Ca Tài Tử Cao Văn Lầu)", "Sẵn sàng nhận lịch");
            dt.Rows.Add("HDV-04", "Phạm Thị Bích Trâm", "0977.112.233", "Tiếng Pháp, Khmer", "BL-003 (Vườn chim Bạc Liêu)", "Nghỉ phép");

            return new GenericModuleView("QUẢN LÝ & PHÂN CÔNG HƯỚNG DẪN VIÊN DU LỊCH",
                "Đội ngũ hướng dẫn viên, thuyết minh viên chuyên nghiệp phụ trách các tuyến điểm du lịch Bạc Liêu", dt);
        }

        private UserControl CreateKhachSanModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã KS");
            dt.Columns.Add("Tên Khách Sạn / Resort");
            dt.Columns.Add("Địa Chỉ");
            dt.Columns.Add("Hạng Sao");
            dt.Columns.Add("Giá Phòng / Đêm");
            dt.Columns.Add("Hotline Đặt Phòng");

            dt.Rows.Add("KS-01", "Khách Sạn Bạc Liêu (Bac Lieu Hotel)", "04 - 06 Hoàng Văn Thụ, P.3, TP. Bạc Liêu", "★★★★", "850,000 đ", "0291.3822.429");
            dt.Rows.Add("KS-02", "Resort Hồ Nam Bạc Liêu", "02 Trần Đình Triều, P.1, TP. Bạc Liêu", "★★★★", "1,200,000 đ", "0291.3989.999");
            dt.Rows.Add("KS-03", "Khách Sạn Trần Vinh", "85 Hai Bà Trưng, P.3, TP. Bạc Liêu", "★★★", "650,000 đ", "0291.3958.888");
            dt.Rows.Add("KS-04", "Khách Sạn Sài Gòn Bạc Liêu", "02 Hoàng Văn Thụ, P.3, TP. Bạc Liêu", "★★★", "700,000 đ", "0291.3959.697");

            return new GenericModuleView("ĐẶT PHÒNG KHÁCH SẠN VÀ KHU NGHỈ DƯỠNG BẠC LIÊU",
                "Mạng lưới liên kết khách sạn, homestay, resort đạt chuẩn đón tiếp khách lưu trú du lịch", dt);
        }

        private UserControl CreateNhaHangModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã NH");
            dt.Columns.Add("Tên Nhà Hàng / Cơ Sở Ẩm Thực");
            dt.Columns.Add("Món Ăn Đặc Sản Phục Vụ");
            dt.Columns.Add("Sức Chứa Khách");
            dt.Columns.Add("Khu Vực");
            dt.Columns.Add("Đánh Giá");

            dt.Rows.Add("NH-01", "Ẩm Thực Sinh Thái Giồng Nhãn", "Bánh xèo Bạc Liêu, Gỏi bồn bồn tép bạc", "400 khách", "Hiệp Thành, Bạc Liêu", "★★★★★");
            dt.Rows.Add("NH-02", "Nhà Hàng Biển Nhân Tạo Nhà Mát", "Cua Cà Mau, Tôm sú nướng muối ớt, Lẩu mắm", "600 khách", "Phường Nhà Mát", "★★★★");
            dt.Rows.Add("NH-03", "Quán Bún Nước Lèo Bạc Liêu", "Bún nước lèo cá lóc đồng, chả giò giòn", "150 khách", "Phường 1, TP. Bạc Liêu", "★★★★★");
            dt.Rows.Add("NH-04", "Nhà Hàng Công Tử Bạc Liêu", "Cơm niêu miền Tây, Cá kho tộ, Canh chua bông điên điển", "300 khách", "Điện Biên Phủ, P.3", "★★★★");

            return new GenericModuleView("ĐẶT BÀN & ĐIỀU PHỐI ẨM THỰC ĐẶC SẢN BẠC LIÊU",
                "Mạng lưới đối tác ẩm thực truyền thống Bạc Liêu phục vụ các bữa ăn theo tiêu chuẩn tour", dt);
        }

        private UserControl CreateThangCanhModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã Điểm Đến");
            dt.Columns.Add("Tên Danh Lam / Di Tích");
            dt.Columns.Add("Địa Điểm");
            dt.Columns.Add("Loại Hình");
            dt.Columns.Add("Giá Vé");
            dt.Columns.Add("Giờ Mở Cửa");

            dt.Rows.Add("TC-01", "Dinh Thự Công Tử Bạc Liêu", "13 Điện Biên Phủ, Phường 3, TP. Bạc Liêu", "Di tích kiến trúc lịch sử", "30,000 đ", "07:30 - 17:30");
            dt.Rows.Add("TC-02", "Cánh Đồng Điện Gió Bạc Liêu", "Ấp Biển Đông A, Xã Vĩnh Trạch Đông", "Thắng cảnh sinh thái năng lượng", "40,000 đ", "06:00 - 18:30");
            dt.Rows.Add("TC-03", "Chùa Quán Âm Phật Đài (Mẹ Nam Hải)", "Đường Đê Biển, Phường Nhà Mát", "Di tích tâm linh tín ngưỡng", "Miễn phí", "05:00 - 21:00");
            dt.Rows.Add("TC-04", "Khu Lưu Niệm Nhạc Sĩ Cao Văn Lầu", "Đường Cao Văn Lầu, Phường 2", "Di sản văn hóa phi vật thể", "20,000 đ", "07:30 - 17:00");
            dt.Rows.Add("TC-05", "Chùa Xiêm Cán Bạc Liêu", "Xã Hiệp Thành, TP. Bạc Liêu", "Chùa Khmer cổ kính tiêu biểu", "Miễn phí", "06:00 - 18:00");
            dt.Rows.Add("TC-06", "Tháp Cổ Vĩnh Hưng", "Xã Vĩnh Hưng A, Huyện Vĩnh Lợi", "Di tích văn hóa Óc Eo cổ", "Miễn phí", "07:00 - 17:00");

            return new GenericModuleView("DANH LAM THẮNG CẢNH & DI TÍCH LỊCH SỬ BẠC LIÊU",
                "Hệ thống danh thắng, điểm tham quan văn hóa, sinh thái và di tích quốc gia tại tỉnh Bạc Liêu", dt);
        }

        private UserControl CreateBaoCaoModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Tháng / Quý");
            dt.Columns.Add("Số Đoàn");
            dt.Columns.Add("Lượt Khách");
            dt.Columns.Add("Doanh Thu Tour");
            dt.Columns.Add("Chi Phí Vận Hành");
            dt.Columns.Add("Lợi Nhuận Ròng");

            dt.Rows.Add("Tháng 01/2026", "24 đoàn", "1,250 khách", "1,120,000,000 đ", "780,000,000 đ", "340,000,000 đ");
            dt.Rows.Add("Tháng 02/2026 (Tết)", "38 đoàn", "2,420 khách", "2,350,000,000 đ", "1,450,000,000 đ", "900,000,000 đ");
            dt.Rows.Add("Tháng 03/2026 (Lễ Mẹ)", "32 đoàn", "1,980 khách", "1,890,000,000 đ", "1,220,000,000 đ", "670,000,000 đ");
            dt.Rows.Add("Tháng 04/2026 (Dự kiến)", "28 đoàn", "1,840 khách", "1,485,000,000 đ", "980,000,000 đ", "505,000,000 đ");

            return new GenericModuleView("BÁO BIỂU THỐNG KÊ DOANH THU & HIỆU SUẤT DU LỊCH",
                "Báo cáo chi tiết lượng khách, cơ cấu doanh thu và hiệu quả khai thác kinh doanh tour", dt);
        }
    }
}
