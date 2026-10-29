using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TourManagerPro.Data;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class LoginWindow : Window
    {
        private bool _isPasswordShown = false;
        private readonly IAuthService _authService = new AuthService();

        public LoginWindow()
        {
            InitializeComponent();
            txtUsername.Focus();

            // Lắng nghe sự kiện Enter để đăng nhập nhanh
            txtUsername.KeyDown += OnInputKeyDown;
            txtPassword.KeyDown += OnInputKeyDown;
            txtPasswordVisible.KeyDown += OnInputKeyDown;

            // Kiểm tra trạng thái CSDL SQL Server ngầm khi mở ứng dụng
            Loaded += async (s, e) => await KiemTraTrangThaiSqlAsync();
        }

        private async Task KiemTraTrangThaiSqlAsync()
        {
            try
            {
                var (isConnected, message) = await _authService.TestSqlConnectionAsync();
                if (isConnected)
                {
                    dotSqlStatus.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                    txtSqlStatus.Text = "Cổng xác thực nội bộ • SQL Server Đã Kết Nối";
                    txtSqlStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#065F46"));
                }
                else
                {
                    dotSqlStatus.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
                    txtSqlStatus.Text = "Chế độ dự phòng Offline (Sẵn sàng cho SQL)";
                    txtSqlStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#92400E"));
                }
            }
            catch
            {
                // Giữ trạng thái mặc định nếu có sự cố
            }
        }

        private async void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await ThucHienDangNhapAsync();
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            await ThucHienDangNhapAsync();
        }

        private async Task ThucHienDangNhapAsync()
        {
            pnlErrorMessage.Visibility = Visibility.Collapsed;
            string username = txtUsername.Text.Trim();
            string password = _isPasswordShown ? txtPasswordVisible.Text : txtPassword.Password;

            if (string.IsNullOrEmpty(username))
            {
                ShowError("Vui lòng nhập tên đăng nhập hoặc email!");
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Vui lòng nhập mật khẩu truy cập!");
                if (_isPasswordShown) txtPasswordVisible.Focus();
                else txtPassword.Focus();
                return;
            }

            // Đổi trạng thái nút bấm trong lúc truy vấn CSDL
            btnLogin.IsEnabled = false;
            if (btnLogin.Template.FindName("txtBtnLoginText", btnLogin) is TextBlock tbText)
            {
                tbText.Text = "ĐANG XÁC THỰC CSDL...";
            }

            try
            {
                // Gọi xác thực qua tầng dịch vụ (Hỗ trợ truy vấn SQL Server trực tiếp hoặc Fallback an toàn)
                var (success, user, message) = await _authService.AuthenticateAsync(username, password);

                if (!success || user == null)
                {
                    ShowError(message);
                    if (_isPasswordShown)
                    {
                        txtPasswordVisible.SelectAll();
                        txtPasswordVisible.Focus();
                    }
                    else
                    {
                        txtPassword.SelectAll();
                        txtPassword.Focus();
                    }
                    return;
                }

                // Đăng nhập thành công -> Mở MainWindow kèm thông tin tài khoản
                var mainWindow = new MainWindow(user);
                mainWindow.Show();
                this.Close();
            }
            finally
            {
                // Khôi phục nút bấm
                btnLogin.IsEnabled = true;
                if (btnLogin.Template.FindName("txtBtnLoginText", btnLogin) is TextBlock tb)
                {
                    tb.Text = "ĐĂNG NHẬP VÀO HỆ THỐNG";
                }
            }
        }

        private void ShowError(string message)
        {
            lblErrorText.Text = message;
            pnlErrorMessage.Visibility = Visibility.Visible;

            // Kích hoạt hiệu ứng rung lắc (Shake) cảnh báo lỗi
            if (FindResource("ShakeStoryboard") is System.Windows.Media.Animation.Storyboard shake)
            {
                shake.Begin();
            }
        }

        // Bật / tắt ẩn hiện mật khẩu (Nút Con Mắt)
        private void BtnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordShown = !_isPasswordShown;
            if (_isPasswordShown)
            {
                txtPasswordVisible.Text = txtPassword.Password;
                txtPassword.Visibility = Visibility.Collapsed;
                txtPasswordVisible.Visibility = Visibility.Visible;
                txtPasswordVisible.Focus();
                txtPasswordVisible.CaretIndex = txtPasswordVisible.Text.Length;

                if (btnTogglePassword.Template.FindName("iconEye", btnTogglePassword) is Path p && FindResource("IconEyeOff") is Geometry geo)
                {
                    p.Data = geo;
                }
            }
            else
            {
                txtPassword.Password = txtPasswordVisible.Text;
                txtPasswordVisible.Visibility = Visibility.Collapsed;
                txtPassword.Visibility = Visibility.Visible;
                txtPassword.Focus();

                if (btnTogglePassword.Template.FindName("iconEye", btnTogglePassword) is Path p && FindResource("IconEye") is Geometry geo)
                {
                    p.Data = geo;
                }
            }
        }

        // Bấm chọn thẻ tài khoản Admin (Chuyển đổi luân phiên giữa Nguyễn Hữu Đạt và Ngô Nhật Duy)
        private void CardAdmin_Click(object sender, MouseButtonEventArgs e)
        {
            if (txtUsername.Text == "huudat")
                txtUsername.Text = "nhatduy";
            else
                txtUsername.Text = "huudat";

            if (_isPasswordShown)
                txtPasswordVisible.Text = "123456";
            else
                txtPassword.Password = "123456";

            cardAdmin.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB"));
            cardStaff.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            pnlErrorMessage.Visibility = Visibility.Collapsed;
        }

        // Bấm chọn thẻ tài khoản Nhân viên (Chuyển đổi luân phiên giữa Trần Mỹ Duyên và Lê Hoàng Kha)
        private void CardStaff_Click(object sender, MouseButtonEventArgs e)
        {
            if (txtUsername.Text == "myduyen")
                txtUsername.Text = "hoangkha";
            else
                txtUsername.Text = "myduyen";

            if (_isPasswordShown)
                txtPasswordVisible.Text = "123456";
            else
                txtPassword.Password = "123456";

            cardStaff.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
            cardAdmin.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            pnlErrorMessage.Visibility = Visibility.Collapsed;
        }

        // Kiểm tra kết nối CSDL SQL Server và hiển thị hướng dẫn
        private async void BtnTestSql_Click(object sender, MouseButtonEventArgs e)
        {
            var (isConnected, message) = await _authService.TestSqlConnectionAsync();
            string statusIcon = isConnected ? "✅" : "ℹ️";

            string info = $"{statusIcon} TRẠNG THÁI KẾT NỐI CƠ SỞ DỮ LIỆU SQL SERVER:\n\n" +
                          $"- Kết quả: {message}\n" +
                          $"- Chuỗi kết nối hiện tại (App.config):\n  \"{DbConfig.ConnectionString}\"\n\n" +
                          "HƯỚNG DẪN KẾT NỐI CSDL CỦA BẠN:\n" +
                          "1. Mở file [App.config] trong dự án TourManagerPro để đổi tên Server (ví dụ: Server=localhost hoặc tên máy bạn).\n" +
                          "2. Mở SQL Server Management Studio (SSMS) và chạy file script:\n" +
                          "   [TourManager_Database_Script.sql] để tự động tạo CSDL và bảng NguoiDung.\n" +
                          "3. Hệ thống có sẵn cơ chế thông minh: Nếu chưa có SQL Server, app vẫn chạy mượt mà bằng tài khoản mẫu dự phòng!";

            MessageBox.Show(info, "Kiểm tra kết nối SQL Server", MessageBoxButton.OK,
                isConnected ? MessageBoxImage.Information : MessageBoxImage.Warning);

            await KiemTraTrangThaiSqlAsync();
        }

        // Hỗ trợ kỹ thuật
        private void BtnHelp_Click(object sender, MouseButtonEventArgs e)
        {
            MessageBox.Show(
                "THÔNG TIN ĐIỀU HÀNH VÀ TÀI KHOẢN MẪU:\n\n" +
                "1. Tài khoản Quản Trị Viên: admin (Mật khẩu: 123456) - Toàn quyền 7 phân hệ\n" +
                "2. Tài khoản Nhân Viên: nhanvien (Mật khẩu: 123456) - Điều phối tour, HDV, khách sạn\n\n" +
                "Hệ thống hỗ trợ kỹ thuật: support@baclieu.travel | Hotline: 0291.3822.xxx",
                "Trung tâm trợ giúp",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }

        // Cho phép kéo thả cửa sổ bằng thanh tiêu đề
        private void PnlWindowHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        // Thu nhỏ cửa sổ
        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Đóng ứng dụng
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
