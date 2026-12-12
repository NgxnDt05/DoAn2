# TỔNG QUAN KIẾN TRÚC & HƯỚNG DẪN DỰ ÁN (AGENTS.MD)

Tài liệu này cung cấp toàn cảnh kiến trúc kỹ thuật, quy ước thiết kế, hệ thống bảng màu (Design Tokens), quy ước đặt tên mã nguồn, cấu trúc thư mục, sơ đồ cơ sở dữ liệu, danh mục màn hình và các quy tắc nghiệp vụ hiện hành của ứng dụng **Hệ Thống Quản Lý & Điều Hành Tour Du Lịch Bạc Liêu (Tour Manager Pro / Bạc Liêu Travel)**.

---

## 1. Tổng Quan Kiến Trúc Dự Án (`TourManagerPro`)

Ứng dụng được xây dựng trên nền tảng **WPF (.NET 8.0 — `net8.0-windows`, High DPI, GPU Rendered)** kết nối trực tiếp cơ sở dữ liệu **Microsoft SQL Server (`QL_TOUR_BAC_LIEU`)** theo mô hình **Session Gate (`LoginWindow`) + Single-Window Shell (`MainWindow`) & Dynamic UserControl Navigation**:

```
[ App.xaml.cs (ShutdownMode.OnExplicitShutdown) ]
       │
       ├──► LoginWindow (Poster Điện Gió Bạc Liêu + Logo mới + Xác thực TAIKHOAN -> UserSession)
       │         ▲ (Khi Đăng xuất -> đóng MainWindow & quay lại LoginWindow)
       ▼         │
+-----------------------------------------------------------------------------------+
|  MAIN SHELL (MainWindow) — Phân quyền 8 Menu theo VaiTro                          |
|  +-------------------------+---------------------------------------------------+  |
|  | SIDEBAR (250px <-> 65px)| TOP HEADER BAR (Title, Breadcrumb, Global Search) |  |
|  | - Brand / Logo mới      +---------------------------------------------------+  |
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
|  | - User Profile Card     | (Click -> Modal Hồ sơ & Đổi mật khẩu SHA-256)     |  |
|  |   (Avatar, Tên, Role)   |                                                   |  |
|  | - Nút Đăng xuất         |                                                   |  |
|  +-------------------------+---------------------------------------------------+  |
+-----------------------------------------------------------------------------------+
```

- **Auth & Session Layer**: `App.xaml.cs` mở `LoginWindow` trước khi vào `MainWindow`, lưu phiên tại `Services/UserSession.cs` (`TaiKhoanModel`), hỗ trợ đăng xuất chuyển tài khoản, tự động gán `NguoiTao` khi lập phiếu đăng ký tour.
- **Role-based Navigation & Global Search**: `MainWindow.ApplyRolePermissions()` ẩn/hiện 8 mục menu theo `VaiTro` (`Admin`, `DieuHanh`, `KeToan`, `KinhDoanh`, `HuongDanVien`); thanh tìm kiếm nhanh `txtGlobalSearch` trên Top Header gợi ý tức thời xuyên qua 6 phân hệ theo đúng quyền hiện hành và điều hướng thẳng khi chọn.
- **View Caching & Live Refresh**: `Dictionary<string, UserControl> _viewCache` giữ trạng thái màn hình kết hợp hiệu ứng Fade-in + Slide-up (`0.25s`, `CubicEase`), đồng thời các màn hình nghiệp vụ tự nạp lại dữ liệu mới khi chuyển tab (`IsVisibleChanged`).
- **Centralized Data, Auto-Sync & Validation Layer**:
  - `Services/DatabaseService.cs` (Singleton, dùng `Microsoft.Data.SqlClient 7.1.2` kết nối `Server=.;Database=QL_TOUR_BAC_LIEU;Integrated Security=True;TrustServerCertificate=True;`).
  - `Services/DatabaseService.SqlScriptSync.cs` tự động đồng bộ toàn bộ 18 bảng dữ liệu thực tế từ SQL Server ra file `Database/Database_BacLieuTour.sql` sau mỗi thao tác thêm/sửa/xóa (giữ nguyên phần DDL, ghi atomically qua file `.tmp`).
  - `Helpers/ValidationHelper.cs` chuẩn hóa kiểm tra Email, Số điện thoại đúng 10 chữ số, và kiểm tra khoảng ngày theo ngữ cảnh Thêm mới / Cập nhật.
