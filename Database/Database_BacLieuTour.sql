-- =========================================================================
-- ĐỒ ÁN 2: HỆ THỐNG QUẢN LÝ TOUR DU LỊCH CỦA CÔNG TY DU LỊCH BẠC LIÊU
-- Mã số đề tài: ĐA2-TH009
-- Hệ Quản Trị CSDL: Microsoft SQL Server 2016 / 2019 / 2022
-- Phiên bản nâng cấp: Tích hợp đầy đủ các phân hệ quản lý tour, phân quyền,
--                   lịch khởi hành, đối tác xe vận chuyển và phiếu thanh toán.
-- =========================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'QL_TOUR_BAC_LIEU')
BEGIN
    CREATE DATABASE QL_TOUR_BAC_LIEU;
END
GO

USE QL_TOUR_BAC_LIEU;
GO

SET QUOTED_IDENTIFIER ON;
GO

-- =========================================================================
-- XÓA CÁC BẢNG CŨ THEO THỨ TỰ RÀNG BUỘC KHÓA NGOẠI (NẾU ĐÃ TỒN TẠI)
-- =========================================================================
IF OBJECT_ID('DANHGIA_DICHVU', 'U') IS NOT NULL DROP TABLE DANHGIA_DICHVU;
IF OBJECT_ID('PHIEU_THU', 'U') IS NOT NULL DROP TABLE PHIEU_THU;
IF OBJECT_ID('DATXE_TOUR', 'U') IS NOT NULL DROP TABLE DATXE_TOUR;
IF OBJECT_ID('DOITAC_XE', 'U') IS NOT NULL DROP TABLE DOITAC_XE;
IF OBJECT_ID('TOUR_DIADIEM', 'U') IS NOT NULL DROP TABLE TOUR_DIADIEM;
IF OBJECT_ID('DATBAN_NH', 'U') IS NOT NULL DROP TABLE DATBAN_NH;
IF OBJECT_ID('DATPHONG_KS', 'U') IS NOT NULL DROP TABLE DATPHONG_KS;
IF OBJECT_ID('LOAIPHONG_KS', 'U') IS NOT NULL DROP TABLE LOAIPHONG_KS;
IF OBJECT_ID('PHANCONG_HDV', 'U') IS NOT NULL DROP TABLE PHANCONG_HDV;
IF OBJECT_ID('DANGKY_TOUR', 'U') IS NOT NULL DROP TABLE DANGKY_TOUR;
IF OBJECT_ID('LICH_KHOI_HANH', 'U') IS NOT NULL DROP TABLE LICH_KHOI_HANH;
IF OBJECT_ID('DIADIEM_THAMQUAN', 'U') IS NOT NULL DROP TABLE DIADIEM_THAMQUAN;
IF OBJECT_ID('NHAHANG', 'U') IS NOT NULL DROP TABLE NHAHANG;
IF OBJECT_ID('KHACHSAN', 'U') IS NOT NULL DROP TABLE KHACHSAN;
IF OBJECT_ID('HUONGDANVIEN', 'U') IS NOT NULL DROP TABLE HUONGDANVIEN;
IF OBJECT_ID('KHACHHANG', 'U') IS NOT NULL DROP TABLE KHACHHANG;
IF OBJECT_ID('TOUR', 'U') IS NOT NULL DROP TABLE TOUR;
IF OBJECT_ID('TAIKHOAN', 'U') IS NOT NULL DROP TABLE TAIKHOAN;
GO

-- =========================================================================
-- 1. BẢNG TÀI KHOẢN VÀ PHÂN QUYỀN (MỚI: Phục vụ đăng nhập và kiểm soát người dùng)
-- =========================================================================
CREATE TABLE TAIKHOAN (
    TenDangNhap VARCHAR(50) PRIMARY KEY,
    MatKhauHash VARCHAR(256) NOT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    Email VARCHAR(100) NULL,
    SoDienThoai VARCHAR(15) NULL,
    VaiTro NVARCHAR(50) NOT NULL CHECK (VaiTro IN (N'Admin', N'DieuHanh', N'KeToan', N'KinhDoanh', N'HuongDanVien')),
    TrangThai BIT DEFAULT 1,
    NgayTao DATETIME DEFAULT GETDATE()
);
GO

