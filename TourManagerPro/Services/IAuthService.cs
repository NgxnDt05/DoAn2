using System.Threading.Tasks;
using TourManagerPro.Models;

namespace TourManagerPro.Services
{
    public interface IAuthService
    {
        /// <summary>
        /// Xác thực thông tin đăng nhập từ CSDL SQL Server hoặc Mock Fallback
        /// </summary>
        Task<(bool Success, UserModel? User, string Message)> AuthenticateAsync(string username, string password);

        /// <summary>
        /// Kiểm tra trạng thái kết nối tới máy chủ SQL Server
        /// </summary>
        Task<(bool IsConnected, string Message)> TestSqlConnectionAsync();
    }
}