- **Design Tokens & Branding Assets**: Tách biệt màu sắc, kiểu dáng, icon vector trong `Resources/` và bộ nhận diện hình ảnh (poster Bạc Liêu, logo PNG trong suốt & ICO ứng dụng) trong `Assets/`.

---

## 2. Cấu Trúc Thư Mục Toàn Dự Án

```
d:\BLU\QuanLyTourDuLich-test\
│
├── AGENTS.md                                  # Tài liệu kiến trúc & quy ước dự án
│
├── Database/                                  # CƠ SỞ DỮ LIỆU SQL SERVER
│   └── Database_BacLieuTour.sql               # Script 18 bảng, 2 Trigger, 1 SP & dữ liệu tự đồng bộ
│
└── TourManagerPro/                            # SOLUTION CHÍNH: WPF (.NET 8.0)
    ├── TourManagerPro.sln
    ├── TourManagerPro.csproj                  # NuGet: Microsoft.Data.SqlClient (7.1.2) + Embedded Assets/Icon
    ├── App.xaml / App.xaml.cs                 # Quản lý vòng đời LoginWindow <-> MainWindow & Resource Merging
    ├── AssemblyInfo.cs
    ├── MainWindow.xaml / MainWindow.xaml.cs   # Shell 8 menu, Sidebar (250<->65), Global Search, Footer & Modal Đổi MK
    │
    ├── Assets/
    │   ├── app_logo.png                       # Logo Bạc Liêu trong suốt (256x256) cho Login & Sidebar
    │   ├── app_logo.ico                       # Icon ứng dụng & thanh Taskbar Windows
    │   └── login_baclieu_poster.jpg           # Poster hoàng hôn Cánh đồng Điện Gió Bạc Liêu (LoginWindow)
    │
    ├── Helpers/
    │   └── ValidationHelper.cs                # Kiểm tra Email, SĐT (10 số) & khoảng ngày (Thêm mới vs Cập nhật)
    │
    ├── Models/
    │   ├── TaiKhoanModel.cs                   # POCO Tài khoản, Initials (2 từ cuối tên Việt), VaiTroDisplay & màu Badge
    │   ├── TourModel.cs                       # POCO Tour, TienDoChoDisplay, TyLeLapDay & ComputeAutoStatus()
    │   ├── BookingModels.cs                   # KhachHangModel & DangKyTourModel (5 loại xe, tự gợi ý & tính chi phí xe)
    │   ├── ServiceModels.cs                   # HuongDanVien, PhanCongHdv, KhachSan, LoaiPhongKs, DatPhongKs,
    │   │                                      # NhaHang, DatBanNh, DiaDiemThamQuan, TourDiaDiem, BaoCaoLoiNhuan,
    │   │                                      # BaoCaoTheoTourModel, ChiTietChiPhiDichVuItem, ServiceStatusHelper
    │   ├── KpiCardModel.cs                    # POCO Thẻ KPI Dashboard
    │   └── ServiceCoordinationModel.cs        # POCO Điều phối dịch vụ thật (HDV, Phương tiện, KS, NH) trên Dashboard
    │
    ├── Resources/
    │   ├── Colors.xaml                        # Bảng màu Slate Navy, Accent Teal/Sky, DropShadows
    │   ├── VectorIcons.xaml                   # Geometry Path Icons chuẩn vector
    │   └── Styles.xaml                        # Button, TextBox, ComboBox, DatePicker, DataGrid, KpiDetailTabStyle
    │
    ├── Services/
    │   ├── DatabaseService.cs                 # Singleton CRUD toàn bộ nghiệp vụ, Transaction & Stored Procedure
    │   ├── DatabaseService.SqlScriptSync.cs   # Tự động đồng bộ 18 bảng SQL Server -> Database_BacLieuTour.sql
    │   └── UserSession.cs                     # Lưu phiên tài khoản đăng nhập & ghi nhớ tên đăng nhập
    │
    └── Views/
        ├── LoginWindow.xaml / .cs             # Đăng nhập Split-card: Poster Bạc Liêu + Logo góc trên trái + Quick Demo
        ├── DashboardView.xaml / .cs           # Tổng quan 100% SQL thật: 4 KPI, 3 Cảnh báo điều hành & 2 Bảng thật
        ├── KpiDetailWindow.xaml / .cs         # Cửa sổ phân tích 100% SQL thật + Biểu đồ đường sóng LINE chuẩn tọa độ
        ├── BookingTourView.xaml / .cs         # Đăng ký Tour (Cá nhân/Đoàn), Phương tiện + Chi phí xe, Cọc 30%/100%
        ├── TourRegistrationView.xaml / .cs    # Quản lý chương trình Tour, đồng bộ trạng thái tự động
        ├── HuongDanVienView.xaml / .cs        # Phân công HDV (Trigger chống trùng lịch)
        ├── KhachSanView.xaml / .cs            # Đặt phòng KS/Resort với danh sách hạng phòng & giá động (LOAIPHONG_KS)
        ├── NhaHangView.xaml / .cs             # Đặt bàn Nhà hàng (9 nhà hàng Bạc Liêu, trạng thái Xác nhận/Đã hủy)
        ├── ThangCanhView.xaml / .cs           # 2 Sub-tabs: Lộ trình Tour (tự tăng thứ tự) & Danh mục Thắng cảnh (12 điểm)
        ├── BaoCaoView.xaml / .cs              # 2 Sub-tabs: 5 chi phí, lọc Tour hoàn thành, Modal chi tiết, CSV & In PDF
        └── GenericModuleView.xaml / .cs       # View khung dùng chung (tham khảo/mở rộng)
```