-- =========================================================================
-- 2. BẢNG TOUR DU LỊCH (Đã bổ sung cột PhanLoai đồng bộ với giao diện C#)
-- =========================================================================
CREATE TABLE TOUR (
    MaTour VARCHAR(20) PRIMARY KEY,
    TenTour NVARCHAR(200) NOT NULL,
    PhanLoai NVARCHAR(100) DEFAULT N'Văn hóa - Lịch sử', -- Khớp với ComboBox C#
    SoNgay INT NOT NULL CHECK (SoNgay > 0),
    SoDem INT NOT NULL CHECK (SoDem >= 0),
    GiaCoBan DECIMAL(18, 2) NOT NULL CHECK (GiaCoBan >= 0),
    SoKhachToiDa INT NOT NULL CHECK (SoKhachToiDa > 0),
    PhuongTien NVARCHAR(100) DEFAULT N'Xe du lịch chất lượng cao',
    MoTa NVARCHAR(MAX) NULL,
    TrangThai NVARCHAR(50) DEFAULT N'DangHoatDong'
);
GO

-- =========================================================================
-- 3. BẢNG KHÁCH HÀNG (Cá nhân hoặc Cơ quan / Doanh nghiệp đặt đoàn)
-- =========================================================================
CREATE TABLE KHACHHANG (
    MaKH VARCHAR(20) PRIMARY KEY,
    LoaiKhach VARCHAR(20) NOT NULL CHECK (LoaiKhach IN ('ca_nhan', 'doan')),
    HoTen NVARCHAR(100) NOT NULL,
    SoDienThoai VARCHAR(15) NOT NULL,
    Email VARCHAR(100) NULL,
    DiaChi NVARCHAR(255) NULL,
    TenDoan NVARCHAR(200) NULL,
    SoLuongNguoi INT DEFAULT 1 CHECK (SoLuongNguoi >= 1),
    NgayTao DATETIME DEFAULT GETDATE()
);
GO

-- =========================================================================
-- 4. BẢNG LỊCH KHỞI HÀNH (MỚI: Quản lý từng chuyến đi thực tế, gom khách lẻ)
-- =========================================================================
CREATE TABLE LICH_KHOI_HANH (
    MaLich VARCHAR(20) PRIMARY KEY,
    MaTour VARCHAR(20) NOT NULL,
    NgayKhoiHanh DATE NOT NULL,
    NgayKetThuc DATE NOT NULL,
    SoChoToiDa INT NOT NULL CHECK (SoChoToiDa > 0),
    SoChoDaDat INT DEFAULT 0 CHECK (SoChoDaDat >= 0),
    GiaTour DECIMAL(18, 2) NOT NULL CHECK (GiaTour >= 0),
    TrangThai NVARCHAR(50) DEFAULT N'Mo_ban' CHECK (TrangThai IN (N'Mo_ban', N'Het_cho', N'Da_khoi_hanh', N'Hoan_thanh', N'Da_huy')),
    GhiChu NVARCHAR(255) NULL,

    CONSTRAINT CK_Lich_NgayKhoiHanh_KetThuc CHECK (NgayKhoiHanh <= NgayKetThuc),
    CONSTRAINT FK_LichKhoiHanh_Tour FOREIGN KEY (MaTour) REFERENCES TOUR(MaTour)
);
GO

-- =========================================================================
-- 5. BẢNG ĐĂNG KÝ TOUR (Booking Hub - Liên kết Tour, Khách, Lịch, Người tạo)
-- =========================================================================
CREATE TABLE DANGKY_TOUR (
    MaDK VARCHAR(20) PRIMARY KEY,
    MaTour VARCHAR(20) NOT NULL,
    MaLich VARCHAR(20) NULL, -- Cho phép liên kết lịch khởi hành thực tế
    MaKH VARCHAR(20) NOT NULL,
    TenDoan NVARCHAR(200) NULL,
    NgayKhoiHanh DATE NOT NULL,
    NgayKetThuc DATE NOT NULL,
    SoLuongKhach INT NOT NULL CHECK (SoLuongKhach >= 1),
    DonGia DECIMAL(18, 2) NOT NULL CHECK (DonGia >= 0),
    TongTien DECIMAL(18, 2) NOT NULL CHECK (TongTien >= 0),
    TienCoc DECIMAL(18, 2) NOT NULL CHECK (TienCoc >= 0),
    ConLai AS (TongTien - TienCoc) PERSISTED,
    TrangThai NVARCHAR(50) DEFAULT N'da_coc',
    PhuongThucThanhToan NVARCHAR(100) DEFAULT N'Chuyển khoản',
    LoaiPhuongTien NVARCHAR(100) DEFAULT N'Xe du lịch (16 chỗ)',
    ChiPhiPhuongTien DECIMAL(18, 2) DEFAULT 0 CHECK (ChiPhiPhuongTien >= 0),
    NguoiTao VARCHAR(50) NULL, -- Tài khoản nhân viên lập phiếu
    GhiChu NVARCHAR(MAX) NULL,
    NgayTao DATETIME DEFAULT GETDATE(),

    CONSTRAINT CK_TienCoc_ToiThieu CHECK (TienCoc >= (TongTien * 0.3)),
    CONSTRAINT CK_DangKy_NgayKhoiHanh_KetThuc CHECK (NgayKhoiHanh <= NgayKetThuc),
    CONSTRAINT FK_DangKy_Tour FOREIGN KEY (MaTour) REFERENCES TOUR(MaTour),
    CONSTRAINT FK_DangKy_Lich FOREIGN KEY (MaLich) REFERENCES LICH_KHOI_HANH(MaLich),
    CONSTRAINT FK_DangKy_KhachHang FOREIGN KEY (MaKH) REFERENCES KHACHHANG(MaKH),
    CONSTRAINT FK_DangKy_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TAIKHOAN(TenDangNhap)
);
GO

-- =========================================================================
-- 6. BẢNG PHIẾU THU TIỀN TOUR (MỚI: Theo dõi thanh toán nhiều đợt & dòng tiền)
-- =========================================================================
CREATE TABLE PHIEU_THU (
    MaPhieu VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    NgayThu DATETIME DEFAULT GETDATE(),
    SoTien DECIMAL(18, 2) NOT NULL CHECK (SoTien > 0),
    HinhThuc NVARCHAR(50) DEFAULT N'Chuyển khoản', -- Tiền mặt, Chuyển khoản, Thẻ, MoMo
    NoiDung NVARCHAR(255) NULL, -- Thu tiền cọc 30%, Thu đợt 2, Quyết toán tour
    NguoiThu VARCHAR(50) NULL,

    CONSTRAINT FK_PhieuThu_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK),
    CONSTRAINT FK_PhieuThu_NguoiThu FOREIGN KEY (NguoiThu) REFERENCES TAIKHOAN(TenDangNhap)
);
GO

-- =========================================================================
-- 7. BẢNG HƯỚNG DẪN VIÊN & PHÂN CÔNG HƯỚNG DẪN VIÊN
-- =========================================================================
CREATE TABLE HUONGDANVIEN (
    MaHDV VARCHAR(20) PRIMARY KEY,
    HoTen NVARCHAR(100) NOT NULL,
    SoDienThoai VARCHAR(15) NOT NULL,
    SoTheHDV VARCHAR(50) NOT NULL UNIQUE,
    NgonNgu NVARCHAR(100) DEFAULT N'Tiếng Việt',
    KinhNghiemNam INT DEFAULT 1 CHECK (KinhNghiemNam >= 0),
    ThuLaoNgay DECIMAL(18, 2) NOT NULL CHECK (ThuLaoNgay >= 0),
    TrangThai NVARCHAR(50) DEFAULT N'san_sang'
);
GO

CREATE TABLE PHANCONG_HDV (
    MaPhanCong VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    MaHDV VARCHAR(20) NOT NULL,
    NgayBatDau DATE NOT NULL,
    NgayKetThuc DATE NOT NULL,
    VaiTro NVARCHAR(50) DEFAULT N'truong_doan',
    ThuLaoDuKien DECIMAL(18, 2) NOT NULL CHECK (ThuLaoDuKien >= 0),
    GhiChu NVARCHAR(255) NULL,

    CONSTRAINT CK_PhanCong_NgayBatDau_KetThuc CHECK (NgayBatDau <= NgayKetThuc),
    CONSTRAINT FK_PhanCong_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK),
    CONSTRAINT FK_PhanCong_HDV FOREIGN KEY (MaHDV) REFERENCES HUONGDANVIEN(MaHDV)
);
GO

-- =========================================================================
-- 8. BẢNG KHÁCH SẠN VÀ ĐẶT PHÒNG KHÁCH SẠN
-- =========================================================================
CREATE TABLE KHACHSAN (
    MaKS VARCHAR(20) PRIMARY KEY,
    TenKS NVARCHAR(200) NOT NULL,
    DiaChi NVARCHAR(255) NOT NULL,
    SoDienThoai VARCHAR(15) NULL,
    HangSao INT DEFAULT 3 CHECK (HangSao BETWEEN 1 AND 5),
    GiaPhongDon DECIMAL(18, 2) NOT NULL,
    GiaPhongDoi DECIMAL(18, 2) NOT NULL,
    GiaPhongVIP DECIMAL(18, 2) NOT NULL
);
GO

CREATE TABLE LOAIPHONG_KS (
    MaLoaiPhong VARCHAR(20) PRIMARY KEY,
    MaKS VARCHAR(20) NOT NULL,
    TenLoaiPhong NVARCHAR(100) NOT NULL,
    GiaDem DECIMAL(18, 2) NOT NULL CHECK (GiaDem >= 0),
    GhiChu NVARCHAR(255) NULL,
    ThuTu INT DEFAULT 1,

    CONSTRAINT FK_LoaiPhong_KhachSan FOREIGN KEY (MaKS) REFERENCES KHACHSAN(MaKS)
);
GO

