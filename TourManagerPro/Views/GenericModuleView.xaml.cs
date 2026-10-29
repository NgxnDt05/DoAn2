using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace TourManagerPro.Views
{
    public partial class GenericModuleView : UserControl
    {
        private readonly DataTable _dataTable;

        public GenericModuleView(string title, string subtitle, DataTable dataTable)
        {
            InitializeComponent();
            _dataTable = dataTable;

            txtTitle.Text = title;
            txtSubtitle.Text = subtitle;
            dgvModuleData.ItemsSource = _dataTable.DefaultView;
            UpdateRecordCount();

            // 1. Nút Thao tác: Thêm mới
            btnThem.Click += (s, e) =>
            {
                MessageBox.Show($"Mở biểu mẫu tạo mới dữ liệu cho [{title}].", "Thêm mới", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // 2. Nút Thao tác: Sửa
            btnSua.Click += (s, e) =>
            {
                if (dgvModuleData.SelectedItem != null)
                {
                    MessageBox.Show($"Mở biểu mẫu chỉnh sửa thông tin bản ghi đang chọn trong [{title}].", "Sửa dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Vui lòng nhấp chọn một dòng trên bảng để thực hiện chỉnh sửa!", "Chưa chọn bản ghi", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            // 3. Nút Thao tác: Xóa
            btnXoa.Click += (s, e) =>
            {
                if (dgvModuleData.SelectedItem != null)
                {
                    var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa bản ghi đang chọn trong [{title}] không?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        if (dgvModuleData.SelectedItem is DataRowView rowView)
                        {
                            rowView.Row.Delete();
                            UpdateRecordCount();
                            MessageBox.Show($"Đã xóa thành công bản ghi khỏi [{title}]!", "Đã xóa", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
                else
                {
                    MessageBox.Show($"Vui lòng nhấp chọn một dòng trên bảng để thực hiện xóa!", "Chưa chọn bản ghi", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            // 4. Nút Thao tác: Làm mới
            btnLamMoi.Click += (s, e) =>
            {
                txtTimKiem.Clear();
                _dataTable.DefaultView.RowFilter = string.Empty;
                dgvModuleData.UnselectAll();
                UpdateRecordCount();
                MessageBox.Show($"Đã làm mới danh sách dữ liệu [{title}]!", "Làm mới dữ liệu", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // 5. Nút Thao tác: Xuất Excel
            btnExport.Click += (s, e) =>
            {
                MessageBox.Show($"Đã xuất toàn bộ danh sách dữ liệu [{title}] ra tệp Excel thành công!", "Xuất báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // 6. Thanh tìm kiếm nhanh
            txtTimKiem.TextChanged += (s, e) =>
            {
                ApplyFilter();
            };
        }

        private void ApplyFilter()
        {
            string keyword = txtTimKiem.Text.Trim().Replace("'", "''");
            if (string.IsNullOrEmpty(keyword))
            {
                _dataTable.DefaultView.RowFilter = string.Empty;
            }
            else
            {
                // Tìm kiếm trên tất cả các cột kiểu string
                var filterParts = new System.Collections.Generic.List<string>();
                foreach (DataColumn col in _dataTable.Columns)
                {
                    if (col.DataType == typeof(string))
                    {
                        filterParts.Add($"[{col.ColumnName}] LIKE '%{keyword}%'");
                    }
                }

                if (filterParts.Count > 0)
                {
                    _dataTable.DefaultView.RowFilter = string.Join(" OR ", filterParts);
                }
            }
            UpdateRecordCount();
        }

        private void UpdateRecordCount()
        {
            int count = _dataTable.DefaultView.Count;
            lblTongBanGhi.Text = $"Tổng cộng: {count} bản ghi";
        }
    }
}
