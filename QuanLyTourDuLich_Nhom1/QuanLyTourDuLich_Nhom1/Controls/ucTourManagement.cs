using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Constants;
using QuanLyTourDuLich_BacLieu.Helpers;
using QuanLyTourDuLich_BacLieu.Models;

namespace QuanLyTourDuLich_BacLieu.Controls
{
    public partial class ucTourManagement : UserControl
    {
        private readonly List<TourModel> _danhSachTour = new();
        private TourModel? _selectedTour = null;

        public ucTourManagement()
        {
            InitializeComponent();
            SetupCustomUI();
            InitializeDataSources();
            LoadMockData();
            RegisterEvents();
            HienThiDanhSach();
        }

        private void SetupCustomUI()
        {
            // Thiết lập phong cách cho bảng dữ liệu
            UIHelper.ApplyModernStyleToGrid(dgvDanhSach);

            // Thiết lập màu sắc và hiệu ứng cho cụm nút hành động
            UIHelper.StyleActionButton(btnThem, UITheme.BtnThemMoi);
            UIHelper.StyleActionButton(btnLuu, UITheme.BtnLuuCapNhat);
            UIHelper.StyleActionButton(btnXoa, UITheme.BtnXoa);
            UIHelper.StyleActionButton(btnLamMoi, UITheme.BtnLamMoi);

            // Vẽ đường viền tinh tế cho các Card Panel
            pnlTopCard.Paint += UIHelper.PaintCardBorder;
            pnlBottomCard.Paint += UIHelper.PaintCardBorder;

            // Cấu hình định dạng căn lề cho các cột trong DataGridView
            colMaTour.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colNgayKhoiHanh.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colSoCho.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colTrangThai.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colDonGia.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void InitializeDataSources()
        {
            // Dữ liệu ComboBox Phân loại
            var listPhanLoai = new[]
            {
                "Tour Văn hóa - Lịch sử",
                "Tour Sinh thái - Rừng ngập mặn",
                "Tour Tâm linh - Hành hương",
                "Tour 1 Ngày (Trong tỉnh)",
                "Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)"
            };
            cboPhanLoai.Items.AddRange(listPhanLoai);
            if (cboPhanLoai.Items.Count > 0) cboPhanLoai.SelectedIndex = 0;

            // Dữ liệu ComboBox Trạng thái
            var listTrangThai = new[]
            {
                "Sẵn sàng nhận khách",
                "Đang nhận khách",
                "Đã đủ chỗ",
                "Đã hoàn thành",
                "Đã hủy"
            };
            cboTrangThai.Items.AddRange(listTrangThai);
            if (cboTrangThai.Items.Count > 0) cboTrangThai.SelectedIndex = 1;

            // Dữ liệu ComboBox Lọc trạng thái
            cboLocTrangThai.Items.Add("Tất cả trạng thái");
            cboLocTrangThai.Items.AddRange(listTrangThai);
            cboLocTrangThai.SelectedIndex = 0;
        }

        private void LoadMockData()
        {
            _danhSachTour.AddRange(new List<TourModel>
            {
                new("BL-001", "Tour Khám Phá Nhà Công Tử Bạc Liêu - Cánh Đồng Điện Gió - Quán Âm Phật Đài", 
                    "Tour Văn hóa - Lịch sử", 750000m, DateTime.Now.AddDays(3), 35, "Đang nhận khách", 
                    "Nhà Công tử Bạc Liêu, Cánh đồng Điện Gió, Chùa Quán Âm Phật Đài"),

                new("BL-002", "Hành Hương Tâm Linh: Nhà Thờ Tắc Sậy (Cha Diệp) - Chùa Ghôsitaram", 
                    "Tour Tâm linh - Hành hương", 650000m, DateTime.Now.AddDays(5), 45, "Sẵn sàng nhận khách", 
                    "Nhà thờ Cha Diệp, Chùa Ghôsitaram Bạc Liêu"),

                new("BL-003", "Khám Phá Thiên Nhiên: Vườn Chim Bạc Liêu - Rừng Ngập Mặn Nhà Mát", 
                    "Tour Sinh thái - Rừng ngập mặn", 1250000m, DateTime.Now.AddDays(7), 25, "Đang nhận khách", 
                    "Khu bảo tồn Vườn chim Bạc Liêu, Biển nhân tạo Nhà Mát"),

                new("BL-004", "Di Sản Đờn Ca Tài Tử: Khu Lưu Niệm Cao Văn Lầu - Tháp Cổ Vĩnh Hưng", 
                    "Tour Văn hóa - Lịch sử", 850000m, DateTime.Now.AddDays(10), 30, "Đã đủ chỗ", 
                    "Nhà hát Cao Văn Lầu hình 3 nón lá, Tháp Cổ Vĩnh Hưng"),

                new("BL-005", "Nghỉ Dưỡng Sinh Thái Bạc Liêu - Cà Mau Đất Mũi (2N1Đ)", 
                    "Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)", 2850000m, DateTime.Now.AddDays(14), 20, "Sẵn sàng nhận khách", 
                    "Khách sạn Bạc Liêu, Rừng U Minh Hạ, Cột mốc Đất Mũi")
            });
        }

        private void RegisterEvents()
        {
            btnThem.Click += BtnThem_Click;
            btnLuu.Click += BtnLuu_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm(xoaChon: true);

            dgvDanhSach.SelectionChanged += DgvDanhSach_SelectionChanged;
            dgvDanhSach.CellFormatting += DgvDanhSach_CellFormatting;

            txtTimKiem.TextChanged += (s, e) => HienThiDanhSach();
            cboLocTrangThai.SelectedIndexChanged += (s, e) => HienThiDanhSach();
        }

        private void HienThiDanhSach()
        {
            string keyword = txtTimKiem.Text.Trim().ToLower();
            string selectedTrangThai = cboLocTrangThai.SelectedItem?.ToString() ?? "Tất cả trạng thái";

            var filtered = _danhSachTour.Where(t =>
                (string.IsNullOrEmpty(keyword) || 
                 t.MaTour.ToLower().Contains(keyword) || 
                 t.TenTour.ToLower().Contains(keyword) ||
                 t.PhanLoai.ToLower().Contains(keyword)) &&
                (selectedTrangThai == "Tất cả trạng thái" || t.TrangThai == selectedTrangThai)
            ).ToList();

            dgvDanhSach.DataSource = null;
            dgvDanhSach.DataSource = filtered;

            lblTongBanGhi.Text = $"Tổng cộng: {filtered.Count} tour";
        }

        private void DgvDanhSach_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvDanhSach.CurrentRow?.DataBoundItem is TourModel tour)
            {
                _selectedTour = tour;
                FillForm(tour);
            }
        }

