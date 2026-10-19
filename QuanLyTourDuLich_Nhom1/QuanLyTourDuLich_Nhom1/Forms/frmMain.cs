using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Constants;
using QuanLyTourDuLich_BacLieu.Controls;

namespace QuanLyTourDuLich_BacLieu.Forms
{
    public partial class frmMain : Form
    {
        private Button? _currentActiveMenuButton = null;
        private readonly Dictionary<string, UserControl> _userControlCache = new();

        public frmMain()
        {
            InitializeComponent();
            SetupFormStyling();
            RegisterNavigationEvents();

            // Khởi động mặc định vào màn hình Đăng ký & Quản lý Tour theo đúng yêu cầu đề tài
            NavigateTo(btnMenuTour, "ĐĂNG KÝ & QUẢN LÝ TOUR DU LỊCH", "Trang chủ > Quản lý Tour & Khách", () => new ucTourManagement());
        }

        private void SetupFormStyling()
        {
            // Thiết lập hiệu ứng viền dưới cho Header
            pnlHeader.Paint += (s, e) =>
            {
                using var pen = new Pen(UITheme.BorderColor, 1);
                e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
            };

            // Tạo viền bo góc nhẹ cho avatar người dùng
            lblUserAvatar.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(199, 210, 254), 1.5f);
                e.Graphics.DrawRectangle(pen, 0, 0, lblUserAvatar.Width - 1, lblUserAvatar.Height - 1);
            };

