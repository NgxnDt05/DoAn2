using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Constants;
using QuanLyTourDuLich_BacLieu.Helpers;

namespace QuanLyTourDuLich_BacLieu.Controls
{
    public partial class ucDashboard : UserControl
    {
        public ucDashboard()
        {
            InitializeComponent();
            SetupCustomUI();
            LoadDashboardData();
        }

        private void SetupCustomUI()
        {
            UIHelper.ApplyModernStyleToGrid(dgvTopTours);

            cardRevenue.Paint += UIHelper.PaintCardBorder;
            cardTours.Paint += UIHelper.PaintCardBorder;
            cardGuests.Paint += UIHelper.PaintCardBorder;
            cardPartners.Paint += UIHelper.PaintCardBorder;
            pnlGridCard.Paint += UIHelper.PaintCardBorder;
            pnlEventCard.Paint += UIHelper.PaintCardBorder;

            colRank.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colBooked.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colRevenue.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colRating.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void LoadDashboardData()
        {
            // Nạp dữ liệu Top Tour
            var topTours = new List<object>
            {
                new { Rank = "#1", TourName = "Tour Nhà Công Tử Bạc Liêu - Cánh Đồng Điện Gió - Mẹ Nam Hải", Booked = "520 khách", Revenue = "390,000,000 đ", Rating = "⭐ 4.9/5" },
                new { Rank = "#2", TourName = "Hành Hương Tâm Linh: Nhà Thờ Cha Diệp - Chùa Ghôsitaram", Booked = "480 khách", Revenue = "312,000,000 đ", Rating = "⭐ 4.8/5" },
                new { Rank = "#3", TourName = "Sinh Thái Bạc Liêu: Vườn Chim - Rừng Ngập Mặn Nhà Mát", Booked = "350 khách", Revenue = "437,500,000 đ", Rating = "⭐ 4.7/5" },
                new { Rank = "#4", TourName = "Di Sản Văn Hóa: Khu Lưu Niệm Đờn Ca Tài Tử Cao Văn Lầu", Booked = "290 khách", Revenue = "246,500,000 đ", Rating = "⭐ 4.9/5" },
                new { Rank = "#5", TourName = "Liên Tuyến Nghỉ Dưỡng: Bạc Liêu - Cà Mau Đất Mũi (2N1Đ)", Booked = "180 khách", Revenue = "513,000,000 đ", Rating = "⭐ 5.0/5" }
            };

            dgvTopTours.DataSource = topTours;

            // Nạp nội dung sự kiện du lịch Bạc Liêu
            lblEventBody.Text = 
                "🏛️ Lễ hội Dạ cổ hoài lang Bạc Liêu:\n" +
                "   Diễn ra vào Rằm tháng 8 Âm lịch tại Khu lưu niệm Nghệ thuật Đờn ca tài tử Nam Bộ và Nhạc sĩ Cao Văn Lầu.\n\n" +
                "🌊 Lễ hội Quán Âm Nam Hải (Mẹ Đông Hải):\n" +
                "   Khai mạc từ ngày 22 - 24 tháng 3 Âm lịch tại Phường Nhà Mát, thu hút hàng vạn Phật tử và du khách thập phương.\n\n" +
                "⚡ Check-in Cánh đồng Điện gió Bạc Liêu:\n" +
                "   Điểm đến biểu tượng xanh với 62 trụ turbine gió trên thềm lục địa ven biển, đẹp nhất vào lúc bình minh và hoàng hôn.\n\n" +
                "🍽️ Ẩm thực Bạc Liêu đặc sắc:\n" +
                "   Bánh xèo Giồng Nhãn, Bún bò cay Ánh Nguyệt, Bún nước lèo Bạc Liêu, Lẩu mắm đậm đà xứ biển.";
        }
    }
}
