# TỔNG QUAN KIẾN TRÚC & HƯỚNG DẪN DỰ ÁN (AGENTS.MD)

Tài liệu này cung cấp toàn cảnh kiến trúc kỹ thuật, quy ước thiết kế, hệ thống bảng màu (Design Tokens), quy ước đặt tên mã nguồn, cấu trúc thư mục, sơ đồ cơ sở dữ liệu, danh mục màn hình và các quy tắc nghiệp vụ hiện hành của ứng dụng **Hệ Thống Quản Lý & Điều Hành Tour Du Lịch Bạc Liêu (Tour Manager Pro / Bạc Liêu Travel)**.

---

## 1. Tổng Quan Kiến Trúc Dự Án (`TourManagerPro`)

Ứng dụng được xây dựng trên nền tảng **WPF (.NET 8.0 — `net8.0-windows`, High DPI, GPU Rendered)** kết nối trực tiếp cơ sở dữ liệu **Microsoft SQL Server (`QL_TOUR_BAC_LIEU`)** theo mô hình **Tour Trọn Gói Đóng Sẵn (Pre-Packaged Tour) + Session Gate (`LoginWindow`) + Single-Window Shell (`MainWindow`) & Dynamic UserControl Navigation**:

```
[ App.xaml.cs (ShutdownMode.OnExplicitShutdown) ]
       │
       ├──► LoginWindow (Poster Điện Gió Bạc Liêu + Logo mới + Xác thực TAIKHOAN -> UserSession)
       │         ▲ (Khi Đăng xuất -> đóng MainWindow & quay lại LoginWindow)
       ▼         │
+-----------------------------------------------------------------------------------+
|  MAIN SHELL (MainWindow) — Phân quyền 9 Menu theo VaiTro                          |
|  +-------------------------+---------------------------------------------------+  |
|  | SIDEBAR (250px <-> 65px)| TOP HEADER BAR (Title, Breadcrumb, Global Search) |  |
|  | - Brand / Logo mới      +---------------------------------------------------+  |
|  | - 9 Menu Tab Items      | DYNAMIC CONTENT WORKSPACE (ucMainContentPresenter)|  |
|  |   1. Tổng quan (Dash)   | (Nạp động qua Dictionary _viewCache + 60fps Fade) |  |
|  |   2. Đăng ký Tour Khách |                                                   |  |
|  |   3. Quản lý các Tour   |   [ DashboardView ]        [ BookingTourView ]    |  |
|  |   4. Chi Tiết Tour      |   [ TourRegistrationView ] [ TourDetailView ]     |  |
|  |   5. Phân công HDV      |   [ HuongDanVienView ]     [ KhachSanView ]       |  |
|  |   6. Đặt phòng KS       |   [ NhaHangView ]          [ ThangCanhView ]      |  |
|  |   7. Đặt bàn Nhà hàng   |   [ BaoCaoView ]                                  |  |
|  |   8. Di tích & Thắng cảnh                                                   |  |
|  |   9. Báo biểu & Doanh thu                                                   |  |
|  |-------------------------|                                                   |  |
|  | [Footer - Phương án 1]  |                                                   |  |
|  | - User Profile Card     | (Click -> Modal Hồ sơ & Đổi mật khẩu SHA-256)     |  |
|  |   (Avatar, Tên, Role)   |                                                   |  |
|  | - Nút Đăng xuất         |                                                   |  |
|  +-------------------------+---------------------------------------------------+  |
+-----------------------------------------------------------------------------------+
```

