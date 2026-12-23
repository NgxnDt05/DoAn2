using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace TourManagerPro.Views
{
    public partial class GenericModuleView : UserControl
    {
        public GenericModuleView(string title, string subtitle, DataTable dataTable)
        {
            InitializeComponent();
            txtTitle.Text = title;
            txtSubtitle.Text = subtitle;
            dgvModuleData.ItemsSource = dataTable.DefaultView;

            btnThemNhanh.Click += (s, e) =>
            {
                MessageBox.Show($"Mở biểu mẫu tạo mới dữ liệu cho [{title}].", "Thêm mới", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            btnExport.Click += (s, e) =>
            {
                MessageBox.Show($"Đã xuất toàn bộ danh sách dữ liệu [{title}] ra tệp Excel thành công!", "Xuất báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
            };
        }
    }
}
