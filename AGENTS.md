# TỔNG QUAN KIẾN TRÚC & HƯỚNG DẪN DỰ ÁN (AGENTS.MD)

Tài liệu này cung cấp toàn cảnh kiến trúc kỹ thuật, quy ước thiết kế, hệ thống bảng màu (Design Tokens), quy ước đặt tên mã nguồn, cấu trúc thư mục, danh mục màn hình và các quy tắc nghiệp vụ hiện hành của hệ sinh thái ứng dụng **Hệ Thống Quản Lý & Điều Hành Tour Du Lịch Bạc Liêu (Tour Manager Pro / Bạc Liêu Tourism)**.

---

## 1. Tổng Quan Hệ Sinh Thái & Kiến Trúc Dự Án

Hệ sinh thái hiện tại bao gồm **02 dự án song hành** trên nền tảng **.NET 8.0 (Windows Desktop)** cùng kết nối chung cơ sở dữ liệu **SQL Server (`QL_TOUR_BAC_LIEU`)**:

| Tiêu chí | Dự án 1: Windows Forms (`QuanLyTourDuLich_Nhom1`) | Dự án 2: WPF (`TourManagerPro`) |
| :--- | :--- | :--- |
| **Công nghệ** | Windows Forms (.NET 8.0 SDK) | Windows Presentation Foundation (.NET 8.0 SDK) |
| **Namespace chính** | `QuanLyTourDuLich_BacLieu` | `TourManagerPro` |
| **Mục đích** | Bản triển khai WinForms chuẩn phẳng | Bản triển khai WPF hoàn chỉnh (SQL Server, Auth/Phân quyền, Animation 60fps, In/Xuất báo cáo) |
| **Solution File** | `QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1.sln` | `TourManagerPro/TourManagerPro.sln` |
| **Target Runtime** | `net8.0-windows` (DPI Aware) | `net8.0-windows` (High DPI, GPU Rendered) |

### Mô Hình Kiến Trúc Ứng Dụng (`TourManagerPro`)

`TourManagerPro` tuân theo mô hình **Session Gate (`LoginWindow`) + Single-Window Shell (`MainWindow`) & Dynamic UserControl Navigation**:

```
[ App.xaml.cs (ShutdownMode.OnExplicitShutdown) ]
       │
       ├──► LoginWindow (Xác thực TAIKHOAN -> Lưu UserSession)
       │         ▲ (Khi Đăng xuất -> đóng MainWindow & quay lại LoginWindow)
       ▼         │
+-----------------------------------------------------------------------------------+
|  MAIN SHELL (MainWindow) — Phân quyền 8 Menu theo VaiTro                          |
|  +-------------------------+---------------------------------------------------+  |
|  | SIDEBAR (250px <-> 65px)| TOP HEADER BAR (Title, Breadcrumb, Search, Status)|  |
|  | - Brand / Logo          +---------------------------------------------------+  |
|  | - 8 Menu Tab Items      | DYNAMIC CONTENT WORKSPACE (ucMainContentPresenter)|  |
|  |   1. Tổng quan (Dash)   | (Nạp động qua Dictionary _viewCache + 60fps Fade) |  |
|  |   2. Đăng ký Tour Khách |                                                   |  |
|  |   3. Quản lý các Tour   |   [ DashboardView ]       [ BookingTourView ]     |  |
|  |   4. Phân công HDV      |   [ TourRegistrationView ] [ HuongDanVienView ]   |  |
|  |   5. Đặt phòng KS       |   [ KhachSanView ]        [ NhaHangView ]         |  |
|  |   6. Đặt bàn Nhà hàng   |   [ ThangCanhView ]       [ BaoCaoView ]          |  |
|  |   7. Di tích & Thắng cảnh                                                   |  |
|  |   8. Báo biểu & Doanh thu                                                   |  |
|  |-------------------------|                                                   |  |
|  | [Footer - Phương án 1]  |                                                   |  |
|  | - User Profile Card     | (Click -> Modal Hồ sơ & Đổi mật khẩu)             |  |
|  |   (Avatar, Tên, Role)   |                                                   |  |
|  | - Nút Đăng xuất         |                                                   |  |
|  +-------------------------+---------------------------------------------------+  |
+-----------------------------------------------------------------------------------+
```