- **Auth & Session Layer**: `App.xaml.cs` mở `LoginWindow` trước khi vào `MainWindow`, lưu phiên tại `Services/UserSession.cs` (`TaiKhoanModel`), hỗ trợ đăng xuất chuyển tài khoản, tự động gán `NguoiTao` khi lập phiếu đăng ký tour.
- **Role-based Navigation & Global Search**: `MainWindow.ApplyRolePermissions()` ẩn/hiện 9 mục menu theo `VaiTro` (`Admin`, `NhanVien`, `KeToan`, `HuongDanVien`); thanh tìm kiếm nhanh `txtGlobalSearch` trên Top Header gợi ý tức thời xuyên qua các phân hệ theo đúng quyền hiện hành và điều hướng thẳng khi chọn.
- **View Caching & Live Refresh**: `Dictionary<string, UserControl> _viewCache` giữ trạng thái màn hình kết hợp hiệu ứng Fade-in + Slide-up (`0.25s`, `CubicEase`), đồng thời `DashboardView.RefreshData()` và sự kiện `IsVisibleChanged` trên các màn hình nghiệp vụ tự động đồng bộ lại số liệu mới nhất từ SQL Server.
- **Centralized Data, Pre-Packaged Tour & Auto-Sync Layer**:
  - `Services/DatabaseService.cs` (Singleton, dùng `Microsoft.Data.SqlClient 7.1.2` kết nối `Server=.;Database=QL_TOUR_BAC_LIEU;Integrated Security=True;TrustServerCertificate=True;`).
  - `Services/DatabaseService.TourPackage.cs` xử lý nghiệp vụ Tour trọn gói (`TOUR_KHACHSAN`, `TOUR_NHAHANG`), tính giá vé theo định mức **70% công suất chuẩn + biên lợi nhuận mục tiêu**, và tự động sinh dịch vụ đặt phòng KS / đặt bàn NH / phân công HDV khi khách đăng ký Tour.
  - `Services/DatabaseService.SqlScriptSync.cs` tự động đồng bộ toàn bộ **20 bảng dữ liệu thực tế** từ SQL Server ra file `Database/Database_BacLieuTour.sql` sau mỗi thao tác thêm/sửa/xóa (giữ nguyên phần DDL, ghi atomically qua file `.tmp`).
  - `Helpers/ValidationHelper.cs` chuẩn hóa kiểm tra Email, Số điện thoại đúng 10 chữ số, và kiểm tra khoảng ngày theo ngữ cảnh Thêm mới / Cập nhật.
- **PDF Preview & Export Suite**:
  - `Helpers/PdfExportHelper.cs`: Dựng **Brochure PDF giới thiệu tổng quan Tour kèm hình ảnh trực quan** và **Hóa đơn thanh toán Khách hàng chuẩn A4** (có đọc số tiền bằng chữ tiếng Việt).
  - `Helpers/PdfReportBuilder.cs`: Dựng 4 mẫu **Báo biểu Tài chính & Bảng kê Chi tiết từng Khoản Phí chuẩn A4** (Báo biểu tổng hợp + bảng kê 5 nhóm phí, Bảng kê chuyên đề khoản phí, Báo biểu Hiệu quả theo Tour, Bảng kê Quyết toán 1 đoàn).
  - `Views/PdfPreviewWindow.xaml / .cs`: Cửa sổ xem trước `FlowDocument` trực quan và in/xuất PDF.
- **Design Tokens & Branding Assets**: Tách biệt màu sắc, kiểu dáng, icon vector trong `Resources/`, bộ nhận diện (`app_logo.png`, `app_logo.ico`, `login_baclieu_poster.jpg`) và **15 ảnh thắng cảnh Bạc Liêu** trong `Assets/Places/`.

---

## 2. Cấu Trúc Thư Mục Toàn Dự Án

