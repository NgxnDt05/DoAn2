using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class LoginWindow : Window
    {
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private bool _isPasswordVisible = false;
        private bool _isSyncingPassword = false;

        public LoginWindow()
        {
            InitializeComponent();
            RegisterEvents();
            LoadInitialState();
        }

        private void LoadInitialState()
        {
            string remembered = UserSession.LoadRememberedUsername();
            if (!string.IsNullOrWhiteSpace(remembered))
            {
                txtUsername.Text = remembered;
                chkRememberMe.IsChecked = true;
                pwdPassword.Focus();
            }
            else
            {
                txtUsername.Focus();
            }

            RefreshDbConnectionStatus();
            UpdateCapsLockWarning();
        }

        private void RegisterEvents()
        {
            // Drag window cleanly from either left branding panel or right top strip
            pnlBrandLeft.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            pnlTopDrag.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

            btnMinimize.Click += (s, e) => WindowState = WindowState.Minimized;
            btnCloseApp.Click += (s, e) =>
            {
                DialogResult = false;
                Close();
            };

            pnlDbStatus.MouseLeftButtonDown += (s, e) => { e.Handled = true; RefreshDbConnectionStatus(); };

            btnTogglePassword.Click += (s, e) => TogglePasswordVisibility();

            pwdPassword.PasswordChanged += (s, e) =>
            {
                if (_isSyncingPassword) return;
                _isSyncingPassword = true;
                txtPasswordVisible.Text = pwdPassword.Password;
                _isSyncingPassword = false;
                UpdatePasswordWatermark();
                HideError();
            };

            txtPasswordVisible.TextChanged += (s, e) =>
            {
                if (_isSyncingPassword) return;
                _isSyncingPassword = true;
                pwdPassword.Password = txtPasswordVisible.Text;
                _isSyncingPassword = false;
                UpdatePasswordWatermark();
                HideError();
            };

            txtUsername.TextChanged += (s, e) => HideError();

            PreviewKeyDown += (s, e) => UpdateCapsLockWarning();
            PreviewKeyUp += (s, e) => UpdateCapsLockWarning();

            btnLogin.Click += BtnLogin_Click;

            lblForgotPass.MouseLeftButtonDown += (s, e) =>
            {
                MessageBox.Show(
                    "Vui lòng liên hệ Quản trị viên hệ thống để được cấp lại mật khẩu:\n\n" +
                    "• Email: admin@baclieutour.vn\n" +
                    "• Hotline nội bộ: 0912.000.111",
                    "Hỗ trợ khôi phục mật khẩu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            };

            // Quick demo pills (4 vai trò chính thức)
            btnDemoAdmin.Click += (s, e) => FillDemoAccount("admin", "123456");
            btnDemoNhanVien.Click += (s, e) => FillDemoAccount("nhanvien", "123456");
            btnDemoKeToan.Click += (s, e) => FillDemoAccount("ketoan", "123456");
            btnDemoHdv.Click += (s, e) => FillDemoAccount("hdv", "123456");
        }

        private void RefreshDbConnectionStatus()
        {
            bool connected = _dbService.TestConnection();
            if (!connected)
            {
                var boot = _dbService.EnsureDatabaseReady();
                connected = boot.Success;
            }

            if (connected)
            {
                ellDbStatus.Fill = CreateBrush("#10B981");
                string srv = _dbService.ActiveServerName;
                lblDbStatus.Text = _dbService.WasDatabaseAutoCreated
                    ? $"SQL ({srv}): Đã khởi tạo QL_TOUR_BAC_LIEU"
                    : $"SQL ({srv}): Đang kết nối (QL_TOUR_BAC_LIEU)";
                lblDbStatus.SetResourceReference(TextBlock.ForegroundProperty, "BadgeSuccessTextBrush");
            }
            else
            {
                ellDbStatus.Fill = CreateBrush("#F59E0B");
                lblDbStatus.Text = "SQL Server: Chưa kết nối (Bấm để tự dò lại)";
                lblDbStatus.SetResourceReference(TextBlock.ForegroundProperty, "BadgeWarnTextBrush");
            }
        }

        private void FillDemoAccount(string username, string password)
        {
            txtUsername.Text = username;
            _isSyncingPassword = true;
            pwdPassword.Password = password;
            txtPasswordVisible.Text = password;
            _isSyncingPassword = false;
            UpdatePasswordWatermark();
            HideError();
            btnLogin.Focus();
        }

        private void TogglePasswordVisibility()
        {
            _isPasswordVisible = !_isPasswordVisible;
            if (_isPasswordVisible)
            {
                txtPasswordVisible.Text = pwdPassword.Password;
                pwdPassword.Visibility = Visibility.Collapsed;
                txtPasswordVisible.Visibility = Visibility.Visible;
                txtPasswordVisible.Focus();
                txtPasswordVisible.CaretIndex = txtPasswordVisible.Text.Length;
            }
            else
            {
                pwdPassword.Password = txtPasswordVisible.Text;
                txtPasswordVisible.Visibility = Visibility.Collapsed;
                pwdPassword.Visibility = Visibility.Visible;
                pwdPassword.Focus();
            }
            UpdatePasswordWatermark();
        }

        private void UpdatePasswordWatermark()
        {
            string current = _isPasswordVisible ? txtPasswordVisible.Text : pwdPassword.Password;
            lblPasswordWatermark.Visibility = string.IsNullOrEmpty(current) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateCapsLockWarning()
        {
            lblCapsLock.Visibility = Keyboard.IsKeyToggled(Key.CapsLock)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = _isPasswordVisible ? txtPasswordVisible.Text : pwdPassword.Password;

            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Vui lòng nhập Tên đăng nhập!");
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Vui lòng nhập Mật khẩu!");
                if (_isPasswordVisible) txtPasswordVisible.Focus();
                else pwdPassword.Focus();
                return;
            }

            btnLogin.IsEnabled = false;
            try
            {
                var (success, account, message) = _dbService.AuthenticateUser(username, password);
                if (!success || account == null)
                {
                    RefreshDbConnectionStatus();
                    ShowError(message);
                    return;
                }

                UserSession.SetUser(account);
                UserSession.SaveRememberedUsername(chkRememberMe.IsChecked == true ? account.TenDangNhap : null);

                DialogResult = true;
                Close();
            }
            finally
            {
                btnLogin.IsEnabled = true;
            }
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            pnlError.Visibility = Visibility.Visible;
            TriggerShakeAnimation();
        }

        private void HideError()
        {
            if (pnlError.Visibility == Visibility.Visible)
                pnlError.Visibility = Visibility.Collapsed;
        }

        private void TriggerShakeAnimation()
        {
            var sb = new Storyboard();
            var anim = new DoubleAnimationUsingKeyFrames();
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(45))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(95))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(145))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(195))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(245))));

            Storyboard.SetTarget(anim, cardShakeTransform);
            Storyboard.SetTargetProperty(anim, new PropertyPath(TranslateTransform.XProperty));
            sb.Children.Add(anim);
            sb.Begin();
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