- **Auth & Session Layer**: `App.xaml.cs` mở `LoginWindow` trước khi vào `MainWindow`, lưu phiên đăng nhập tại `Services/UserSession.cs` (`TaiKhoanModel`), hỗ trợ đăng xuất quay lại màn hình đăng nhập để chuyển tài khoản, và tự động gán `NguoiTao` khi lập đăng ký tour.
- **Role-based Navigation**: `MainWindow.ApplyRolePermissions()` ẩn/hiện các mục menu dựa trên `VaiTro` (`Admin`, `DieuHanh`, `KeToan`, `KinhDoanh`, `HuongDanVien`) trong bảng `TAIKHOAN`.
- **View Caching & Smooth Transition**: `Dictionary<string, UserControl> _viewCache` giữ trạng thái các màn hình sau lần nạp đầu, kết hợp hiệu ứng Fade-in + Slide-up (`0.25s`, `CubicEase`).
- **Centralized Data & Validation Layer**: `Services/DatabaseService.cs` (Singleton, dùng `Microsoft.Data.SqlClient` kết nối `Server=.;Database=QL_TOUR_BAC_LIEU;Integrated Security=True;TrustServerCertificate=True;`) và `Helpers/ValidationHelper.cs` chuẩn hóa kiểm tra ngày tháng thêm mới/cập nhật.
- **Design Tokens Layer**: Tách biệt màu sắc, kiểu dáng, icon vector trong `Resources/Colors.xaml`, `Resources/Styles.xaml`, `Resources/VectorIcons.xaml` (WPF) và `Constants/UITheme.cs` (WinForms).

---

## 2. Cấu Trúc Thư Mục Toàn Dự Án

