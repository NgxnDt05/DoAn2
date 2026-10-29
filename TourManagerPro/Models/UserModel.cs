using System;

namespace TourManagerPro.Models
{
    public class UserModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public string Role { get; set; } = "Staff"; // "Admin" hoặc "Staff"
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Nguồn xác thực: "SQL Server" hoặc "Bộ nhớ tạm (Offline Mock)"
        /// </summary>
        public string AuthSource { get; set; } = "Local";

        public string RoleDisplayName => Role == "Admin" ? "Quản Trị Viên (Admin)" : "Nhân Viên Điều Hành";

        public string Initials
        {
            get
            {
                if (string.IsNullOrWhiteSpace(FullName)) return "AD";
                var parts = FullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpper();
                return $"{parts[0][0]}{parts[^1][0]}".ToUpper();
            }
        }
    }
}
