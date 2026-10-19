namespace QuanLyTourDuLich_BacLieu.Controls
{
    partial class ucDashboard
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
            this.pnlTopCards = new System.Windows.Forms.TableLayoutPanel();
            this.cardRevenue = new System.Windows.Forms.Panel();
            this.lblRevSub = new System.Windows.Forms.Label();
            this.lblRevVal = new System.Windows.Forms.Label();
            this.lblRevTitle = new System.Windows.Forms.Label();
            this.cardTours = new System.Windows.Forms.Panel();
            this.lblToursSub = new System.Windows.Forms.Label();
            this.lblToursVal = new System.Windows.Forms.Label();
            this.lblToursTitle = new System.Windows.Forms.Label();
            this.cardGuests = new System.Windows.Forms.Panel();
            this.lblGuestsSub = new System.Windows.Forms.Label();
            this.lblGuestsVal = new System.Windows.Forms.Label();
            this.lblGuestsTitle = new System.Windows.Forms.Label();
            this.cardPartners = new System.Windows.Forms.Panel();
            this.lblPartnersSub = new System.Windows.Forms.Label();
            this.lblPartnersVal = new System.Windows.Forms.Label();
            this.lblPartnersTitle = new System.Windows.Forms.Label();
            this.pnlBottomSection = new System.Windows.Forms.Panel();
            this.pnlEventCard = new System.Windows.Forms.Panel();
            this.lblEventBody = new System.Windows.Forms.Label();
            this.lblEventTitle = new System.Windows.Forms.Label();
            this.pnlGridCard = new System.Windows.Forms.Panel();
            this.dgvTopTours = new System.Windows.Forms.DataGridView();
            this.colRank = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTourName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colBooked = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRevenue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRating = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblGridTitle = new System.Windows.Forms.Label();
            this.pnlTopCards.SuspendLayout();
            this.cardRevenue.SuspendLayout();
            this.cardTours.SuspendLayout();
            this.cardGuests.SuspendLayout();
            this.cardPartners.SuspendLayout();
            this.pnlBottomSection.SuspendLayout();
            this.pnlEventCard.SuspendLayout();
            this.pnlGridCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTopTours)).BeginInit();
            this.SuspendLayout();
            // 
            // pnlTopCards
            // 
            this.pnlTopCards.ColumnCount = 4;
            this.pnlTopCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.pnlTopCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.pnlTopCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.pnlTopCards.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.pnlTopCards.Controls.Add(this.cardRevenue, 0, 0);
            this.pnlTopCards.Controls.Add(this.cardTours, 1, 0);
            this.pnlTopCards.Controls.Add(this.cardGuests, 2, 0);
            this.pnlTopCards.Controls.Add(this.cardPartners, 3, 0);
            this.pnlTopCards.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopCards.Location = new System.Drawing.Point(16, 16);
            this.pnlTopCards.Name = "pnlTopCards";
            this.pnlTopCards.RowCount = 1;
            this.pnlTopCards.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlTopCards.Size = new System.Drawing.Size(1048, 125);
            this.pnlTopCards.TabIndex = 0;
            // 
            // cardRevenue
            // 
            this.cardRevenue.BackColor = System.Drawing.Color.White;
            this.cardRevenue.Controls.Add(this.lblRevSub);
            this.cardRevenue.Controls.Add(this.lblRevVal);
            this.cardRevenue.Controls.Add(this.lblRevTitle);
            this.cardRevenue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardRevenue.Location = new System.Drawing.Point(0, 0);
            this.cardRevenue.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.cardRevenue.Name = "cardRevenue";
            this.cardRevenue.Padding = new System.Windows.Forms.Padding(16, 14, 16, 14);
            this.cardRevenue.Size = new System.Drawing.Size(252, 125);
            this.cardRevenue.TabIndex = 0;
            // 
            // lblRevSub
            // 
            this.lblRevSub.AutoSize = true;
            this.lblRevSub.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblRevSub.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(13)))), ((int)(((byte)(148)))), ((int)(((byte)(136)))));
            this.lblRevSub.Location = new System.Drawing.Point(16, 88);
            this.lblRevSub.Name = "lblRevSub";
            this.lblRevSub.Size = new System.Drawing.Size(175, 15);
            this.lblRevSub.TabIndex = 2;
            this.lblRevSub.Text = "↗ +18.5% so với tháng trước";
            // 
            // lblRevVal
            // 
            this.lblRevVal.AutoSize = true;
            this.lblRevVal.Font = new System.Drawing.Font("Segoe UI", 15.5F, System.Drawing.FontStyle.Bold);
            this.lblRevVal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblRevVal.Location = new System.Drawing.Point(14, 46);
            this.lblRevVal.Name = "lblRevVal";
            this.lblRevVal.Size = new System.Drawing.Size(193, 30);
            this.lblRevVal.TabIndex = 1;
            this.lblRevVal.Text = "1,485,000,000 đ";
            // 
            // lblRevTitle
            // 
            this.lblRevTitle.AutoSize = true;
            this.lblRevTitle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblRevTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblRevTitle.Location = new System.Drawing.Point(16, 16);
            this.lblRevTitle.Name = "lblRevTitle";
            this.lblRevTitle.Size = new System.Drawing.Size(126, 17);
            this.lblRevTitle.TabIndex = 0;
            this.lblRevTitle.Text = "DOANH THU TOUR";
            // 
            // cardTours
            // 
            this.cardTours.BackColor = System.Drawing.Color.White;
            this.cardTours.Controls.Add(this.lblToursSub);
            this.cardTours.Controls.Add(this.lblToursVal);
            this.cardTours.Controls.Add(this.lblToursTitle);
            this.cardTours.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardTours.Location = new System.Drawing.Point(262, 0);
            this.cardTours.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.cardTours.Name = "cardTours";
            this.cardTours.Padding = new System.Windows.Forms.Padding(16, 14, 16, 14);
            this.cardTours.Size = new System.Drawing.Size(252, 125);
            this.cardTours.TabIndex = 1;
            // 
            // lblToursSub
            // 
            this.lblToursSub.AutoSize = true;
            this.lblToursSub.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblToursSub.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(99)))), ((int)(((byte)(235)))));
            this.lblToursSub.Location = new System.Drawing.Point(16, 88);
            this.lblToursSub.Name = "lblToursSub";
            this.lblToursSub.Size = new System.Drawing.Size(155, 15);
            this.lblToursSub.TabIndex = 2;
            this.lblToursSub.Text = "12 Tour khởi hành tuần này";
            // 
            // lblToursVal
            // 
            this.lblToursVal.AutoSize = true;
            this.lblToursVal.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblToursVal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblToursVal.Location = new System.Drawing.Point(14, 46);
            this.lblToursVal.Name = "lblToursVal";
            this.lblToursVal.Size = new System.Drawing.Size(95, 30);
            this.lblToursVal.TabIndex = 1;
            this.lblToursVal.Text = "28 Tour";
            // 
            // lblToursTitle
            // 
            this.lblToursTitle.AutoSize = true;
            this.lblToursTitle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblToursTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblToursTitle.Location = new System.Drawing.Point(16, 16);
            this.lblToursTitle.Name = "lblToursTitle";
            this.lblToursTitle.Size = new System.Drawing.Size(117, 17);
            this.lblToursTitle.TabIndex = 0;
            this.lblToursTitle.Text = "TOUR HOẠT ĐỘNG";
            // 
            // cardGuests
            // 
            this.cardGuests.BackColor = System.Drawing.Color.White;
            this.cardGuests.Controls.Add(this.lblGuestsSub);
            this.cardGuests.Controls.Add(this.lblGuestsVal);
            this.cardGuests.Controls.Add(this.lblGuestsTitle);
            this.cardGuests.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardGuests.Location = new System.Drawing.Point(524, 0);
            this.cardGuests.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.cardGuests.Name = "cardGuests";
            this.cardGuests.Padding = new System.Windows.Forms.Padding(16, 14, 16, 14);
            this.cardGuests.Size = new System.Drawing.Size(252, 125);
            this.cardGuests.TabIndex = 2;
            // 
            // lblGuestsSub
            // 
            this.lblGuestsSub.AutoSize = true;
            this.lblGuestsSub.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblGuestsSub.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(13)))), ((int)(((byte)(148)))), ((int)(((byte)(136)))));
            this.lblGuestsSub.Location = new System.Drawing.Point(16, 88);
            this.lblGuestsSub.Name = "lblGuestsSub";
            this.lblGuestsSub.Size = new System.Drawing.Size(155, 15);
            this.lblGuestsSub.TabIndex = 2;
            this.lblGuestsSub.Text = "85% Công suất ghế đăng ký";
            // 
            // lblGuestsVal
            // 
            this.lblGuestsVal.AutoSize = true;
            this.lblGuestsVal.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblGuestsVal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblGuestsVal.Location = new System.Drawing.Point(14, 46);
            this.lblGuestsVal.Name = "lblGuestsVal";
            this.lblGuestsVal.Size = new System.Drawing.Size(135, 30);
            this.lblGuestsVal.TabIndex = 1;
            this.lblGuestsVal.Text = "1,840 Khách";
            // 
            // lblGuestsTitle
            // 
            this.lblGuestsTitle.AutoSize = true;
            this.lblGuestsTitle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblGuestsTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblGuestsTitle.Location = new System.Drawing.Point(16, 16);
            this.lblGuestsTitle.Name = "lblGuestsTitle";
            this.lblGuestsTitle.Size = new System.Drawing.Size(117, 17);
            this.lblGuestsTitle.TabIndex = 0;
            this.lblGuestsTitle.Text = "LƯỢNG DU KHÁCH";
            // 
            // cardPartners
            // 
            this.cardPartners.BackColor = System.Drawing.Color.White;
            this.cardPartners.Controls.Add(this.lblPartnersSub);
            this.cardPartners.Controls.Add(this.lblPartnersVal);
            this.cardPartners.Controls.Add(this.lblPartnersTitle);
            this.cardPartners.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardPartners.Location = new System.Drawing.Point(786, 0);
            this.cardPartners.Margin = new System.Windows.Forms.Padding(0);
            this.cardPartners.Name = "cardPartners";
            this.cardPartners.Padding = new System.Windows.Forms.Padding(16, 14, 16, 14);
            this.cardPartners.Size = new System.Drawing.Size(262, 125);
            this.cardPartners.TabIndex = 3;
            // 
            // lblPartnersSub
            // 
            this.lblPartnersSub.AutoSize = true;
            this.lblPartnersSub.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblPartnersSub.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblPartnersSub.Location = new System.Drawing.Point(16, 88);
            this.lblPartnersSub.Name = "lblPartnersSub";
            this.lblPartnersSub.Size = new System.Drawing.Size(185, 15);
            this.lblPartnersSub.TabIndex = 2;
            this.lblPartnersSub.Text = "Khách sạn, Nhà hàng & Thắng cảnh";
            // 
            // lblPartnersVal
            // 
            this.lblPartnersVal.AutoSize = true;
            this.lblPartnersVal.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblPartnersVal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblPartnersVal.Location = new System.Drawing.Point(14, 46);
            this.lblPartnersVal.Name = "lblPartnersVal";
            this.lblPartnersVal.Size = new System.Drawing.Size(117, 30);
            this.lblPartnersVal.TabIndex = 1;
            this.lblPartnersVal.Text = "45 Đối tác";
            // 
            // lblPartnersTitle
            // 
            this.lblPartnersTitle.AutoSize = true;
            this.lblPartnersTitle.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblPartnersTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblPartnersTitle.Location = new System.Drawing.Point(16, 16);
            this.lblPartnersTitle.Name = "lblPartnersTitle";
            this.lblPartnersTitle.Size = new System.Drawing.Size(126, 17);
            this.lblPartnersTitle.TabIndex = 0;
            this.lblPartnersTitle.Text = "MẠNG LƯỚI ĐỐI TÁC";
            // 
            // pnlBottomSection
            // 
            this.pnlBottomSection.Controls.Add(this.pnlEventCard);
            this.pnlBottomSection.Controls.Add(this.pnlGridCard);
            this.pnlBottomSection.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBottomSection.Location = new System.Drawing.Point(16, 153);
            this.pnlBottomSection.Name = "pnlBottomSection";
            this.pnlBottomSection.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.pnlBottomSection.Size = new System.Drawing.Size(1048, 539);
            this.pnlBottomSection.TabIndex = 1;
            // 
            // pnlEventCard
            // 
            this.pnlEventCard.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlEventCard.BackColor = System.Drawing.Color.White;
            this.pnlEventCard.Controls.Add(this.lblEventBody);
            this.pnlEventCard.Controls.Add(this.lblEventTitle);
            this.pnlEventCard.Location = new System.Drawing.Point(718, 12);
            this.pnlEventCard.Name = "pnlEventCard";
            this.pnlEventCard.Padding = new System.Windows.Forms.Padding(18, 16, 18, 16);
            this.pnlEventCard.Size = new System.Drawing.Size(330, 527);
            this.pnlEventCard.TabIndex = 1;
            // 
            // lblEventBody
            // 
            this.lblEventBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEventBody.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblEventBody.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(51)))), ((int)(((byte)(65)))), ((int)(((byte)(85)))));
            this.lblEventBody.Location = new System.Drawing.Point(18, 44);
            this.lblEventBody.Name = "lblEventBody";
            this.lblEventBody.Size = new System.Drawing.Size(294, 467);
            this.lblEventBody.TabIndex = 1;
            this.lblEventBody.Text = "Đang cập nhật sự kiện...";
            // 
            // lblEventTitle
            // 
            this.lblEventTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblEventTitle.Font = new System.Drawing.Font("Segoe UI", 11.5F, System.Drawing.FontStyle.Bold);
            this.lblEventTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblEventTitle.Location = new System.Drawing.Point(18, 16);
            this.lblEventTitle.Name = "lblEventTitle";
            this.lblEventTitle.Size = new System.Drawing.Size(294, 28);
            this.lblEventTitle.TabIndex = 0;
            this.lblEventTitle.Text = "SỰ KIỆN DU LỊCH BẠC LIÊU";
            // 
            // pnlGridCard
            // 
            this.pnlGridCard.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlGridCard.BackColor = System.Drawing.Color.White;
            this.pnlGridCard.Controls.Add(this.dgvTopTours);
            this.pnlGridCard.Controls.Add(this.lblGridTitle);
            this.pnlGridCard.Location = new System.Drawing.Point(0, 12);
            this.pnlGridCard.Name = "pnlGridCard";
            this.pnlGridCard.Padding = new System.Windows.Forms.Padding(18, 16, 18, 16);
            this.pnlGridCard.Size = new System.Drawing.Size(704, 527);
            this.pnlGridCard.TabIndex = 0;
            // 
            // dgvTopTours
            // 
            this.dgvTopTours.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvTopTours.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colRank,
            this.colTourName,
            this.colBooked,
            this.colRevenue,
            this.colRating});
            this.dgvTopTours.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvTopTours.Location = new System.Drawing.Point(18, 44);
            this.dgvTopTours.Name = "dgvTopTours";
            this.dgvTopTours.Size = new System.Drawing.Size(668, 467);
            this.dgvTopTours.TabIndex = 1;
            // 
            // colRank
            // 
            this.colRank.DataPropertyName = "Rank";
            this.colRank.HeaderText = "Top";
            this.colRank.Name = "colRank";
            this.colRank.ReadOnly = true;
            this.colRank.Width = 60;
            // 
            // colTourName
            // 
            this.colTourName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colTourName.DataPropertyName = "TourName";
            this.colTourName.HeaderText = "Tên Tour Du Lịch";
            this.colTourName.Name = "colTourName";
            this.colTourName.ReadOnly = true;
            // 
            // colBooked
            // 
            this.colBooked.DataPropertyName = "Booked";
            this.colBooked.HeaderText = "Khách Đã Đặt";
            this.colBooked.Name = "colBooked";
            this.colBooked.ReadOnly = true;
            this.colBooked.Width = 115;
            // 
            // colRevenue
            // 
            this.colRevenue.DataPropertyName = "Revenue";
            this.colRevenue.HeaderText = "Doanh Thu";
            this.colRevenue.Name = "colRevenue";
            this.colRevenue.ReadOnly = true;
            this.colRevenue.Width = 125;
            // 
            // colRating
            // 
            this.colRating.DataPropertyName = "Rating";
            this.colRating.HeaderText = "Đánh Giá";
            this.colRating.Name = "colRating";
            this.colRating.ReadOnly = true;
            this.colRating.Width = 90;
            // 
            // lblGridTitle
            // 
            this.lblGridTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblGridTitle.Font = new System.Drawing.Font("Segoe UI", 11.5F, System.Drawing.FontStyle.Bold);
            this.lblGridTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblGridTitle.Location = new System.Drawing.Point(18, 16);
            this.lblGridTitle.Name = "lblGridTitle";
            this.lblGridTitle.Size = new System.Drawing.Size(668, 28);
            this.lblGridTitle.TabIndex = 0;
            this.lblGridTitle.Text = "TOP CÁC TOUR ĐƯỢC YÊU THÍCH NHẤT TẠI BẠC LIÊU";
            // 
            // ucDashboard
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.Controls.Add(this.pnlBottomSection);
            this.Controls.Add(this.pnlTopCards);
            this.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.Margin = new System.Windows.Forms.Padding(0);
            this.Name = "ucDashboard";
            this.Padding = new System.Windows.Forms.Padding(16);
            this.Size = new System.Drawing.Size(1080, 708);
            this.pnlTopCards.ResumeLayout(false);
            this.cardRevenue.ResumeLayout(false);
            this.cardRevenue.PerformLayout();
            this.cardTours.ResumeLayout(false);
            this.cardTours.PerformLayout();
            this.cardGuests.ResumeLayout(false);
            this.cardGuests.PerformLayout();
            this.cardPartners.ResumeLayout(false);
            this.cardPartners.PerformLayout();
            this.pnlBottomSection.ResumeLayout(false);
            this.pnlEventCard.ResumeLayout(false);
            this.pnlGridCard.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvTopTours)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel pnlTopCards;
        private System.Windows.Forms.Panel cardRevenue;
        private System.Windows.Forms.Label lblRevSub;
        private System.Windows.Forms.Label lblRevVal;
        private System.Windows.Forms.Label lblRevTitle;
        private System.Windows.Forms.Panel cardTours;
        private System.Windows.Forms.Label lblToursSub;
        private System.Windows.Forms.Label lblToursVal;
        private System.Windows.Forms.Label lblToursTitle;
        private System.Windows.Forms.Panel cardGuests;
        private System.Windows.Forms.Label lblGuestsSub;
        private System.Windows.Forms.Label lblGuestsVal;
        private System.Windows.Forms.Label lblGuestsTitle;
        private System.Windows.Forms.Panel cardPartners;
        private System.Windows.Forms.Label lblPartnersSub;
        private System.Windows.Forms.Label lblPartnersVal;
        private System.Windows.Forms.Label lblPartnersTitle;
        private System.Windows.Forms.Panel pnlBottomSection;
        private System.Windows.Forms.Panel pnlGridCard;
        private System.Windows.Forms.Label lblGridTitle;
        private System.Windows.Forms.DataGridView dgvTopTours;
        private System.Windows.Forms.Panel pnlEventCard;
        private System.Windows.Forms.Label lblEventTitle;
        private System.Windows.Forms.Label lblEventBody;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRank;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTourName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colBooked;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRevenue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRating;
    }
}
