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
IF OBJECT_ID('TOUR_NHAHANG', 'U') IS NOT NULL DROP TABLE TOUR_NHAHANG;
IF OBJECT_ID('TOUR_KHACHSAN', 'U') IS NOT NULL DROP TABLE TOUR_KHACHSAN;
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
    SoKhachTieuChuan INT NULL,
    MaHDVMacDinh VARCHAR(20) NULL,
    ThuLaoHdvNgay DECIMAL(18, 2) DEFAULT 700000 CHECK (ThuLaoHdvNgay >= 0),
    LoaiPhuongTienMacDinh NVARCHAR(100) DEFAULT N'Xe du lịch (29 - 35 chỗ)',
    ChiPhiXeNgay DECIMAL(18, 2) DEFAULT 3500000 CHECK (ChiPhiXeNgay >= 0),
    TyLeLoiNhuan DECIMAL(5, 2) DEFAULT 25 CHECK (TyLeLoiNhuan >= 0),
    PhuongTien NVARCHAR(100) DEFAULT N'Xe du lịch chất lượng cao',
    MoTa NVARCHAR(MAX) NULL,
    TrangThai NVARCHAR(50) DEFAULT N'DangHoatDong',
    MuaDuLich NVARCHAR(50) NOT NULL DEFAULT N'Quanh năm',
    DiemNhanMua NVARCHAR(255) NULL,
    DieuChinhGiaMua DECIMAL(5, 2) NOT NULL DEFAULT 0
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
    ChiPhiVeThamQuanSnapshot DECIMAL(18, 2) NULL CHECK (ChiPhiVeThamQuanSnapshot >= 0),
    NguoiTao VARCHAR(50) NULL, -- Tài khoản nhân viên lập phiếu
    GhiChu NVARCHAR(MAX) NULL,
    NgayTao DATETIME DEFAULT GETDATE(),

    CONSTRAINT CK_TienCoc_ToiThieu CHECK (TienCoc >= (TongTien * 0.3)),
    CONSTRAINT CK_TienCoc_KhongVuotTongTien CHECK (TienCoc <= TongTien),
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

ALTER TABLE TOUR ADD CONSTRAINT FK_Tour_HDVMacDinh FOREIGN KEY (MaHDVMacDinh) REFERENCES HUONGDANVIEN(MaHDV);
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
    DonGia DECIMAL(18, 2) NOT NULL CHECK (DonGia >= 0),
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
    DonGiaSuat DECIMAL(18, 2) NOT NULL CHECK (DonGiaSuat >= 0),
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
    ChuDe NVARCHAR(100) NULL,
    HinhAnh NVARCHAR(255) NULL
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
-- 11b. ĐỊNH MỨC DỊCH VỤ GÓI TOUR CHUẨN (KHÁCH SẠN & NHÀ HÀNG GẮN VỚI TOUR)
-- =========================================================================
CREATE TABLE TOUR_KHACHSAN (
    MaTourKS VARCHAR(20) PRIMARY KEY,
    MaTour VARCHAR(20) NOT NULL,
    MaKS VARCHAR(20) NOT NULL,
    MaLoaiPhong VARCHAR(20) NULL,
    TenLoaiPhong NVARCHAR(100) NOT NULL,
    DonGiaDem DECIMAL(18, 2) NOT NULL CHECK (DonGiaDem >= 0),
    SoDem INT NOT NULL DEFAULT 1 CHECK (SoDem > 0),
    SoKhachMoiPhong INT NOT NULL DEFAULT 2 CHECK (SoKhachMoiPhong >= 1),
    GhiChu NVARCHAR(255) NULL,

    CONSTRAINT FK_TourKS_Tour FOREIGN KEY (MaTour) REFERENCES TOUR(MaTour),
    CONSTRAINT FK_TourKS_KS FOREIGN KEY (MaKS) REFERENCES KHACHSAN(MaKS),
    CONSTRAINT FK_TourKS_LoaiPhong FOREIGN KEY (MaLoaiPhong) REFERENCES LOAIPHONG_KS(MaLoaiPhong)
);
GO