CREATE TABLE DATPHONG_KS (
    MaDatPhong VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    MaKS VARCHAR(20) NOT NULL,
    LoaiPhong NVARCHAR(100),
    SoLuongPhong INT NOT NULL CHECK (SoLuongPhong > 0),
    SoDem INT NOT NULL CHECK (SoDem > 0),
    NgayNhan DATE NOT NULL,
    NgayTra DATE NOT NULL,
    DonGia DECIMAL(18, 2) NOT NULL,
    TongChiPhi AS (SoLuongPhong * SoDem * DonGia) PERSISTED,
    TrangThai NVARCHAR(50) DEFAULT N'da_xac_nhan',

    CONSTRAINT CK_DatPhong_NgayNhan_Tra CHECK (NgayNhan <= NgayTra),
    CONSTRAINT FK_DatPhong_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK),
    CONSTRAINT FK_DatPhong_KhachSan FOREIGN KEY (MaKS) REFERENCES KHACHSAN(MaKS)
);
GO

-- =========================================================================
-- 9. BẢNG NHÀ HÀNG VÀ ĐẶT BÀN ẨM THỰC ĐẶC SẢN
-- =========================================================================
CREATE TABLE NHAHANG (
    MaNH VARCHAR(20) PRIMARY KEY,
    TenNH NVARCHAR(200) NOT NULL,
    DiaChi NVARCHAR(255) NOT NULL,
    SoDienThoai VARCHAR(15) NULL,
    DacSan NVARCHAR(255) NULL,
    GiaSuatAn DECIMAL(18, 2) NOT NULL CHECK (GiaSuatAn >= 0)
);
GO

CREATE TABLE DATBAN_NH (
    MaDatBan VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    MaNH VARCHAR(20) NOT NULL,
    SoLuongBan INT NOT NULL CHECK (SoLuongBan > 0),
    SoSuatAn INT NOT NULL CHECK (SoSuatAn > 0),
    BuaAn NVARCHAR(50), -- Sáng, Trưa, Tối, Tiệc Gala
    NgayAn DATE NOT NULL,
    DonGiaSuat DECIMAL(18, 2) NOT NULL,
    TongChiPhi AS (SoSuatAn * DonGiaSuat) PERSISTED,
    TrangThai NVARCHAR(50) DEFAULT N'da_xac_nhan',

    CONSTRAINT FK_DatBan_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK),
    CONSTRAINT FK_DatBan_NhaHang FOREIGN KEY (MaNH) REFERENCES NHAHANG(MaNH)
);
GO

-- =========================================================================
-- 10. BẢNG ĐỐI TÁC VẬN CHUYỂN & ĐẶT XE DU LỊCH (MỚI: Quản lý phương tiện di chuyển)
-- =========================================================================
CREATE TABLE DOITAC_XE (
    MaNhaXe VARCHAR(20) PRIMARY KEY,
    TenNhaXe NVARCHAR(200) NOT NULL,
    SoDienThoai VARCHAR(15) NULL,
    DiaChi NVARCHAR(255) NULL,
    LoaiXe NVARCHAR(100) NOT NULL, -- 16 chỗ, 29 chỗ, 34 chỗ, 45 chỗ Universe, Limousine
    BienSoXe VARCHAR(20) NULL,
    SoChoNgoi INT NOT NULL CHECK (SoChoNgoi > 0),
    GiaThueNgay DECIMAL(18, 2) DEFAULT 0 CHECK (GiaThueNgay >= 0)
);
GO

CREATE TABLE DATXE_TOUR (
    MaDatXe VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    MaNhaXe VARCHAR(20) NOT NULL,
    NgayDon DATE NOT NULL,
    NgayTra DATE NOT NULL,
    SoLuongXe INT DEFAULT 1 CHECK (SoLuongXe > 0),
    DonGia DECIMAL(18, 2) NOT NULL CHECK (DonGia >= 0),
    TongChiPhi AS (SoLuongXe * DonGia) PERSISTED,
    TrangThai NVARCHAR(50) DEFAULT N'da_xac_nhan',

    CONSTRAINT CK_DatXe_NgayDon_Tra CHECK (NgayDon <= NgayTra),
    CONSTRAINT FK_DatXe_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK),
    CONSTRAINT FK_DatXe_NhaXe FOREIGN KEY (MaNhaXe) REFERENCES DOITAC_XE(MaNhaXe)
);
GO

-- =========================================================================
-- 11. BẢNG ĐIỂM THAM QUAN & LỘ TRÌNH TOUR (TOUR_DIADIEM)
-- =========================================================================
CREATE TABLE DIADIEM_THAMQUAN (
    MaDiaDiem VARCHAR(20) PRIMARY KEY,
    TenDiaDiem NVARCHAR(200) NOT NULL,
    DiaChi NVARCHAR(255) NOT NULL,
    MoTa NVARCHAR(MAX) NULL,
    GiaVe DECIMAL(18, 2) DEFAULT 0 CHECK (GiaVe >= 0),
    ChuDe NVARCHAR(100) NULL
);
GO

CREATE TABLE TOUR_DIADIEM (
    MaTour VARCHAR(20) NOT NULL,
    MaDiaDiem VARCHAR(20) NOT NULL,
    ThuTuThamQuan INT NOT NULL CHECK (ThuTuThamQuan > 0),
    GhiChu NVARCHAR(255) NULL,

    PRIMARY KEY (MaTour, MaDiaDiem),
    CONSTRAINT FK_TourDiaDiem_Tour FOREIGN KEY (MaTour) REFERENCES TOUR(MaTour),
    CONSTRAINT FK_TourDiaDiem_DiaDiem FOREIGN KEY (MaDiaDiem) REFERENCES DIADIEM_THAMQUAN(MaDiaDiem)
);
GO

-- =========================================================================
-- 12. BẢNG ĐÁNH GIÁ CHẤT LƯỢNG DỊCH VỤ (MỚI: Phục vụ đo lường KPI & Feedback)
-- =========================================================================
CREATE TABLE DANHGIA_DICHVU (
    MaDanhGia VARCHAR(20) PRIMARY KEY,
    MaDK VARCHAR(20) NOT NULL,
    DiemTour INT CHECK (DiemTour BETWEEN 1 AND 5),
    DiemHDV INT CHECK (DiemHDV BETWEEN 1 AND 5),
    DiemKhachSan INT CHECK (DiemKhachSan BETWEEN 1 AND 5),
    DiemNhaHang INT CHECK (DiemNhaHang BETWEEN 1 AND 5),
    NhanXet NVARCHAR(MAX) NULL,
    NgayDanhGia DATETIME DEFAULT GETDATE(),

    CONSTRAINT FK_DanhGia_DangKy FOREIGN KEY (MaDK) REFERENCES DANGKY_TOUR(MaDK)
);
GO

-- =========================================================================
-- TRIGGERS NGHIỆP VỤ NÂNG CAO
-- =========================================================================