```
d:\BLU\QuanLyTourDuLich-test\
│
├── AGENTS.md                                  # Tài liệu kiến trúc & quy ước dự án
│
├── Database/                                  # CƠ SỞ DỮ LIỆU SQL SERVER
│   └── Database_BacLieuTour.sql               # Script tạo bảng, trigger nghiệp vụ, SP báo cáo & seed data
│
├── QuanLyTourDuLich_Nhom1/                    # SOLUTION 1: WINFORMS (.NET 8.0)
│   ├── QuanLyTourDuLich_Nhom1.sln
│   └── QuanLyTourDuLich_Nhom1/
│       ├── QuanLyTourDuLich_Nhom1.csproj
│       ├── Program.cs                         # Điểm khởi chạy (STAThread Main -> frmMain)
│       ├── App.config
│       ├── Constants/UITheme.cs               # Design Tokens WinForms
│       ├── Controls/
│       │   ├── ucDashboard.cs / .Designer.cs
│       │   ├── ucTourManagement.cs / .Designer.cs
│       │   └── ucGenericModule.cs / .Designer.cs
│       ├── Forms/
│       │   └── frmMain.cs / .Designer.cs / .resx
│       ├── Helpers/UIHelper.cs                # Tiện ích DataGridView, Button, Border Card
│       ├── Models/TourModel.cs
│       └── Properties/
│
└── TourManagerPro/                            # SOLUTION 2: WPF (.NET 8.0) — DỰ ÁN CHÍNH ĐANG PHÁT TRIỂN
    ├── TourManagerPro.sln
    ├── TourManagerPro.csproj                  # NuGet: Microsoft.Data.SqlClient (7.1.2)
    ├── App.xaml / App.xaml.cs                 # Quản lý vòng đời LoginWindow <-> MainWindow & Resource Merging
    ├── AssemblyInfo.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs   # Shell chính, Sidebar (250<->65), Footer Phương án 1, Modal Đổi mật khẩu
    │
    ├── Helpers/
    │   └── ValidationHelper.cs                # Kiểm tra ngày khởi hành/kết thúc/dịch vụ (Thêm mới vs Cập nhật)
    │
    ├── Models/
    │   ├── TaiKhoanModel.cs                   # POCO Tài khoản, Initials, VaiTroDisplay & màu Badge
    │   ├── TourModel.cs                       # POCO Tour, formatters & ComputeAutoStatus() đồng bộ trạng thái
    │   ├── BookingModels.cs                   # KhachHangModel & DangKyTourModel (công nợ, PTTT, trạng thái)
    │   ├── ServiceModels.cs                   # HuongDanVien, PhanCongHdv, KhachSan, DatPhongKs, NhaHang,
    │   │                                      # DatBanNh, DiaDiemThamQuan, TourDiaDiem, BaoCaoLoiNhuan,
    │   │                                      # BaoCaoTheoTourModel, ChiTietChiPhiDichVuItem, ServiceStatusHelper
    │   ├── KpiCardModel.cs                    # POCO Thẻ KPI Dashboard
    │   └── ServiceCoordinationModel.cs        # POCO Điều phối dịch vụ nhanh trên Dashboard
    │
    ├── Resources/
    │   ├── Colors.xaml                        # Bảng màu Slate Navy, Accent Teal/Sky, DropShadows
    │   ├── VectorIcons.xaml                   # Geometry Path Icons chuẩn vector
    │   └── Styles.xaml                        # Button, TextBox, ComboBox, DatePicker, DataGrid, KpiDetailTabStyle
    │
    ├── Services/
    │   ├── DatabaseService.cs                 # Singleton truy vấn/CRUD toàn bộ 17 bảng & SP SQL Server
    │   └── UserSession.cs                     # Lưu phiên tài khoản đăng nhập & ghi nhớ tên đăng nhập
    │
    └── Views/
        ├── LoginWindow.xaml / .cs             # Đăng nhập Split-card 2 cột, xem mật khẩu, CapsLock, Quick Demo
        ├── DashboardView.xaml / .cs           # Tổng quan 4 KPI, Top Tour & Điều phối dịch vụ
        ├── KpiDetailWindow.xaml / .cs         # Cửa sổ phân tích biểu đồ sóng 12 tháng khi click KPI Card
        ├── BookingTourView.xaml / .cs         # Đăng ký Tour (Khách cá nhân / Đoàn), cọc & công nợ
        ├── TourRegistrationView.xaml / .cs    # Quản lý chương trình Tour, đồng bộ trạng thái tự động
        ├── HuongDanVienView.xaml / .cs        # Phân công HDV (kèm trigger chống trùng lịch)
        ├── KhachSanView.xaml / .cs            # Đặt phòng Khách sạn (thêm/cập nhật/hủy & tính tiền phòng)
        ├── NhaHangView.xaml / .cs             # Đặt bàn Nhà hàng (thêm/cập nhật/hủy & tính suất ăn)
        ├── ThangCanhView.xaml / .cs           # 2 Sub-tabs: Điều phối Lộ trình Tour & Quản lý Thắng cảnh
        ├── BaoCaoView.xaml / .cs              # 2 Sub-tabs: Doanh thu/Chi phí/Lợi nhuận, Modal chi tiết, CSV BOM & In PDF
        └── GenericModuleView.xaml / .cs       # View khung dùng chung (tham khảo/mở rộng)
```

---

## 3. Cơ Sở Dữ Liệu SQL Server (`QL_TOUR_BAC_LIEU`)

Script gốc tại [Database/Database_BacLieuTour.sql](Database/Database_BacLieuTour.sql) gồm **17 bảng**, **2 Trigger nghiệp vụ** và **1 Stored Procedure báo cáo**:

- **Quản trị người dùng**: `TAIKHOAN` (các vai trò: `Admin`, `DieuHanh`, `KeToan`, `KinhDoanh`, `HuongDanVien`; seed data: `admin`, `dieuhanh`, `ketoan`, `kinhdoanh` đều có mật khẩu mẫu `123456`).
- **Tour & Đăng ký**: `TOUR`, `LICH_KHOI_HANH`, `KHACHHANG`, `DANGKY_TOUR`, `PHIEU_THU`.
- **Dịch vụ & Điều phối**: `HUONGDANVIEN`, `PHANCONG_HDV`, `KHACHSAN`, `DATPHONG_KS`, `NHAHANG`, `DATBAN_NH`, `DOITAC_XE`, `DATXE_TOUR`.
- **Điểm tham quan & Đánh giá**: `DIADIEM_THAMQUAN`, `TOUR_DIADIEM`, `DANHGIA_DICHVU`.
- **Triggers**:
  - `trg_KiemTraTrungLichHDV` (chống phân công trùng lịch dẫn đoàn của cùng 1 HDV).
  - `trg_CapNhatSoChoLichTour` (tự cập nhật số chỗ đã đặt trên `LICH_KHOI_HANH` và chặn vượt sức chứa).
- **Stored Procedure**:
  - `sp_BaoCaoDoanhThuVaLoiNhuanTour(@TuNgay DATE = NULL, @DenNgay DATE = NULL, @IncludeCancelled BIT = 0)`: tổng hợp doanh thu, thực thu (`TienCoc`), công nợ (`ConLai`), chi phí 5 hạng mục (loại trừ dịch vụ có trạng thái `Đã hủy`/`da_huy`), tổng chi phí và lợi nhuận gộp.

---

## 4. Hệ Thống Bảng Màu & Quy Ước Đặt Tên (Design Tokens & Naming)

### 4.1. Bảng màu giao diện chính
| Token Tên / XAML Key | Mã Màu Hex | Mục đích sử dụng |
| :--- | :--- | :--- |
| `PrimaryDark` / `PrimaryNavy` | `#0F172A` | Nền Sidebar chính, Header cấp cao, Text đậm |
| `SidebarCardBg` / `Slate800` | `#1E293B` | Header DataGrid/DataGridView, panel phụ Sidebar |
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

### 4.2. Quy ước đặt tên WPF & WinForms
- **Classes / Methods / Properties**: `PascalCase`; **Private fields**: `_camelCase`; **Local/Parameters**: `camelCase`.
- **WPF**: Window `[Name]Window`, View `[Name]View`, Tab `btnMenu[Name]`, Button `btn[Action]`, TextBox `txt[Name]`, PasswordBox `pwd[Name]`, ComboBox `cbo[Name]`, DatePicker `dp[Name]`, Label/TextBlock `lbl[Name]`, Panel/Border `pnl[Name]`, DataGrid `dgv[Name]`.
- **WinForms**: Form `frm[Name]`, UserControl `uc[Name]`, Button `btn[Action]`, TextBox `txt[Name]`, ComboBox `cbo[Name]`, DateTimePicker `dtp[Name]`, DataGridView `dgv[Name]`.

---

## 5. Danh Mục Màn Hình & Quy Tắc Nghiệp Vụ (`TourManagerPro`)

### 5.1. Đăng nhập (`LoginWindow`) & Shell Tài khoản (`MainWindow`)
- **Đăng nhập**: Split-card 2 cột, kiểm tra kết nối SQL Server trực tiếp, ẩn/hiện mật khẩu, cảnh báo Caps Lock, ghi nhớ tên đăng nhập, hiệu ứng rung khi nhập sai, và 4 nút điền nhanh tài khoản demo theo vai trò.
- **Footer Sidebar (Phương án 1)**: Hiển thị động Avatar viết tắt, Họ tên, Badge Vai trò và Email; thu gọn Sidebar xuống `65px` vẫn giữ gọn Avatar và icon Đăng xuất. Click thẻ tài khoản mở Modal xem hồ sơ & **Đổi mật khẩu**.
- **Phân quyền Menu theo `VaiTro`**:
  - `Admin`: Toàn bộ 8 màn hình.
  - `DieuHanh`: 7 màn hình điều hành (ẩn `BaoCaoView`).
  - `KinhDoanh`: Dashboard, Đăng ký Tour của Khách, Quản lý Tour, Di tích & Thắng cảnh.
  - `KeToan`: Dashboard, Đăng ký Tour (theo dõi cọc/công nợ), Khách sạn, Nhà hàng, Báo biểu & Doanh thu.
  - `HuongDanVien`: Dashboard, Phân công HDV, Di tích & Thắng cảnh.