CREATE TABLE TOUR_NHAHANG (
    MaTourNH VARCHAR(20) PRIMARY KEY,
    MaTour VARCHAR(20) NOT NULL,
    MaNH VARCHAR(20) NOT NULL,
    BuaAn NVARCHAR(50) DEFAULT N'Trưa',
    SoBuaAn INT NOT NULL DEFAULT 1 CHECK (SoBuaAn > 0),
    DonGiaSuat DECIMAL(18, 2) NOT NULL CHECK (DonGiaSuat >= 0),
    GhiChu NVARCHAR(255) NULL,

    CONSTRAINT FK_TourNH_Tour FOREIGN KEY (MaTour) REFERENCES TOUR(MaTour),
    CONSTRAINT FK_TourNH_NH FOREIGN KEY (MaNH) REFERENCES NHAHANG(MaNH)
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

-- Trigger 1: Chống trùng lịch công tác của Hướng dẫn viên (hỗ trợ ghép khách cùng 1 chuyến Tour có sẵn)
CREATE OR ALTER TRIGGER trg_KiemTraTrungLichHDV
ON PHANCONG_HDV
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM PHANCONG_HDV p1
        JOIN inserted i ON p1.MaHDV = i.MaHDV AND p1.MaDK = i.MaDK AND p1.MaPhanCong <> i.MaPhanCong
    )
    BEGIN
        RAISERROR (N'Lỗi nghiệp vụ: Hướng dẫn viên này đã được phân công cho đoàn đăng ký này rồi!', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END

    IF EXISTS (
        SELECT 1
        FROM PHANCONG_HDV p1
        JOIN inserted i ON p1.MaHDV = i.MaHDV AND p1.MaPhanCong <> i.MaPhanCong
        JOIN DANGKY_TOUR dk1 ON p1.MaDK = dk1.MaDK
        JOIN DANGKY_TOUR dk2 ON i.MaDK = dk2.MaDK
        WHERE ISNULL(dk1.TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
          AND ISNULL(dk2.TrangThai, N'') NOT IN (N'Đã hủy', N'da_huy')
          AND (i.NgayBatDau <= p1.NgayKetThuc AND i.NgayKetThuc >= p1.NgayBatDau)
          AND NOT (
              dk1.MaTour = dk2.MaTour
              AND dk1.NgayKhoiHanh = dk2.NgayKhoiHanh
              AND dk1.NgayKetThuc = dk2.NgayKetThuc
          )
    )
    BEGIN
        RAISERROR (N'Lỗi nghiệp vụ: Hướng dẫn viên đã có lịch dẫn chuyến Tour khác trong khoảng thời gian này!', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END
END;
GO

-- Trigger 2: Tự động cập nhật số chỗ đã đặt trong Lịch Khởi Hành (xử lý đủ INSERT, UPDATE, DELETE) & Chặn nếu quá tải
CREATE OR ALTER TRIGGER trg_CapNhatSoChoLichTour
ON DANGKY_TOUR
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AffectedLich TABLE (MaLich VARCHAR(20) PRIMARY KEY);
    INSERT INTO @AffectedLich (MaLich)
    SELECT DISTINCT MaLich FROM inserted WHERE MaLich IS NOT NULL
    UNION
    SELECT DISTINCT MaLich FROM deleted WHERE MaLich IS NOT NULL;

    IF EXISTS (SELECT 1 FROM @AffectedLich)
    BEGIN
        UPDATE l
        SET l.SoChoDaDat = ISNULL(d.TongKhach, 0),
            l.TrangThai = CASE
                WHEN l.TrangThai = N'Da_huy' THEN N'Da_huy'
                WHEN l.NgayKetThuc <= CAST(GETDATE() AS DATE) THEN N'Hoan_thanh'
                WHEN ISNULL(d.TongKhach, 0) >= l.SoChoToiDa THEN N'Het_cho'
                ELSE N'Mo_ban'
            END
        FROM LICH_KHOI_HANH l
        JOIN @AffectedLich a ON l.MaLich = a.MaLich
        LEFT JOIN (
            SELECT MaLich, SUM(SoLuongKhach) AS TongKhach
            FROM DANGKY_TOUR
            WHERE MaLich IS NOT NULL AND ISNULL(TrangThai, N'') NOT IN (N'da_huy', N'Đã hủy')
            GROUP BY MaLich
        ) d ON l.MaLich = d.MaLich;

        IF EXISTS (
            SELECT 1
            FROM LICH_KHOI_HANH l
            JOIN inserted i ON l.MaLich = i.MaLich
            WHERE ISNULL(i.TrangThai, N'') NOT IN (N'da_huy', N'Đã hủy')
              AND l.SoChoDaDat > l.SoChoToiDa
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
-- (Tích hợp Chi phí Phương tiện xe từ DANGKY_TOUR + Snapshot Vé tham quan + Khách sạn + Nhà hàng + HDV,
--  loại trừ dịch vụ Đã hủy và không cộng ảo doanh thu/công nợ của đoàn Đã hủy)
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
        ISNULL(t.MuaDuLich, N'Quanh năm') AS MuaDuLich,
        ISNULL(t.TrangThai, N'Sẵn sàng nhận khách') AS TrangThaiTour,
        dk.NgayKhoiHanh,
        dk.NgayKetThuc,
        dk.SoLuongKhach,
        ISNULL(dk.DonGia, 0) AS DonGiaVe,
        ISNULL(dk.PhuongThucThanhToan, N'Chuyển khoản') AS PhuongThucThanhToan,
        ISNULL(dk.LoaiPhuongTien, N'Xe du lịch (16 chỗ)') AS LoaiPhuongTien,
        ISNULL(dk.NguoiTao, '') AS NguoiTao,
        ISNULL(dk.TrangThai, N'Mới đăng ký') AS TrangThaiDangKy,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE dk.TongTien END AS DoanhThu,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.TienCoc, 0) END AS DaThu,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ConLai, 0) END AS ConLai,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(ks.ChiPhiKS, 0) END AS ChiPhiKhachSan,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(nh.ChiPhiNH, 0) END AS ChiPhiNhaHang,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(hdv.ChiPhiHDV, 0) END AS ChiPhiHDV,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiPhuongTien, 0) END AS ChiPhiXe,
        CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiVeThamQuanSnapshot, ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0)) END AS ChiPhiVeThamQuan,
        (
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(ks.ChiPhiKS, 0) END +
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(nh.ChiPhiNH, 0) END +
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(hdv.ChiPhiHDV, 0) END +
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiPhuongTien, 0) END +
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiVeThamQuanSnapshot, ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0)) END
        ) AS TongChiPhi,
        (
            CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE dk.TongTien END
            - (
                CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(ks.ChiPhiKS, 0) END +
                CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(nh.ChiPhiNH, 0) END +
                CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(hdv.ChiPhiHDV, 0) END +
                CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiPhuongTien, 0) END +
                CASE WHEN ISNULL(dk.TrangThai, N'') IN (N'Đã hủy', N'da_huy') THEN CAST(0 AS DECIMAL(18, 2)) ELSE ISNULL(dk.ChiPhiVeThamQuanSnapshot, ISNULL(ve.ChiPhiVe * dk.SoLuongKhach, 0)) END
            )
        ) AS LoiNhuanGop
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
('dieuhanh', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Lê Văn Điều Hành', 'dieuhanh@baclieutour.vn', '0913.111.222', N'DieuHanh', 1, '2026-11-19 17:18:14.390'),
('hdv', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Lê Minh Triết (HDV)', 'hdv@baclieutour.vn', '0913.887.766', N'HuongDanVien', 1, '2026-12-20 19:07:10.807'),
('ketoan', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Trần Thị Kế Toán', 'ketoan@baclieutour.vn', '0914.222.333', N'KeToan', 1, '2026-11-19 17:18:14.390'),
('kinhdoanh', '8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'Nguyễn Văn Sale', 'sale@baclieutour.vn', '0915.333.444', N'KinhDoanh', 1, '2026-11-19 17:18:14.390');

-- 2. Tour du lịch
INSERT INTO TOUR (MaTour, TenTour, PhanLoai, SoNgay, SoDem, GiaCoBan, SoKhachToiDa, SoKhachTieuChuan, MaHDVMacDinh, ThuLaoHdvNgay, LoaiPhuongTienMacDinh, ChiPhiXeNgay, TyLeLoiNhuan, PhuongTien, MoTa, TrangThai, MuaDuLich, DiemNhanMua, DieuChinhGiaMua) VALUES
('TOUR001', N'Khám Phá Xứ Công Tử & Miền Tây Đệ Nhất', N'Tour Văn hóa - Lịch sử', 2, 1, 1850000, 30, 21, 'HDV001', 750000, N'Xe du lịch (4 - 5 chỗ)', 1200000, 20, N'Xe du lịch (4 - 5 chỗ)', N'Hành trình thăm Nhà Công Tử Bạc Liêu, Khu lưu niệm Cao Văn Lầu, Cánh đồng Điện Gió và Chùa Xiêm Cán, thưởng thức đặc sản lẩu mắm và hải sản Nhà Mát.', N'Đang nhận khách', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR002', N'Hành Hương Mẹ Nam Hải & Cha Diệp Tắc Sậy', N'Tour Tâm linh - Hành hương', 2, 1, 1450000, 45, 32, 'HDV003', 500000, N'Xe du lịch (45 - 47 chỗ)', 4500000, 20, N'Xe du lịch (45 - 47 chỗ)', N'Chiêm bái Quán Âm Phật Đài (Mẹ Nam Hải), viếng Nhà thờ Cha Diệp Tắc Sậy, dâng hương Đền thờ Bác Hồ Châu Thới và thăm Nhà Công Tử.', N'Đã hoàn thành', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR003', N'Văn Hóa Khmer & Đờn Ca Tài Tử Bạc Liêu (3N2Đ)', N'Tour Văn hóa - Lịch sử', 3, 2, 2650000, 25, 18, 'HDV002', 650000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 25, N'Xe du lịch (29 - 35 chỗ)', N'Khám phá kiến trúc Angkor tại Chùa Xiêm Cán, Chùa Ghositaram, di tích Óc Eo Tháp Cổ Vĩnh Hưng và giao lưu nghệ nhân Đờn ca tài tử.', N'Đã hoàn thành', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR004', N'Sinh Thái Rừng Ngập Mặn, Vườn Chim & Biển Bạc Liêu', N'Tour Sinh thái - Rừng ngập mặn', 2, 1, 1650000, 35, 25, 'HDV004', 700000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 20, N'Xe du lịch (29 - 35 chỗ)', N'Tham quan Vườn chim Bạc Liêu, Vườn nhãn cổ trăm năm, Cây xoài di sản 300 năm và đón hoàng hôn tại Cánh đồng Điện gió ven biển.', N'Đang nhận khách', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR005', N'Bạc Liêu Trong Ngày: Công Tử – Điện Gió – Đồng Muối', N'Tour 1 Ngày (Nội tỉnh Bạc Liêu)', 1, 0, 890000, 15, 11, 'HDV005', 650000, N'Xe du lịch (16 chỗ)', 2200000, 20, N'Xe du lịch (16 chỗ)', N'Chuyến đi gọn nhẹ trong ngày khám phá Nhà Công Tử Bạc Liêu, Nhà hát Ba Nón Lá, Cánh đồng Điện gió và làng nghề Di sản Muối Bạc Liêu.', N'Đang nhận khách', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR006', N'Nghỉ Dưỡng Cao Cấp Bạc Liêu – Biển Nhà Mát & Gala Dinner', N'Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)', 3, 2, 3650000, 16, 12, 'HDV003', 500000, N'Xe du lịch (16 chỗ)', 2200000, 22, N'Xe du lịch (16 chỗ)', N'Trải nghiệm nghỉ dưỡng tiêu chuẩn cao tại KS Thiên Ân Vincom, vui chơi KDL Nhà Mát, thưởng thức tiệc hải sản Gala Dinner và tham quan 5 điểm biểu tượng Bạc Liêu.', N'Đã đủ chỗ', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR007', N'Di Sản Đờn Ca Tài Tử & Biển Đông Bạc Liêu (Cuối Tuần)', N'Tour Văn hóa - Lịch sử', 2, 1, 1950000, 20, 14, 'HDV004', 700000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 20, N'Xe du lịch (29 - 35 chỗ)', N'Chương trình cuối tuần về nguồn nghe Dạ Cổ Hoài Lang, tham quan Nhà hát Ba Nón Lá, Điện gió Bạc Liêu và vui chơi biển nhân tạo Nhà Mát.', N'Đã hoàn thành', N'Quanh năm', N'Khởi hành linh hoạt quanh năm, phù hợp khách lẻ và đoàn cơ quan', 0),
('TOUR008', N'Du Xuân Bạc Liêu: Lễ Hội Quán Âm Nam Hải & Hành Hương Đầu Năm', N'Tour Tâm linh - Hành hương', 2, 1, 1650000, 35, 25, 'HDV003', 500000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 20, N'Xe du lịch (29 - 35 chỗ)', N'Hành trình du xuân cầu an đầu năm tại Quán Âm Phật Đài (Mẹ Nam Hải), viếng Nhà thờ Cha Diệp Tắc Sậy, dâng hương Đền thờ Bác Hồ và tham quan Dinh thự Công tử Bạc Liêu.', N'Sẵn sàng nhận khách', N'Mùa Xuân (Tháng 1-3)', N'Lễ hội Quán Âm Nam Hải đầu xuân, hành hương cầu an & bánh xèo Nam Bộ', 10),
('TOUR009', N'Sắc Hè Biển Nhà Mát, Điện Gió Trời Xanh & Mùa Nhãn Cổ Chín Rộ', N'Tour Sinh thái - Rừng ngập mặn', 2, 1, 2050000, 30, 21, 'HDV001', 750000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 20, N'Xe du lịch (29 - 35 chỗ)', N'Khám phá mùa hè rực rỡ tại biển nhân tạo KDL Nhà Mát, thưởng thức nhãn cổ trăm năm chín rộ tại vườn, check-in Cánh đồng Điện gió trời trong và Cây xoài di sản 300 năm.', N'Sẵn sàng nhận khách', N'Mùa Hè (Tháng 4-6)', N'Mùa nhãn cổ chín rộ, biển Nhà Mát giải nhiệt & Điện gió trời xanh nắng đẹp', 5),
('TOUR010', N'Mùa Nước Nổi, Vườn Chim Sinh Sản & Lễ Hội Văn Hóa Khmer (3N2Đ)', N'Tour Văn hóa - Lịch sử', 3, 2, 2390000, 25, 18, 'HDV002', 650000, N'Xe du lịch (29 - 35 chỗ)', 3500000, 22, N'Xe du lịch (29 - 35 chỗ)', N'Chiêm ngưỡng hàng chục ngàn cá thể chim về làm tổ tại Vườn Chim Bạc Liêu mùa nước nổi, hòa mình lễ hội Khmer tại Chùa Xiêm Cán, Chùa Ghositaram, Tháp Cổ Vĩnh Hưng và nghe Đờn ca tài tử.', N'Sẵn sàng nhận khách', N'Mùa Thu (Tháng 7-10)', N'Mùa chim làm tổ rợp trời Vườn Chim, lễ hội Khmer Sene Dolta & ưu đãi -5% kích cầu', -5),
('TOUR011', N'Mùa Muối Trắng Hòa Bình, Hoàng Hôn Điện Gió & Gala Cuối Năm', N'Tour Tuyến Liên tỉnh (2N1Đ - 3N2Đ)', 2, 1, 2250000, 20, 14, 'HDV005', 650000, N'Xe du lịch (16 chỗ)', 2200000, 20, N'Xe du lịch (16 chỗ)', N'Trải nghiệm khởi đầu vụ muối trắng Di sản Quốc gia tại Hòa Bình trong tiết trời mát dịu cuối năm, ngắm hoàng hôn Điện gió, nghỉ dưỡng KS Công Tử Bạc Liêu và tiệc Gala Dinner.', N'Sẵn sàng nhận khách', N'Mùa Đông (Tháng 11-12)', N'Vụ muối trắng Hòa Bình, khí hậu cuối năm mát dịu & tiệc Gala Dinner ấm cúng', 8);

-- 3. Khách hàng
INSERT INTO KHACHHANG (MaKH, LoaiKhach, HoTen, SoDienThoai, Email, DiaChi, TenDoan, SoLuongNguoi, NgayTao) VALUES
('KH001', 'doan', N'Trần Văn Long', '0903123456', 'long.tran@saigontex.vn', N'Quận 1, TP. Hồ Chí Minh', N'Công ty Dệt May Sài Gòn', 20, '2026-11-19 17:18:14'),
('KH002', 'ca_nhan', N'Nguyễn Thị Mai', '0918765432', 'mai.nguyen@gmail.com', N'Quận Ninh Kiều, Cần Thơ', NULL, 4, '2026-11-02 10:15:00'),
('KH003', 'doan', N'Lê Hoàng Phúc', '0988665544', 'phuc.le@vietbank.com.vn', N'TP. Biên Hòa, Đồng Nai', N'VietBank Chi nhánh Đồng Nai', 25, '2026-10-15 09:00:00'),
('KH004', 'ca_nhan', N'Phạm Minh Tuấn', '0933221100', 'tuan.pham@fpt.com.vn', N'Quận Bình Thạnh, TP. Hồ Chí Minh', NULL, 2, '2026-12-10 14:20:00'),
('KH005', 'ca_nhan', N'Hoàng Minh Khôi', '0912889900', 'khoi.hoang@gmail.com', N'TP. Cà Mau, Tỉnh Cà Mau', NULL, 4, '2026-12-14 08:45:00'),
('KH006', 'doan', N'Đặng Thu Thảo', '0977556677', 'thao.dang@mekongtech.vn', N'Quận 7, TP. Hồ Chí Minh', N'Công ty Phần Mềm Mekong Tech', 16, '2026-12-15 11:30:00'),
('KH007', 'ca_nhan', N'Bùi Quang Huy', '0944332211', 'huy.bui@gmail.com', N'TP. Sóc Trăng, Sóc Trăng', NULL, 2, '2026-12-16 16:10:00'),
('KH008', 'doan', N'Nguyễn Ngọc Ánh', '0909445566', 'anh.nguyen@chuyenbaclieu.edu.vn', N'Phường 1, TP. Bạc Liêu', N'Trường THPT Chuyên Bạc Liêu', 15, '2026-12-12 09:20:00'),
('KH009', 'ca_nhan', N'Nguyễn Văn A', '0888257297', 'duy@gmail.com', N'Bạc Liêu', NULL, 4, '2026-12-23 21:19:23.870'),
('KH010', 'doan', N'Nguyễn Văn B', '0274888278', 'nduy@gmail.com', N'Bạc Liêu', N'Công ty sg', 4, '2026-12-23 21:28:58.517'),
('KH011', 'ca_nhan', N'Nguyễn Thị B', '0888257297', 'B@gmail.com', N'Bạc Liêu', NULL, 4, '2026-12-23 21:33:39.763');

-- 4. Lịch khởi hành
INSERT INTO LICH_KHOI_HANH (MaLich, MaTour, NgayKhoiHanh, NgayKetThuc, SoChoToiDa, SoChoDaDat, GiaTour, TrangThai, GhiChu) VALUES
('LICH2026-01', 'TOUR001', '2026-12-27', '2026-12-28', 30, 28, 1850000, N'Mo_ban', N'Đợt khởi hành cuối tháng 12/2026 từ TP. Bạc Liêu'),
('LICH2026-02', 'TOUR002', '2026-11-20', '2026-11-21', 45, 4, 1450000, N'Hoan_thanh', N'Tour hành hương rằm tháng 10 âm lịch'),
('LICH2026-03', 'TOUR003', '2026-11-05', '2026-11-07', 25, 25, 2650000, N'Hoan_thanh', N'Đoàn văn hóa Khmer – Đờn ca tài tử VietBank'),
('LICH2026-04', 'TOUR004', '2027-01-02', '2027-01-03', 35, 6, 1650000, N'Mo_ban', N'Tour sinh thái đầu năm mới 2027'),
('LICH2026-05', 'TOUR005', '2027-01-10', '2027-01-10', 15, 4, 890000, N'Mo_ban', N'Tour đi về trong ngày 1N0Đ (chưa có khách)'),
('LICH2026-06', 'TOUR006', '2027-01-15', '2027-01-17', 16, 16, 3650000, N'Het_cho', N'Tour nghỉ dưỡng cao cấp 3N2Đ đã đủ chỗ 16/16'),
('LICH2026-07', 'TOUR007', '2026-12-20', '2026-12-21', 20, 15, 1950000, N'Hoan_thanh', N'Đoàn đang khởi hành hôm nay tại Bạc Liêu'),
('LICH2027-08', 'TOUR008', '2027-02-18', '2027-02-19', 35, 0, 1650000, N'Mo_ban', N'Đợt du xuân lễ hội Quán Âm Nam Hải tháng Giêng 2027'),
('LICH2027-09', 'TOUR009', '2027-05-15', '2027-05-16', 30, 0, 2050000, N'Mo_ban', N'Tour mùa hè biển Nhà Mát & mùa nhãn cổ chín rộ 05/2027'),
('LICH2027-10', 'TOUR010', '2027-09-10', '2027-09-12', 25, 0, 2390000, N'Mo_ban', N'Tour mùa nước nổi & lễ hội văn hóa Khmer tháng 9/2027'),
('LICH2027-11', 'TOUR011', '2027-11-20', '2027-11-21', 20, 0, 2250000, N'Mo_ban', N'Tour mùa muối trắng Hòa Bình & Gala cuối năm 11/2027');

-- 5. Đăng ký Tour
INSERT INTO DANGKY_TOUR (MaDK, MaTour, MaLich, MaKH, TenDoan, NgayKhoiHanh, NgayKetThuc, SoLuongKhach, DonGia, TongTien, TienCoc, TrangThai, PhuongThucThanhToan, LoaiPhuongTien, ChiPhiPhuongTien, ChiPhiVeThamQuanSnapshot, NguoiTao, GhiChu, NgayTao) VALUES
('DK2026001', 'TOUR001', 'LICH2026-01', 'KH001', N'Công ty Dệt May Sài Gòn', '2026-12-27', '2026-12-28', 20, 1850000, 37000000, 20000000, N'Đã đặt cọc', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 6666667, 1900000, 'kinhdoanh', N'Đoàn doanh nghiệp, bố trí 2 HDV (1 Trưởng đoàn + 1 Thuyết minh viên)', '2026-11-19 17:18:14'),
('DK2026002', 'TOUR002', 'LICH2026-02', 'KH002', N'Nguyễn Thị Mai', '2026-11-20', '2026-11-21', 4, 1450000, 5800000, 5800000, N'Đã thanh toán đủ', N'Tiền mặt', N'Xe du lịch (45 - 47 chỗ)', 1125000, 180000, 'kinhdoanh', N'Gia đình hành hương có người lớn tuổi', '2026-11-02 10:15:00'),
('DK2026003', 'TOUR003', 'LICH2026-03', 'KH003', N'VietBank Chi nhánh Đồng Nai', '2026-11-05', '2026-11-07', 25, 2650000, 66250000, 66250000, N'Đã thanh toán đủ', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 10500000, 500000, 'kinhdoanh', N'Đoàn trọn gói 3N2Đ 2 khách sạn, có HDV chuyên tiếng Khmer', '2026-10-15 09:00:00'),
('DK2026004', 'TOUR004', 'LICH2026-04', 'KH004', N'Phạm Minh Tuấn', '2027-01-02', '2027-01-03', 2, 1650000, 3300000, 3300000, N'Đã thanh toán đủ', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 560000, 180000, 'kinhdoanh', N'Yêu cầu phòng view hồ sinh thái', '2026-12-10 14:20:00'),
('DK2026005', 'TOUR001', 'LICH2026-01', 'KH005', N'Hoàng Minh Khôi', '2026-12-27', '2026-12-28', 4, 1850000, 7400000, 7400000, N'Đã thanh toán đủ', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 1333333, 380000, 'kinhdoanh', N'Gia đình 4 khách ghép chuyến TOUR001 cuối tháng 12', '2026-12-14 08:45:00'),
('DK2026006', 'TOUR006', 'LICH2026-06', 'KH006', N'Công ty Phần Mềm Mekong Tech', '2027-01-15', '2027-01-17', 16, 3650000, 58400000, 25000000, N'Đã đặt cọc', N'Chuyển khoản', N'Xe du lịch (16 chỗ)', 6600000, 2480000, 'kinhdoanh', N'Tổ chức Year-End Party Gala Dinner tại Làng Nướng 89', '2026-12-15 11:30:00'),
('DK2026007', 'TOUR006', 'LICH2026-06', 'KH007', N'Bùi Quang Huy', '2027-01-15', '2027-01-17', 2, 3650000, 7300000, 2190000, N'Đã hủy', N'Tiền mặt', N'Xe du lịch (16 chỗ)', 1100000, 310000, 'kinhdoanh', N'Khách báo hủy do thay đổi lịch công tác', '2026-12-16 16:10:00'),
('DK2026008', 'TOUR007', 'LICH2026-07', 'KH008', N'Trường THPT Chuyên Bạc Liêu', '2026-12-20', '2026-12-21', 15, 1950000, 29250000, 15000000, N'Đã đặt cọc', N'Chuyển khoản', N'Xe du lịch (29 - 35 chỗ)', 7000000, 1500000, 'dieuhanh', N'Đoàn giáo viên & học sinh tiêu biểu đang tham gia hành trình hôm nay', '2026-12-12 09:20:00'),
('DK2026009', 'TOUR005', 'LICH2026-05', 'KH009', N'Nguyễn Văn A', '2027-01-10', '2027-01-10', 4, 890000, 3560000, 1068000, N'Đã đặt cọc', N'Tiền mặt', N'Xe du lịch (16 chỗ)', 800000, 300000, 'admin', N'không có', '2026-12-23 21:19:23.880'),
('DK2026010', 'TOUR001', 'LICH2026-01', 'KH010', N'Công ty sg', '2026-12-27', '2026-12-28', 4, 1850000, 7400000, 2220000, N'Đã đặt cọc', N'Tiền mặt', N'Xe du lịch (7 chỗ)', 571429, 500000, 'admin', N'không có', '2026-12-23 21:28:58.523'),
('DK2026011', 'TOUR004', 'LICH2026-04', 'KH011', N'Nguyễn Thị B', '2027-01-02', '2027-01-03', 4, 1650000, 6600000, 1980000, N'Đã đặt cọc', N'Tiền mặt', N'Xe du lịch (4 - 5 chỗ)', 384000, 360000, 'admin', N'không có', '2026-12-23 21:33:39.780');

-- 6. Phiếu thu tiền
INSERT INTO PHIEU_THU (MaPhieu, MaDK, NgayThu, SoTien, HinhThuc, NoiDung, NguoiThu) VALUES
('PT2026-001', 'DK2026001', '2026-11-20 09:30:00', 20000000, N'Chuyển khoản', N'Thu đặt cọc Công ty Dệt May Sài Gòn', 'ketoan'),
('PT2026-002', 'DK2026002', '2026-11-05 14:15:00', 5800000, N'Tiền mặt', N'Thu đủ 100% tour hành hương Mẹ Nam Hải', 'ketoan'),
('PT2026-003', 'DK2026003', '2026-10-20 10:00:00', 50000000, N'Chuyển khoản', N'Tạm ứng đợt 1 đoàn VietBank Đồng Nai', 'ketoan'),
('PT2026-004', 'DK2026003', '2026-11-04 15:00:00', 16250000, N'Chuyển khoản', N'Quyết toán đủ phần còn lại đoàn VietBank', 'ketoan'),
('PT2026-005', 'DK2026004', '2026-12-10 15:00:00', 3300000, N'Chuyển khoản', N'Thanh toán đủ 100% tour sinh thái Vườn Chim', 'ketoan'),
('PT2026-006', 'DK2026005', '2026-12-14 09:10:00', 7400000, N'Chuyển khoản', N'Thanh toán đủ 100% gia đình Hoàng Minh Khôi', 'ketoan'),
('PT2026-007', 'DK2026006', '2026-12-15 14:00:00', 25000000, N'Chuyển khoản', N'Thu cọc đoàn Công ty Mekong Tech', 'ketoan'),
('PT2026-008', 'DK2026008', '2026-12-13 10:00:00', 15000000, N'Chuyển khoản', N'Thu cọc đoàn THPT Chuyên Bạc Liêu', 'ketoan'),
('PT2026-009', 'DK2026009', '2026-12-23 21:19:23.930', 1068000, N'Tiền mặt', N'Thu tiền đặt cọc phiếu đăng ký DK2026009', 'admin'),
('PT2026-010', 'DK2026010', '2026-12-23 21:28:58.570', 2220000, N'Tiền mặt', N'Thu tiền đặt cọc phiếu đăng ký DK2026010', 'admin'),
('PT2026-011', 'DK2026011', '2026-12-23 21:33:39.840', 1980000, N'Tiền mặt', N'Thu tiền đặt cọc phiếu đăng ký DK2026011', 'admin');

-- 7. Hướng dẫn viên
INSERT INTO HUONGDANVIEN (MaHDV, HoTen, SoDienThoai, SoTheHDV, NgonNgu, KinhNghiemNam, ThuLaoNgay, TrangThai) VALUES
('HDV001', N'Lê Minh Triết', '0913887766', 'HDV-BL-001', N'Tiếng Việt, Tiếng Anh', 6, 750000, N'san_sang'),
('HDV002', N'Thạch Thị Sô Phia', '0945112233', 'HDV-BL-002', N'Tiếng Việt, Tiếng Khmer', 4, 650000, N'san_sang'),
('HDV003', N'Nguyễn Thanh Tùng', '0978998877', 'HDV-BL-003', N'Tiếng Việt', 3, 500000, N'san_sang'),
('HDV004', N'Huỳnh Kim Ngân', '0939554433', 'HDV-BL-004', N'Tiếng Việt, Tiếng Hoa', 5, 700000, N'san_sang'),
('HDV005', N'Võ Hoàng Khang', '0907665544', 'HDV-BL-005', N'Tiếng Việt, Tiếng Anh', 4, 650000, N'san_sang'),
('HDV006', N'Lâm Thị Ngọc Hân', '0916443322', 'HDV-BL-006', N'Tiếng Việt, Tiếng Khmer', 3, 600000, N'san_sang'),
('HDV007', N'Phạm Quốc Bảo', '0983221199', 'HDV-BL-007', N'Tiếng Việt, Tiếng Anh, Tiếng Pháp', 7, 800000, N'nghi_phep');

-- 8. Phân công hướng dẫn viên
INSERT INTO PHANCONG_HDV (MaPhanCong, MaDK, MaHDV, NgayBatDau, NgayKetThuc, VaiTro, ThuLaoDuKien, GhiChu) VALUES
('PC001', 'DK2026001', 'HDV001', '2026-12-27', '2026-12-28', N'Trưởng đoàn', 1500000, N'Trưởng đoàn điều hành toàn tuyến Công Tử Bạc Liêu'),
('PC002', 'DK2026001', 'HDV005', '2026-12-27', '2026-12-28', N'Thuyết minh viên', 1300000, N'Thuyết minh song ngữ Anh-Việt tại Dinh thự Công tử & Điện gió'),
('PC003', 'DK2026005', 'HDV001', '2026-12-27', '2026-12-28', N'Trưởng đoàn', 286000, N'Ghép nhóm gia đình 4 khách chung chuyến TOUR001'),
('PC004', 'DK2026002', 'HDV003', '2026-11-20', '2026-11-21', N'Trưởng đoàn', 1000000, N'Dẫn đoàn viếng Mẹ Nam Hải, Cha Diệp và Đền Bác Hồ'),
('PC005', 'DK2026003', 'HDV002', '2026-11-05', '2026-11-07', N'Trưởng đoàn', 1950000, N'Trưởng đoàn thuyết minh văn hóa Khmer & Chùa Ghositaram'),
('PC006', 'DK2026003', 'HDV006', '2026-11-05', '2026-11-07', N'Thuyết minh viên', 1800000, N'Thuyết minh viên hỗ trợ đoàn 25 khách & giao lưu Đờn ca tài tử'),
('PC007', 'DK2026006', 'HDV003', '2027-01-15', '2027-01-17', N'Trưởng đoàn', 1500000, N'Phụ trách đoàn Mekong Tech 3N2Đ & điều phối Gala Dinner'),
('PC008', 'DK2026008', 'HDV004', '2026-12-20', '2026-12-21', N'Trưởng đoàn', 1400000, N'Đang dẫn đoàn Trường THPT Chuyên Bạc Liêu thực địa hôm nay'),
('PC009', 'DK2026009', 'HDV002', '2027-01-10', '2027-01-10', N'Trưởng đoàn', 650000, N'không có'),
('PC010', 'DK2026010', 'HDV001', '2026-12-27', '2026-12-28', N'Trưởng đoàn', 1500000, N'không có'),
('PC011', 'DK2026011', 'HDV001', '2027-01-02', '2027-01-03', N'Trưởng đoàn', 1500000, N'không có');

-- 9. Đối tác vận chuyển (Xe du lịch)
INSERT INTO DOITAC_XE (MaNhaXe, TenNhaXe, SoDienThoai, DiaChi, LoaiXe, BienSoXe, SoChoNgoi, GiaThueNgay) VALUES
('XE001', N'Nhà Xe Phương Trang Bạc Liêu', '0291.3888.888', N'Bến xe Bạc Liêu, TP. Bạc Liêu', N'Universe 45 chỗ', '94B-012.34', 45, 3500000),
('XE002', N'Dịch Vụ Xe Du Lịch Bạc Liêu Limousine', '0918.999.777', N'Trần Phú, Phường 7, TP. Bạc Liêu', N'Dcar Limousine 29 chỗ', '94B-008.88', 29, 3200000),
('XE003', N'Công Ty Vận Tải Tuấn Hiệp', '0291.3666.999', N'Quốc Lộ 1A, Huyện Hòa Bình', N'Samco 34 chỗ', '94B-005.67', 34, 2500000);

-- 10. Đặt xe cho Tour
-- (Chưa có dữ liệu)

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
('DP001', 'DK2026001', 'KS002', N'Deluxe Double/Twin', 10, 1, '2026-12-27', '2026-12-28', 750000, N'Đã xác nhận'),
('DP002', 'DK2026002', 'KS005', N'Deluxe', 2, 1, '2026-11-20', '2026-11-21', 500000, N'Đã xác nhận'),
('DP003', 'DK2026003', 'KS003', N'Standard Double/Twin', 13, 1, '2026-11-05', '2026-11-06', 600000, N'Đã xác nhận'),
('DP004', 'DK2026003', 'KS011', N'Superior Twin/Double', 13, 1, '2026-11-06', '2026-11-07', 1200000, N'Đã xác nhận'),
('DP005', 'DK2026004', 'KS004', N'Resort', 1, 1, '2027-01-02', '2027-01-03', 550000, N'Đã xác nhận'),
('DP006', 'DK2026005', 'KS002', N'Deluxe Double/Twin', 2, 1, '2026-12-27', '2026-12-28', 750000, N'Đã xác nhận'),
('DP007', 'DK2026006', 'KS010', N'Deluxe', 8, 2, '2027-01-15', '2027-01-17', 1500000, N'Đã xác nhận'),
('DP008', 'DK2026007', 'KS010', N'Deluxe', 1, 2, '2027-01-15', '2027-01-17', 1500000, N'Đã hủy'),
('DP009', 'DK2026008', 'KS001', N'Đôi Standard', 8, 1, '2026-12-20', '2026-12-21', 750000, N'Đã xác nhận'),
('DP010', 'DK2026004', 'KS001', N'Đơn Standard', 1, 1, '2027-01-02', '2027-01-03', 550000, N'Đã xác nhận'),
('DP011', 'DK2026010', 'KS002', N'Deluxe Double/Twin', 2, 1, '2026-12-27', '2026-12-28', 750000, N'Đã xác nhận'),
('DP012', 'DK2026011', 'KS004', N'Resort', 2, 1, '2027-01-02', '2027-01-03', 550000, N'Đã xác nhận');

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
('DB001', 'DK2026001', 'NH001', 4, 20, N'Trưa', '2026-12-27', 220000, N'Đã xác nhận'),
('DB002', 'DK2026001', 'NH003', 4, 20, N'Tối', '2026-12-27', 250000, N'Đã xác nhận'),
('DB003', 'DK2026001', 'NH004', 4, 20, N'Trưa', '2026-12-28', 200000, N'Đã xác nhận'),
('DB004', 'DK2026002', 'NH002', 1, 4, N'Trưa', '2026-11-20', 180000, N'Đã xác nhận'),
('DB005', 'DK2026002', 'NH009', 1, 4, N'Tối', '2026-11-20', 240000, N'Đã xác nhận'),
('DB006', 'DK2026003', 'NH006', 5, 25, N'Trưa', '2026-11-05', 210000, N'Đã xác nhận'),
('DB007', 'DK2026003', 'NH007', 5, 25, N'Tối', '2026-11-06', 170000, N'Đã xác nhận'),
('DB008', 'DK2026004', 'NH009', 1, 2, N'Trưa', '2027-01-02', 240000, N'Đã xác nhận'),
('DB009', 'DK2026004', 'NH007', 1, 2, N'Tối', '2027-01-02', 170000, N'Đã xác nhận'),
('DB010', 'DK2026005', 'NH001', 1, 4, N'Trưa', '2026-12-27', 220000, N'Đã xác nhận'),
('DB011', 'DK2026005', 'NH003', 1, 4, N'Tối', '2026-12-27', 250000, N'Đã xác nhận'),
('DB012', 'DK2026006', 'NH004', 3, 16, N'Trưa', '2027-01-15', 200000, N'Đã xác nhận'),
('DB013', 'DK2026006', 'NH003', 3, 16, N'Tối', '2027-01-15', 250000, N'Đã xác nhận'),
('DB014', 'DK2026006', 'NH008', 3, 16, N'Tiệc Gala', '2027-01-16', 230000, N'Đã xác nhận'),
('DB015', 'DK2026007', 'NH008', 1, 2, N'Tiệc Gala', '2027-01-16', 230000, N'Đã hủy'),
('DB016', 'DK2026008', 'NH001', 3, 15, N'Trưa', '2026-12-20', 220000, N'Đã xác nhận'),
('DB017', 'DK2026008', 'NH008', 3, 15, N'Tối', '2026-12-20', 230000, N'Đã xác nhận'),
('DB018', 'DK2026009', 'NH001', 1, 4, N'Trưa', '2027-01-10', 220000, N'Đã xác nhận'),
('DB019', 'DK2026009', 'NH005', 1, 4, N'Tối', '2027-01-10', 180000, N'Đã xác nhận'),
('DB020', 'DK2026009', 'NH001', 1, 4, N'Trưa', '2027-01-10', 220000, N'Đã xác nhận'),
('DB021', 'DK2026010', 'NH001', 1, 4, N'Trưa', '2026-12-27', 220000, N'Đã xác nhận'),
('DB022', 'DK2026010', 'NH003', 1, 4, N'Tối', '2026-12-27', 250000, N'Đã xác nhận'),
('DB023', 'DK2026010', 'NH004', 1, 4, N'Trưa', '2026-12-27', 200000, N'Đã xác nhận'),
('DB024', 'DK2026011', 'NH009', 1, 4, N'Trưa', '2027-01-02', 240000, N'Đã xác nhận'),
('DB025', 'DK2026011', 'NH009', 1, 4, N'Trưa', '2027-01-03', 240000, N'Đã xác nhận'),
('DB026', 'DK2026011', 'NH007', 1, 4, N'Tối', '2027-01-02', 170000, N'Đã xác nhận');

-- 15. Điểm tham quan
INSERT INTO DIADIEM_THAMQUAN (MaDiaDiem, TenDiaDiem, DiaChi, MoTa, GiaVe, ChuDe, HinhAnh) VALUES
('DD001', N'Nhà Công Tử Bạc Liêu', N'13 Điện Biên Phủ, Phường 3, TP. Bạc Liêu', N'Dinh thự phong cách Pháp xây năm 1919 gắn liền với huyền thoại Công tử Trần Trinh Huy (Vé người lớn 45.000 đ, trẻ em 20.000 đ gồm thuyết minh).', 45000, N'Lịch sử & Di sản', N'nha_cong_tu.jpg'),
('DD002', N'Cánh Đồng Điện Gió Bạc Liêu', N'Ấp Biển Đông A, Xã Vĩnh Trạch Đông, TP. Bạc Liêu', N'Hàng chục turbin gió khổng lồ vươn ra biển Đông tạo nên khung cảnh tráng lệ, điểm check-in biểu tượng.', 30000, N'Cảnh quan & Năng lượng xanh', N'dien_gio.jpg'),
('DD003', N'Chùa Xiêm Cán', N'Ấp Biển Đông B, Xã Vĩnh Trạch Đông, TP. Bạc Liêu', N'Ngôi chùa Khmer cổ kính và lộng lẫy bậc nhất miền Tây với kiến trúc Angkor tráng lệ.', 0, N'Văn hóa Khmer', N'chua_xiem_can.jpg'),
('DD004', N'Khu Lưu Niệm Nhạc Sĩ Cao Văn Lầu', N'Đường Ninh Bình, Phường 2, TP. Bạc Liêu', N'Nơi vinh danh bản Dạ Cổ Hoài Lang bất hủ và nghệ thuật Đờn ca tài tử Nam Bộ được UNESCO công nhận.', 20000, N'Âm nhạc & Nghệ thuật', N'cao_van_lau.jpg'),
('DD005', N'Quán Âm Phật Đài (Mẹ Nam Hải)', N'Đường Bạch Đằng, Phường Nhà Mát, TP. Bạc Liêu', N'Tượng Phật Bà Quan Âm cao 11m ngự giữa trời biển bao la, chốn hành hương tâm linh nổi tiếng phương Nam.', 0, N'Tâm linh & Hành hương', N'me_nam_hai.jpg'),
('DD006', N'Nhà Thờ Tắc Sậy (Cha Diệp)', N'Ấp 2, Xã Tân Phong, TX. Giá Rai, Bạc Liêu', N'Nơi an nghỉ của Linh mục Trương Bửu Diệp, điểm hành hương Công giáo thu hút hàng triệu lượt khách mỗi năm.', 0, N'Tâm linh & Tôn giáo', N'nha_tho_tac_say.jpg'),
('DD007', N'Chùa Ghositaram', N'Ấp Cù Lao, Xã Hưng Hội, Huyện Vĩnh Lợi, Bạc Liêu', N'Bảo tàng mỹ thuật điêu khắc Khmer sống động với hoa văn vàng rực rỡ và các pho tượng thần linh.', 0, N'Văn hóa & Tôn giáo', N'chua_ghositaram.jpg'),
('DD008', N'Vườn Chim Bạc Liêu', N'Xã Hiệp Thành, TP. Bạc Liêu', N'Khu bảo tồn đất ngập nước tự nhiên với hơn 40 loài chim quý cư trú sinh sản giữa rừng ngập mặn (Giá vé tham khảo: 20.000 – 40.000 đ/người).', 30000, N'Thiên nhiên & Sinh thái', N'vuon_chim.jpg'),
('DD010', N'Vườn Nhãn Cổ Bạc Liêu', N'Xã Hiệp Thành, Bạc Liêu', N'Vườn nhãn cổ hàng trăm năm tuổi nổi tiếng xứ Bạc Liêu, không gian miệt vườn thanh bình (giá vé tham khảo: miễn phí – 60.000 đ/người).', 30000, N'Thiên nhiên & Sinh thái', N'vuon_nhan_co.jpg'),
('DD011', N'Quảng Trường Hùng Vương – Nhà Hát Cao Văn Lầu', N'Phường Bạc Liêu', N'Quảng trường trung tâm với biểu tượng cây đờn kìm cách điệu và Nhà hát Ba Nón Lá độc đáo (tham quan bên ngoài miễn phí).', 0, N'Âm nhạc & Nghệ thuật', N'quang_truong_hung_vuong.jpg'),
('DD012', N'Tháp Cổ Vĩnh Hưng', N'Xã Vĩnh Hưng A, Vĩnh Lợi, Bạc Liêu', N'Di tích kiến trúc văn hóa Óc Eo cổ kính hiếm có còn lưu giữ tại đồng bằng sông Cửu Long (miễn phí vé tham quan).', 0, N'Lịch sử & Di sản', N'thap_co_vinh_hung.jpg'),
('DD013', N'Khu Du Lịch Nhà Mát', N'Đường Bạch Đằng, khóm Nhà Mát, Bạc Liêu', N'Khu vui chơi giải trí, biển nhân tạo và nghỉ dưỡng ven biển nổi tiếng (giá vé tham khảo: 30.000 – 100.000 đ/người).', 50000, N'Cảnh quan & Năng lượng xanh', N'kdl_nha_mat.jpg'),
('DD014', N'Đền Thờ Chủ Tịch Hồ Chí Minh (Châu Thới)', N'Xã Châu Thới, Huyện Vĩnh Lợi, Bạc Liêu', N'Di tích lịch sử Quốc gia được nhân dân Bạc Liêu xây dựng năm 1972 giữa vùng căn cứ kháng chiến, không gian trang nghiêm và vườn cây xanh mát (miễn phí vé vào cổng).', 0, N'Lịch sử & Di sản', N'den_tho_bac_ho.jpg'),
('DD015', N'Cây Xoài Cổ Thụ 300 Năm Bạc Liêu', N'Ấp Biển Tây B, Xã Vĩnh Trạch Đông, TP. Bạc Liêu', N'Cây Di sản Việt Nam có tuổi đời hơn 300 năm với tán rộng hơn 300m², chứng nhân lịch sử khai hoang mở cõi vùng đất Bạc Liêu (miễn phí tham quan).', 0, N'Thiên nhiên & Sinh thái', N'cay_xoai_300_nam.jpg'),
('DD016', N'Cánh Đồng Muối Bạc Liêu (Hòa Bình)', N'Xã Vĩnh Thịnh, Huyện Hòa Bình, Bạc Liêu', N'Nghề làm muối truyền thống hơn 100 năm được công nhận Di sản Văn hóa Phi vật thể Quốc gia, khung cảnh ruộng muối trắng xóa soi bóng trời mây tuyệt đẹp.', 0, N'Cảnh quan & Năng lượng xanh', N'canh_dong_muoi.jpg');

-- 16. Lộ trình tham quan của Tour
INSERT INTO TOUR_DIADIEM (MaTour, MaDiaDiem, ThuTuThamQuan, GhiChu) VALUES
('TOUR001', 'DD001', 1, N'Tham quan dinh thự & nghe giai thoại Công tử Bạc Liêu'),
('TOUR001', 'DD004', 2, N'Thưởng thức nghệ thuật Đờn ca tài tử Nam Bộ'),
('TOUR001', 'DD002', 3, N'Đón hoàng hôn & chụp ảnh cầu cánh đồng điện gió'),
('TOUR001', 'DD003', 4, N'Viếng chùa Khmer Xiêm Cán cổ kính sáng ngày 2'),
('TOUR001', 'DD008', 5, N'không có'),
('TOUR002', 'DD005', 1, N'Hành hương chiêm bái Phật Bà Nam Hải sáng sớm'),
('TOUR002', 'DD006', 2, N'Viếng Nhà thờ Cha Diệp Tắc Sậy buổi trưa'),
('TOUR002', 'DD014', 3, N'Dâng hương tại Đền thờ Chủ tịch Hồ Chí Minh (Châu Thới)'),
('TOUR002', 'DD001', 4, N'Tham quan Nhà Công Tử Bạc Liêu trước khi về'),
('TOUR003', 'DD003', 1, N'Tìm hiểu kiến trúc Angkor tại Chùa Xiêm Cán'),
('TOUR003', 'DD007', 2, N'Chiêm bái Chùa Ghositaram rực rỡ sắc vàng'),
('TOUR003', 'DD012', 3, N'Khám phá di tích văn hóa Óc Eo Tháp Cổ Vĩnh Hưng'),
('TOUR003', 'DD004', 4, N'Giao lưu nghệ nhân Đờn ca tài tử Dạ Cổ Hoài Lang'),
('TOUR004', 'DD008', 1, N'Ngắm hơn 40 loài chim quý tại Vườn chim Bạc Liêu'),
('TOUR004', 'DD010', 2, N'Trải nghiệm miệt vườn tại Vườn nhãn cổ trăm năm'),
('TOUR004', 'DD015', 3, N'Check-in Cây xoài cổ thụ di sản 300 năm tuổi'),
('TOUR004', 'DD002', 4, N'Ngắm biển & turbin điện gió buổi chiều'),
('TOUR005', 'DD011', 2, N'Chụp hình Quảng trường Hùng Vương & Nhà hát Ba Nón Lá'),
('TOUR005', 'DD002', 3, N'Check-in Cánh đồng Điện gió Bạc Liêu buổi chiều'),
('TOUR005', 'DD016', 4, N'Trải nghiệm nghề làm muối truyền thống tại Đồng muối Hòa Bình'),
('TOUR005', 'DD001', 6, N'không có'),
('TOUR006', 'DD001', 1, N'Tham quan Dinh thự Công tử Bạc Liêu ngày 1'),
('TOUR006', 'DD011', 2, N'Dạo Quảng trường Hùng Vương & biểu tượng Đờn Kìm'),
('TOUR006', 'DD013', 3, N'Vui chơi biển nhân tạo & nghỉ dưỡng tại KDL Nhà Mát'),
('TOUR006', 'DD002', 4, N'Ngắm bình minh Cánh đồng Điện gió'),
('TOUR006', 'DD010', 5, N'Thưởng thức trái cây miệt vườn tại Vườn nhãn cổ'),
('TOUR007', 'DD004', 1, N'Nghe bản Dạ Cổ Hoài Lang tại Khu lưu niệm Cao Văn Lầu'),
('TOUR007', 'DD011', 2, N'Check-in Nhà hát Ba Nón Lá & Quảng trường trung tâm'),
('TOUR007', 'DD002', 3, N'Hoàng hôn Cánh đồng Điện gió Bạc Liêu'),
('TOUR007', 'DD013', 4, N'Vui chơi & thưởng thức hải sản tại KDL Nhà Mát'),
('TOUR008', 'DD005', 1, N'Chiêm bái Lễ hội Quán Âm Phật Đài (Mẹ Nam Hải) cầu bình an đầu xuân'),
('TOUR008', 'DD006', 2, N'Viếng Nhà thờ Cha Diệp Tắc Sậy đầu năm'),
('TOUR008', 'DD014', 3, N'Dâng hương đầu xuân tại Đền thờ Chủ tịch Hồ Chí Minh Châu Thới'),
('TOUR008', 'DD001', 4, N'Tham quan Nhà Công Tử Bạc Liêu và chụp ảnh xuân'),
('TOUR009', 'DD013', 1, N'Vui chơi biển nhân tạo & công viên nước KDL Nhà Mát giải nhiệt mùa hè'),
('TOUR009', 'DD010', 2, N'Trải nghiệm hái và thưởng thức nhãn cổ Bạc Liêu vào chính vụ chín rộ'),
('TOUR009', 'DD002', 3, N'Check-in Cánh đồng Điện gió dưới nắng hè trời trong xanh'),
('TOUR009', 'DD015', 4, N'Nghỉ mát dưới tán Cây xoài cổ thụ di sản 300 năm'),
('TOUR010', 'DD008', 1, N'Ngắm mùa chim sinh sản & rừng ngập mặn Vườn Chim Bạc Liêu'),
('TOUR010', 'DD003', 2, N'Tham gia không khí lễ hội Khmer tại Chùa Xiêm Cán cổ kính'),
('TOUR010', 'DD007', 3, N'Chiêm ngưỡng hoa văn vàng rực rỡ tại Chùa Ghositaram'),
('TOUR010', 'DD012', 4, N'Khám phá di tích văn hóa Óc Eo Tháp Cổ Vĩnh Hưng'),
('TOUR010', 'DD004', 5, N'Giao lưu nghệ nhân Đờn ca tài tử Dạ Cổ Hoài Lang'),
('TOUR011', 'DD016', 1, N'Trải nghiệm vụ muối trắng tinh khôi tại Cánh đồng muối Hòa Bình'),
('TOUR011', 'DD002', 2, N'Đón hoàng hôn gió mát cuối năm tại Cánh đồng Điện gió Bạc Liêu'),
('TOUR011', 'DD001', 3, N'Tham quan Dinh thự Công tử Bạc Liêu'),
('TOUR011', 'DD011', 4, N'Dạo Quảng trường Hùng Vương – Nhà hát Ba Nón Lá buổi tối');

-- 16b. Định mức Khách sạn của gói Tour
INSERT INTO TOUR_KHACHSAN (MaTourKS, MaTour, MaKS, MaLoaiPhong, TenLoaiPhong, DonGiaDem, SoDem, SoKhachMoiPhong, GhiChu) VALUES
('TKS001', 'TOUR001', 'KS002', 'LP007', N'Deluxe Double/Twin', 750000, 1, 2, N'KS 3 sao trung tâm Bạc Liêu (2 khách/phòng)'),
('TKS002', 'TOUR002', 'KS005', 'LP025', N'Deluxe', 500000, 1, 2, N'Nghỉ dưỡng ven biển gần khu Mẹ Nam Hải'),
('TKS003', 'TOUR003', 'KS003', 'LP014', N'Standard Double/Twin', 600000, 1, 2, N'Đêm 1 tại KS Trần Vinh trung tâm'),
('TKS004', 'TOUR003', 'KS011', 'LP051', N'Superior Twin/Double', 1200000, 1, 2, N'Đêm 2 trải nghiệm KS Công Tử Bạc Liêu'),
('TKS005', 'TOUR004', 'KS004', 'LP022', N'Resort', 550000, 1, 2, N'Không gian sinh thái hồ sinh thái Hồ Nam'),
('TKS006', 'TOUR006', 'KS010', 'LP048', N'Deluxe', 1500000, 2, 2, N'Lưu trú 2 đêm cao cấp tại KS Thiên Ân Vincom'),
('TKS007', 'TOUR007', 'KS001', 'LP002', N'Đôi Standard', 750000, 1, 2, N'KS Bạc Liêu trung tâm (2 khách/phòng)'),
('TKS008', 'TOUR008', 'KS005', 'LP025', N'Deluxe', 500000, 1, 2, N'Nghỉ dưỡng ven biển gần khu Lễ hội Mẹ Nam Hải'),
('TKS009', 'TOUR009', 'KS002', 'LP007', N'Deluxe Double/Twin', 750000, 1, 2, N'KS 3 sao trung tâm tiện di chuyển biển Nhà Mát'),
('TKS010', 'TOUR010', 'KS004', 'LP022', N'Resort', 550000, 2, 2, N'Nghỉ dưỡng 2 đêm sinh thái ven hồ Hồ Nam'),
('TKS011', 'TOUR011', 'KS011', 'LP051', N'Superior Twin/Double', 1200000, 1, 2, N'Lưu trú sang trọng tại KS Công Tử Bạc Liêu');

-- 16c. Định mức Nhà hàng của gói Tour
INSERT INTO TOUR_NHAHANG (MaTourNH, MaTour, MaNH, BuaAn, SoBuaAn, DonGiaSuat, GhiChu) VALUES
('TNH001', 'TOUR001', 'NH001', N'Trưa', 1, 220000, N'Đặc sản Lẩu mắm Dạ Cổ & Ba khía Bạc Liêu'),
('TNH002', 'TOUR001', 'NH003', N'Tối', 1, 250000, N'Tiệc hải sản tươi sống ven biển Nhà Mát'),
('TNH003', 'TOUR001', 'NH004', N'Trưa', 1, 200000, N'Cơm đoàn ngày 2 tại NH KS Sài Gòn - Bạc Liêu'),
('TNH004', 'TOUR002', 'NH002', N'Trưa', 2, 180000, N'Bánh xèo Nam Bộ & cơm đoàn hành hương'),
('TNH005', 'TOUR002', 'NH009', N'Tối', 1, 240000, N'Hải sản ven biển Nhà Mát'),
('TNH006', 'TOUR003', 'NH006', N'Trưa', 2, 210000, N'Đặc sản Nam Bộ không gian rộng'),
('TNH007', 'TOUR003', 'NH007', N'Tối', 2, 170000, N'Lẩu mắm Hồng Gấm trứ danh Bạc Liêu'),
('TNH008', 'TOUR004', 'NH009', N'Trưa', 2, 240000, N'Hải sản tươi sống đặc sản ven biển'),
('TNH009', 'TOUR004', 'NH007', N'Tối', 1, 170000, N'Lẩu mắm & món dân dã miền Tây'),
('TNH010', 'TOUR005', 'NH001', N'Trưa', 1, 220000, N'Cơm trưa đặc sản Công Tử Bạc Liêu'),
('TNH011', 'TOUR005', 'NH005', N'Tối', 1, 180000, N'Cơm tối đặc sản miền Tây trước khi kết thúc tour'),
('TNH012', 'TOUR006', 'NH004', N'Trưa', 2, 200000, N'Cơm đoàn cao cấp KS Sài Gòn - Bạc Liêu'),
('TNH013', 'TOUR006', 'NH003', N'Tối', 1, 250000, N'Hải sản Cua Gành Hào tối ngày 1'),
('TNH014', 'TOUR006', 'NH008', N'Tiệc Gala', 1, 230000, N'Tiệc Gala Dinner nướng & hải sản Làng Nướng 89'),
('TNH015', 'TOUR007', 'NH001', N'Trưa', 1, 220000, N'Lẩu mắm Dạ Cổ trưa ngày 1'),
('TNH016', 'TOUR007', 'NH008', N'Tối', 1, 230000, N'Ẩm thực nướng & hải sản tối ngày 1'),
('TNH017', 'TOUR007', 'NH002', N'Trưa', 1, 180000, N'Bánh xèo Nam Bộ trưa ngày 2'),
('TNH018', 'TOUR008', 'NH002', N'Trưa', 2, 180000, N'Bánh xèo Nam Bộ & cơm đoàn du xuân'),
('TNH019', 'TOUR008', 'NH009', N'Tối', 1, 240000, N'Hải sản tươi sống ven biển Nhà Mát'),
('TNH020', 'TOUR009', 'NH003', N'Tối', 1, 250000, N'Tiệc hải sản cua Gành Hào & tôm càng xanh mùa hè'),
('TNH021', 'TOUR009', 'NH009', N'Trưa', 2, 240000, N'Ẩm thực hải sản ven biển KDL Nhà Mát'),
('TNH022', 'TOUR010', 'NH006', N'Trưa', 2, 210000, N'Đặc sản mùa nước nổi Nam Bộ tại NH Thuyền Trăng'),
('TNH023', 'TOUR010', 'NH007', N'Tối', 2, 170000, N'Lẩu mắm Hồng Gấm trứ danh chiều mưa thu Bạc Liêu'),
('TNH024', 'TOUR011', 'NH001', N'Trưa', 1, 220000, N'Lẩu mắm Dạ Cổ & Ba khía muối đặc sản'),
('TNH025', 'TOUR011', 'NH008', N'Tiệc Gala', 1, 230000, N'Tiệc Gala Dinner cuối năm tại Làng Nướng 89'),
('TNH026', 'TOUR011', 'NH004', N'Trưa', 1, 200000, N'Cơm đoàn ngày 2 tại KS Sài Gòn - Bạc Liêu');

-- 17. Đánh giá chất lượng dịch vụ
INSERT INTO DANHGIA_DICHVU (MaDanhGia, MaDK, DiemTour, DiemHDV, DiemKhachSan, DiemNhaHang, NhanXet, NgayDanhGia) VALUES
('DG001', 'DK2026002', 5, 5, 4, 5, N'Gia đình đi hành hương Mẹ Nam Hải và Cha Diệp rất thuận lợi, HDV Tùng tận tâm với người lớn tuổi.', '2026-11-22 09:00:00'),
('DG002', 'DK2026003', 5, 5, 5, 5, N'Hành trình 3N2Đ tuyệt vời! Hai bạn HDV Sô Phia và Ngọc Hân thuyết minh văn hóa Khmer rất sâu sắc, khách sạn Công Tử ấn tượng.', '2026-11-08 15:30:00');

GO