```
d:\BLU\QuanLyTourDuLich-test\
│
├── AGENTS.md                                  # Tài liệu kiến trúc & quy ước dự án
│
├── Database/                                  # CƠ SỞ DỮ LIỆU SQL SERVER
│   └── Database_BacLieuTour.sql               # Script 20 bảng, 2 Trigger, 1 SP & dữ liệu tự đồng bộ
│
├── TourManagerPro_Setup.exe                   # Bộ cài đặt Windows 1 chạm (Self-Contained .NET 8 + Auto Init DB)
│
├── Installer/                                 # ĐÓNG GÓI BỘ CÀI ĐẶT WINDOWS (INNO SETUP 6)
│   ├── TourManagerPro.iss                     # Script tạo TourManagerPro_Setup.exe ở thư mục gốc
│   └── build-setup.ps1                        # Script 1 chạm: dotnet publish win-x64 -> ISCC.exe
│
└── TourManagerPro/                            # SOLUTION CHÍNH: WPF (.NET 8.0)
    ├── TourManagerPro.sln
    ├── TourManagerPro.csproj                  # NuGet: Microsoft.Data.SqlClient (7.1.2) + Assets/Places CopyToOutput
    ├── App.xaml / App.xaml.cs                 # Quản lý vòng đời LoginWindow <-> MainWindow & Resource Merging
    ├── AssemblyInfo.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs   # Shell 9 menu, Sidebar (250<->65), Global Search, Footer & Modal Đổi MK
    │
    ├── Assets/
    │   ├── app_logo.png                       # Logo Bạc Liêu trong suốt (256x256) cho Login, Sidebar & PDF
    │   ├── app_logo.ico                       # Icon ứng dụng & thanh Taskbar Windows
    │   ├── login_baclieu_poster.jpg           # Poster hoàng hôn Cánh đồng Điện Gió Bạc Liêu (LoginWindow)
    │   └── Places/                            # 15 ảnh thắng cảnh & di tích Bạc Liêu phục vụ Brochure PDF & UI
    │
    ├── Helpers/
    │   ├── ValidationHelper.cs                # Kiểm tra Email, SĐT (10 số) & khoảng ngày (Thêm mới vs Cập nhật)
    │   ├── ImageAssetHelper.cs                # Nạp ảnh thắng cảnh, ảnh đại diện & logo ứng dụng an toàn
    │   ├── PdfExportHelper.cs                 # Dựng Brochure Tour có ảnh & Hóa đơn Khách hàng chuẩn A4
    │   └── PdfReportBuilder.cs                # Dựng 4 mẫu Báo biểu Doanh thu & Bảng kê Chi tiết Chi phí chuẩn A4
    │
    ├── Models/
    │   ├── TaiKhoanModel.cs                   # POCO Tài khoản, Initials (2 từ cuối tên Việt), VaiTroDisplay & màu Badge
    │   ├── TourModel.cs                       # POCO Tour, SoKhachTieuChuan (70%), TyLeLoiNhuan, TourKhachSan/NhaHang, ComputeAutoStatus()
    │   ├── BookingModels.cs                   # KhachHangModel & DangKyTourModel (5 loại xe, tự gợi ý & tính chi phí xe)
    │   ├── ServiceModels.cs                   # HuongDanVien, PhanCongHdv, KhachSan, LoaiPhongKs, DatPhongKs,
    │   │                                      # NhaHang, DatBanNh, DiaDiemThamQuan, TourDiaDiem, BaoCaoLoiNhuanModel,
    │   │                                      # BaoCaoTheoTourModel (5 khoản phí), ChiTietChiPhiDichVuItem, ServiceStatusHelper
    │   ├── KpiCardModel.cs                    # POCO Thẻ KPI Dashboard
    │   └── ServiceCoordinationModel.cs        # POCO Điều phối dịch vụ thật (HDV, Phương tiện, KS, NH) trên Dashboard
    │
    ├── Resources/
    │   ├── Colors.xaml                        # Bảng màu Slate Navy, Accent Teal/Sky, DropShadows
    │   ├── VectorIcons.xaml                   # Geometry Path Icons chuẩn vector
    │   └── Styles.xaml                        # Button, TextBox, ComboBox, DatePicker, DataGrid, KpiDetailTabStyle
    │
    ├── Services/
    │   ├── DatabaseService.cs                 # Singleton CRUD toàn bộ nghiệp vụ, Bảng kê chi tiết 5 khoản phí & SP
    │   ├── DatabaseService.AutoBootstrap.cs   # Tự dò SQL Server (., .\SQLEXPRESS, LocalDB) & tự khởi tạo QL_TOUR_BAC_LIEU
    │   ├── DatabaseService.TourPackage.cs     # Cấu hình gói dịch vụ Tour trọn gói (TOUR_KHACHSAN, TOUR_NHAHANG) & sinh dịch vụ tự động
    │   ├── DatabaseService.SqlScriptSync.cs   # Đồng bộ 20 bảng SQL -> Database_BacLieuTour.sql & Sao lưu CSDL (.sql / .bak)
    │   ├── ThemeManager.cs                    # Quản lý chế độ hiển thị Sáng / Tối toàn cục (DynamicResource) & lưu cấu hình cục bộ
    │   └── UserSession.cs                     # Lưu phiên tài khoản đăng nhập & ghi nhớ tên đăng nhập
    │
    └── Views/
        ├── LoginWindow.xaml / .cs             # Đăng nhập Split-card: Poster Bạc Liêu + Logo góc trên trái + Quick Demo
        ├── DashboardView.xaml / .cs           # Tổng quan 100% SQL thật: 4 KPI (HDV thực tế theo ngày), 3 Cảnh báo & 2 Bảng thật
        ├── KpiDetailWindow.xaml / .cs         # 4 tab phân tích 100% khớp Dashboard (mặc định "Tất cả các năm") + Biểu đồ sóng LINE
        ├── BookingTourView.xaml / .cs         # Đăng ký Tour trọn gói, tự sinh dịch vụ, Cọc 30%/100% & In Hóa đơn PDF
        ├── TourRegistrationView.xaml / .cs    # Quản lý chương trình Tour, đồng bộ trạng thái tự động
        ├── TourDetailView.xaml / .cs          # Thiết kế Chi Tiết Tour trọn gói (KS, NH, Lộ trình, HDV, Xe, Giá vé 70% + Lãi %) & In Brochure PDF
        ├── HuongDanVienView.xaml / .cs        # 2 Sub-tabs: Phân công nhiều HDV theo vai trò + Quản lý Danh sách HDV (CRUD)
        ├── KhachSanView.xaml / .cs            # Đặt phòng KS/Resort với 52 hạng phòng & giá động (LOAIPHONG_KS)
        ├── NhaHangView.xaml / .cs             # Đặt bàn Nhà hàng (9 nhà hàng Bạc Liêu, trạng thái Xác nhận/Đã hủy)
        ├── ThangCanhView.xaml / .cs           # 2 Sub-tabs: Lộ trình Tour (tự tăng thứ tự) & Danh mục 15 Thắng cảnh (kèm chọn/xem ảnh)
        ├── BaoCaoView.xaml / .cs              # 3 Sub-tabs (Theo Đoàn, Bảng kê chi tiết từng khoản phí, Theo Tour), 4 mẫu PDF Preview & CSV
        ├── PdfPreviewWindow.xaml / .cs        # Cửa sổ xem trước & In/Xuất PDF dùng chung cho Brochure, Hóa đơn & Báo biểu
        └── GenericModuleView.xaml / .cs       # View khung dùng chung (tham khảo/mở rộng)
```

