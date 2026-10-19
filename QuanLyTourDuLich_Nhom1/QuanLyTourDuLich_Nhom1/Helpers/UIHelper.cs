using System;
using System.Drawing;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Constants;

namespace QuanLyTourDuLich_BacLieu.Helpers
{
    /// <summary>
    /// Tiện ích hỗ trợ định hình giao diện hiện đại cho Windows Forms
    /// </summary>
    public static class UIHelper
    {
        /// <summary>
        /// Chuẩn hóa giao diện DataGridView theo phong cách Modern Clean Table
        /// </summary>
        public static void ApplyModernStyleToGrid(DataGridView dgv)
        {
            dgv.EnableHeadersVisualStyles = false;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = UITheme.GridLineColor;
            dgv.BackgroundColor = Color.White;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoGenerateColumns = false;
            dgv.AllowUserToResizeRows = false;
            dgv.RowTemplate.Height = 42;

            // Header Style
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeight = 44;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = UITheme.GridHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = UITheme.GridHeaderFg;
            dgv.ColumnHeadersDefaultCellStyle.Font = UITheme.FontGridHeader;
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);

            // Row Normal Style
            dgv.DefaultCellStyle.BackColor = UITheme.GridRowWhite;
            dgv.DefaultCellStyle.ForeColor = UITheme.TextDark;
            dgv.DefaultCellStyle.Font = UITheme.FontBody;
            dgv.DefaultCellStyle.SelectionBackColor = UITheme.GridSelectedBg;
            dgv.DefaultCellStyle.SelectionForeColor = UITheme.GridSelectedFg;
            dgv.DefaultCellStyle.Padding = new Padding(10, 0, 10, 0);

            // Alternating Row Style
            dgv.AlternatingRowsDefaultCellStyle.BackColor = UITheme.GridRowAlt;
            dgv.AlternatingRowsDefaultCellStyle.ForeColor = UITheme.TextDark;
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = UITheme.GridSelectedBg;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = UITheme.GridSelectedFg;
            dgv.AlternatingRowsDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
        }

        /// <summary>
        /// Tạo nút hành động chuẩn phẳng, bo góc nhẹ và hiệu ứng hover
        /// </summary>
        public static void StyleActionButton(Button btn, Color normalColor)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = normalColor;
            btn.ForeColor = Color.White;
            btn.Font = UITheme.FontBodyBold;
            btn.Cursor = Cursors.Hand;
            btn.Height = 38;

            int r = Math.Max(0, normalColor.R - 25);
            int g = Math.Max(0, normalColor.G - 25);
            int b = Math.Max(0, normalColor.B - 25);
            Color hoverColor = Color.FromArgb(r, g, b);

            btn.MouseEnter += (s, e) => btn.BackColor = hoverColor;
            btn.MouseLeave += (s, e) => btn.BackColor = normalColor;
        }

        /// <summary>
        /// Vẽ viền mềm nhẹ quanh panel để tạo hiệu ứng Card
        /// </summary>
        public static void PaintCardBorder(object? sender, PaintEventArgs e)
        {
            if (sender is Control ctrl)
            {
                using (var pen = new Pen(UITheme.BorderColor, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, ctrl.Width - 1, ctrl.Height - 1);
                }
            }
        }
    }
}