---

## 3. Cơ Sở Dữ Liệu SQL Server (`QL_TOUR_BAC_LIEU`)

Script gốc tại [Database/Database_BacLieuTour.sql](Database/Database_BacLieuTour.sql) gồm **18 bảng**, **2 Trigger nghiệp vụ** và **1 Stored Procedure báo cáo**:

- **Quản trị người dùng**: `TAIKHOAN` (vai trò: `Admin`, `DieuHanh`, `KeToan`, `KinhDoanh`, `HuongDanVien`; tài khoản mẫu: `admin`, `dieuhanh`, `ketoan`, `kinhdoanh` — mật khẩu `123456`).
- **Tour & Đăng ký**: `TOUR` (4 tour chuẩn), `LICH_KHOI_HANH`, `KHACHHANG`, `DANGKY_TOUR` (bổ sung `LoaiPhuongTien`, `ChiPhiPhuongTien`, ràng buộc `CK_TienCoc_ToiThieu >= 30%`, `ConLai` computed), `PHIEU_THU`.
- **Dịch vụ & Đối tác lưu trú / ẩm thực**:
  - `HUONGDANVIEN` (4 HDV), `PHANCONG_HDV`.
  - `KHACHSAN` (**11 khách sạn/resort Bạc Liêu**), **`LOAIPHONG_KS`** (**52 hạng phòng & đơn giá/đêm riêng theo từng khách sạn/resort**), `DATPHONG_KS`.
  - `NHAHANG` (**9 nhà hàng du lịch**), `DATBAN_NH`.
  - `DOITAC_XE`, `DATXE_TOUR` (lưu giữ cấu trúc lược đồ tham chiếu; nghiệp vụ vận chuyển hiện gộp gọn trực tiếp trong `DANGKY_TOUR`).
- **Điểm tham quan & Đánh giá**: `DIADIEM_THAMQUAN` (**12 di tích/thắng cảnh chuẩn Bạc Liêu**), `TOUR_DIADIEM`, `DANHGIA_DICHVU`.
- **Triggers**:
  - `trg_KiemTraTrungLichHDV`: Chống phân công trùng khoảng thời gian dẫn đoàn của cùng 1 HDV.
  - `trg_CapNhatSoChoLichTour`: Tự cập nhật số chỗ đã đặt trên `LICH_KHOI_HANH` (loại trừ đoàn `Đã hủy`/`da_huy`) và chặn vượt sức chứa.
