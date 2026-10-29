using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using TourManagerPro.Data;
using TourManagerPro.Models;

namespace TourManagerPro.Services
{
    public class AuthService : IAuthService
    {
        // Danh sách tài khoản dự phòng khi chưa cấu hình xong SQL Server
        private readonly List<UserModel> _fallbackUsers = new()
        {
            new UserModel
            {
                Id = 1,
                Username = "huudat",
                Password = "123456",
                FullName = "Nguyễn Hữu Đạt",
                Email = "huudat@baclieu.travel",
                PhoneNumber = "0918.234.567",
                Role = "Admin",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            },
            new UserModel
            {
                Id = 2,
                Username = "nhatduy",
                Password = "123456",
                FullName = "Ngô Nhật Duy",
                Email = "nhatduy@baclieu.travel",
                PhoneNumber = "0945.678.901",
                Role = "Admin",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            },
            new UserModel
            {
                Id = 3,
                Username = "myduyen",
                Password = "123456",
                FullName = "Trần Mỹ Duyên",
                Email = "myduyen@baclieu.travel",
                PhoneNumber = "0903.112.233",
                Role = "Staff",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            },
            new UserModel
            {
                Id = 4,
                Username = "hoangkha",
                Password = "123456",
                FullName = "Lê Hoàng Kha",
                Email = "hoangkha@baclieu.travel",
                PhoneNumber = "0977.889.900",
                Role = "Staff",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            },
            new UserModel
            {
                Id = 5,
                Username = "admin",
                Password = "123456",
                FullName = "Nguyễn Hữu Đạt",
                Email = "admin@baclieu.travel",
                PhoneNumber = "0918.234.567",
                Role = "Admin",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            },
            new UserModel
            {
                Id = 6,
                Username = "nhanvien",
                Password = "123456",
                FullName = "Trần Mỹ Duyên",
                Email = "nhanvien@baclieu.travel",
                PhoneNumber = "0903.112.233",
                Role = "Staff",
                IsActive = true,
                AuthSource = "Bộ nhớ dự phòng (Offline Mock)"
            }
        };

        public async Task<(bool Success, UserModel? User, string Message)> AuthenticateAsync(string username, string password)
        {
            string mode = DbConfig.DatabaseMode;

            // 1. Chế độ dùng Mock thuần
            if (string.Equals(mode, "Mock", StringComparison.OrdinalIgnoreCase))
            {
                var mockUser = AuthenticateMock(username, password);
                if (mockUser != null)
                {
                    return (true, mockUser, "Đăng nhập thành công (Chế độ Mock Dữ Liệu)");
                }
                return (false, null, "Tên đăng nhập hoặc mật khẩu không chính xác!");
            }

            // 2. Chế độ thử kết nối SQL Server (Auto hoặc SqlOnly)
            try
            {
                using var conn = new SqlConnection(DbConfig.ConnectionString);
                await conn.OpenAsync();

                // Câu lệnh SQL tham số hóa chống SQL Injection
                const string query = @"
                    SELECT TOP 1 
                        MaNguoiDung, TenDangNhap, MatKhau, HoTen, Email, SoDienThoai, VaiTro, TrangThai
                    FROM NguoiDung
                    WHERE (TenDangNhap = @User OR Email = @User) 
                      AND MatKhau = @Pass";

                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.Add("@User", SqlDbType.NVarChar, 100).Value = username;
                cmd.Parameters.Add("@Pass", SqlDbType.NVarChar, 100).Value = password;

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    bool isActive = reader["TrangThai"] != DBNull.Value && Convert.ToBoolean(reader["TrangThai"]);
                    if (!isActive)
                    {
                        return (false, null, "Tài khoản của bạn đã bị khóa! Vui lòng liên hệ quản trị viên.");
                    }

                    var user = new UserModel
                    {
                        Id = reader["MaNguoiDung"] != DBNull.Value ? Convert.ToInt32(reader["MaNguoiDung"]) : 0,
                        Username = reader["TenDangNhap"]?.ToString() ?? username,
                        Password = "", // Không lưu mật khẩu trên model sau khi xác thực
                        FullName = reader["HoTen"]?.ToString() ?? "Người Dùng",
                        Email = reader["Email"]?.ToString() ?? "",
                        PhoneNumber = reader["SoDienThoai"]?.ToString() ?? "",
                        Role = reader["VaiTro"]?.ToString() ?? "Staff",
                        IsActive = isActive,
                        AuthSource = "Cơ Sở Dữ Liệu SQL Server"
                    };

                    return (true, user, "Đăng nhập thành công từ CSDL SQL Server!");
                }

                // Kết nối SQL được nhưng không tìm thấy user hoặc sai mật khẩu
                return (false, null, "Tên đăng nhập hoặc mật khẩu không chính xác!");
            }
            catch (Exception ex)
            {
                // Nếu bắt buộc SqlOnly thì báo lỗi kết nối SQL trực tiếp
                if (string.Equals(mode, "SqlOnly", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, null, $"Lỗi kết nối CSDL SQL Server: {ex.Message}");
                }

                // Nếu chế độ Auto: Tự động Fallback sang tài khoản mẫu an toàn để không chặn quá trình test
                var fallbackUser = AuthenticateMock(username, password);
                if (fallbackUser != null)
                {
                    return (true, fallbackUser, "Đăng nhập thành công (Dự phòng Offline do SQL Server chưa kết nối)");
                }

                return (false, null, "Tên đăng nhập hoặc mật khẩu không chính xác!");
            }
        }

        public async Task<(bool IsConnected, string Message)> TestSqlConnectionAsync()
        {
            try
            {
                using var conn = new SqlConnection(DbConfig.ConnectionString);
                await conn.OpenAsync();

                // Kiểm tra xem bảng NguoiDung đã tồn tại chưa
                const string checkTableQuery = @"
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES 
                    WHERE TABLE_NAME = 'NguoiDung'";

                using var cmd = new SqlCommand(checkTableQuery, conn);
                int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());

                if (count > 0)
                {
                    return (true, "Kết nối SQL Server thành công và bảng [NguoiDung] đã sẵn sàng!");
                }
                else
                {
                    return (true, "Đã kết nối SQL Server nhưng chưa có bảng [NguoiDung]. Hãy chạy file script tạo bảng.");
                }
            }
            catch (Exception ex)
            {
                return (false, $"Chưa kết nối được SQL Server: {ex.Message}");
            }
        }

        private UserModel? AuthenticateMock(string username, string password)
        {
            return _fallbackUsers.FirstOrDefault(u =>
                (u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) ||
                 u.Email.Equals(username, StringComparison.OrdinalIgnoreCase)) &&
                u.Password == password);
        }
    }
}