        private void DgvDanhSach_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            // Căn phải và format tiền tệ cho cột Đơn giá
            if (dgvDanhSach.Columns[e.ColumnIndex].Name == colDonGia.Name && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal gia))
                {
                    e.Value = gia.ToString("#,##0", CultureInfo.InvariantCulture) + " VNĐ";
                    e.FormattingApplied = true;
                }
            }
            // Định dạng ngày hiển thị đẹp mắt dd/MM/yyyy
            else if (dgvDanhSach.Columns[e.ColumnIndex].Name == colNgayKhoiHanh.Name && e.Value is DateTime dt)
            {
                e.Value = dt.ToString("dd/MM/yyyy");
                e.FormattingApplied = true;
            }
        }

        private void FillForm(TourModel tour)
        {
            errProvider.Clear();
            txtMaTour.Text = tour.MaTour;
            txtTenTour.Text = tour.TenTour;
            cboPhanLoai.SelectedItem = tour.PhanLoai;
            txtDonGia.Text = tour.DonGia.ToString("G29");
            dtpNgayKhoiHanh.Value = tour.NgayKhoiHanh;
            txtSoCho.Text = tour.SoCho.ToString();
            cboTrangThai.SelectedItem = tour.TrangThai;
            txtGhiChu.Text = tour.GhiChu;
            txtMaTour.ReadOnly = true; // Khóa mã khi chỉnh sửa
        }

        private void ResetForm(bool xoaChon)
        {
            errProvider.Clear();
            if (xoaChon)
            {
                _selectedTour = null;
                dgvDanhSach.ClearSelection();
            }

            txtMaTour.ReadOnly = false;
            txtMaTour.Text = GenerateNewMaTour();
            txtTenTour.Clear();
            if (cboPhanLoai.Items.Count > 0) cboPhanLoai.SelectedIndex = 0;
            txtDonGia.Clear();
            dtpNgayKhoiHanh.Value = DateTime.Today.AddDays(1);
            txtSoCho.Text = "30";
            if (cboTrangThai.Items.Count > 0) cboTrangThai.SelectedIndex = 0;
            txtGhiChu.Clear();

            txtTenTour.Focus();
        }

        private string GenerateNewMaTour()
        {
            int nextIndex = _danhSachTour.Count + 1;
            string newCode;
            do
            {
                newCode = $"BL-{nextIndex:D3}";
                nextIndex++;
            } while (_danhSachTour.Any(t => t.MaTour.Equals(newCode, StringComparison.OrdinalIgnoreCase)));

            return newCode;
        }

        private bool ValidateFormInputs(out decimal donGia, out int soCho)
        {
            bool isValid = true;
            errProvider.Clear();
            donGia = 0;
            soCho = 0;

            // 1. Kiểm tra Mã Tour
            if (string.IsNullOrWhiteSpace(txtMaTour.Text))
            {
                errProvider.SetError(txtMaTour, "Mã Tour không được để trống!");
                isValid = false;
            }

            // 2. Kiểm tra Tên Tour
            if (string.IsNullOrWhiteSpace(txtTenTour.Text))
            {
                errProvider.SetError(txtTenTour, "Vui lòng nhập Tên Tour!");
                isValid = false;
            }
            else if (txtTenTour.Text.Trim().Length < 5)
            {
                errProvider.SetError(txtTenTour, "Tên Tour phải có ít nhất 5 ký tự!");
                isValid = false;
            }

            // 3. Kiểm tra Đơn giá (phải là số dương)
            string rawGia = txtDonGia.Text.Trim().Replace(",", "").Replace(".", "");
            if (string.IsNullOrWhiteSpace(rawGia))
            {
                errProvider.SetError(txtDonGia, "Vui lòng nhập đơn giá tour!");
                isValid = false;
            }
            else if (!decimal.TryParse(rawGia, out donGia) || donGia <= 0)
            {
                errProvider.SetError(txtDonGia, "Đơn giá phải là số dương hợp lệ (> 0 VNĐ)!");
                isValid = false;
            }

            // 4. Kiểm tra Số chỗ (số nguyên > 0 và <= 100)
            if (string.IsNullOrWhiteSpace(txtSoCho.Text))
            {
                errProvider.SetError(txtSoCho, "Vui lòng nhập số chỗ ngồi!");
                isValid = false;
            }
            else if (!int.TryParse(txtSoCho.Text.Trim(), out soCho) || soCho <= 0 || soCho > 120)
            {
                errProvider.SetError(txtSoCho, "Số chỗ phải nằm trong khoảng từ 1 đến 120 chỗ!");
                isValid = false;
            }

            // 5. Kiểm tra ComboBox
            if (cboPhanLoai.SelectedIndex < 0)
            {
                errProvider.SetError(cboPhanLoai, "Vui lòng chọn phân loại tour!");
                isValid = false;
            }

            if (cboTrangThai.SelectedIndex < 0)
            {
                errProvider.SetError(cboTrangThai, "Vui lòng chọn trạng thái tour!");
                isValid = false;
            }

            return isValid;
        }

        private void BtnThem_Click(object? sender, EventArgs e)
        {
            ResetForm(xoaChon: true);
        }

        private void BtnLuu_Click(object? sender, EventArgs e)
        {
            if (!ValidateFormInputs(out decimal donGia, out int soCho))
            {
                MessageBox.Show(
                    "Dữ liệu nhập vào chưa hợp lệ. Vui lòng kiểm tra các vị trí báo đỏ!",
                    "Cảnh báo hợp lệ dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            string maTour = txtMaTour.Text.Trim();
            string tenTour = txtTenTour.Text.Trim();
            string phanLoai = cboPhanLoai.SelectedItem?.ToString() ?? "";
            DateTime ngayKhoiHanh = dtpNgayKhoiHanh.Value.Date;
            string trangThai = cboTrangThai.SelectedItem?.ToString() ?? "";
            string ghiChu = txtGhiChu.Text.Trim();

            // Nếu đang chọn sửa bản ghi
            if (_selectedTour != null)
            {
                _selectedTour.TenTour = tenTour;
                _selectedTour.PhanLoai = phanLoai;
                _selectedTour.DonGia = donGia;
                _selectedTour.NgayKhoiHanh = ngayKhoiHanh;
                _selectedTour.SoCho = soCho;
                _selectedTour.TrangThai = trangThai;
                _selectedTour.GhiChu = ghiChu;

                MessageBox.Show(
                    $"Cập nhật thông tin Tour [{maTour}] thành công!",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            else
            {
                // Thêm bản ghi mới
                if (_danhSachTour.Any(t => t.MaTour.Equals(maTour, StringComparison.OrdinalIgnoreCase)))
                {
                    errProvider.SetError(txtMaTour, "Mã Tour đã tồn tại trên hệ thống!");
                    MessageBox.Show("Mã Tour này đã tồn tại, vui lòng nhập mã khác!", "Trùng mã Tour", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var newTour = new TourModel(maTour, tenTour, phanLoai, donGia, ngayKhoiHanh, soCho, trangThai, ghiChu);
                _danhSachTour.Insert(0, newTour);

                MessageBox.Show(
                    $"Thêm mới Tour du lịch [{tenTour}] thành công!",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }

            HienThiDanhSach();
            ResetForm(xoaChon: false);
        }

        private void BtnXoa_Click(object? sender, EventArgs e)
        {
            if (_selectedTour == null)
            {
                MessageBox.Show(
                    "Vui lòng chọn dòng Tour cần xóa trên bảng dữ liệu bên dưới!",
                    "Chưa chọn Tour",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            var dialogResult = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa Tour [{_selectedTour.MaTour} - {_selectedTour.TenTour}] khỏi hệ thống Bạc Liêu Tourism không?",
                "Xác nhận xóa dữ liệu",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (dialogResult == DialogResult.Yes)
            {
                _danhSachTour.Remove(_selectedTour);
                _selectedTour = null;
                HienThiDanhSach();
                ResetForm(xoaChon: true);

                MessageBox.Show(
                    "Đã xóa Tour thành công!",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }
    }
}