- **Stored Procedure**:
  - `sp_BaoCaoDoanhThuVaLoiNhuanTour(@TuNgay DATE = NULL, @DenNgay DATE = NULL, @IncludeCancelled BIT = 0)`: Trả doanh thu, thực thu (`TienCoc`), công nợ (`ConLai`), `TrangThaiTour`, 5 hạng mục chi phí (`ChiPhiKhachSan`, `ChiPhiNhaHang`, `ChiPhiHDV`, `ChiPhiXe` từ `DANGKY_TOUR.ChiPhiPhuongTien`, `ChiPhiVeThamQuan = SUM(GiaVe) * SoLuongKhach`), loại trừ dịch vụ `Đã hủy`/`da_huy`, tổng chi phí và lợi nhuận gộp.

---

## 4. Hệ Thống Bảng Màu & Quy Ước Đặt Tên (Design Tokens & Naming)

### 4.1. Bảng màu giao diện chính
| XAML Resource Key | Mã Màu Hex | Mục đích sử dụng |
| :--- | :--- | :--- |
| `PrimaryDark` / `PrimaryNavy` | `#0F172A` | Nền Sidebar chính, Header cấp cao, Text đậm |
| `SidebarCardBg` / `Slate800` | `#1E293B` | Header DataGrid, panel phụ Sidebar |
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
- **Đăng nhập**: Split-card 2 cột; nửa trái hiển thị trọn vẹn poster hoàng hôn Cánh đồng Điện Gió Bạc Liêu + logo tròn mới ở góc trên trái; nửa phải chứa pill trạng thái SQL Server, form đăng nhập (ẩn/hiện mật khẩu, cảnh báo Caps Lock, ghi nhớ username, rung khi sai) và 4 nút điền nhanh tài khoản phân quyền.
- **Footer Sidebar (Phương án 1)**: Hiển thị động Avatar viết tắt (2 từ cuối tên Việt), Họ tên, Badge Vai trò và Email; thu gọn Sidebar xuống `65px` vẫn giữ gọn Avatar và icon Đăng xuất. Click thẻ tài khoản mở Modal xem hồ sơ & **Đổi mật khẩu (băm SHA-256)**.
- **Thanh tìm kiếm nhanh (`txtGlobalSearch`)**: Gõ từ khóa mở Popup gợi ý tức thời từ SQL Server qua các phân hệ được phép truy cập và điều hướng nhanh bằng click hoặc `Enter`.
- **Phân quyền 8 Menu theo `VaiTro`**:
  - `Admin`: Toàn bộ 8 màn hình.
  - `DieuHanh`: 7 màn hình điều hành (ẩn `BaoCaoView`).
  - `KinhDoanh`: Dashboard, Đăng ký Tour của Khách, Quản lý Tour, Di tích & Thắng cảnh.
  - `KeToan`: Dashboard, Đăng ký Tour (cọc/công nợ), Khách sạn, Nhà hàng, Báo biểu & Doanh thu.
  - `HuongDanVien`: Dashboard, Phân công HDV, Di tích & Thắng cảnh.

### 5.2. Tổng quan Điều hành (`DashboardView` + `KpiDetailWindow`)
- **4 Thẻ KPI (100% SQL Server thật)**: Tổng số Tour (đang mở / đủ chỗ), Lượng du khách + `% Công suất lấp đầy` thật, Doanh thu hợp đồng + Đã thu / Còn phải thu, Đội ngũ HDV (sẵn sàng / đang dẫn) + tổng lượt phân công.
- **Dải Cảnh báo Điều hành (3 thẻ)**: (1) Rà soát đoàn đang hoạt động thiếu dịch vụ (HDV, Khách sạn, Nhà hàng), (2) Công nợ chưa quyết toán (`ConLai > 0`), (3) Cảnh báo đoàn lỗ vốn (`LoiNhuanGop < 0`).
- **2 Bảng dữ liệu thật**: Bảng trái ưu tiên Tour đang mở lên đầu kèm cột `Đã Đặt / Chỗ` (thanh `ProgressBar`) & badge trạng thái động; bảng phải tổng hợp điều phối mới nhất từ **HDV, Phương tiện đoàn, Khách sạn và Nhà hàng**.
- **Cửa sổ `KpiDetailWindow` (100% SQL Server thật)**: Click vào bất kỳ thẻ KPI nào để mở phân tích chuyên sâu 4 tab + chọn năm + **biểu đồ đường sóng LINE** co giãn chuẩn tọa độ trên `Canvas` (trục Y chia mốc tròn đẹp, 12 cột mốc tháng căn chính xác đường gióng & nhãn, đường trung bình năm thực tế, nhãn giá trị trực tiếp trên điểm, Tooltip đa dòng, click mốc cập nhật dải chi tiết bên dưới) + xuất CSV UTF-8 BOM.

