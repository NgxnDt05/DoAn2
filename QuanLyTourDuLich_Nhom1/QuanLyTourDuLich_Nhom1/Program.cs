using System;
using System.Windows.Forms;
using QuanLyTourDuLich_BacLieu.Forms;

namespace QuanLyTourDuLich_BacLieu
{
    internal static class Program
    {
        /// <summary>
        /// Điểm khởi chạy chính của ứng dụng Quản lý Tour Du Lịch Bạc Liêu (.NET 8 WinForms)
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new frmMain());
        }
    }
}
