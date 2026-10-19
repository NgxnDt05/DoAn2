using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TourManagerPro.Models;

namespace TourManagerPro.Views
{
    public partial class TourRegistrationView : UserControl
    {
        private readonly List<TourModel> _danhSachTour = new();
        private TourModel? _selectedTour = null;

        public TourRegistrationView()
        {
            InitializeComponent();
            InitializeDataSources();
            LoadMockData();
            RegisterEvents();
            HienThiDanhSach();
        }

        private void InitializeDataSources()
        {
            cboPhanLoai.ItemsSource = new[]
            {
                "Tour Văn hóa - Lịch sử",
                "Tour Sinh thái - Rừng ngập mặn",
                "Tour Tâm linh - Hành hương",
                "Tour 1 Ngày (Nội tỉnh Bạc Liêu)",
                "Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)"
            };
            cboPhanLoai.SelectedIndex = 0;

            var listTrangThai = new[]
            {
                "Sẵn sàng nhận khách",
                "Đang nhận khách",
                "Đã đủ chỗ",
                "Đã hoàn thành",
                "Đã hủy"
            };
            cboTrangThai.ItemsSource = listTrangThai;
            cboTrangThai.SelectedIndex = 1;

            var filterList = new List<string> { "Tất cả trạng thái" };
            filterList.AddRange(listTrangThai);
            cboLocTrangThai.ItemsSource = filterList;
            cboLocTrangThai.SelectedIndex = 0;

            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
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
            btnCapNhat.Click += BtnCapNhat_Click;
            btnXoa.Click += BtnXoa_Click;
            btnLamMoi.Click += (s, e) => ResetForm(xoaChon: true);

            dgvDanhSach.SelectionChanged += DgvDanhSach_SelectionChanged;
            txtTimKiem.TextChanged += (s, e) => HienThiDanhSach();
            cboLocTrangThai.SelectionChanged += (s, e) => HienThiDanhSach();
        }

        private void HienThiDanhSach()
        {
            string keyword = txtTimKiem.Text.Trim().ToLower();
            string selectedStatus = cboLocTrangThai.SelectedItem?.ToString() ?? "Tất cả trạng thái";

            var filtered = _danhSachTour.Where(t =>
                (string.IsNullOrEmpty(keyword) || 
                 t.MaTour.ToLower().Contains(keyword) || 
                 t.TenTour.ToLower().Contains(keyword) ||
                 t.PhanLoai.ToLower().Contains(keyword)) &&
                (selectedStatus == "Tất cả trạng thái" || t.TrangThai == selectedStatus)
            ).ToList();

            dgvDanhSach.ItemsSource = null;
            dgvDanhSach.ItemsSource = filtered;
            lblTongBanGhi.Text = $"Tổng cộng: {filtered.Count} tour";
        }