-- Trigger 1: Chống trùng lịch công tác của Hướng dẫn viên
CREATE OR ALTER TRIGGER trg_KiemTraTrungLichHDV
ON PHANCONG_HDV
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM PHANCONG_HDV p1
        JOIN inserted i ON p1.MaHDV = i.MaHDV AND p1.MaPhanCong <> i.MaPhanCong
        WHERE (i.NgayBatDau <= p1.NgayKetThuc AND i.NgayKetThuc >= p1.NgayBatDau)
    )
    BEGIN
        RAISERROR (N'Lỗi nghiệp vụ: Hướng dẫn viên đã có lịch dẫn đoàn trong khoảng thời gian này!', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END
END;
GO

-- Trigger 2: Tự động cập nhật số chỗ đã đặt trong Lịch Khởi Hành & Chặn nếu quá tải
CREATE OR ALTER TRIGGER trg_CapNhatSoChoLichTour
ON DANGKY_TOUR
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Kiểm tra nếu thêm hoặc cập nhật đăng ký
    IF EXISTS (SELECT 1 FROM inserted WHERE MaLich IS NOT NULL)
    BEGIN
        -- Cập nhật lại số chỗ đã đặt
        UPDATE l
        SET l.SoChoDaDat = ISNULL(d.TongKhach, 0),
            l.TrangThai = CASE 
                            WHEN ISNULL(d.TongKhach, 0) >= l.SoChoToiDa THEN N'Het_cho'
                            ELSE N'Mo_ban'
                          END
        FROM LICH_KHOI_HANH l
        LEFT JOIN (
            SELECT MaLich, SUM(SoLuongKhach) AS TongKhach
            FROM DANGKY_TOUR
            WHERE MaLich IS NOT NULL AND ISNULL(TrangThai, N'') NOT IN (N'da_huy', N'Đã hủy')
            GROUP BY MaLich
        ) d ON l.MaLich = d.MaLich
        WHERE l.MaLich IN (SELECT DISTINCT MaLich FROM inserted WHERE MaLich IS NOT NULL);

        -- Kiểm tra nếu vượt quá số chỗ tối đa của chuyến đi
        IF EXISTS (
            SELECT 1 
            FROM LICH_KHOI_HANH l
            JOIN inserted i ON l.MaLich = i.MaLich
            WHERE l.SoChoDaDat > l.SoChoToiDa
        )
        BEGIN
            RAISERROR (N'Lỗi nghiệp vụ: Số lượng khách đăng ký vượt quá số chỗ tối đa còn lại của lịch khởi hành này!', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END
    END
END;
GO

-- =========================================================================
-- STORED PROCEDURE: BÁO CÁO DOANH THU, TOÀN BỘ CHI PHÍ VÀ LỢI NHUẬN GỘP
-- (Tích hợp Chi phí Phương tiện xe từ DANGKY_TOUR + Khách sạn + Nhà hàng + HDV + Vé tham quan,
--  loại trừ dịch vụ Đã hủy và hỗ trợ lọc/bao gồm đoàn Đã hủy + Công nợ)
-- =========================================================================
CREATE OR ALTER PROCEDURE sp_BaoCaoDoanhThuVaLoiNhuanTour
    @TuNgay DATE = NULL,
    @DenNgay DATE = NULL,
    @IncludeCancelled BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        dk.MaDK,
        dk.MaTour,
        ISNULL(dk.TenDoan, ISNULL(kh.TenDoan, kh.HoTen)) AS TenDoan,
        t.TenTour,
        t.PhanLoai,
        ISNULL(t.TrangThai, N'Sẵn sàng nhận khách') AS TrangThaiTour,
        dk.NgayKhoiHanh,
        dk.NgayKetThuc,
        dk.SoLuongKhach,
        ISNULL(dk.TrangThai, N'Mới đăng ký') AS TrangThaiDangKy,
        dk.TongTien AS DoanhThu,
        ISNULL(dk.TienCoc, 0) AS DaThu,
        ISNULL(dk.ConLai, 0) AS ConLai,
        ISNULL(ks.ChiPhiKS, 0) AS ChiPhiKhachSan,
        ISNULL(nh.ChiPhiNH, 0) AS ChiPhiNhaHang,
        ISNULL(hdv.ChiPhiHDV, 0) AS ChiPhiHDV,
        ISNULL(dk.ChiPhiPhuongTien, 0) AS ChiPhiXe,
        ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0) AS ChiPhiVeThamQuan,
        (ISNULL(ks.ChiPhiKS, 0) + ISNULL(nh.ChiPhiNH, 0) + ISNULL(hdv.ChiPhiHDV, 0) + ISNULL(dk.ChiPhiPhuongTien, 0) + ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0)) AS TongChiPhi,
        (dk.TongTien - (ISNULL(ks.ChiPhiKS, 0) + ISNULL(nh.ChiPhiNH, 0) + ISNULL(hdv.ChiPhiHDV, 0) + ISNULL(dk.ChiPhiPhuongTien, 0) + ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0))) AS LoiNhuanGop
    FROM DANGKY_TOUR dk
    JOIN TOUR t ON dk.MaTour = t.MaTour
    JOIN KHACHHANG kh ON dk.MaKH = kh.MaKH
    LEFT JOIN (
        SELECT MaDK, SUM(TongChiPhi) AS ChiPhiKS
        FROM DATPHONG_KS
        WHERE ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
        GROUP BY MaDK
    ) ks ON dk.MaDK = ks.MaDK
    LEFT JOIN (
        SELECT MaDK, SUM(TongChiPhi) AS ChiPhiNH
        FROM DATBAN_NH
        WHERE ISNULL(TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
        GROUP BY MaDK
    ) nh ON dk.MaDK = nh.MaDK
    LEFT JOIN (
        SELECT MaDK, SUM(ThuLaoDuKien) AS ChiPhiHDV
        FROM PHANCONG_HDV
        GROUP BY MaDK
    ) hdv ON dk.MaDK = hdv.MaDK
    LEFT JOIN (
        SELECT td.MaTour, SUM(dd.GiaVe) AS ChiPhiVe
        FROM TOUR_DIADIEM td
        JOIN DIADIEM_THAMQUAN dd ON td.MaDiaDiem = dd.MaDiaDiem
        GROUP BY td.MaTour
    ) ve ON dk.MaTour = ve.MaTour
    WHERE (@TuNgay IS NULL OR dk.NgayKhoiHanh >= @TuNgay)
      AND (@DenNgay IS NULL OR dk.NgayKhoiHanh <= @DenNgay)
      AND (@IncludeCancelled = 1 OR ISNULL(dk.TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy'))
    ORDER BY dk.NgayKhoiHanh DESC;
END;
GO

-- =========================================================================
-- CHÈN DỮ LIỆU MẪU ĐẶC SẮC BẠC LIÊU (SEED DATA TOÀN DIỆN)
-- =========================================================================

-- 1. Tài khoản hệ thống
INSERT INTO TAIKHOAN (TenDangNhap, MatKhauHash, HoTen, Email, SoDienThoai, VaiTro, TrangThai, NgayTao) VALUES
('admin', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Quản Trị Viên Hệ Thống', 'admin@baclieutour.vn', '0912.000.111', N'Admin', 1, '2026-11-19 17:18:14.390'),
('dieuhanh', '123456', N'Lê Văn Điều Hành', 'dieuhanh@baclieutour.vn', '0913.111.222', N'DieuHanh', 1, '2026-11-19 17:18:14.390'),
('ketoan', '123456', N'Trần Thị Kế Toán', 'ketoan@baclieutour.vn', '0914.222.333', N'KeToan', 1, '2026-11-19 17:18:14.390'),
('kinhdoanh', '123456', N'Nguyễn Văn Sale', 'sale@baclieutour.vn', '0915.333.444', N'KinhDoanh', 1, '2026-11-19 17:18:14.390');

-- 2. Tour du lịch
INSERT INTO TOUR (MaTour, TenTour, PhanLoai, SoNgay, SoDem, GiaCoBan, SoKhachToiDa, PhuongTien, MoTa, TrangThai) VALUES
('TOUR001', N'Khám Phá Xứ Công Tử & Miền Tây Đệ Nhất', N'Tour Văn hóa - Lịch sử', 2, 1, 1850000, 30, N'Xe du lịch Universe 45 chỗ', N'Hành trình thăm Nhà Công Tử Bạc Liêu, Cánh đồng Điện Gió, Chùa Xiêm Cán, thưởng thức đờn ca tài tử.', N'Đã hủy'),
('TOUR002', N'Hành Hương Mẹ Nam Hải & Cha Diệp Tắc Sậy', N'Tour Tâm linh - Hành hương', 1, 1, 1200000, 45, N'Xe Hyundai 45 chỗ VIP', N'Viếng Phật Bà Nam Hải (Quán Âm Phật Đài) và Nhà thờ Cha Diệp Tắc Sậy linh thiêng.', N'Đã hoàn thành'),
('TOUR003', N'Văn Hóa Khmer & Đờn Ca Tài Tử Bạc Liêu', N'Tour Văn hóa - Lịch sử', 2, 1, 2650000, 25, N'Xe Limousine 29 chỗ', N'Trải nghiệm văn hóa Khmer, viếng Chùa Ghositaram rực rỡ, tham quan Khu lưu niệm Nhạc sĩ Cao Văn Lầu.', N'Đã hoàn thành'),
('TOUR004', N'Tour Sinh Thái Rừng Ngập Mặn & Biển Bạc Liêu', N'Tour Sinh thái - Rừng ngập mặn', 15, 14, 1550000, 35, N'Xe Samco 34 chỗ', N'Tham quan Vườn chim Bạc Liêu, Cây xoài di sản 300 năm, thưởng thức đặc sản tôm cá tươi sống.', N'Đã hoàn thành');

-- 3. Khách hàng
INSERT INTO KHACHHANG (MaKH, LoaiKhach, HoTen, SoDienThoai, Email, DiaChi, TenDoan, SoLuongNguoi, NgayTao) VALUES
('KH001', 'doan', N'Trần Văn Long', '0903123456', 'long.tran@saigontex.vn', N'Quận 1, TP. Hồ Chí Minh', N'Công ty Dệt May Sài Gòn', 28, '2026-11-19 17:18:14.393'),
('KH002', 'ca_nhan', N'Nguyễn Thị Mai', '0918765432', 'mai.nguyen@gmail.com', N'Quận Ninh Kiều, Cần Thơ', NULL, 4, '2026-11-19 17:18:14.393'),
('KH003', 'doan', N'Lê Hoàng Phúc', '0988665544', 'phuc.le@vietbank.com.vn', N'TP. Biên Hòa, Đồng Nai', N'VietBank Chi nhánh Đồng Nai', 35, '2026-11-19 17:18:14.393'),
('KH004', 'ca_nhan', N'Phạm Minh Tuấn', '0933221100', 'tuan.pham@fpt.com.vn', N'Quận Bình Thạnh, TP. Hồ Chí Minh', N'Nhóm bạn Tuấn - Lan', 2, '2026-11-19 17:18:14.393');

-- 4. Lịch khởi hành
INSERT INTO LICH_KHOI_HANH (MaLich, MaTour, NgayKhoiHanh, NgayKetThuc, SoChoToiDa, SoChoDaDat, GiaTour, TrangThai, GhiChu) VALUES
('LICH2026-01', 'TOUR001', '2026-10-18', '2026-10-19', 30, 28, 1850000, N'Mo_ban', N'Khởi hành sáng Chủ Nhật từ TP. Bạc Liêu'),
('LICH2026-02', 'TOUR002', '2026-11-20', '2026-11-21', 45, 4, 1200000, N'Mo_ban', N'Tour ngày rằm viếng Mẹ Nam Hải'),
('LICH2026-03', 'TOUR003', '2026-11-27', '2026-11-28', 35, 25, 2650000, N'Mo_ban', N'Đoàn độc quyền của VietBank Đồng Nai'),
('LICH2026-04', 'TOUR004', '2026-11-12', '2026-11-26', 35, 2, 1550000, N'Mo_ban', N'Tour sinh thái ngắm chim sinh sản');

-- 5. Đăng ký Tour
INSERT INTO DANGKY_TOUR (MaDK, MaTour, MaLich, MaKH, TenDoan, NgayKhoiHanh, NgayKetThuc, SoLuongKhach, DonGia, TongTien, TienCoc, TrangThai, PhuongThucThanhToan, LoaiPhuongTien, ChiPhiPhuongTien, NguoiTao, GhiChu, NgayTao) VALUES
('DK2026001', 'TOUR001', 'LICH2026-01', 'KH001', N'Công ty Dệt May Sài Gòn', '2026-10-18', '2026-10-19', 28, 1850000, 51800000, 25000000, N'Đã đặt cọc', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 7000000, 'kinhdoanh', N'Đoàn yêu cầu bố trí tiệc gala dinner tối 18/10', '2026-11-19 17:18:14.400'),
('DK2026002', 'TOUR002', 'LICH2026-02', 'KH002', N'Gia đình chị Mai', '2026-10-25', '2026-10-25', 4, 1200000, 4800000, 4800000, N'Đã thanh toán đủ', N'Tiền mặt', N'Xe du lịch (4 - 5 chỗ)', 3500000, 'kinhdoanh', N'Hành hương ngày rằm, gia đình có người cao tuổi', '2026-11-19 17:18:14.400'),
('DK2026003', 'TOUR003', 'LICH2026-03', 'KH003', N'VietBank Chi nhánh Đồng Nai', '2026-11-05', '2026-11-07', 25, 2650000, 66250000, 66250000, N'Đã thanh toán đủ', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 10500000, 'kinhdoanh', N'Tổ chức teambuilding và giao lưu đờn ca tài tử', '2026-11-19 17:18:14.400'),
('DK2026004', 'TOUR004', 'LICH2026-04', 'KH004', N'Nhóm bạn Tuấn - Lan', '2026-11-12', '2026-11-13', 2, 1550000, 3100000, 1500000, N'Đã thanh toán đủ', N'Chuyển khoản', N'Xe du lịch (4 - 5 chỗ)', 5000000, 'kinhdoanh', N'Phòng đôi view sông', '2026-11-19 17:18:14.400');

-- 6. Phiếu thu tiền
INSERT INTO PHIEU_THU (MaPhieu, MaDK, NgayThu, SoTien, HinhThuc, NoiDung, NguoiThu) VALUES
('PT2026-001', 'DK2026001', '2026-10-01 09:30:00', 25000000, N'Chuyển khoản', N'Thu tiền đặt cọc 50% tour Công Tử Bạc Liêu', 'ketoan'),
('PT2026-002', 'DK2026002', '2026-10-05 14:15:00', 4800000, N'Tiền mặt', N'Thu đủ 100% tour hành hương Mẹ Nam Hải', 'ketoan'),
('PT2026-003', 'DK2026003', '2026-10-10 10:00:00', 50000000, N'Chuyển khoản', N'Tạm ứng đợt 1 tour văn hóa Khmer đoàn VietBank', 'ketoan'),
('PT2026-004', 'DK2026004', '2026-10-12 16:45:00', 1500000, N'Chuyển khoản', N'Cọc giữ chỗ 2 khách tour sinh thái rừng', 'ketoan');

-- 7. Hướng dẫn viên
INSERT INTO HUONGDANVIEN (MaHDV, HoTen, SoDienThoai, SoTheHDV, NgonNgu, KinhNghiemNam, ThuLaoNgay, TrangThai) VALUES
('HDV001', N'Lê Minh Triết', '0913887766', 'HDV-BL-001', N'Tiếng Việt, Tiếng Anh', 6, 750000, N'dang_di_tour'),
('HDV002', N'Thạch Thị Sô Phia', '0945112233', 'HDV-BL-002', N'Tiếng Việt, Tiếng Khmer', 4, 650000, N'san_sang'),
('HDV003', N'Nguyễn Thanh Tùng', '0978998877', 'HDV-BL-003', N'Tiếng Việt', 3, 500000, N'san_sang'),
('HDV004', N'Huỳnh Kim Ngân', '0939554433', 'HDV-BL-004', N'Tiếng Việt, Tiếng Hoa', 5, 700000, N'san_sang');

-- 8. Phân công hướng dẫn viên
INSERT INTO PHANCONG_HDV (MaPhanCong, MaDK, MaHDV, NgayBatDau, NgayKetThuc, VaiTro, ThuLaoDuKien, GhiChu) VALUES
('PC001', 'DK2026001', 'HDV001', '2026-10-18', '2026-10-19', N'truong_doan', 1500000, N'Phụ trách chính thuyết minh lịch sử Công tử Bạc Liêu'),
('PC002', 'DK2026002', 'HDV003', '2026-10-25', '2026-10-25', N'truong_doan', 500000, N'Dẫn đoàn viếng Mẹ Nam Hải và Tắc Sậy'),
('PC003', 'DK2026003', 'HDV002', '2026-11-05', '2026-11-07', N'truong_doan', 1950000, N'Thuyết minh văn hóa chùa Khmer và phong tục');

-- 9. Đối tác vận chuyển (Xe du lịch)
INSERT INTO DOITAC_XE (MaNhaXe, TenNhaXe, SoDienThoai, DiaChi, LoaiXe, BienSoXe, SoChoNgoi, GiaThueNgay) VALUES
('XE001', N'Nhà Xe Phương Trang Bạc Liêu', '0291.3888.888', N'Bến xe Bạc Liêu, TP. Bạc Liêu', N'Universe 45 chỗ', '94B-012.34', 45, 3500000),
('XE002', N'Dịch Vụ Xe Du Lịch Bạc Liêu Limousine', '0918.999.777', N'Trần Phú, Phường 7, TP. Bạc Liêu', N'Dcar Limousine 29 chỗ', '94B-008.88', 29, 3200000),
('XE003', N'Công Ty Vận Tải Tuấn Hiệp', '0291.3666.999', N'Quốc Lộ 1A, Huyện Hòa Bình', N'Samco 34 chỗ', '94B-005.67', 34, 2500000);

-- 10. Đặt xe cho Tour
INSERT INTO DATXE_TOUR (MaDatXe, MaDK, MaNhaXe, NgayDon, NgayTra, SoLuongXe, DonGia, TrangThai) VALUES
('DX001', 'DK2026001', 'XE001', '2026-10-18', '2026-10-19', 1, 7000000, N'Đã xác nhận'),
('DX002', 'DK2026002', 'XE001', '2026-10-25', '2026-10-25', 1, 3500000, N'Đã xác nhận'),
('DX003', 'DK2026003', 'XE002', '2026-11-05', '2026-11-07', 1, 9600000, N'Đã xác nhận'),
('DX004', 'DK2026004', 'XE003', '2026-11-12', '2026-11-13', 1, 5000000, N'Đã xác nhận');

-- 11. Khách sạn
INSERT INTO KHACHSAN (MaKS, TenKS, DiaChi, SoDienThoai, HangSao, GiaPhongDon, GiaPhongDoi, GiaPhongVIP) VALUES
('KS001', N'Khách Sạn Bạc Liêu (Bac Lieu Hotel)', N'04-06 Hoàng Văn Thụ, Phường 3, TP. Bạc Liêu', '0291.3822437', 3, 550000, 750000, 1400000),
('KS002', N'Khách sạn Sài Gòn Bạc Liêu', N'02-04-06 Hoàng Văn Thụ, phường Bạc Liêu', '0291.3959697', 3, 580000, 750000, 1900000),
('KS003', N'Khách sạn Trần Vinh', N'85-87 Hai Bà Trưng, phường Bạc Liêu', '0291.3958888', 3, 600000, 1050000, 1750000),
('KS004', N'Khách sạn Hồ Nam', N'Đường Trần Quang Diệu, phường Bạc Liêu', NULL, 3, 550000, 550000, 1400000),
('KS005', N'Resort Khu du lịch Nhà Mát', N'Đường Bạch Đằng, khóm Nhà Mát, Bạc Liêu', NULL, 2, 450000, 500000, 800000),
('KS006', N'Khách sạn Diamond', N'36 Trần Huỳnh, phường Bạc Liêu', NULL, 2, 450000, 800000, 1000000),
('KS007', N'Khách sạn Royal', N'63 Nguyễn Vĩnh Nghiệp, phường Bạc Liêu', NULL, 2, 420000, 570000, 700000),
('KS008', N'Khách sạn Thành Đạt', N'145/2 Trần Phú, phường Bạc Liêu', NULL, 2, 250000, 350000, 550000),
('KS009', N'Khách sạn Hoàng Sa', N'234B/7 đường Hoàng Sa, Bạc Liêu', NULL, 2, 300000, 500000, 1000000),
('KS010', N'Khách sạn Thiên Ân', N'Khu Vincom Trần Huỳnh, phường Bạc Liêu', NULL, 3, 1100000, 1500000, 3000000),
('KS011', N'Khách sạn Công Tử Bạc Liêu', N'139 Hai Bà Trưng, phường Bạc Liêu', NULL, 3, 1200000, 1200000, 1440000);

-- 11b. Hạng phòng & bảng giá theo Khách sạn / Resort
INSERT INTO LOAIPHONG_KS (MaLoaiPhong, MaKS, TenLoaiPhong, GiaDem, GhiChu, ThuTu) VALUES
('LP001', 'KS001', N'Đơn Standard', 550000, NULL, 1),
('LP002', 'KS001', N'Đôi Standard', 750000, NULL, 2),
('LP003', 'KS001', N'Phòng VIP', 1400000, NULL, 3),
('LP004', 'KS002', N'Standard Double', 580000, NULL, 1),
('LP005', 'KS002', N'Select Double/Twin', 650000, NULL, 2),
('LP006', 'KS002', N'Superior Double/Twin', 700000, NULL, 3),
('LP007', 'KS002', N'Deluxe Double/Twin', 750000, NULL, 4),
('LP008', 'KS002', N'Superior Triple', 850000, NULL, 5),
('LP009', 'KS002', N'Deluxe Triple', 950000, NULL, 6),
('LP010', 'KS002', N'Premium Double/Twin', 1000000, NULL, 7),
('LP011', 'KS002', N'Deluxe Family', 1200000, NULL, 8),
('LP012', 'KS002', N'VIP', 1500000, NULL, 9),
('LP013', 'KS002', N'Super VIP', 1900000, NULL, 10),
('LP014', 'KS003', N'Standard Double/Twin', 600000, NULL, 1),
('LP015', 'KS003', N'Superior Double/Twin', 800000, NULL, 2),
('LP016', 'KS003', N'Superior Senior', 1050000, NULL, 3),
('LP017', 'KS003', N'Family Junior', 1150000, NULL, 4),
('LP018', 'KS003', N'Family Deluxe', 1300000, NULL, 5),
('LP019', 'KS003', N'Suite Twin', 1550000, NULL, 6),
('LP020', 'KS003', N'Suite Senior', 1650000, NULL, 7),
('LP021', 'KS003', N'Executive Suite', 1750000, NULL, 8),
('LP022', 'KS004', N'Resort', 550000, NULL, 1),
('LP023', 'KS004', N'Villa', 1400000, N'Khoảng 1.350.000 – 1.450.000 đ/đêm', 2),
('LP024', 'KS005', N'Standard', 450000, NULL, 1),
('LP025', 'KS005', N'Deluxe', 500000, NULL, 2),
('LP026', 'KS005', N'Family', 750000, NULL, 3),
('LP027', 'KS005', N'Family Deluxe', 800000, NULL, 4),
('LP028', 'KS006', N'Đơn thường', 450000, NULL, 1),
('LP029', 'KS006', N'Đơn hạng sang', 550000, NULL, 2),
('LP030', 'KS006', N'Đơn VIP', 700000, NULL, 3),
('LP031', 'KS006', N'Đôi thường', 800000, NULL, 4),
('LP032', 'KS006', N'Đôi VIP', 1000000, NULL, 5),
('LP033', 'KS007', N'Phòng loại 1', 420000, NULL, 1),
('LP034', 'KS007', N'Phòng loại 2', 570000, NULL, 2),
('LP035', 'KS007', N'Phòng loại 3', 650000, NULL, 3),
('LP036', 'KS007', N'Phòng loại 4', 700000, NULL, 4),
('LP037', 'KS008', N'Phòng đơn', 250000, NULL, 1),
('LP038', 'KS008', N'Phòng đôi', 350000, NULL, 2),
('LP039', 'KS008', N'Phòng ba', 400000, NULL, 3),
('LP040', 'KS008', N'Đơn VIP', 400000, NULL, 4),
('LP041', 'KS008', N'Đôi VIP', 550000, N'Khoảng 500.000 – 600.000 đ/đêm', 5),
('LP042', 'KS009', N'1 giường', 300000, NULL, 1),
('LP043', 'KS009', N'2 giường', 500000, NULL, 2),
('LP044', 'KS009', N'3 giường', 800000, NULL, 3),
('LP045', 'KS009', N'4 giường', 1000000, NULL, 4),
('LP046', 'KS010', N'Standard', 1100000, N'T2–T5: 990.000 đ', 1),
('LP047', 'KS010', N'Superior', 1300000, N'T2–T5: 1.200.000 đ', 2),
('LP048', 'KS010', N'Deluxe', 1500000, N'T2–T5: 1.350.000 đ', 3),
('LP049', 'KS010', N'Suite', 1800000, N'T2–T5: 1.600.000 đ', 4),
('LP050', 'KS010', N'Executive Suite', 3000000, N'T2–T5: 2.500.000 đ', 5),
('LP051', 'KS011', N'Superior Twin/Double', 1200000, NULL, 1),
('LP052', 'KS011', N'Deluxe', 1440000, NULL, 2);

-- 12. Đặt phòng khách sạn
INSERT INTO DATPHONG_KS (MaDatPhong, MaDK, MaKS, LoaiPhong, SoLuongPhong, SoDem, NgayNhan, NgayTra, DonGia, TrangThai) VALUES
('DP001', 'DK2026001', 'KS001', N'Đôi Standard', 14, 1, '2026-10-18', '2026-10-19', 750000, N'Đã xác nhận'),
('DP002', 'DK2026003', 'KS002', N'Đôi Deluxe', 18, 2, '2026-11-05', '2026-11-07', 1150000, N'Đã xác nhận');

-- 13. Nhà hàng ẩm thực
INSERT INTO NHAHANG (MaNH, TenNH, DiaChi, SoDienThoai, DacSan, GiaSuatAn) VALUES
('NH001', N'Nhà Hàng Công Tử Bạc Liêu', N'139A Hai Bà Trưng, phường Bạc Liêu', '0291.3822266', N'Lẩu mắm Dạ Cổ, Ba khía muối Bạc Liêu, Bồn bồn xào tôm', 220000),
('NH002', N'Nhà Hàng Dạ Cổ Hoài Lang', N'Khu Quán Âm Phật Đài, Phường Nhà Mát, TP. Bạc Liêu', '0291.3835678', N'Bánh xèo Nam Bộ giòn rụm, Cá thòi lòi nướng muối ớt', 180000),
('NH003', N'Nhà Hàng Hải Sản Gió Biển', N'Đường ven biển Nhà Mát, TP. Bạc Liêu', '0291.3842999', N'Cua biển Gành Hào, Tôm càng xanh hấp nước dừa', 250000),
('NH004', N'Nhà hàng Khách sạn Sài Gòn – Bạc Liêu', N'02-04-06 Hoàng Văn Thụ, phường Bạc Liêu', NULL, N'Cơm đoàn du lịch, tiệc hội nghị (phục vụ đến 200 khách)', 200000),
('NH005', N'Nhà hàng Diamond', N'36 Trần Huỳnh, phường Bạc Liêu', NULL, N'Cơm đoàn du lịch, ẩm thực đặc sản miền Tây', 180000),
('NH006', N'Nhà hàng Thuyền Trăng', N'128 Võ Thị Sáu, phường Bạc Liêu', NULL, N'Không gian rộng, đặc sản Nam Bộ và hải sản tươi sống', 210000),
('NH007', N'Nhà hàng Lẩu mắm Hồng Gấm', N'Phường Bạc Liêu', NULL, N'Lẩu mắm Bạc Liêu trứ danh, các món ăn dân dã miền Tây', 170000),
('NH008', N'Làng Nướng 89', N'Phường Bạc Liêu', NULL, N'Ẩm thực nướng & hải sản, không gian rộng sức chứa lớn', 230000),
('NH009', N'Nhà hàng Hương Biển', N'Khu du lịch Nhà Mát, phường Bạc Liêu', NULL, N'Hải sản tươi sống đặc sản ven biển Nhà Mát', 240000);

-- 14. Đặt bàn nhà hàng
INSERT INTO DATBAN_NH (MaDatBan, MaDK, MaNH, SoLuongBan, SoSuatAn, BuaAn, NgayAn, DonGiaSuat, TrangThai) VALUES
('DB001', 'DK2026001', 'NH001', 5, 28, N'Trưa', '2026-10-18', 220000, N'Đã xác nhận'),
('DB002', 'DK2026001', 'NH003', 5, 28, N'Tối', '2026-10-18', 250000, N'Đã xác nhận'),
('DB003', 'DK2026002', 'NH002', 1, 4, N'Trưa', '2026-10-25', 180000, N'Đã xác nhận');

-- 15. Điểm tham quan
INSERT INTO DIADIEM_THAMQUAN (MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe) VALUES
('DD001', N'Nhà Công Tử Bạc Liêu', N'13 Điện Biên Phủ, Phường 3, TP. Bạc Liêu', N'Dinh thự phong cách Pháp xây năm 1919 gắn liền với huyền thoại Công tử Trần Trinh Huy (Vé người lớn 45.000 đ, trẻ em 20.000 đ gồm thuyết minh).', 45000, N'Lịch sử & Di sản'),
('DD002', N'Cánh Đồng Điện Gió Bạc Liêu', N'Ấp Biển Đông A, Xã Vĩnh Trạch Đông, TP. Bạc Liêu', N'Hàng chục turbin gió khổng lồ vươn ra biển Đông tạo nên khung cảnh tráng lệ, điểm check-in biểu tượng.', 30000, N'Cảnh quan & Năng lượng xanh'),
('DD003', N'Chùa Xiêm Cán', N'Ấp Biển Đông B, Xã Vĩnh Trạch Đông, TP. Bạc Liêu', N'Ngôi chùa Khmer cổ kính và lộng lẫy bậc nhất miền Tây với kiến trúc Angkor tráng lệ.', 0, N'Văn hóa Khmer'),
('DD004', N'Khu Lưu Niệm Nhạc Sĩ Cao Văn Lầu', N'Đường Ninh Bình, Phường 2, TP. Bạc Liêu', N'Nơi vinh danh bản Dạ Cổ Hoài Lang bất hủ và nghệ thuật Đờn ca tài tử Nam Bộ được UNESCO công nhận.', 20000, N'Âm nhạc & Nghệ thuật'),
('DD005', N'Quán Âm Phật Đài (Mẹ Nam Hải)', N'Đường Bạch Đằng, Phường Nhà Mát, TP. Bạc Liêu', N'Tượng Phật Bà Quan Âm cao 11m ngự giữa trời biển bao la, chốn hành hương tâm linh nổi tiếng phương Nam.', 0, N'Tâm linh & Hành hương'),
('DD006', N'Nhà Thờ Tắc Sậy (Cha Diệp)', N'Ấp 2, Xã Tân Phong, TX. Giá Rai, Bạc Liêu', N'Nơi an nghỉ của Linh mục Trương Bửu Diệp, điểm hành hương Công giáo thu hút hàng triệu lượt khách mỗi năm.', 0, N'Tâm linh & Tôn giáo'),
('DD007', N'Chùa Ghositaram', N'Ấp Cù Lao, Xã Hưng Hội, Huyện Vĩnh Lợi, Bạc Liêu', N'Bảo tàng mỹ thuật điêu khắc Khmer sống động với hoa văn vàng rực rỡ và các pho tượng thần linh.', 0, N'Văn hóa & Tôn giáo'),
('DD008', N'Vườn Chim Bạc Liêu', N'Xã Hiệp Thành, TP. Bạc Liêu', N'Khu bảo tồn đất ngập nước tự nhiên với hơn 40 loài chim quý cư trú sinh sản giữa rừng ngập mặn (Giá vé tham khảo: 20.000 – 40.000 đ/người).', 30000, N'Thiên nhiên & Sinh thái'),
('DD010', N'Vườn Nhãn Cổ Bạc Liêu', N'Xã Hiệp Thành, Bạc Liêu', N'Vườn nhãn cổ hàng trăm năm tuổi nổi tiếng xứ Bạc Liêu, không gian miệt vườn thanh bình (giá vé tham khảo: miễn phí – 60.000 đ/người).', 30000, N'Thiên nhiên & Sinh thái'),
('DD011', N'Quảng Trường Hùng Vương – Nhà Hát Cao Văn Lầu', N'Phường Bạc Liêu', N'Quảng trường trung tâm với biểu tượng cây đờn kìm cách điệu và Nhà hát Ba Nón Lá độc đáo (tham quan bên ngoài miễn phí).', 0, N'Âm nhạc & Nghệ thuật'),
('DD012', N'Tháp Cổ Vĩnh Hưng', N'Xã Vĩnh Hưng A, Vĩnh Lợi, Bạc Liêu', N'Di tích kiến trúc văn hóa Óc Eo cổ kính hiếm có còn lưu giữ tại đồng bằng sông Cửu Long (miễn phí vé tham quan).', 0, N'Lịch sử & Di sản'),
('DD013', N'Khu Du Lịch Nhà Mát', N'Đường Bạch Đằng, khóm Nhà Mát, Bạc Liêu', N'Khu vui chơi giải trí, biển nhân tạo và nghỉ dưỡng ven biển nổi tiếng (giá vé tham khảo: 30.000 – 100.000 đ/người).', 50000, N'Cảnh quan & Năng lượng xanh');

-- 16. Lộ trình tham quan của Tour
INSERT INTO TOUR_DIADIEM (MaTour, MaDiaDiem, ThuTuThamQuan, GhiChu) VALUES
('TOUR001', 'DD001', 1, N'không có'),
('TOUR001', 'DD004', 2, N'Nghe đờn ca tài tử đầu giờ chiều'),
('TOUR001', 'DD002', 3, N'Đón hoàng hôn tại cầu điện gió'),
('TOUR001', 'DD003', 4, N'Viếng chùa Xiêm Cán sáng ngày 2'),
('TOUR002', 'DD005', 1, N'Hành hương Mẹ Nam Hải sáng sớm'),
('TOUR002', 'DD006', 2, N'Viếng Cha Diệp Tắc Sậy buổi chiều'),
('TOUR003', 'DD003', 1, N'Tìm hiểu kiến trúc Khmer'),
('TOUR003', 'DD007', 2, N'Chiêm bái chùa Ghositaram'),
('TOUR003', 'DD004', 3, N'Giao lưu nghệ nhân Dạ Cổ'),
('TOUR004', 'DD008', 1, N'Ngắm chim rừng ngập mặn'),
('TOUR004', 'DD002', 2, N'Check-in cánh đồng điện gió');

-- 17. Đánh giá chất lượng dịch vụ
INSERT INTO DANHGIA_DICHVU (MaDanhGia, MaDK, DiemTour, DiemHDV, DiemKhachSan, DiemNhaHang, NhanXet, NgayDanhGia) VALUES
('DG001', 'DK2026001', 5, 5, 4, 5, N'Chuyến đi rất tuyệt vời, HDV Triết thuyết minh cực kỳ cuốn hút, ẩm thực lẩu mắm đậm đà.', '2026-11-19 17:18:14.550'),
('DG002', 'DK2026002', 5, 5, 4, 4, N'Gia đình đi hành hương thuận lợi, xe chạy êm, bác tài và HDV rất chu đáo với người lớn tuổi.', '2026-11-19 17:18:14.550');

GO