            // Tìm kiếm Header Placeholder
            txtHeaderSearch.GotFocus += (s, e) =>
            {
                if (txtHeaderSearch.Text.Contains("Tìm kiếm thông tin"))
                {
                    txtHeaderSearch.Text = "";
                    txtHeaderSearch.ForeColor = UITheme.TextDark;
                }
            };
            txtHeaderSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtHeaderSearch.Text))
                {
                    txtHeaderSearch.Text = "🔍 Tìm kiếm thông tin hệ thống...";
                    txtHeaderSearch.ForeColor = UITheme.TextMuted;
                }
            };

            // Định hình các nút Menu trên Sidebar
            var menuButtons = new[]
            {
                btnMenuDashboard,
                btnMenuTour,
                btnMenuHDV,
                btnMenuKhachSan,
                btnMenuNhaHang,
                btnMenuThangCanh,
                btnMenuBaoCao
            };

            foreach (var btn in menuButtons)
            {
                btn.MouseEnter += (s, e) =>
                {
                    if (btn != _currentActiveMenuButton)
                    {
                        btn.BackColor = UITheme.SidebarItemHover;
                        btn.ForeColor = Color.White;
                    }
                };

                btn.MouseLeave += (s, e) =>
                {
                    if (btn != _currentActiveMenuButton)
                    {
                        btn.BackColor = Color.Transparent;
                        btn.ForeColor = UITheme.SidebarTextMuted;
                    }
                };
            }

            // Nút đăng xuất
            btnDangXuat.MouseEnter += (s, e) => btnDangXuat.BackColor = Color.FromArgb(69, 10, 10);
            btnDangXuat.MouseLeave += (s, e) => btnDangXuat.BackColor = Color.Transparent;
            btnDangXuat.Click += (s, e) =>
            {
                var result = MessageBox.Show(
                    "Bạn có muốn kết thúc phiên làm việc và đăng xuất khỏi phần mềm Quản lý Tour Bạc Liêu?",
                    "Xác nhận đăng xuất",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
                {
                    Application.Exit();
                }
            };
        }

        private void RegisterNavigationEvents()
        {
            btnMenuDashboard.Click += (s, e) =>
            {
                NavigateTo(btnMenuDashboard, "TỔNG QUAN ĐIỀU HÀNH DOANH NGHIỆP", "Trang chủ > Tổng quan điều hành", () => new ucDashboard());
            };

            btnMenuTour.Click += (s, e) =>
            {
                NavigateTo(btnMenuTour, "ĐĂNG KÝ & QUẢN LÝ TOUR DU LỊCH", "Trang chủ > Quản lý Tour & Khách", () => new ucTourManagement());
            };

            btnMenuHDV.Click += (s, e) =>
            {
                NavigateTo(btnMenuHDV, "HƯỚNG DẪN VIÊN & PHÂN CÔNG LỊCH TRÌNH", "Nghiệp vụ > Quản lý hướng dẫn viên", () => CreateHDVModule());
            };

            btnMenuKhachSan.Click += (s, e) =>
            {
                NavigateTo(btnMenuKhachSan, "QUẢN LÝ ĐẶT PHÒNG KHÁCH SẠN BẠC LIÊU", "Dịch vụ liên kết > Khách sạn", () => CreateKhachSanModule());
            };

            btnMenuNhaHang.Click += (s, e) =>
            {
                NavigateTo(btnMenuNhaHang, "ĐẶT BÀN & ẨM THỰC ĐẶC SẢN BẠC LIÊU", "Dịch vụ liên kết > Nhà hàng ẩm thực", () => CreateNhaHangModule());
            };

            btnMenuThangCanh.Click += (s, e) =>
            {
                NavigateTo(btnMenuThangCanh, "DANH LAM THẮNG CẢNH & DI TÍCH BẠC LIÊU", "Khám phá > Danh lam thắng cảnh", () => CreateThangCanhModule());
            };

            btnMenuBaoCao.Click += (s, e) =>
            {
                NavigateTo(btnMenuBaoCao, "BÁO BIỂU THỐNG KÊ & DOANH THU DU LỊCH", "Báo cáo thống kê > Doanh thu", () => CreateBaoCaoModule());
            };
        }

        private void NavigateTo(Button targetButton, string screenTitle, string breadcrumb, Func<UserControl> controlFactory)
        {
            // Cập nhật trạng thái Active trên Menu
            if (_currentActiveMenuButton != null)
            {
                _currentActiveMenuButton.BackColor = Color.Transparent;
                _currentActiveMenuButton.ForeColor = UITheme.SidebarTextMuted;
            }

            _currentActiveMenuButton = targetButton;
            _currentActiveMenuButton.BackColor = UITheme.SidebarItemActive;
            _currentActiveMenuButton.ForeColor = Color.White;

            // Cập nhật Header
            lblCurrentScreenTitle.Text = screenTitle;
            lblBreadcrumb.Text = breadcrumb;

            // Nạp hoặc chuyển đổi UserControl trong Content Panel
            string key = targetButton.Name;
            if (!_userControlCache.TryGetValue(key, out UserControl? activeControl))
            {
                activeControl = controlFactory();
                activeControl.Dock = DockStyle.Fill;
                _userControlCache[key] = activeControl;
            }

            pnlContentArea.SuspendLayout();
            pnlContentArea.Controls.Clear();
            pnlContentArea.Controls.Add(activeControl);
            pnlContentArea.ResumeLayout(true);
        }

        // ================= DỮ LIỆU CÁC PHÂN HỆ MỞ RỘNG (BẠC LIÊU) =================

        private UserControl CreateHDVModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã HDV");
            dt.Columns.Add("Họ và Tên");
            dt.Columns.Add("Số Điện Thoại");
            dt.Columns.Add("Ngoại Ngữ");
            dt.Columns.Add("Tour Đang Phụ Trách");
            dt.Columns.Add("Trạng Thái");

            dt.Rows.Add("HDV-01", "Trần Quốc Toàn", "0918.234.567", "Tiếng Anh, Tiếng Hoa", "BL-001 (Nhà Công Tử - Điện Gió)", "Đang dẫn đoàn");
            dt.Rows.Add("HDV-02", "Nguyễn Mỹ Duyên", "0945.789.123", "Tiếng Anh, Khmer", "BL-002 (Nhà Thờ Cha Diệp - Chùa Ghôsitaram)", "Đang dẫn đoàn");
            dt.Rows.Add("HDV-03", "Lê Hoàng Kha", "0903.456.789", "Tiếng Anh", "BL-004 (Đờn Ca Tài Tử Cao Văn Lầu)", "Sẵn sàng nhận lịch");
            dt.Rows.Add("HDV-04", "Phạm Thị Bích Trâm", "0977.112.233", "Tiếng Pháp, Khmer", "BL-003 (Vườn chim Bạc Liêu)", "Nghỉ phép");

            return new ucGenericModule("QUẢN LÝ & PHÂN CÔNG HƯỚNG DẪN VIÊN DU LỊCH", 
                "Danh sách đội ngũ thuyết minh viên, hướng dẫn viên chuyên nghiệp phụ trách các tuyến điểm Bạc Liêu", dt);
        }

        private UserControl CreateKhachSanModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã Khách Sạn");
            dt.Columns.Add("Tên Khách Sạn / Resort");
            dt.Columns.Add("Địa Chỉ");
            dt.Columns.Add("Hạng Sao");
            dt.Columns.Add("Giá Phòng / Đêm");
            dt.Columns.Add("Liên Hệ Đặt Phòng");

            dt.Rows.Add("KS-01", "Khách Sạn Bạc Liêu (Bac Lieu Hotel)", "Số 04 - 06 Hoàng Văn Thụ, Phường 3, TP. Bạc Liêu", "⭐⭐⭐⭐", "850,000 đ", "0291.3822.429");
            dt.Rows.Add("KS-02", "Resort Hồ Nam Bạc Liêu", "Số 02 Trần Đình Triều, Phường 1, TP. Bạc Liêu", "⭐⭐⭐⭐", "1,200,000 đ", "0291.3989.999");
            dt.Rows.Add("KS-03", "Khách Sạn Trần Vinh (Tran Vinh Hotel)", "85 Hai Bà Trưng, Phường 3, TP. Bạc Liêu", "⭐⭐⭐", "650,000 đ", "0291.3958.888");
            dt.Rows.Add("KS-04", "Khách Sạn Sài Gòn Bạc Liêu", "02 Hoàng Văn Thụ, Phường 3, TP. Bạc Liêu", "⭐⭐⭐", "700,000 đ", "0291.3959.697");

            return new ucGenericModule("ĐẶT PHÒNG KHÁCH SẠN VÀ KHU NGHỈ DƯỠNG BẠC LIÊU", 
                "Hệ thống liên kết đặt phòng khách sạn, homestay và resort đạt chuẩn đón khách du lịch", dt);
        }

        private UserControl CreateNhaHangModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã Nhà Hàng");
            dt.Columns.Add("Tên Cơ Sở Ẩm Thực");
            dt.Columns.Add("Món Ăn Đặc Sản");
            dt.Columns.Add("Sức Chứa Khách");
            dt.Columns.Add("Khu Vực");
            dt.Columns.Add("Đánh Giá");

            dt.Rows.Add("NH-01", "Ẩm Thực Sinh Thái Giồng Nhãn", "Bánh xèo Bạc Liêu, Gỏi bồn bồn tép bạc", "400 khách", "Hiệp Thành, Bạc Liêu", "⭐⭐⭐⭐⭐");
            dt.Rows.Add("NH-02", "Nhà Hàng Biển Nhân Tạo Nhà Mát", "Cua Cà Mau, Tôm sú nướng muối ớt, Lẩu mắm", "600 khách", "Phường Nhà Mát, Bạc Liêu", "⭐⭐⭐⭐");
            dt.Rows.Add("NH-03", "Quán Bún Nước Lèo Bạc Liêu", "Bún nước lèo cá lóc, chả giò giòn rụm", "150 khách", "Phường 1, TP. Bạc Liêu", "⭐⭐⭐⭐⭐");
            dt.Rows.Add("NH-04", "Nhà Hàng Công Tử Bạc Liêu", "Cơm niêu miền Tây, Cá kho tộ, Canh chua bông điên điển", "300 khách", "Điện Biên Phủ, Phường 3", "⭐⭐⭐⭐");

            return new ucGenericModule("ĐẶT BÀN & ĐIỀU PHỐI ẨM THỰC ĐẶC SẢN BẠC LIÊU", 
                "Mạng lưới liên kết nhà hàng, quán ăn đặc sản phục vụ các bữa ăn theo tiêu chuẩn tour du lịch", dt);
        }

        private UserControl CreateThangCanhModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Mã Thắng Cảnh");
            dt.Columns.Add("Tên Danh Lam / Di Tích");
            dt.Columns.Add("Địa Điểm");
            dt.Columns.Add("Loại Hình");
            dt.Columns.Add("Giá Vé Tham Quan");
            dt.Columns.Add("Giờ Mở Cửa");

            dt.Rows.Add("TC-01", "Dinh Thự Công Tử Bạc Liêu", "13 Điện Biên Phủ, Phường 3, TP. Bạc Liêu", "Di tích kiến trúc lịch sử", "30,000 đ", "07:30 - 17:30");
            dt.Rows.Add("TC-02", "Cánh Đồng Điện Gió Bạc Liêu", "Ấp Biển Đông A, Xã Vĩnh Trạch Đông", "Thắng cảnh sinh thái năng lượng", "40,000 đ", "06:00 - 18:30");
            dt.Rows.Add("TC-03", "Chùa Quán Âm Phật Đài (Mẹ Nam Hải)", "Đường Đê Biển, Phường Nhà Mát", "Di tích tâm linh tín ngưỡng", "Miễn phí", "05:00 - 21:00");
            dt.Rows.Add("TC-04", "Khu Lưu Niệm Nhạc Sĩ Cao Văn Lầu", "Đường Cao Văn Lầu, Phường 2", "Di sản văn hóa phi vật thể", "20,000 đ", "07:30 - 17:00");
            dt.Rows.Add("TC-05", "Chùa Xiêm Cán Bạc Liêu", "Xã Hiệp Thành, TP. Bạc Liêu", "Chùa Khmer cổ kính tiêu biểu", "Miễn phí", "06:00 - 18:00");
            dt.Rows.Add("TC-06", "Tháp Cổ Vĩnh Hưng", "Xã Vĩnh Hưng A, Huyện Vĩnh Lợi", "Di tích văn hóa Óc Eo cổ", "Miễn phí", "07:00 - 17:00");

            return new ucGenericModule("HỆ THỐNG DI TÍCH LỊCH SỬ & THẮNG CẢNH DU LỊCH BẠC LIÊU", 
                "Thông tin chi tiết các điểm đến văn hóa, danh lam thắng cảnh và di tích quốc gia tại tỉnh Bạc Liêu", dt);
        }

        private UserControl CreateBaoCaoModule()
        {
            var dt = new DataTable();
            dt.Columns.Add("Tháng / Quý");
            dt.Columns.Add("Số Lượng Đoàn");
            dt.Columns.Add("Tổng Lượt Khách");
            dt.Columns.Add("Doanh Thu Tour");
            dt.Columns.Add("Chi Phí Vận Hành");
            dt.Columns.Add("Lợi Nhuận Ròng");

            dt.Rows.Add("Tháng 01/2026", "24 đoàn", "1,250 khách", "1,120,000,000 đ", "780,000,000 đ", "340,000,000 đ");
            dt.Rows.Add("Tháng 02/2026 (Tết)", "38 đoàn", "2,420 khách", "2,350,000,000 đ", "1,450,000,000 đ", "900,000,000 đ");
            dt.Rows.Add("Tháng 03/2026 (Lễ Mẹ)", "32 đoàn", "1,980 khách", "1,890,000,000 đ", "1,220,000,000 đ", "670,000,000 đ");
            dt.Rows.Add("Tháng 04/2026 (Dự kiến)", "28 đoàn", "1,840 khách", "1,485,000,000 đ", "980,000,000 đ", "505,000,000 đ");

            return new ucGenericModule("BÁO BIỂU THỐNG KÊ DOANH THU & HIỆU QUẢ HOẠT ĐỘNG", 
                "Báo cáo tổng hợp số lượng đoàn, lượt du khách, cơ cấu doanh thu và lợi nhuận kinh doanh du lịch", dt);
        }
    }
}
