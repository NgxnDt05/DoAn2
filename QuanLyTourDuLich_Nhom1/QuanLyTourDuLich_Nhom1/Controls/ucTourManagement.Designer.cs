namespace QuanLyTourDuLich_BacLieu.Controls
{
    partial class ucTourManagement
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

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlTopCard = new System.Windows.Forms.Panel();
            this.lblFormSubtitle = new System.Windows.Forms.Label();
            this.lblFormTitle = new System.Windows.Forms.Label();
            this.tblInputLayout = new System.Windows.Forms.TableLayoutPanel();
            this.lblMaTour = new System.Windows.Forms.Label();
            this.txtMaTour = new System.Windows.Forms.TextBox();
            this.lblTenTour = new System.Windows.Forms.Label();
            this.txtTenTour = new System.Windows.Forms.TextBox();
            this.lblPhanLoai = new System.Windows.Forms.Label();
            this.cboPhanLoai = new System.Windows.Forms.ComboBox();
            this.lblDonGia = new System.Windows.Forms.Label();
            this.txtDonGia = new System.Windows.Forms.TextBox();
            this.lblNgayKhoiHanh = new System.Windows.Forms.Label();
            this.dtpNgayKhoiHanh = new System.Windows.Forms.DateTimePicker();
            this.lblSoCho = new System.Windows.Forms.Label();
            this.txtSoCho = new System.Windows.Forms.TextBox();
            this.lblTrangThai = new System.Windows.Forms.Label();
            this.cboTrangThai = new System.Windows.Forms.ComboBox();
            this.lblGhiChu = new System.Windows.Forms.Label();
            this.txtGhiChu = new System.Windows.Forms.TextBox();
            this.pnlActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnThem = new System.Windows.Forms.Button();
            this.btnLuu = new System.Windows.Forms.Button();
            this.btnXoa = new System.Windows.Forms.Button();
            this.btnLamMoi = new System.Windows.Forms.Button();
            this.pnlBottomCard = new System.Windows.Forms.Panel();
            this.dgvDanhSach = new System.Windows.Forms.DataGridView();
            this.colMaTour = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTenTour = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPhanLoai = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDonGia = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colNgayKhoiHanh = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSoCho = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTrangThai = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGhiChu = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlFilterBar = new System.Windows.Forms.Panel();
            this.lblTongBanGhi = new System.Windows.Forms.Label();
            this.cboLocTrangThai = new System.Windows.Forms.ComboBox();
            this.lblLoc = new System.Windows.Forms.Label();
            this.txtTimKiem = new System.Windows.Forms.TextBox();
            this.lblTimKiem = new System.Windows.Forms.Label();
            this.errProvider = new System.Windows.Forms.ErrorProvider(this.components);
            this.pnlTopCard.SuspendLayout();
            this.tblInputLayout.SuspendLayout();
            this.pnlActions.SuspendLayout();
            this.pnlBottomCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDanhSach)).BeginInit();
            this.pnlFilterBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.errProvider)).BeginInit();
            this.SuspendLayout();
            // 
            // pnlTopCard
            // 
            this.pnlTopCard.BackColor = System.Drawing.Color.White;
            this.pnlTopCard.Controls.Add(this.pnlActions);
            this.pnlTopCard.Controls.Add(this.tblInputLayout);
            this.pnlTopCard.Controls.Add(this.lblFormSubtitle);
            this.pnlTopCard.Controls.Add(this.lblFormTitle);
            this.pnlTopCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopCard.Location = new System.Drawing.Point(16, 16);
            this.pnlTopCard.Name = "pnlTopCard";
            this.pnlTopCard.Padding = new System.Windows.Forms.Padding(20, 16, 20, 14);
            this.pnlTopCard.Size = new System.Drawing.Size(1048, 280);
            this.pnlTopCard.TabIndex = 0;
            // 
            // lblFormTitle
            // 
            this.lblFormTitle.AutoSize = true;
            this.lblFormTitle.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblFormTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblFormTitle.Location = new System.Drawing.Point(18, 12);
            this.lblFormTitle.Name = "lblFormTitle";
            this.lblFormTitle.Size = new System.Drawing.Size(270, 21);
            this.lblFormTitle.TabIndex = 0;
            this.lblFormTitle.Text = "THÔNG TIN ĐĂNG KÝ TOUR DU LỊCH";
            // 
            // lblFormSubtitle
            // 
            this.lblFormSubtitle.AutoSize = true;
            this.lblFormSubtitle.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblFormSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblFormSubtitle.Location = new System.Drawing.Point(19, 35);
            this.lblFormSubtitle.Name = "lblFormSubtitle";
            this.lblFormSubtitle.Size = new System.Drawing.Size(395, 15);
            this.lblFormSubtitle.TabIndex = 1;
            this.lblFormSubtitle.Text = "Nhập thông tin hành trình, đơn giá và số lượng khách đăng ký tour Bạc Liêu";
            // 
            // tblInputLayout
            // 
            this.tblInputLayout.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tblInputLayout.ColumnCount = 4;
            this.tblInputLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.tblInputLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tblInputLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 125F));
            this.tblInputLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tblInputLayout.Controls.Add(this.lblMaTour, 0, 0);
            this.tblInputLayout.Controls.Add(this.txtMaTour, 1, 0);
            this.tblInputLayout.Controls.Add(this.lblNgayKhoiHanh, 2, 0);
            this.tblInputLayout.Controls.Add(this.dtpNgayKhoiHanh, 3, 0);
            this.tblInputLayout.Controls.Add(this.lblTenTour, 0, 1);
            this.tblInputLayout.Controls.Add(this.txtTenTour, 1, 1);
            this.tblInputLayout.Controls.Add(this.lblSoCho, 2, 1);
            this.tblInputLayout.Controls.Add(this.txtSoCho, 3, 1);
            this.tblInputLayout.Controls.Add(this.lblPhanLoai, 0, 2);
            this.tblInputLayout.Controls.Add(this.cboPhanLoai, 1, 2);
            this.tblInputLayout.Controls.Add(this.lblTrangThai, 2, 2);
            this.tblInputLayout.Controls.Add(this.cboTrangThai, 3, 2);
            this.tblInputLayout.Controls.Add(this.lblDonGia, 0, 3);
            this.tblInputLayout.Controls.Add(this.txtDonGia, 1, 3);
            this.tblInputLayout.Controls.Add(this.lblGhiChu, 2, 3);
            this.tblInputLayout.Controls.Add(this.txtGhiChu, 3, 3);
            this.tblInputLayout.Location = new System.Drawing.Point(18, 58);
            this.tblInputLayout.Name = "tblInputLayout";
            this.tblInputLayout.RowCount = 4;
            this.tblInputLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tblInputLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tblInputLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tblInputLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tblInputLayout.Size = new System.Drawing.Size(1008, 146);
            this.tblInputLayout.TabIndex = 2;
            // 
            // lblMaTour
            // 
            this.lblMaTour.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblMaTour.AutoSize = true;
            this.lblMaTour.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblMaTour.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblMaTour.Location = new System.Drawing.Point(3, 9);
            this.lblMaTour.Name = "lblMaTour";
            this.lblMaTour.Size = new System.Drawing.Size(63, 17);
            this.lblMaTour.TabIndex = 0;
            this.lblMaTour.Text = "Mã Tour:";
            // 
            // txtMaTour
            // 
            this.txtMaTour.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtMaTour.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.txtMaTour.Location = new System.Drawing.Point(113, 5);
            this.txtMaTour.Name = "txtMaTour";
            this.txtMaTour.Size = new System.Drawing.Size(380, 25);
            this.txtMaTour.TabIndex = 1;
            // 
            // lblNgayKhoiHanh
            // 
            this.lblNgayKhoiHanh.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNgayKhoiHanh.AutoSize = true;
            this.lblNgayKhoiHanh.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblNgayKhoiHanh.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblNgayKhoiHanh.Location = new System.Drawing.Point(499, 9);
            this.lblNgayKhoiHanh.Name = "lblNgayKhoiHanh";
            this.lblNgayKhoiHanh.Size = new System.Drawing.Size(109, 17);
            this.lblNgayKhoiHanh.TabIndex = 2;
            this.lblNgayKhoiHanh.Text = "Ngày khởi hành:";
            // 
            // dtpNgayKhoiHanh
            // 
            this.dtpNgayKhoiHanh.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.dtpNgayKhoiHanh.CustomFormat = "dd/MM/yyyy";
            this.dtpNgayKhoiHanh.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.dtpNgayKhoiHanh.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpNgayKhoiHanh.Location = new System.Drawing.Point(624, 5);
            this.dtpNgayKhoiHanh.Name = "dtpNgayKhoiHanh";
            this.dtpNgayKhoiHanh.Size = new System.Drawing.Size(381, 25);
            this.dtpNgayKhoiHanh.TabIndex = 3;
            // 
            // lblTenTour
            // 
            this.lblTenTour.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTenTour.AutoSize = true;
            this.lblTenTour.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTenTour.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblTenTour.Location = new System.Drawing.Point(3, 45);
            this.lblTenTour.Name = "lblTenTour";
            this.lblTenTour.Size = new System.Drawing.Size(66, 17);
            this.lblTenTour.TabIndex = 4;
            this.lblTenTour.Text = "Tên Tour:";
            // 
            // txtTenTour
            // 
            this.txtTenTour.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtTenTour.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.txtTenTour.Location = new System.Drawing.Point(113, 41);
            this.txtTenTour.Name = "txtTenTour";
            this.txtTenTour.Size = new System.Drawing.Size(380, 25);
            this.txtTenTour.TabIndex = 5;
            // 
            // lblSoCho
            // 
            this.lblSoCho.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblSoCho.AutoSize = true;
            this.lblSoCho.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblSoCho.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblSoCho.Location = new System.Drawing.Point(499, 45);
            this.lblSoCho.Name = "lblSoCho";
            this.lblSoCho.Size = new System.Drawing.Size(95, 17);
            this.lblSoCho.TabIndex = 6;
            this.lblSoCho.Text = "Số lượng chỗ:";
            // 
            // txtSoCho
            // 
            this.txtSoCho.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtSoCho.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.txtSoCho.Location = new System.Drawing.Point(624, 41);
            this.txtSoCho.Name = "txtSoCho";
            this.txtSoCho.Size = new System.Drawing.Size(381, 25);
            this.txtSoCho.TabIndex = 7;
            // 
            // lblPhanLoai
            // 
            this.lblPhanLoai.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPhanLoai.AutoSize = true;
            this.lblPhanLoai.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblPhanLoai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblPhanLoai.Location = new System.Drawing.Point(3, 81);
            this.lblPhanLoai.Name = "lblPhanLoai";
            this.lblPhanLoai.Size = new System.Drawing.Size(73, 17);
            this.lblPhanLoai.TabIndex = 8;
            this.lblPhanLoai.Text = "Phân loại:";
            // 
            // cboPhanLoai
            // 
            this.cboPhanLoai.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.cboPhanLoai.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPhanLoai.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.cboPhanLoai.FormattingEnabled = true;
            this.cboPhanLoai.Location = new System.Drawing.Point(113, 77);
            this.cboPhanLoai.Name = "cboPhanLoai";
            this.cboPhanLoai.Size = new System.Drawing.Size(380, 25);
            this.cboPhanLoai.TabIndex = 9;
            // 
            // lblTrangThai
            // 
            this.lblTrangThai.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTrangThai.AutoSize = true;
            this.lblTrangThai.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTrangThai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblTrangThai.Location = new System.Drawing.Point(499, 81);
            this.lblTrangThai.Name = "lblTrangThai";
            this.lblTrangThai.Size = new System.Drawing.Size(75, 17);
            this.lblTrangThai.TabIndex = 10;
            this.lblTrangThai.Text = "Trạng thái:";
            // 
            // cboTrangThai
            // 
            this.cboTrangThai.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.cboTrangThai.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTrangThai.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.cboTrangThai.FormattingEnabled = true;
            this.cboTrangThai.Location = new System.Drawing.Point(624, 77);
            this.cboTrangThai.Name = "cboTrangThai";
            this.cboTrangThai.Size = new System.Drawing.Size(381, 25);
            this.cboTrangThai.TabIndex = 11;
            // 
            // lblDonGia
            // 
            this.lblDonGia.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDonGia.AutoSize = true;
            this.lblDonGia.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblDonGia.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblDonGia.Location = new System.Drawing.Point(3, 118);
            this.lblDonGia.Name = "lblDonGia";
            this.lblDonGia.Size = new System.Drawing.Size(95, 17);
            this.lblDonGia.TabIndex = 12;
            this.lblDonGia.Text = "Đơn giá (VNĐ):";
            // 
            // txtDonGia
            // 
            this.txtDonGia.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtDonGia.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.txtDonGia.Location = new System.Drawing.Point(113, 114);
            this.txtDonGia.Name = "txtDonGia";
            this.txtDonGia.Size = new System.Drawing.Size(380, 25);
            this.txtDonGia.TabIndex = 13;
            // 
            // lblGhiChu
            // 
            this.lblGhiChu.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblGhiChu.AutoSize = true;
            this.lblGhiChu.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblGhiChu.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblGhiChu.Location = new System.Drawing.Point(499, 118);
            this.lblGhiChu.Name = "lblGhiChu";
            this.lblGhiChu.Size = new System.Drawing.Size(120, 17);
            this.lblGhiChu.TabIndex = 14;
            this.lblGhiChu.Text = "Điểm tham quan:";
            // 
            // txtGhiChu
            // 
            this.txtGhiChu.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtGhiChu.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.txtGhiChu.Location = new System.Drawing.Point(624, 114);
            this.txtGhiChu.Name = "txtGhiChu";
            this.txtGhiChu.Size = new System.Drawing.Size(381, 25);
            this.txtGhiChu.TabIndex = 15;
            // 
            // pnlActions
            // 
            this.pnlActions.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlActions.Controls.Add(this.btnLamMoi);
            this.pnlActions.Controls.Add(this.btnXoa);
            this.pnlActions.Controls.Add(this.btnLuu);
            this.pnlActions.Controls.Add(this.btnThem);
            this.pnlActions.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.pnlActions.Location = new System.Drawing.Point(426, 218);
            this.pnlActions.Name = "pnlActions";
            this.pnlActions.Size = new System.Drawing.Size(600, 48);
            this.pnlActions.TabIndex = 3;
            // 
            // btnThem
            // 
            this.btnThem.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnThem.Location = new System.Drawing.Point(460, 3);
            this.btnThem.Margin = new System.Windows.Forms.Padding(6, 3, 3, 3);
            this.btnThem.Name = "btnThem";
            this.btnThem.Size = new System.Drawing.Size(135, 40);
            this.btnThem.TabIndex = 0;
            this.btnThem.Text = "+ Thêm mới";
            this.btnThem.UseVisualStyleBackColor = true;
            // 
            // btnLuu
            // 
            this.btnLuu.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnLuu.Location = new System.Drawing.Point(314, 3);
            this.btnLuu.Margin = new System.Windows.Forms.Padding(6, 3, 3, 3);
            this.btnLuu.Name = "btnLuu";
            this.btnLuu.Size = new System.Drawing.Size(137, 40);
            this.btnLuu.TabIndex = 1;
            this.btnLuu.Text = "Lưu / Cập nhật";
            this.btnLuu.UseVisualStyleBackColor = true;
            // 
            // btnXoa
            // 
            this.btnXoa.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnXoa.Location = new System.Drawing.Point(195, 3);
            this.btnXoa.Margin = new System.Windows.Forms.Padding(6, 3, 3, 3);
            this.btnXoa.Name = "btnXoa";
            this.btnXoa.Size = new System.Drawing.Size(110, 40);
            this.btnXoa.TabIndex = 2;
            this.btnXoa.Text = "Xóa bỏ";
            this.btnXoa.UseVisualStyleBackColor = true;
            // 
            // btnLamMoi
            // 
            this.btnLamMoi.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnLamMoi.Location = new System.Drawing.Point(76, 3);
            this.btnLamMoi.Margin = new System.Windows.Forms.Padding(6, 3, 3, 3);
            this.btnLamMoi.Name = "btnLamMoi";
            this.btnLamMoi.Size = new System.Drawing.Size(110, 40);
            this.btnLamMoi.TabIndex = 3;
            this.btnLamMoi.Text = "Làm mới";
            this.btnLamMoi.UseVisualStyleBackColor = true;
            // 
            // pnlBottomCard
            // 
            this.pnlBottomCard.BackColor = System.Drawing.Color.White;
            this.pnlBottomCard.Controls.Add(this.dgvDanhSach);
            this.pnlBottomCard.Controls.Add(this.pnlFilterBar);
            this.pnlBottomCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBottomCard.Location = new System.Drawing.Point(16, 308);
            this.pnlBottomCard.Name = "pnlBottomCard";
            this.pnlBottomCard.Padding = new System.Windows.Forms.Padding(18, 14, 18, 14);
            this.pnlBottomCard.Size = new System.Drawing.Size(1048, 384);
            this.pnlBottomCard.TabIndex = 1;
            // 
            // dgvDanhSach
            // 
            this.dgvDanhSach.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDanhSach.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colMaTour,
            this.colTenTour,
            this.colPhanLoai,
            this.colDonGia,
            this.colNgayKhoiHanh,
            this.colSoCho,
            this.colTrangThai,
            this.colGhiChu});
            this.dgvDanhSach.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDanhSach.Location = new System.Drawing.Point(18, 62);
            this.dgvDanhSach.Name = "dgvDanhSach";
            this.dgvDanhSach.Size = new System.Drawing.Size(1012, 308);
            this.dgvDanhSach.TabIndex = 0;
            // 
            // colMaTour
            // 
            this.colMaTour.DataPropertyName = "MaTour";
            this.colMaTour.HeaderText = "Mã Tour";
            this.colMaTour.Name = "colMaTour";
            this.colMaTour.ReadOnly = true;
            this.colMaTour.Width = 100;
            // 
            // colTenTour
            // 
            this.colTenTour.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colTenTour.DataPropertyName = "TenTour";
            this.colTenTour.HeaderText = "Tên Tour Du Lịch";
            this.colTenTour.MinimumWidth = 220;
            this.colTenTour.Name = "colTenTour";
            this.colTenTour.ReadOnly = true;
            // 
            // colPhanLoai
            // 
            this.colPhanLoai.DataPropertyName = "PhanLoai";
            this.colPhanLoai.HeaderText = "Phân Loại";
            this.colPhanLoai.Name = "colPhanLoai";
            this.colPhanLoai.ReadOnly = true;
            this.colPhanLoai.Width = 150;
            // 
            // colDonGia
            // 
            this.colDonGia.DataPropertyName = "DonGia";
            this.colDonGia.HeaderText = "Đơn Giá";
            this.colDonGia.Name = "colDonGia";
            this.colDonGia.ReadOnly = true;
            this.colDonGia.Width = 130;
            // 
            // colNgayKhoiHanh
            // 
            this.colNgayKhoiHanh.DataPropertyName = "NgayKhoiHanh";
            this.colNgayKhoiHanh.HeaderText = "Khởi Hành";
            this.colNgayKhoiHanh.Name = "colNgayKhoiHanh";
            this.colNgayKhoiHanh.ReadOnly = true;
            this.colNgayKhoiHanh.Width = 110;
            // 
            // colSoCho
            // 
            this.colSoCho.DataPropertyName = "SoCho";
            this.colSoCho.HeaderText = "Số Chỗ";
            this.colSoCho.Name = "colSoCho";
            this.colSoCho.ReadOnly = true;
            this.colSoCho.Width = 85;
            // 
            // colTrangThai
            // 
            this.colTrangThai.DataPropertyName = "TrangThai";
            this.colTrangThai.HeaderText = "Trạng Thái";
            this.colTrangThai.Name = "colTrangThai";
            this.colTrangThai.ReadOnly = true;
            this.colTrangThai.Width = 135;
            // 
            // colGhiChu
            // 
            this.colGhiChu.DataPropertyName = "GhiChu";
            this.colGhiChu.HeaderText = "Điểm Tham Quan Nổi Bật";
            this.colGhiChu.Name = "colGhiChu";
            this.colGhiChu.ReadOnly = true;
            this.colGhiChu.Width = 180;
            // 
            // pnlFilterBar
            // 
            this.pnlFilterBar.Controls.Add(this.lblTongBanGhi);
            this.pnlFilterBar.Controls.Add(this.cboLocTrangThai);
            this.pnlFilterBar.Controls.Add(this.lblLoc);
            this.pnlFilterBar.Controls.Add(this.txtTimKiem);
            this.pnlFilterBar.Controls.Add(this.lblTimKiem);
            this.pnlFilterBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlFilterBar.Location = new System.Drawing.Point(18, 14);
            this.pnlFilterBar.Name = "pnlFilterBar";
            this.pnlFilterBar.Size = new System.Drawing.Size(1012, 48);
            this.pnlFilterBar.TabIndex = 1;
            // 
            // lblTongBanGhi
            // 
            this.lblTongBanGhi.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblTongBanGhi.AutoSize = true;
            this.lblTongBanGhi.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTongBanGhi.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(99)))), ((int)(((byte)(235)))));
            this.lblTongBanGhi.Location = new System.Drawing.Point(860, 14);
            this.lblTongBanGhi.Name = "lblTongBanGhi";
            this.lblTongBanGhi.Size = new System.Drawing.Size(125, 17);
            this.lblTongBanGhi.TabIndex = 4;
            this.lblTongBanGhi.Text = "Tổng cộng: 0 tour";
            // 
            // cboLocTrangThai
            // 
            this.cboLocTrangThai.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboLocTrangThai.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.cboLocTrangThai.FormattingEnabled = true;
            this.cboLocTrangThai.Location = new System.Drawing.Point(520, 10);
            this.cboLocTrangThai.Name = "cboLocTrangThai";
            this.cboLocTrangThai.Size = new System.Drawing.Size(190, 25);
            this.cboLocTrangThai.TabIndex = 3;
            // 
            // lblLoc
            // 
            this.lblLoc.AutoSize = true;
            this.lblLoc.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblLoc.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblLoc.Location = new System.Drawing.Point(440, 14);
            this.lblLoc.Name = "lblLoc";
            this.lblLoc.Size = new System.Drawing.Size(75, 17);
            this.lblLoc.TabIndex = 2;
            this.lblLoc.Text = "Trạng thái:";
            // 
            // txtTimKiem
            // 
            this.txtTimKiem.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.txtTimKiem.Location = new System.Drawing.Point(120, 10);
            this.txtTimKiem.Name = "txtTimKiem";
            this.txtTimKiem.Size = new System.Drawing.Size(280, 25);
            this.txtTimKiem.TabIndex = 1;
            // 
            // lblTimKiem
            // 
            this.lblTimKiem.AutoSize = true;
            this.lblTimKiem.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTimKiem.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblTimKiem.Location = new System.Drawing.Point(3, 14);
            this.lblTimKiem.Name = "lblTimKiem";
            this.lblTimKiem.Size = new System.Drawing.Size(107, 17);
            this.lblTimKiem.TabIndex = 0;
            this.lblTimKiem.Text = "Tìm kiếm nhanh:";
            // 
            // errProvider
            // 
            this.errProvider.BlinkStyle = System.Windows.Forms.ErrorBlinkStyle.NeverBlink;
            this.errProvider.ContainerControl = this;
            // 
            // ucTourManagement
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.Controls.Add(this.pnlBottomCard);
            this.Controls.Add(this.pnlTopCard);
            this.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.Margin = new System.Windows.Forms.Padding(0);
            this.Name = "ucTourManagement";
            this.Padding = new System.Windows.Forms.Padding(16, 16, 16, 16);
            this.Size = new System.Drawing.Size(1080, 708);
            this.pnlTopCard.ResumeLayout(false);
            this.pnlTopCard.PerformLayout();
            this.tblInputLayout.ResumeLayout(false);
            this.tblInputLayout.PerformLayout();
            this.pnlActions.ResumeLayout(false);
            this.pnlBottomCard.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvDanhSach)).EndInit();
            this.pnlFilterBar.ResumeLayout(false);
            this.pnlFilterBar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.errProvider)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlTopCard;
        private System.Windows.Forms.Label lblFormTitle;
        private System.Windows.Forms.Label lblFormSubtitle;
        private System.Windows.Forms.TableLayoutPanel tblInputLayout;
        private System.Windows.Forms.Label lblMaTour;
        private System.Windows.Forms.TextBox txtMaTour;
        private System.Windows.Forms.Label lblNgayKhoiHanh;
        private System.Windows.Forms.DateTimePicker dtpNgayKhoiHanh;
        private System.Windows.Forms.Label lblTenTour;
        private System.Windows.Forms.TextBox txtTenTour;
        private System.Windows.Forms.Label lblSoCho;
        private System.Windows.Forms.TextBox txtSoCho;
        private System.Windows.Forms.Label lblPhanLoai;
        private System.Windows.Forms.ComboBox cboPhanLoai;
        private System.Windows.Forms.Label lblTrangThai;
        private System.Windows.Forms.ComboBox cboTrangThai;
        private System.Windows.Forms.Label lblDonGia;
        private System.Windows.Forms.TextBox txtDonGia;
        private System.Windows.Forms.Label lblGhiChu;
        private System.Windows.Forms.TextBox txtGhiChu;
        private System.Windows.Forms.FlowLayoutPanel pnlActions;
        private System.Windows.Forms.Button btnThem;
        private System.Windows.Forms.Button btnLuu;
        private System.Windows.Forms.Button btnXoa;
        private System.Windows.Forms.Button btnLamMoi;
        private System.Windows.Forms.Panel pnlBottomCard;
        private System.Windows.Forms.Panel pnlFilterBar;
        private System.Windows.Forms.Label lblTimKiem;
        private System.Windows.Forms.TextBox txtTimKiem;
        private System.Windows.Forms.Label lblLoc;
        private System.Windows.Forms.ComboBox cboLocTrangThai;
        private System.Windows.Forms.Label lblTongBanGhi;
        private System.Windows.Forms.DataGridView dgvDanhSach;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMaTour;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTenTour;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPhanLoai;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDonGia;
        private System.Windows.Forms.DataGridViewTextBoxColumn colNgayKhoiHanh;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSoCho;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTrangThai;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGhiChu;
        private System.Windows.Forms.ErrorProvider errProvider;
    }
}