### 5.2. Tổng quan Điều hành (`DashboardView` + `KpiDetailWindow`)
- Hiển thị 4 thẻ KPI (click mở `KpiDetailWindow` có biểu đồ sóng 12 tháng & xuất CSV), bảng Top Tour sắp khởi hành lấy từ `DatabaseService.GetAllTours()`, bảng điều phối dịch vụ và bản tin du lịch Bạc Liêu.

### 5.3. Đăng ký Tour của Khách (`BookingTourView`)
- Tiếp nhận đặt tour theo `Khách cá nhân` hoặc `Đoàn / Doanh nghiệp`; chọn Tour tự tính `TongTien` và `ConLai` theo số khách và tiền cọc.
- Phương thức thanh toán: `Tiền mặt` (mặc định), `Chuyển khoản`.
- Trạng thái thanh toán: `Đã đặt cọc`, `Đã thanh toán đủ`, `Đã hủy`.
- Tự động kiểm tra ngày qua `ValidationHelper.ValidateDateRange` (thêm mới không cho chọn ngày quá khứ; cập nhật giữ nguyên được ngày cũ của bản ghi để sửa trạng thái/thanh toán).

### 5.4. Quản lý các Tour Du lịch (`TourRegistrationView`)
- CRUD Tour Bạc Liêu kèm số chỗ tối đa (`1..120`), ngày khởi hành, ngày kết thúc, điểm đến nổi bật (`GhiChu`, trống mặc định `"không có"`).
- **Tự động đồng bộ trạng thái** qua `TourModel.ComputeAutoStatus()` & `DatabaseService.SyncTourStatus()`:
  - `0` khách → `Sẵn sàng nhận khách`; `> 0` khách → `Đang nhận khách`; đủ `SoCho` → `Đã đủ chỗ`.
  - Tới `NgayKhoiHanh <= Today` → `Đã ngưng nhận khách`; tới `NgayKetThuc <= Today` → `Đã hoàn thành`.
  - Giữ tùy chọn chỉnh tay `Đã ngưng nhận khách` (nằm ngay trên `Đã hủy`) và `Đã hủy` trong ComboBox.

### 5.5. Phân công Hướng dẫn viên (`HuongDanVienView`)
- Chọn HDV và Đoàn đăng ký tour, chọn vai trò (`Trưởng đoàn`, `Thuyết minh viên`), tính thù lao dự kiến theo số ngày dẫn đoàn.
- Bảo vệ trùng lịch công tác bằng Trigger SQL Server `trg_KiemTraTrungLichHDV`. Bảng danh sách hỗ trợ cuộn ngang đầy đủ (`1710px`) và tự cuộn về đầu khi mở.

### 5.6. Đặt phòng Khách sạn (`KhachSanView`) & Đặt bàn Nhà hàng (`NhaHangView`)
- Hỗ trợ đầy đủ Thêm / **Cập nhật** / Xóa / Làm mới; tính `TongChiPhi` tự động theo phòng/đêm (`KhachSanView`) hoặc số suất ăn (`NhaHangView`).
- ComboBox trạng thái chuẩn tiếng Việt có dấu: `Đã xác nhận` và `Đã hủy`, hiển thị bằng badge màu trên DataGrid và kiểm tra ngày qua `ValidationHelper`.

