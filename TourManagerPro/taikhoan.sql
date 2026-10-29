-- ===================================================================================
-- HỆ THỐNG QUẢN LÝ & ĐIỀU HÀNH TOUR DU LỊCH BẠC LIÊU (TOUR MANAGER PRO)
-- KỊCH BẢN TẠO CƠ SỞ DỮ LIỆU ĐĂNG NHẬP (SQL SERVER AUTHENTICATION SCRIPT)
-- ===================================================================================

-- 1. TẠO CƠ SỞ DỮ LIỆU
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'QuanLyTourDuLich')
BEGIN
    CREATE DATABASE QuanLyTourDuLich;
END
GO

USE QuanLyTourDuLich;
GO

-- 2. TẠO BẢNG NGƯỜI DÙNG PHỤC VỤ ĐĂNG NHẬP & PHÂN QUYỀN
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[NguoiDung]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[NguoiDung] (
        [MaNguoiDung] INT IDENTITY(1,1) PRIMARY KEY,
        [TenDangNhap] NVARCHAR(50) NOT NULL UNIQUE,  -- Tên tài khoản đăng nhập
        [MatKhau] NVARCHAR(100) NOT NULL,            -- Mật khẩu
        [HoTen] NVARCHAR(100) NOT NULL,              -- Họ và tên đầy đủ
        [Email] NVARCHAR(100) NULL,                  -- Email (có thể dùng để đăng nhập)
        [SoDienThoai] NVARCHAR(20) NULL,             -- Số điện thoại liên hệ
        [VaiTro] NVARCHAR(20) NOT NULL DEFAULT 'Staff', -- 'Admin' (Toàn quyền) hoặc 'Staff' (Nhân viên)
        [TrangThai] BIT NOT NULL DEFAULT 1,          -- 1: Hoạt động / Cho phép đăng nhập, 0: Khóa
        [NgayTao] DATETIME DEFAULT GETDATE(),        -- Ngày tạo tài khoản
        [GhiChu] NVARCHAR(255) NULL
    );
END
GO

-- 3. XÓA DỮ LIỆU CŨ NẾU CÓ ĐỂ NẠP LẠI CHUẨN XÁC
DELETE FROM [dbo].[NguoiDung];
GO

-- 4. CHÈN DỮ LIỆU TÀI KHOẢN THEO YÊU CẦU:
-- 2 Quản trị viên (Admin): Nguyễn Hữu Đạt & Ngô Nhật Duy
-- 2 Nhân viên (Staff): Trần Mỹ Duyên & Lê Hoàng Kha
-- Kèm tài khoản nhanh (admin, nhanvien) để thuận tiện kiểm thử

INSERT INTO [dbo].[NguoiDung] ([TenDangNhap], [MatKhau], [HoTen], [Email], [SoDienThoai], [VaiTro], [TrangThai], [GhiChu])
VALUES 
-- 1. ADMIN 1: Nguyễn Hữu Đạt
('huudat', '123456', N'Nguyễn Hữu Đạt', 'huudat@baclieu.travel', '0918.234.567', 'Admin', 1, N'Quản trị viên cấp cao hệ thống'),

-- 2. ADMIN 2: Ngô Nhật Duy
('nhatduy', '123456', N'Ngô Nhật Duy', 'nhatduy@baclieu.travel', '0945.678.901', 'Admin', 1, N'Quản trị viên cấp cao hệ thống'),

-- 3. NHÂN VIÊN 1: Trần Mỹ Duyên
('myduyen', '123456', N'Trần Mỹ Duyên', 'myduyen@baclieu.travel', '0903.112.233', 'Staff', 1, N'Nhân viên điều phối tour và khách hàng'),

-- 4. NHÂN VIÊN 2: Lê Hoàng Kha
('hoangkha', '123456', N'Lê Hoàng Kha', 'hoangkha@baclieu.travel', '0977.889.900', 'Staff', 1, N'Nhân viên hướng dẫn viên thực địa'),

-- 5. Tài khoản tắt "admin" gán cho Nguyễn Hữu Đạt
('admin', '123456', N'Nguyễn Hữu Đạt', 'admin@baclieu.travel', '0918.234.567', 'Admin', 1, N'Tài khoản đăng nhập nhanh Quản trị viên'),

-- 6. Tài khoản tắt "nhanvien" gán cho Ngô Nhật Duy / Nhân viên
('nhanvien', '123456', N'Trần Mỹ Duyên', 'nhanvien@baclieu.travel', '0903.112.233', 'Staff', 1, N'Tài khoản đăng nhập nhanh Nhân viên');
GO

-- 5. KIỂM TRA DỮ LIỆU VỪA TẠO
SELECT 
    MaNguoiDung AS [ID],
    TenDangNhap AS [Tên Đăng Nhập],
    MatKhau AS [Mật Khẩu],
    HoTen AS [Họ Và Tên],
    VaiTro AS [Vai Trò],
    Email AS [Email],
    SoDienThoai AS [Điện Thoại],
    TrangThai AS [Kích Hoạt]
FROM [dbo].[NguoiDung];
GO

PRINT N'Khởi tạo Cơ Sở Dữ Liệu Đăng Nhập [QuanLyTourDuLich] thành công!';
GO