---

## 3. Cơ Sở Dữ Liệu SQL Server (`QL_TOUR_BAC_LIEU`)

Script gốc tại [Database/Database_BacLieuTour.sql](Database/Database_BacLieuTour.sql) gồm **20 bảng**, **2 Trigger nghiệp vụ** và **1 Stored Procedure báo cáo**:

- **Quản trị người dùng**: `TAIKHOAN` (4 vai trò chính thức: `Admin`, `NhanVien`, `KeToan`, `HuongDanVien`; tài khoản mẫu: `admin`, `nhanvien`, `ketoan`, `hdv` — mật khẩu `123456`).
- **Tour trọn gói & Đăng ký**:
  - `TOUR` (7 tour chuẩn đa dạng `TOUR001`–`TOUR007`, bổ sung `SoKhachTieuChuan`, `MaHDVMacDinh`, `ThuLaoHdvNgay`, `LoaiPhuongTienMacDinh`, `ChiPhiXeNgay`, `TyLeLoiNhuan`).
  - **`TOUR_KHACHSAN`** & **`TOUR_NHAHANG`**: Cấu hình đối tác lưu trú và thực đơn nhà hàng chuẩn gắn sẵn vào từng chương trình Tour.
  - `LICH_KHOI_HANH`, `KHACHHANG`, `DANGKY_TOUR` (bổ sung `LoaiPhuongTien`, `ChiPhiPhuongTien`, `ChiPhiVeThamQuanSnapshot`, ràng buộc `CK_TienCoc_ToiThieu >= 30%`, `CK_TienCoc_KhongVuotTongTien`, `ConLai` computed), `PHIEU_THU`.
- **Dịch vụ & Đối tác lưu trú / ẩm thực**:
  - `HUONGDANVIEN` (**7 HDV** `HDV001`–`HDV007`), `PHANCONG_HDV` (hỗ trợ nhiều HDV/vai trò trong cùng 1 đoàn).
  - `KHACHSAN` (**11 khách sạn/resort Bạc Liêu**), **`LOAIPHONG_KS`** (**52 hạng phòng & đơn giá/đêm riêng**), `DATPHONG_KS`.
  - `NHAHANG` (**9 nhà hàng du lịch**), `DATBAN_NH`.
  - `DOITAC_XE`, `DATXE_TOUR` (lưu giữ lược đồ tham chiếu; vận chuyển tích hợp trực tiếp vào `TOUR` và `DANGKY_TOUR`).
- **Điểm tham quan & Đánh giá**: `DIADIEM_THAMQUAN` (**15 di tích/thắng cảnh Bạc Liêu** có cột `HinhAnh` liên kết 15/15 ảnh thật trong `Assets/Places/`), `TOUR_DIADIEM`, `DANHGIA_DICHVU`.
- **Triggers**:
  - `trg_KiemTraTrungLichHDV`: Chống phân công trùng khoảng thời gian dẫn đoàn của cùng 1 HDV (nhưng cho phép phân công nhiều HDV khác nhau với các vai trò khác nhau trên cùng 1 đoàn).
  - `trg_CapNhatSoChoLichTour`: Tự cập nhật số chỗ đã đặt trên `LICH_KHOI_HANH` (loại trừ đoàn `Đã hủy`/`da_huy`) và chặn vượt sức chứa.