        private void DgvDanhSach_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgvDanhSach.SelectedItem is TourModel tour)
            {
                _selectedTour = tour;
                FillForm(tour);
            }
        }

        private void FillForm(TourModel tour)
        {
            txtMaTour.Text = tour.MaTour;
            txtTenTour.Text = tour.TenTour;
            cboPhanLoai.SelectedItem = tour.PhanLoai;
            txtDonGia.Text = tour.DonGia.ToString("G29");
            dpNgayKhoiHanh.SelectedDate = tour.NgayKhoiHanh;
            txtSoCho.Text = tour.SoCho.ToString();
            cboTrangThai.SelectedItem = tour.TrangThai;
            txtGhiChu.Text = tour.GhiChu;
            txtMaTour.IsReadOnly = true;
        }

        private void ResetForm(bool xoaChon)
        {
            if (xoaChon)
            {
                _selectedTour = null;
                dgvDanhSach.UnselectAll();
            }

            txtMaTour.IsReadOnly = false;
            txtMaTour.Text = GenerateNewMaTour();
            txtTenTour.Clear();
            cboPhanLoai.SelectedIndex = 0;
            txtDonGia.Clear();
            dpNgayKhoiHanh.SelectedDate = DateTime.Today.AddDays(3);
            txtSoCho.Text = "30";
            cboTrangThai.SelectedIndex = 0;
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
            donGia = 0;
            soCho = 0;

            if (string.IsNullOrWhiteSpace(txtMaTour.Text))
            {
                MessageBox.Show("Mã Tour không được để trống!", "Cảnh báo nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtMaTour.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtTenTour.Text) || txtTenTour.Text.Trim().Length < 5)
            {
                MessageBox.Show("Tên Tour phải có ít nhất 5 ký tự!", "Cảnh báo nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTenTour.Focus();
                return false;
            }

            string rawGia = txtDonGia.Text.Trim().Replace(",", "").Replace(".", "");
            if (!decimal.TryParse(rawGia, out donGia) || donGia <= 0)
            {
                MessageBox.Show("Đơn giá tour phải là số tiền dương (> 0 VNĐ)!", "Cảnh báo nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDonGia.Focus();
                return false;
            }

            if (!int.TryParse(txtSoCho.Text.Trim(), out soCho) || soCho <= 0 || soCho > 120)
            {
                MessageBox.Show("Số chỗ ngồi phải là số nguyên dương từ 1 đến 120 chỗ!", "Cảnh báo nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtSoCho.Focus();
                return false;
            }

            if (dpNgayKhoiHanh.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày khởi hành của tour!", "Cảnh báo nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTour != null)
            {
                ResetForm(xoaChon: true);
                return;
            }

            if (!ValidateFormInputs(out decimal donGia, out int soCho)) return;

            string maTour = txtMaTour.Text.Trim();
            if (_danhSachTour.Any(t => t.MaTour.Equals(maTour, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show($"Mã tour [{maTour}] đã tồn tại trong hệ thống!", "Trùng mã", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var newTour = new TourModel(
                maTour,
                txtTenTour.Text.Trim(),
                cboPhanLoai.SelectedItem?.ToString() ?? "",
                donGia,
                dpNgayKhoiHanh.SelectedDate!.Value,
                soCho,
                cboTrangThai.SelectedItem?.ToString() ?? "",
                txtGhiChu.Text.Trim()
            );

            _danhSachTour.Insert(0, newTour);
            HienThiDanhSach();
            ResetForm(xoaChon: true);

            MessageBox.Show($"Đã thêm mới Tour du lịch [{newTour.TenTour}] thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnCapNhat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTour == null)
            {
                MessageBox.Show("Vui lòng chọn một dòng tour trên danh sách bên dưới để cập nhật!", "Chưa chọn tour", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateFormInputs(out decimal donGia, out int soCho)) return;

            _selectedTour.TenTour = txtTenTour.Text.Trim();
            _selectedTour.PhanLoai = cboPhanLoai.SelectedItem?.ToString() ?? "";
            _selectedTour.DonGia = donGia;
            _selectedTour.NgayKhoiHanh = dpNgayKhoiHanh.SelectedDate!.Value;
            _selectedTour.SoCho = soCho;
            _selectedTour.TrangThai = cboTrangThai.SelectedItem?.ToString() ?? "";
            _selectedTour.GhiChu = txtGhiChu.Text.Trim();

            HienThiDanhSach();
            MessageBox.Show($"Đã cập nhật thông tin Tour [{_selectedTour.MaTour}] thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTour == null)
            {
                MessageBox.Show("Vui lòng chọn một dòng tour cần xóa trên danh sách bên dưới!", "Chưa chọn tour", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa Tour [{_selectedTour.MaTour} - {_selectedTour.TenTour}] khỏi hệ thống Bạc Liêu Travel không?", 
                "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _danhSachTour.Remove(_selectedTour);
                _selectedTour = null;
                HienThiDanhSach();
                ResetForm(xoaChon: true);
                MessageBox.Show("Đã xóa tour thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