### 5.7. Di tích, Thắng cảnh & Lộ trình Tour (`ThangCanhView`)
Tổ chức thành **2 Sub-tab** dùng `KpiDetailTabStyle`:
- **Tab 1 — Điều phối Lộ trình Tour (`TOUR_DIADIEM`)**:
  - Tự động tăng `ThuTuThamQuan` (`MAX(ThuTuThamQuan) + 1`) khi mở form, khi đổi `cboTour`, hoặc ngay sau khi lưu thêm điểm vào Tour (`DatabaseService.GetNextThuTuThamQuan`).
  - Kiểm tra và báo lỗi (UI + SQL Server trong `AddTourDiaDiem`) nếu trùng `ThuTuThamQuan` giữa 2 địa điểm khác nhau trong cùng một Tour.
- **Tab 2 — Quản lý Thắng cảnh & Di tích (`DIADIEM_THAMQUAN`)**:
  - CRUD danh mục điểm tham quan Bạc Liêu; tự sinh mã `DDxxx`; tên thắng cảnh yêu cầu **tối thiểu 10 ký tự**; không bắt buộc địa chỉ trên UI (CSDL gán mặc định `"Tỉnh Bạc Liêu"`); mô tả trống mặc định `"không có"`.

### 5.8. Báo biểu Doanh thu & Phân tích Lợi nhuận (`BaoCaoView`)
- **Bộ lọc đa chiều**: 5 nút chọn nhanh kỳ thời gian (`Hôm nay`, `Tháng này`, `Quý này`, `Năm nay`, `Tất cả`), `Từ ngày - Đến ngày`, `Phân loại Tour`, `Hiệu quả / Công nợ`, tìm kiếm nhanh và checkbox `Bao gồm đoàn đã hủy`.
- **4 KPI**: Doanh thu hợp đồng, Đã thu & Công nợ còn phải thu, Chi phí vận hành (% doanh thu) và Lợi nhuận gộp (tự đổi màu đỏ `#DC2626` khi âm).
- **2 Sub-tab**:
  - *Tab 1*: 5 thanh tỷ trọng cơ cấu chi phí (Khách sạn, Nhà hàng, Xe, HDV, Vé thắng cảnh) + Bảng chi tiết 19 cột theo đoàn + Footer tổng cộng + **Double-click mở Modal bảng kê chi tiết dịch vụ (`GetChiTietChiPhiDoan`)**.
  - *Tab 2*: Bảng tổng hợp hiệu quả theo Chương trình Tour (`BaoCaoTheoTourModel`, gồm `Tỷ trọng doanh thu` và `Tỷ suất lợi nhuận`).
- **Xuất báo cáo**: Xuất CSV chuẩn **UTF-8 BOM** kèm dòng `TỔNG CỘNG` qua `SaveFileDialog`, và **In / Xuất PDF** bằng `FlowDocument` + `PrintDialog`.

---

## 6. Hướng Dẫn Dành Cho AI Agents & Lập Trình Viên

1. **Quy ước dữ liệu & Validation chung**:
   - Mọi trường ghi chú/mô tả không bắt buộc khi để trống phải chuẩn hóa thành `"không có"` trước khi lưu/hiển thị.
   - Mọi kiểm tra ngày ở form Thêm/Sửa đều dùng `Helpers/ValidationHelper.cs` (cho phép giữ nguyên ngày cũ khi cập nhật bản ghi quá khứ).
   - Mọi số liệu báo cáo phải tôn trọng cờ loại trừ trạng thái `Đã hủy` / `da_huy` trên `DANGKY_TOUR`, `DATPHONG_KS`, `DATBAN_NH`, `DATXE_TOUR`.
2. **Mở rộng màn hình / Model**:
   - Đăng ký View mới vào `MainWindow.NavigateTo` và cập nhật ma trận phân quyền trong `MainWindow.ApplyRolePermissions()`.
   - Không hardcode màu cục bộ — tái sử dụng Resource từ `Resources/Colors.xaml` và `Resources/Styles.xaml`.
3. **Biên dịch kiểm tra**:
   - WinForms: `dotnet build QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1.csproj`
   - WPF: `dotnet build TourManagerPro/TourManagerPro.csproj`
   - Chú ý đóng tiến trình `TourManagerPro.exe` đang chạy (nếu có) trước khi chạy `dotnet build` để tránh lỗi lock file `.exe`/`.dll`.