### 5.3. Đăng ký Tour của Khách (`BookingTourView`)
- Phân loại `Khách cá nhân` (tự động khóa & làm xám ô `Tên Đoàn / Doanh Nghiệp`) hoặc `Đoàn / Doanh nghiệp`.
- **Tích hợp Loại phương tiện & Chi phí xe (Hướng B)**:
  - 5 loại xe tự gợi ý theo `Số lượng khách` (`1–4`: 4–5 chỗ `1.2tr/ngày`; `5–6`: 7 chỗ `1.5tr/ngày`; `7–15`: 16 chỗ `2.2tr/ngày`; `16–34`: 29–35 chỗ `3.5tr/ngày`; `≥35`: 45–47 chỗ `4.5tr/ngày`).
  - Tự tính `ChiPhiPhuongTien = Đơn giá xe × Số ngày Tour` (cho phép điều chỉnh thủ công `>= 0`).
- Tự tính `TongTien`, tự điền `TienCoc = 30%` tổng tiền (hoặc `100%` khi chọn `Đã thanh toán đủ`), tự tính `ConLai`.
- Ràng buộc chặt: SĐT bắt buộc đúng 10 chữ số (chặn nhập/dán chữ & ký tự đặc biệt), kiểm tra Email chuẩn, kiểm tra ngày qua `ValidationHelper`, chặn vượt sức chứa & Tour đã đóng/đủ chỗ (`ValidateTourCapacityForBooking`), lưu Transaction (`KHACHHANG` + `DANGKY_TOUR`) và xóa giao dịch dây chuyền (`DeleteDangKyTour` xóa kèm dịch vụ con + dọn khách mồ côi + đồng bộ lại trạng thái Tour).

### 5.4. Quản lý các Tour Du lịch (`TourRegistrationView`)
- CRUD Tour Bạc Liêu (`1..120` chỗ, `GhiChu` trống mặc định `"không có"`).
- **Tự động đồng bộ trạng thái** (`TourModel.ComputeAutoStatus()` & `DatabaseService.SyncTourStatus()`):
  - `0` khách → `Sẵn sàng nhận khách`; `> 0` khách → `Đang nhận khách`; đủ `SoCho` → `Đã đủ chỗ`.
  - `NgayKhoiHanh <= Today` → `Đã ngưng nhận khách`; `NgayKetThuc <= Today` → `Đã hoàn thành`.
  - Hỗ trợ chỉnh tay `Đã ngưng nhận khách` (ngay trên `Đã hủy`) và `Đã hủy`. Chặn xóa Tour đang có phiếu đăng ký.

### 5.5. Phân công Hướng dẫn viên (`HuongDanVienView`)
- Chọn HDV & Đoàn đăng ký tour (tự làm mới khi chuyển tab), chọn vai trò (`Trưởng đoàn`, `Thuyết minh viên`), tính thù lao dự kiến. Chống trùng lịch bằng Trigger `trg_KiemTraTrungLichHDV`.

### 5.6. Đặt phòng Khách sạn / Resort (`KhachSanView`) & Đặt bàn Nhà hàng (`NhaHangView`)
- **`KhachSanView`**: Nạp **11 khách sạn/resort** kèm **52 hạng phòng & đơn giá riêng** từ bảng `LOAIPHONG_KS`; đổi khách sạn tự động thay đổi danh sách loại phòng và điền đúng giá/đêm (cho phép chỉnh tay đơn giá khi áp dụng giá ưu đãi/thỏa thuận), tự tính `Số đêm` theo ngày nhận/trả và `TongChiPhi`.
- **`NhaHangView`**: Nạp **9 nhà hàng du lịch Bạc Liêu**, tự tính `TongChiPhi = Số suất ăn × Đơn giá suất`.
- Cả hai hỗ trợ Thêm / Cập nhật / Xóa / Làm mới, trạng thái chuẩn tiếng Việt (`Đã xác nhận`, `Đã hủy`) với badge màu và kiểm tra ngày qua `ValidationHelper`.