- **Stored Procedure**:
  - `sp_BaoCaoDoanhThuVaLoiNhuanTour(@TuNgay DATE = NULL, @DenNgay DATE = NULL, @IncludeCancelled BIT = 0)`: Trả đầy đủ `DonGiaVe`, `PhuongThucThanhToan`, `LoaiPhuongTien`, `NguoiTao`, doanh thu, thực thu (`TienCoc`), công nợ (`ConLai`), `TrangThaiTour`, 5 hạng mục chi phí (`ChiPhiKhachSan`, `ChiPhiNhaHang`, `ChiPhiHDV`, `ChiPhiXe`, `ChiPhiVeThamQuan` ưu tiên `ChiPhiVeThamQuanSnapshot`), ép `0 đ` đồng nhất cho đoàn `Đã hủy`/`da_huy`, tổng chi phí và lợi nhuận gộp.

---

## 4. Hệ Thống Bảng Màu & Quy Ước Đặt Tên (Design Tokens & Naming)

### 4.1. Bảng màu giao diện chính
| XAML Resource Key | Mã Màu Hex | Mục đích sử dụng |
| :--- | :--- | :--- |
| `PrimaryDark` / `PrimaryNavy` | `#0F172A` | Nền Sidebar chính, Header cấp cao, Banner PDF, Text đậm |
| `SidebarCardBg` / `Slate800` | `#1E293B` | Header DataGrid, Header bảng PDF, panel phụ Sidebar |
| `SidebarItemHover` / `Slate700` | `#334155` | Nền hover menu danh mục, vòng avatar |
| `AccentTealBrush` / `BtnPrimaryBrush` | `#10B981` | Điểm nhấn chính, nút Thêm mới / Lưu chính |
| `AccentSkyBrush` / `BtnUpdateBrush` | `#0EA5E9` | Điểm nhấn phụ, nút Cập nhật / Xuất CSV |
| `BtnDangerBrush` | `#EF4444` | Nút Xóa, nút Đăng xuất |
| `BtnResetBrush` | `#64748B` | Nút Làm mới / Đóng |
| `WorkspaceBackgroundBrush` | `#F8FAFC` | Nền không gian làm việc chính |
| `CardBackgroundBrush` | `#FFFFFF` | Nền Card nội dung, Form, DataGrid |
| `CardBorderBrush` | `#E2E8F0` | Đường viền Card, phân cách |
| `TextPrimaryBrush` | `#0F172A` | Chữ tiêu đề, số liệu chính |
| `TextSecondaryBrush` | `#64748B` | Nhãn phụ, mô tả |
| Trạng thái Lãi / Lỗ | `#059669` / `#DC2626` | Lợi nhuận dương (xanh) / âm hoặc lỗi (đỏ) |

### 4.2. Quy ước đặt tên WPF
- **Classes / Methods / Properties**: `PascalCase`; **Private fields**: `_camelCase`; **Local/Parameters**: `camelCase`.
- **Controls**: Window `[Name]Window`, View `[Name]View`, Tab `btnMenu[Name]`, Button `btn[Action]`, TextBox `txt[Name]`, PasswordBox `pwd[Name]`, ComboBox `cbo[Name]`, DatePicker `dp[Name]`, Label/TextBlock `lbl[Name]`, Panel/Border `pnl[Name]`, DataGrid `dgv[Name]`.

---

## 5. Danh Mục Màn Hình & Quy Tắc Nghiệp Vụ (`TourManagerPro`)

