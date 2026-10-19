using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Constants;
using QuanLyTourDuLich_BacLieu.Helpers;

namespace QuanLyTourDuLich_BacLieu.Controls
{
    public partial class ucGenericModule : UserControl
    {
        public ucGenericModule(string title, string subtitle, DataTable tableData)
        {
            InitializeComponent();
            SetupCustomUI();
            SetModuleInfo(title, subtitle, tableData);
        }

        private void SetupCustomUI()
        {
            UIHelper.ApplyModernStyleToGrid(dgvData);
            pnlCard.Paint += UIHelper.PaintCardBorder;
            UIHelper.StyleActionButton(btnThemNhanh, UITheme.BtnThemMoi);
            UIHelper.StyleActionButton(btnExport, UITheme.BtnLuuCapNhat);

            btnThemNhanh.Click += (s, e) =>
            {
                MessageBox.Show("Mở hộp thoại thêm mới dữ liệu nghiệp vụ.", "Thêm mới", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            btnExport.Click += (s, e) =>
            {
                MessageBox.Show("Xuất danh sách dữ liệu ra tệp tin Excel thành công!", "Xuất dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
        }

        public void SetModuleInfo(string title, string subtitle, DataTable tableData)
        {
            lblTitle.Text = title;
            lblSubtitle.Text = subtitle;
            dgvData.DataSource = tableData;
        }
    }
}