### 5.7. Di tích, Thắng cảnh & Lộ trình Tour (`ThangCanhView`)
- **Tab 1 — Điều phối Lộ trình Tour (`TOUR_DIADIEM`)**: Tự động tăng `ThuTuThamQuan` (`MAX + 1`), chặn trùng thứ tự giữa 2 địa điểm khác nhau trên cùng 1 Tour.
- **Tab 2 — Quản lý Thắng cảnh & Di tích (`DIADIEM_THAMQUAN`)**: 12 điểm tham quan chuẩn Bạc Liêu (đã cập nhật giá vé Nhà Công Tử `45.000 đ`, Vườn Chim `30.000 đ` và thêm Vườn Nhãn Cổ, Quảng Trường Hùng Vương, Tháp Cổ Vĩnh Hưng, KDL Nhà Mát); tự sinh mã `DDxxx`, tên yêu cầu tối thiểu 10 ký tự, địa chỉ mặc định `"Tỉnh Bạc Liêu"`, mô tả trống mặc định `"không có"`.

### 5.8. Báo biểu Doanh thu & Phân tích Lợi nhuận (`BaoCaoView`)
- **Bộ lọc đa chiều**: 5 nút chọn nhanh kỳ thời gian (`Hôm nay`, `Tháng này`, `Quý này`, `Năm nay`, `Tất cả`), `Từ ngày - Đến ngày`, `Phân loại Tour`, `Hiệu quả / Công nợ`, tìm kiếm nhanh, checkbox `Bao gồm đoàn 'Đã hủy'` và checkbox **`Chỉ thống kê Tour 'Đã hoàn thành'`**.
- **4 KPI + 2 Sub-tab**:
  - *Tab 1*: 5 thanh tỷ trọng cơ cấu chi phí (Khách sạn, Nhà hàng, Vận chuyển xe từ `DANGKY_TOUR.ChiPhiPhuongTien`, HDV, Vé thắng cảnh = `SUM(GiaVe) × SoLuongKhach`) + Bảng chi tiết theo đoàn + **Double-click mở Modal bảng kê chi tiết 5 nhóm dịch vụ (`GetChiTietChiPhiDoan`)**.
  - *Tab 2*: Bảng tổng hợp hiệu quả theo Chương trình Tour (`Tỷ trọng doanh thu`, `Tỷ suất lợi nhuận`).
- **Xuất báo cáo**: CSV chuẩn **UTF-8 BOM** kèm dòng `TỔNG CỘNG`, và **In / Xuất PDF** bằng `FlowDocument` + `PrintDialog`.

---

## 6. Hướng Dẫn Dành Cho AI Agents & Lập Trình Viên

1. **Quy ước dữ liệu & Validation chung**:
   - Mọi trường ghi chú/mô tả không bắt buộc khi để trống phải chuẩn hóa thành `"không có"`.
   - Mọi kiểm tra Email, SĐT (10 chữ số) và khoảng ngày ở form Thêm/Sửa đều dùng `Helpers/ValidationHelper.cs`.
   - Mọi số liệu báo cáo & Dashboard phải tôn trọng loại trừ trạng thái `Đã hủy` / `da_huy` trên `DANGKY_TOUR`, `DATPHONG_KS`, `DATBAN_NH`.
   - Mọi thay đổi schema bảng mới đều phải cập nhật đồng bộ tại `Database/Database_BacLieuTour.sql` và danh sách `ScriptTables` trong `Services/DatabaseService.SqlScriptSync.cs`.
2. **Mở rộng màn hình / Model**:
   - Đăng ký View mới vào `MainWindow.NavigateTo` và cập nhật ma trận phân quyền trong `MainWindow.ApplyRolePermissions()`.
   - Tái sử dụng Design Tokens từ `Resources/Colors.xaml`, `Resources/Styles.xaml` và `Resources/VectorIcons.xaml`.
3. **Biên dịch & Kiểm chứng**:
   - Đóng tiến trình `TourManagerPro.exe` trước khi build để tránh lỗi lock file:
     `Get-Process TourManagerPro -ErrorAction SilentlyContinue | Stop-Process -Force; dotnet build TourManagerPro\TourManagerPro.csproj`
   - Trạng thái QA gần nhất (12/12/2026): **48/48 E2E Test Cases PASS (100%)**, build **0 Warning(s), 0 Error(s)**.