### 5.1. Đăng nhập (`LoginWindow`) & Shell Tài khoản (`MainWindow`)
- **Đăng nhập**: Split-card 2 cột; nửa trái hiển thị poster hoàng hôn Cánh đồng Điện Gió Bạc Liêu + logo tròn mới ở góc trên trái; nửa phải chứa pill trạng thái SQL Server, form đăng nhập (ẩn/hiện mật khẩu, cảnh báo Caps Lock, ghi nhớ username, rung khi sai) và các nút điền nhanh tài khoản phân quyền.
- **Footer Sidebar (Phương án 1)**: Hiển thị động Avatar viết tắt (2 từ cuối tên Việt), Họ tên, Badge Vai trò và Email; bên dưới gồm nút **Đăng xuất hệ thống** và nút bánh răng **Cài đặt (`btnSettings`)** đặt bên phải (khi thu gọn Sidebar xuống `65px`, nút bánh răng tự xếp gọn bên dưới nút Đăng xuất). Click thẻ tài khoản mở Modal xem hồ sơ & **Đổi mật khẩu (băm SHA-256)**.
- **Modal Cài đặt hệ thống (`pnlSettingsModal` — gọn `390px`)**:
  - **Chế độ hiển thị Sáng / Tối**: Chuyển tức thời toàn bộ giao diện qua `{DynamicResource}` (`Services/ThemeManager.cs`) và lưu lựa chọn tại `%LocalAppData%\TourManagerPro\theme.txt`.
  - **Sao lưu dữ liệu (Backup CSDL)**: Xuất bản sao lưu toàn bộ CSDL `QL_TOUR_BAC_LIEU` (20 bảng) ra định dạng kịch bản `.sql` đầy đủ hoặc tệp nhị phân SQL Server `.bak` (`DatabaseService.BackupDatabase`), hiển thị kết quả nội tuyến kèm nút mở thư mục chứa tệp sao lưu.
- **Phân quyền 9 Menu theo `VaiTro` (4 vai trò chính thức)**:
  - `Admin` (`admin`): Toàn bộ 9 màn hình.
  - `NhanVien` (`nhanvien`): 8 màn hình điều hành — thừa hưởng trọn vẹn phân quyền từ `DieuHanh` cũ (ẩn `BaoCaoView`).
  - `KeToan` (`ketoan`): 3 màn hình — Tổng quan, Đăng ký Tour của Khách (chỉ xem: ẩn Thêm/Cập nhật/Xóa, chỉ giữ `Làm mới` & `In Hóa đơn PDF`) và Báo biểu & Doanh thu.
  - `HuongDanVien` (`hdv`): 4 màn hình ở chế độ chỉ xem — Tổng quan, Chi Tiết Tour (kèm In Brochure PDF), Phân công HDV (ẩn tab CRUD HDV), Di tích & Thắng cảnh.

### 5.2. Tổng quan Điều hành (`DashboardView` + `KpiDetailWindow`)
- **4 Thẻ KPI (100% SQL Server thật, tự đồng bộ qua `RefreshData()`)**:
  1. Tổng số Tour (`đang mở • đủ chỗ • hoàn thành`).
  2. Lượng du khách + `% Công suất lấp đầy` + số đoàn hoạt động (loại trừ đoàn/tour hủy).
  3. Doanh thu hợp đồng + Đã thu / Còn phải thu.
  4. Đội ngũ HDV tính trạng thái thực tế theo ngày hiện tại (`sẵn sàng • đang dẫn • nghỉ phép`) + lượt phân công thuộc đoàn đang hoạt động.
- **Dải Cảnh báo Điều hành (3 thẻ)** & **2 Bảng dữ liệu thật** (Tiến độ lấp đầy Tour & 30 hoạt động điều phối dịch vụ mới nhất).
- **Cửa sổ `KpiDetailWindow` (4 Bảng phân tích)**: Mặc định chọn **`"Tất cả các năm"`** để khớp **100%** với 4 thẻ KPI Tổng quan (hỗ trợ lọc riêng từng năm `2026`/`2027` cho cả 4 tab, kể cả Tab `Tổng Số Tour`), kết hợp **biểu đồ đường sóng LINE** chính xác tọa độ + Tooltip hiển thị rõ năm của từng mốc tháng + Xuất CSV UTF-8 BOM.

### 5.3. Thiết kế Chi Tiết Tour Trọn Gói (`TourDetailView`)
- Chọn Tour để cấu hình đồng bộ toàn bộ dịch vụ gói sẵn: **Khách sạn/Resort** (`TOUR_KHACHSAN`), **Nhà hàng/Bữa ăn** (`TOUR_NHAHANG`), **Lộ trình điểm tham quan** (`TOUR_DIADIEM` có giá vé & ảnh), **HDV mặc định & thù lao/ngày**, **Loại xe mặc định & chi phí xe/ngày**.
- **Công thức định giá vé thông minh**: Tính tổng định phí (Xe + HDV) chia cho **số khách tiêu chuẩn (`70%` sức chứa tối đa)** + biến phí/khách (Phòng KS + Bữa ăn NH + Vé tham quan), sau đó cộng **% biên lợi nhuận mục tiêu** để gợi ý giá vé bán/người hợp lý và có lãi.
- Nút **Xem & In Brochure PDF Giới thiệu Tour** mở `PdfPreviewWindow` dựng tự động cẩm nang giới thiệu Tour kèm ảnh trực quan các điểm tham quan, lịch trình, dịch vụ ăn nghỉ và giá vé trọn gói.

