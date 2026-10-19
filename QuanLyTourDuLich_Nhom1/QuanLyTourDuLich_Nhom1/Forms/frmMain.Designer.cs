namespace QuanLyTourDuLich_BacLieu.Forms
{
    partial class frmMain
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            pnlSidebar = new Panel();
            pnlMenuContainer = new Panel();
            btnMenuBaoCao = new Button();
            btnMenuThangCanh = new Button();
            btnMenuNhaHang = new Button();
            btnMenuKhachSan = new Button();
            btnMenuHDV = new Button();
            btnMenuTour = new Button();
            btnMenuDashboard = new Button();
            pnlSidebarFooter = new Panel();
            btnDangXuat = new Button();
            lblAppVersion = new Label();
            pnlLogo = new Panel();
            lblLogoSubtitle = new Label();
            lblLogoTitle = new Label();
            pnlMain = new Panel();
            pnlContentArea = new Panel();
            pnlHeader = new Panel();
            pnlUserProfile = new Panel();
            lblUserRole = new Label();
            lblUserName = new Label();
            lblUserAvatar = new Label();
            pnlHeaderSearch = new Panel();
            txtHeaderSearch = new TextBox();
            pnlHeaderTitle = new Panel();
            lblBreadcrumb = new Label();
            lblCurrentScreenTitle = new Label();
            pnlSidebar.SuspendLayout();
            pnlMenuContainer.SuspendLayout();
            pnlSidebarFooter.SuspendLayout();
            pnlLogo.SuspendLayout();
            pnlMain.SuspendLayout();
            pnlHeader.SuspendLayout();
            pnlUserProfile.SuspendLayout();
            pnlHeaderSearch.SuspendLayout();
            pnlHeaderTitle.SuspendLayout();
            SuspendLayout();
            // 
            // pnlSidebar
            // 
            pnlSidebar.BackColor = Color.FromArgb(15, 23, 42);
            pnlSidebar.Controls.Add(pnlMenuContainer);
            pnlSidebar.Controls.Add(pnlSidebarFooter);
            pnlSidebar.Controls.Add(pnlLogo);
            pnlSidebar.Dock = DockStyle.Left;
            pnlSidebar.Location = new Point(0, 0);
            pnlSidebar.Name = "pnlSidebar";
            pnlSidebar.Size = new Size(235, 768);
            pnlSidebar.TabIndex = 0;
            // 
            // pnlMenuContainer
            // 
            pnlMenuContainer.AutoScroll = true;
            pnlMenuContainer.Controls.Add(btnMenuBaoCao);
            pnlMenuContainer.Controls.Add(btnMenuThangCanh);
            pnlMenuContainer.Controls.Add(btnMenuNhaHang);
            pnlMenuContainer.Controls.Add(btnMenuKhachSan);
            pnlMenuContainer.Controls.Add(btnMenuHDV);
            pnlMenuContainer.Controls.Add(btnMenuTour);
            pnlMenuContainer.Controls.Add(btnMenuDashboard);
            pnlMenuContainer.Dock = DockStyle.Fill;
            pnlMenuContainer.Location = new Point(0, 80);
            pnlMenuContainer.Name = "pnlMenuContainer";
            pnlMenuContainer.Padding = new Padding(10, 15, 10, 15);
            pnlMenuContainer.Size = new Size(235, 618);
            pnlMenuContainer.TabIndex = 2;
            // 
            // btnMenuBaoCao
            // 
            btnMenuBaoCao.Dock = DockStyle.Top;
            btnMenuBaoCao.FlatAppearance.BorderSize = 0;
            btnMenuBaoCao.FlatStyle = FlatStyle.Flat;
            btnMenuBaoCao.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuBaoCao.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuBaoCao.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuBaoCao.Location = new Point(10, 285);
            btnMenuBaoCao.Margin = new Padding(0, 4, 0, 4);
            btnMenuBaoCao.Name = "btnMenuBaoCao";
            btnMenuBaoCao.Padding = new Padding(12, 0, 0, 0);
            btnMenuBaoCao.Size = new Size(215, 45);
            btnMenuBaoCao.TabIndex = 6;
            btnMenuBaoCao.Text = "  📊  Báo biểu & Doanh thu";
            btnMenuBaoCao.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuBaoCao.UseVisualStyleBackColor = true;
            // 
            // btnMenuThangCanh
            // 
            btnMenuThangCanh.Dock = DockStyle.Top;
            btnMenuThangCanh.FlatAppearance.BorderSize = 0;
            btnMenuThangCanh.FlatStyle = FlatStyle.Flat;
            btnMenuThangCanh.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuThangCanh.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuThangCanh.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuThangCanh.Location = new Point(10, 240);
            btnMenuThangCanh.Margin = new Padding(0, 4, 0, 4);
            btnMenuThangCanh.Name = "btnMenuThangCanh";
            btnMenuThangCanh.Padding = new Padding(12, 0, 0, 0);
            btnMenuThangCanh.Size = new Size(215, 45);
            btnMenuThangCanh.TabIndex = 5;
            btnMenuThangCanh.Text = "  🏛️  Di tích & Thắng cảnh";
            btnMenuThangCanh.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuThangCanh.UseVisualStyleBackColor = true;
            // 
            // btnMenuNhaHang
            // 
            btnMenuNhaHang.Dock = DockStyle.Top;
            btnMenuNhaHang.FlatAppearance.BorderSize = 0;
            btnMenuNhaHang.FlatStyle = FlatStyle.Flat;
            btnMenuNhaHang.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuNhaHang.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuNhaHang.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuNhaHang.Location = new Point(10, 195);
            btnMenuNhaHang.Margin = new Padding(0, 4, 0, 4);
            btnMenuNhaHang.Name = "btnMenuNhaHang";
            btnMenuNhaHang.Padding = new Padding(12, 0, 0, 0);
            btnMenuNhaHang.Size = new Size(215, 45);
            btnMenuNhaHang.TabIndex = 4;
            btnMenuNhaHang.Text = "  🍽️  Đặt bàn nhà hàng";
            btnMenuNhaHang.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuNhaHang.UseVisualStyleBackColor = true;
            // 
            // btnMenuKhachSan
            // 
            btnMenuKhachSan.Dock = DockStyle.Top;
            btnMenuKhachSan.FlatAppearance.BorderSize = 0;
            btnMenuKhachSan.FlatStyle = FlatStyle.Flat;
            btnMenuKhachSan.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuKhachSan.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuKhachSan.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuKhachSan.Location = new Point(10, 150);
            btnMenuKhachSan.Margin = new Padding(0, 4, 0, 4);
            btnMenuKhachSan.Name = "btnMenuKhachSan";
            btnMenuKhachSan.Padding = new Padding(12, 0, 0, 0);
            btnMenuKhachSan.Size = new Size(215, 45);
            btnMenuKhachSan.TabIndex = 3;
            btnMenuKhachSan.Text = "  🏨  Đặt phòng khách sạn";
            btnMenuKhachSan.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuKhachSan.UseVisualStyleBackColor = true;
            // 
            // btnMenuHDV
            // 
            btnMenuHDV.Dock = DockStyle.Top;
            btnMenuHDV.FlatAppearance.BorderSize = 0;
            btnMenuHDV.FlatStyle = FlatStyle.Flat;
            btnMenuHDV.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuHDV.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuHDV.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuHDV.Location = new Point(10, 105);
            btnMenuHDV.Margin = new Padding(0, 4, 0, 4);
            btnMenuHDV.Name = "btnMenuHDV";
            btnMenuHDV.Padding = new Padding(12, 0, 0, 0);
            btnMenuHDV.Size = new Size(215, 45);
            btnMenuHDV.TabIndex = 2;
            btnMenuHDV.Text = "  \U0001f9d1‍💼  Quản lý hướng dẫn viên";
            btnMenuHDV.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuHDV.UseVisualStyleBackColor = true;
            // 
            // btnMenuTour
            // 
            btnMenuTour.Dock = DockStyle.Top;
            btnMenuTour.FlatAppearance.BorderSize = 0;
            btnMenuTour.FlatStyle = FlatStyle.Flat;
            btnMenuTour.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuTour.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuTour.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuTour.Location = new Point(10, 60);
            btnMenuTour.Margin = new Padding(0, 4, 0, 4);
            btnMenuTour.Name = "btnMenuTour";
            btnMenuTour.Padding = new Padding(12, 0, 0, 0);
            btnMenuTour.Size = new Size(215, 45);
            btnMenuTour.TabIndex = 1;
            btnMenuTour.Text = "  🏖️  Đăng ký Tour & Khách";
            btnMenuTour.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuTour.UseVisualStyleBackColor = true;
            // 
            // btnMenuDashboard
            // 
            btnMenuDashboard.Dock = DockStyle.Top;
            btnMenuDashboard.FlatAppearance.BorderSize = 0;
            btnMenuDashboard.FlatStyle = FlatStyle.Flat;
            btnMenuDashboard.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnMenuDashboard.ForeColor = Color.FromArgb(148, 163, 184);
            btnMenuDashboard.ImageAlign = ContentAlignment.MiddleLeft;
            btnMenuDashboard.Location = new Point(10, 15);
            btnMenuDashboard.Margin = new Padding(0, 4, 0, 4);
            btnMenuDashboard.Name = "btnMenuDashboard";
            btnMenuDashboard.Padding = new Padding(12, 0, 0, 0);
            btnMenuDashboard.Size = new Size(215, 45);
            btnMenuDashboard.TabIndex = 0;
            btnMenuDashboard.Text = "  📈  Tổng quan điều hành";
            btnMenuDashboard.TextAlign = ContentAlignment.MiddleLeft;
            btnMenuDashboard.UseVisualStyleBackColor = true;
            // 
            // pnlSidebarFooter
            // 
            pnlSidebarFooter.Controls.Add(btnDangXuat);
            pnlSidebarFooter.Controls.Add(lblAppVersion);
            pnlSidebarFooter.Dock = DockStyle.Bottom;
            pnlSidebarFooter.Location = new Point(0, 698);
            pnlSidebarFooter.Name = "pnlSidebarFooter";
            pnlSidebarFooter.Padding = new Padding(14, 8, 14, 12);
            pnlSidebarFooter.Size = new Size(235, 70);
            pnlSidebarFooter.TabIndex = 1;
            // 
            // btnDangXuat
            // 
            btnDangXuat.Dock = DockStyle.Top;
            btnDangXuat.FlatAppearance.BorderSize = 0;
            btnDangXuat.FlatStyle = FlatStyle.Flat;
            btnDangXuat.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnDangXuat.ForeColor = Color.FromArgb(248, 113, 113);
            btnDangXuat.Location = new Point(14, 8);
            btnDangXuat.Name = "btnDangXuat";
            btnDangXuat.Size = new Size(207, 34);
            btnDangXuat.TabIndex = 1;
            btnDangXuat.Text = "🚪  Đăng xuất";
            btnDangXuat.UseVisualStyleBackColor = true;
            // 
            // lblAppVersion
            // 
            lblAppVersion.Dock = DockStyle.Bottom;
            lblAppVersion.Font = new Font("Segoe UI", 8.5F);
            lblAppVersion.ForeColor = Color.FromArgb(100, 116, 139);
            lblAppVersion.Location = new Point(14, 45);
            lblAppVersion.Name = "lblAppVersion";
            lblAppVersion.Size = new Size(207, 13);
            lblAppVersion.TabIndex = 0;
            lblAppVersion.Text = "Bạc Liêu Tourism v1.0 .NET 8";
            lblAppVersion.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pnlLogo
            // 
            pnlLogo.BackColor = Color.FromArgb(15, 23, 42);
            pnlLogo.Controls.Add(lblLogoSubtitle);
            pnlLogo.Controls.Add(lblLogoTitle);
            pnlLogo.Dock = DockStyle.Top;
            pnlLogo.Location = new Point(0, 0);
            pnlLogo.Name = "pnlLogo";
            pnlLogo.Padding = new Padding(16, 16, 16, 12);
            pnlLogo.Size = new Size(235, 80);
            pnlLogo.TabIndex = 0;
            // 
            // lblLogoSubtitle
            // 
            lblLogoSubtitle.AutoSize = true;
            lblLogoSubtitle.Font = new Font("Segoe UI", 8.5F);
            lblLogoSubtitle.ForeColor = Color.FromArgb(148, 163, 184);
            lblLogoSubtitle.Location = new Point(16, 44);
            lblLogoSubtitle.Name = "lblLogoSubtitle";
            lblLogoSubtitle.Size = new Size(158, 20);
            lblLogoSubtitle.TabIndex = 1;
            lblLogoSubtitle.Text = "Hệ thống Quản lý Tour";
            // 
            // lblLogoTitle
            // 
            lblLogoTitle.AutoSize = true;
            lblLogoTitle.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            lblLogoTitle.ForeColor = Color.White;
            lblLogoTitle.Location = new Point(15, 18);
            lblLogoTitle.Name = "lblLogoTitle";
            lblLogoTitle.Size = new Size(219, 30);
            lblLogoTitle.TabIndex = 0;
            lblLogoTitle.Text = "🌴 BẠC LIÊU TRAVEL";
            // 
            // pnlMain
            // 
            pnlMain.Controls.Add(pnlContentArea);
            pnlMain.Controls.Add(pnlHeader);
            pnlMain.Dock = DockStyle.Fill;
            pnlMain.Location = new Point(235, 0);
            pnlMain.Name = "pnlMain";
            pnlMain.Size = new Size(1045, 768);
            pnlMain.TabIndex = 1;
            // 
            // pnlContentArea
            // 
            pnlContentArea.BackColor = Color.FromArgb(241, 245, 249);
            pnlContentArea.Dock = DockStyle.Fill;
            pnlContentArea.Location = new Point(0, 68);
            pnlContentArea.Name = "pnlContentArea";
            pnlContentArea.Size = new Size(1045, 700);
            pnlContentArea.TabIndex = 1;
            // 
            // pnlHeader
            // 
            pnlHeader.BackColor = Color.White;
            pnlHeader.Controls.Add(pnlUserProfile);
            pnlHeader.Controls.Add(pnlHeaderSearch);
            pnlHeader.Controls.Add(pnlHeaderTitle);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(1045, 68);
            pnlHeader.TabIndex = 0;
            // 
            // pnlUserProfile
            // 
            pnlUserProfile.Controls.Add(lblUserRole);
            pnlUserProfile.Controls.Add(lblUserName);
            pnlUserProfile.Controls.Add(lblUserAvatar);
            pnlUserProfile.Dock = DockStyle.Right;
            pnlUserProfile.Location = new Point(825, 0);
            pnlUserProfile.Name = "pnlUserProfile";
            pnlUserProfile.Padding = new Padding(0, 12, 16, 12);
            pnlUserProfile.Size = new Size(220, 68);
            pnlUserProfile.TabIndex = 2;
            // 
            // lblUserRole
            // 
            lblUserRole.AutoSize = true;
            lblUserRole.Font = new Font("Segoe UI", 8.5F);
            lblUserRole.ForeColor = Color.FromArgb(100, 116, 139);
            lblUserRole.Location = new Point(52, 36);
            lblUserRole.Name = "lblUserRole";
            lblUserRole.Size = new Size(181, 20);
            lblUserRole.TabIndex = 2;
            lblUserRole.Text = "Quản trị viên (Admin BLU)";
            // 
            // lblUserName
            // 
            lblUserName.AutoSize = true;
            lblUserName.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblUserName.ForeColor = Color.FromArgb(15, 23, 42);
            lblUserName.Location = new Point(52, 16);
            lblUserName.Name = "lblUserName";
            lblUserName.Size = new Size(119, 21);
            lblUserName.TabIndex = 1;
            lblUserName.Text = "Nguyễn Văn A";
            // 
            // lblUserAvatar
            // 
            lblUserAvatar.BackColor = Color.FromArgb(224, 231, 255);
            lblUserAvatar.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblUserAvatar.ForeColor = Color.FromArgb(37, 99, 235);
            lblUserAvatar.Location = new Point(6, 14);
            lblUserAvatar.Name = "lblUserAvatar";
            lblUserAvatar.Size = new Size(40, 40);
            lblUserAvatar.TabIndex = 0;
            lblUserAvatar.Text = "NA";
            lblUserAvatar.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pnlHeaderSearch
            // 
            pnlHeaderSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pnlHeaderSearch.BackColor = Color.FromArgb(248, 250, 252);
            pnlHeaderSearch.BorderStyle = BorderStyle.FixedSingle;
            pnlHeaderSearch.Controls.Add(txtHeaderSearch);
            pnlHeaderSearch.Location = new Point(495, 16);
            pnlHeaderSearch.Name = "pnlHeaderSearch";
            pnlHeaderSearch.Padding = new Padding(8, 6, 8, 6);
            pnlHeaderSearch.Size = new Size(305, 36);
            pnlHeaderSearch.TabIndex = 1;
            // 
            // txtHeaderSearch
            // 
            txtHeaderSearch.BackColor = Color.FromArgb(248, 250, 252);
            txtHeaderSearch.BorderStyle = BorderStyle.None;
            txtHeaderSearch.Dock = DockStyle.Fill;
            txtHeaderSearch.Font = new Font("Segoe UI", 10F);
            txtHeaderSearch.ForeColor = Color.FromArgb(100, 116, 139);
            txtHeaderSearch.Location = new Point(8, 6);
            txtHeaderSearch.Name = "txtHeaderSearch";
            txtHeaderSearch.Size = new Size(287, 23);
            txtHeaderSearch.TabIndex = 0;
            txtHeaderSearch.Text = "🔍 Tìm kiếm thông tin hệ thống...";
            // 
            // pnlHeaderTitle
            // 
            pnlHeaderTitle.Controls.Add(lblBreadcrumb);
            pnlHeaderTitle.Controls.Add(lblCurrentScreenTitle);
            pnlHeaderTitle.Dock = DockStyle.Left;
            pnlHeaderTitle.Location = new Point(0, 0);
            pnlHeaderTitle.Name = "pnlHeaderTitle";
            pnlHeaderTitle.Padding = new Padding(24, 12, 0, 10);
            pnlHeaderTitle.Size = new Size(460, 68);
            pnlHeaderTitle.TabIndex = 0;
            // 
            // lblBreadcrumb
            // 
            lblBreadcrumb.AutoSize = true;
            lblBreadcrumb.Font = new Font("Segoe UI", 8.5F);
            lblBreadcrumb.ForeColor = Color.FromArgb(100, 116, 139);
            lblBreadcrumb.Location = new Point(24, 38);
            lblBreadcrumb.Name = "lblBreadcrumb";
            lblBreadcrumb.Size = new Size(174, 20);
            lblBreadcrumb.TabIndex = 1;
            lblBreadcrumb.Text = "Trang chủ > Quản lý Tour";
            // 
            // lblCurrentScreenTitle
            // 
            lblCurrentScreenTitle.AutoSize = true;
            lblCurrentScreenTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblCurrentScreenTitle.ForeColor = Color.FromArgb(15, 23, 42);
            lblCurrentScreenTitle.Location = new Point(23, 11);
            lblCurrentScreenTitle.Name = "lblCurrentScreenTitle";
            lblCurrentScreenTitle.Size = new Size(312, 32);
            lblCurrentScreenTitle.TabIndex = 0;
            lblCurrentScreenTitle.Text = "ĐĂNG KÝ & QUẢN LÝ TOUR";
            // 
            // frmMain
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(1280, 768);
            Controls.Add(pnlMain);
            Controls.Add(pnlSidebar);
            Font = new Font("Segoe UI", 9.75F);
            MinimumSize = new Size(1100, 680);
            Name = "frmMain";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Hệ Thống Quản Lý Tour Du Lịch Bạc Liêu - Bạc Liêu Tourism";
            pnlSidebar.ResumeLayout(false);
            pnlMenuContainer.ResumeLayout(false);
            pnlSidebarFooter.ResumeLayout(false);
            pnlLogo.ResumeLayout(false);
            pnlLogo.PerformLayout();
            pnlMain.ResumeLayout(false);
            pnlHeader.ResumeLayout(false);
            pnlUserProfile.ResumeLayout(false);
            pnlUserProfile.PerformLayout();
            pnlHeaderSearch.ResumeLayout(false);
            pnlHeaderSearch.PerformLayout();
            pnlHeaderTitle.ResumeLayout(false);
            pnlHeaderTitle.PerformLayout();
            ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel pnlLogo;
        private System.Windows.Forms.Label lblLogoSubtitle;
        private System.Windows.Forms.Label lblLogoTitle;
        private System.Windows.Forms.Panel pnlMenuContainer;
        private System.Windows.Forms.Button btnMenuDashboard;
        private System.Windows.Forms.Button btnMenuTour;
        private System.Windows.Forms.Button btnMenuHDV;
        private System.Windows.Forms.Button btnMenuKhachSan;
        private System.Windows.Forms.Button btnMenuNhaHang;
        private System.Windows.Forms.Button btnMenuThangCanh;
        private System.Windows.Forms.Button btnMenuBaoCao;
        private System.Windows.Forms.Panel pnlSidebarFooter;
        private System.Windows.Forms.Button btnDangXuat;
        private System.Windows.Forms.Label lblAppVersion;
        private System.Windows.Forms.Panel pnlMain;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Panel pnlHeaderTitle;
        private System.Windows.Forms.Label lblBreadcrumb;
        private System.Windows.Forms.Label lblCurrentScreenTitle;
        private System.Windows.Forms.Panel pnlHeaderSearch;
        private System.Windows.Forms.TextBox txtHeaderSearch;
        private System.Windows.Forms.Panel pnlUserProfile;
        private System.Windows.Forms.Label lblUserRole;
        private System.Windows.Forms.Label lblUserName;
        private System.Windows.Forms.Label lblUserAvatar;
        private System.Windows.Forms.Panel pnlContentArea;
    }
}