### 5.4. Đăng ký Tour của Khách (`BookingTourView`)
- Khách chọn **Tour đóng sẵn** đã được chốt giá vé (**chặn đăng ký mới** với Tour có `DonGia <= 0` / `"Chưa định giá"` tại mục Chi Tiết Tour); hệ thống tự động nạp đơn giá vé, ngày khởi hành–kết thúc, phân bổ chi phí phương tiện và chốt `ChiPhiVeThamQuanSnapshot`.
- Phân loại `Khách cá nhân` (khóa ô `Tên Đoàn / Doanh Nghiệp`) hoặc `Đoàn / Doanh nghiệp`; tự động tính `TongTien`, `TienCoc` (mặc định 30% hoặc 100% khi chọn `Đã thanh toán đủ`), `ConLai`.
- Khi lưu đăng ký mới (Transaction), hệ thống **tự động sinh phiếu đặt phòng KS, phiếu đặt bàn NH và phân công HDV mặc định** theo cấu hình của Tour trọn gói; khi hủy/xóa phiếu đăng ký tự động xử lý dây chuyền và đồng bộ lại trạng thái Tour.
- Hỗ trợ nút **Xem & In Hóa đơn PDF** (`PdfPreviewWindow`) cho từng phiếu đăng ký kèm đọc số tiền bằng chữ tiếng Việt.

### 5.5. Quản lý các Tour Du lịch (`TourRegistrationView`)
- CRUD khung chương trình Tour (`1..120` chỗ, `GhiChu` trống mặc định `"không có"`): ô **Đơn giá vé** ở chế độ **chỉ đọc** (mới thêm lưu `0 đ` hiển thị `"Chưa định giá"` và giữ nguyên giá đã chốt khi cập nhật) để đảm bảo giá vé luôn được tính từ chi phí lộ trình & dịch vụ tại **Chi Tiết Tour**; tự động đồng bộ trạng thái (`Sẵn sàng nhận khách`, `Đang nhận khách`, `Đã đủ chỗ`, `Đã ngưng nhận khách`, `Đã hoàn thành`, `Đã hủy`), chặn xóa Tour đang có phiếu đăng ký.

### 5.6. Hướng dẫn viên & Phân công (`HuongDanVienView` — 2 Sub-tabs)
- **Tab 1 — Phân công HDV theo Đoàn**: Hỗ trợ phân công **nhiều HDV cùng dẫn 1 đoàn** theo các vai trò khác nhau (`Trưởng đoàn`, `Thuyết minh viên`), tính thù lao dự kiến, chống trùng lịch cùng 1 HDV bằng Trigger `trg_KiemTraTrungLichHDV`.
- **Tab 2 — Quản lý Danh sách HDV**: Thêm, cập nhật, xóa hồ sơ HDV (SĐT 10 số, số thẻ HDV, ngôn ngữ, kinh nghiệm, thù lao/ngày, trạng thái `Sẵn sàng` / `Đang đi tour` / `Nghỉ phép`), chặn xóa HDV đang có lịch phân công.

### 5.7. Đặt phòng Khách sạn (`KhachSanView`), Đặt bàn Nhà hàng (`NhaHangView`) & Thắng cảnh (`ThangCanhView`)
- **`KhachSanView`**: 11 khách sạn/resort kèm 52 hạng phòng & giá động (`LOAIPHONG_KS`), tự tính số đêm và tổng chi phí.
- **`NhaHangView`**: 9 nhà hàng Bạc Liêu, tự tính tổng chi phí theo suất ăn, trạng thái chuẩn tiếng Việt (`Đã xác nhận`, `Đã hủy`).
- **`ThangCanhView`** (2 Sub-tabs): Tab 1 điều phối lộ trình Tour (tự tăng `ThuTuThamQuan`, chặn trùng thứ tự); Tab 2 quản lý **15 thắng cảnh & di tích Bạc Liêu** (hỗ trợ chọn & xem ảnh minh họa lưu vào `Assets/Places/`).

### 5.8. Báo biểu Doanh thu & Bảng kê Chi tiết Chi phí (`BaoCaoView`)
- **Bộ lọc đa chiều**: Mặc định kỳ **`"Tất cả"`** (kèm 4 kỳ nhanh `Hôm nay`, `Tháng này`, `Quý này`, `Năm nay`, tự bỏ chọn kỳ nhanh khi chỉnh tay `DatePicker`), `Phân loại Tour`, `Hiệu quả / Công nợ`, tìm kiếm nhanh, `Bao gồm đoàn 'Đã hủy' (0 đ)` (không cộng ảo vào số đoàn/khách hoạt động) và `Chỉ thống kê Tour 'Đã hoàn thành'`.
- **4 Thẻ KPI nâng cấp** (có doanh thu/chi phí/lãi bình quân/khách và phân bổ `Chuyển khoản` vs `Tiền mặt`) + **5 Thẻ Cơ cấu Chi phí tương tác** (hiển thị số tiền, `%`, số khoản mục, TB/khách — click để nhảy thẳng sang Tab 2 lọc đúng hạng mục).
- **3 Sub-tabs**:
  1. **Tổng hợp theo Đoàn (22 cột)**: Có `Trạng Thái Tour`, `Phương Thức TT`, đủ 5 cột chi phí, `LN / Khách`, thanh tổng kết 5 khoản phí ở chân bảng; double-click mở Modal chi tiết đoàn (có nút in PDF riêng cho đoàn).
  2. **Bảng kê Chi tiết từng Khoản Phí**: Liệt kê toàn bộ từng phiếu KS, bữa ăn NH, lượt HDV, xe và từng điểm vé tham quan kèm thời gian, SL/quy cách, đơn giá, thành tiền, `% tổng CP`, tự động sinh dòng `CHOT-GIA` nếu giá vé thay đổi sau khi chốt đơn (khớp 0 đ sai lệch); có lọc theo 5 hạng mục, tìm kiếm và ẩn khoản `0 đ`.
  3. **Hiệu quả theo Chương trình Tour**: Có đầy đủ 5 cột chi phí chi tiết, `Tỷ trọng DT`, `LN / Khách`, `Tỷ suất LN` và thanh tổng kết cuối bảng; double-click để lọc nhanh các đoàn thuộc Tour đó.
- **Xuất báo cáo theo ngữ cảnh từng Tab**: Xuất **CSV UTF-8 BOM** và **Xem & In PDF (`PdfPreviewWindow`)** riêng biệt cho từng Tab và từng Đoàn.

---

## 6. Hướng Dẫn Dành Cho AI Agents & Lập Trình Viên

1. **Quy ước dữ liệu & Validation chung**:
   - Mọi trường ghi chú/mô tả không bắt buộc khi để trống phải chuẩn hóa thành `"không có"`.
   - Mọi kiểm tra Email, SĐT (10 chữ số) và khoảng ngày ở form Thêm/Sửa đều dùng `Helpers/ValidationHelper.cs`.
   - Mọi số liệu báo cáo, Dashboard & `KpiDetailWindow` phải loại trừ trạng thái `Đã hủy` / `da_huy` trên `DANGKY_TOUR`, `TOUR`, `DATPHONG_KS`, `DATBAN_NH` (kể cả số đoàn/số khách/ca HDV).
   - Khi chạy `sqlcmd` với file `.sql` có tiếng Việt UTF-8, **luôn truyền cờ `-f 65001`**.
   - Mọi thay đổi schema bảng mới đều phải cập nhật đồng bộ tại `Database/Database_BacLieuTour.sql` và danh sách `ScriptTables` trong `Services/DatabaseService.SqlScriptSync.cs`.
2. **Mở rộng màn hình / Model**:
   - Đăng ký View mới vào `MainWindow.NavigateTo` và cập nhật ma trận phân quyền trong `MainWindow.ApplyRolePermissions()`.
   - Tái sử dụng Design Tokens từ `Resources/Colors.xaml`, `Resources/Styles.xaml`, `Resources/VectorIcons.xaml` và `PdfPreviewWindow` cho các tài liệu in/xuất PDF.
3. **Biên dịch & Kiểm chứng**:
   - Đóng tiến trình `TourManagerPro.exe` trước khi build để tránh lỗi lock file:
     `Get-Process TourManagerPro -ErrorAction SilentlyContinue | Stop-Process -Force; dotnet build TourManagerPro\TourManagerPro.csproj`
   - Trạng thái kiểm chứng gần nhất (21/12/2026): **Build 0 Warning(s), 0 Error(s)**; kiểm chứng đối soát Báo biểu & Bảng kê chi tiết **13/13 PASS (sai lệch 0 đ)**; kiểm chứng đồng bộ Dashboard & 4 bảng phân tích `KpiDetailWindow` **6/6 PASS**.
