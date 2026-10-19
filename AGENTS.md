# TỔNG QUAN KIẾN TRÚC & HƯỚNG DẪN DỰ ÁN (AGENTS.MD)

Tài liệu này cung cấp toàn cảnh kiến trúc kỹ thuật, quy ước thiết kế, hệ thống bảng màu (Design Tokens), quy ước đặt tên mã nguồn, cấu trúc thư mục và danh mục các màn hình thuộc hệ sinh thái ứng dụng **Hệ Thống Quản Lý & Điều Hành Tour Du Lịch Bạc Liêu (Tour Manager Pro / Bạc Liêu Tourism)**.

---

## 1. Tổng Quan Hệ Sinh Thái & Kiến Trúc Dự Án

Hệ sinh thái hiện tại bao gồm **02 dự án song hành** được phát triển trên nền tảng **.NET 8.0 (Windows Desktop)**:

| Tiêu chí | Dự án 1: Windows Forms (`QuanLyTourDuLich_Nhom1`) | Dự án 2: WPF (`TourManagerPro`) |
| :--- | :--- | :--- |
| **Công nghệ** | Windows Forms (.NET 8.0 SDK) | Windows Presentation Foundation (.NET 8.0 SDK) |
| **Namespace chính** | `QuanLyTourDuLich_BacLieu` | `TourManagerPro` |
| **Mục đích** | Bản triển khai WinForms hiện đại hóa giao diện chuẩn phẳng | Bản triển khai WPF cao cấp (Animation 60fps, Vector Icons, XAML) |
| **Solution File** | `QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1.sln` | `TourManagerPro/TourManagerPro.sln` |
| **Target Runtime** | `net8.0-windows` (DPI Aware) | `net8.0-windows` (High DPI, GPU Rendered) |

### Mô Hình Kiến Trúc Ứng Dụng (Architecture Pattern)

Cả hai dự án đều tuân theo mô hình **Single-Window Host & Dynamic Component Navigation**:

```
+-----------------------------------------------------------------------------------+
|  MAIN SHELL (frmMain / MainWindow)                                               |
|  +---------------------+-------------------------------------------------------+  |
|  | SIDEBAR NAVIGATION  | TOP HEADER BAR (Screen Title, Breadcrumb, Search, User)|  |
|  | - Brand / Logo      +-------------------------------------------------------+  |
|  | - Menu Tab Items    | DYNAMIC CONTENT WORKSPACE                             |  |
|  |   * Dashboard       | (Nạp động qua View Cache / UserControl Factory)       |  |
|  |   * Tour & Khách    |                                                       |  |
|  |   * Hướng Dẫn Viên  |   [ ucDashboard / DashboardView ]                     |  |
|  |   * Khách Sạn       |   [ ucTourManagement / TourRegistrationView ]         |  |
|  |   * Nhà Hàng        |   [ ucGenericModule / GenericModuleView ]             |  |
|  |   * Thắng Cảnh      |                                                       |  |
|  |   * Báo Cáo         |                                                       |  |
|  | - User Profile      |                                                       |  |
|  | - Đăng Xuất         |                                                       |  |
|  +---------------------+-------------------------------------------------------+  |
+-----------------------------------------------------------------------------------+
```

- **Shell Container Pattern**: `frmMain` (WinForms) hoặc `MainWindow` (WPF) đóng vai trò khung điều phối ứng dụng chính, chia thành 2 phần: **Sidebar bên trái** và **Khu vực nội dung bên phải**.
- **Dynamic UserControl Navigation**: Chuyển đổi màn hình không mở thêm cửa sổ con mà tráo đổi (swap) UserControl trong vùng hiển thị nội dung (`pnlContentArea` / `ucMainContentPresenter`).
- **View Caching Mechanism**: Áp dụng `Dictionary<string, UserControl> _viewCache` để lưu cache các View sau lần nạp đầu tiên, giúp chuyển trang tức thì, giữ nguyên trạng thái dữ liệu và giải phóng áp lực tạo lại instance.
- **Design Tokens Layer**: Tách biệt toàn bộ mã màu, font chữ và kiểu nút ra hằng số (`Constants/UITheme.cs` trong WinForms) và XAML Resource Dictionary (`Resources/Colors.xaml`, `Resources/Styles.xaml`, `Resources/VectorIcons.xaml` trong WPF).
- **Separation of Concerns (SoC)**: Mô hình thực thể POCO (`Models`) tách biệt với giao diện; tầng Helper xử lý định dạng hiển thị, phân trang, vẽ bo viền thẻ.

---

## 2. Cấu Trúc Thư Mục Toàn Dự Án

```
d:\BLU\New folder\
│
├── AGENTS.md                                  # Tài liệu tóm tắt kiến trúc cho AI Agents & Devs
│
├── QuanLyTourDuLich_Nhom1/                    # SOLUTION 1: WINFORMS (.NET 8.0)
│   ├── QuanLyTourDuLich_Nhom1.sln             # Visual Studio Solution
│   └── QuanLyTourDuLich_Nhom1/
│       ├── QuanLyTourDuLich_Nhom1.csproj      # File cấu hình Project C# WinForms
│       ├── Program.cs                         # Điểm khởi chạy (STAThread Main -> frmMain)
│       ├── App.config
│       │
│       ├── Constants/
│       │   └── UITheme.cs                     # Bảng màu Design Tokens, Phông chữ chuẩn
│       │
│       ├── Controls/
│       │   ├── ucDashboard.cs                 # UserControl: Tổng quan KPI, Top Tour, Sự kiện
│       │   ├── ucDashboard.Designer.cs
│       │   ├── ucTourManagement.cs            # UserControl: Quản lý Tour, CRUD & Tìm kiếm
│       │   ├── ucTourManagement.Designer.cs
│       │   ├── ucGenericModule.cs             # UserControl: Mẫu chung cho HDV, KS, Nhà Hàng, Thắng Cảnh, Báo Cáo
│       │   └── ucGenericModule.Designer.cs
│       │
│       ├── Forms/
│       │   ├── frmMain.cs                     # Form chủ (Sidebar Menu + Host UserControl)
│       │   ├── frmMain.Designer.cs
│       │   └── frmMain.resx
│       │
│       ├── Helpers/
│       │   └── UIHelper.cs                    # Tiện ích tạo kiểu DataGridView, Button, Border Card
│       │
│       ├── Models/
│       │   └── TourModel.cs                   # Lớp đối tượng lưu trữ thông tin Tour Du Lịch
│       │
│       └── Properties/
│           ├── AssemblyInfo.cs
│           ├── Resources.resx / Resources.Designer.cs
│           └── Settings.settings / Settings.Designer.cs
│
└── TourManagerPro/                            # SOLUTION 2: WPF (.NET 8.0)
    ├── TourManagerPro.sln                     # Visual Studio Solution
    ├── TourManagerPro.csproj                  # File cấu hình Project WPF
    ├── App.xaml                               # Resource Merging & Khởi động MainWindow
    ├── App.xaml.cs
    ├── AssemblyInfo.cs
    ├── MainWindow.xaml                        # Window chính: Collapsible Sidebar & Page Animation
    ├── MainWindow.xaml.cs                     # Code-behind: Điều hướng, chuyển cảnh 60fps
    │
    ├── Models/
    │   ├── TourModel.cs                       # POCO Tour Model kèm getter định dạng (Formatters)
    │   ├── KpiCardModel.cs                    # POCO Card KPI chỉ số tăng trưởng
    │   └── ServiceCoordinationModel.cs        # POCO Điều phối dịch vụ đối tác liên kết
    │
    ├── Resources/
    │   ├── Colors.xaml                        # SolidColorBrush, Gradients, Drop Shadows
    │   ├── VectorIcons.xaml                   # Hệ thống Geometry Path Icons chuẩn SVG
    │   └── Styles.xaml                        # XAML Styles, ControlTemplates, Hoạt họa CubicEase
    │
    └── Views/
        ├── DashboardView.xaml / .cs           # View: 4 KPI Cards, Top Tour, Điều phối dịch vụ
        ├── TourRegistrationView.xaml / .cs    # View: Đăng ký & Quản lý Tour (CRUD, Validate)
        └── GenericModuleView.xaml / .cs       # View: Khung hiển thị linh hoạt các phân hệ dịch vụ
```

---

## 3. Hệ Thống Bảng Màu & Design System (Design Tokens)

Hệ thống sử dụng phong cách thiết kế **Slate Navy Hiện Đại (Modern Slate & Dark Blue)** kết hợp với điểm nhấn **Vibrant Teal/Emerald** và **Sky Blue**.

### 3.1. Bảng màu giao diện chính

| Token Tên / XAML Key | Mã Màu Hex / RGB | Mô tả mục đích sử dụng |
| :--- | :--- | :--- |
| `PrimaryDark` / `PrimaryNavy` | `#0F172A` / (15, 23, 42) | Nền Sidebar chính, Header cấp cao, Text đậm |
| `SidebarCardBg` / `Slate800` | `#1E293B` / (30, 41, 59) | Header của DataGridView, Thẻ panel phụ trên Sidebar |
| `SidebarItemHover` / `Slate700` | `#334155` / (51, 65, 85) | Nền hover của các nút menu danh mục |
| `SidebarItemActive` | `#2563EB` / (37, 99, 235) | Menu item đang được kích hoạt (WinForms) |
| `AccentTealBrush` | `#10B981` / (16, 185, 129) | Màu điểm nhấn thương hiệu chính, nút Thêm mới (WPF) |
| `AccentSkyBrush` | `#0EA5E9` / (14, 165, 233) | Màu điểm nhấn phụ, nút Cập nhật/Lưu dữ liệu (WPF) |
| `BackgroundLight` / `WorkspaceBackgroundBrush` | `#F1F5F9` - `#F8FAFC` | Nền toàn bộ không gian làm việc Content Workspace |
| `CardBg` / `CardBackgroundBrush` | `#FFFFFF` | Nền các thẻ Card nội dung, Form nhập liệu, DataGrid |
| `BorderColor` / `CardBorderBrush` | `#E2E8F0` / (226, 232, 240) | Viền phân cách mềm, đường viền thẻ Card |
| `SidebarTextMuted` / `Slate400` | `#94A3B8` / (148, 163, 184) | Chữ menu khi chưa chọn, icon phụ |
| `TextDark` / `TextPrimaryBrush` | `#0F172A` | Màu chữ tiêu đề, số liệu chính, nội dung bảng |
| `TextMuted` / `TextSecondaryBrush` | `#64748B` / (100, 116, 139) | Chữ phụ đề, tiêu đề cột nhãn, placeholder |

### 3.2. Màu sắc cụm nút hành động (Action Buttons)

| Nút Hành Động | Mã Màu WinForms | Mã Màu WPF | Ý nghĩa nghiệp vụ |
| :--- | :--- | :--- | :--- |
| **Thêm Mới** | `#2563EB` (Xanh dương) | `#10B981` (`BtnPrimaryBrush`) | Tạo mới tour, kích hoạt form nhập |
| **Lưu / Cập Nhật** | `#0D9488` (Teal tin cậy) | `#0EA5E9` (`BtnUpdateBrush`) | Lưu dữ liệu vào hệ thống |
| **Xóa** | `#EF4444` (Đỏ cảnh báo) | `#EF4444` (`BtnDangerBrush`) | Xóa bản ghi đã chọn (kèm confirm) |
| **Làm Mới / Hủy** | `#64748B` (Xám trung tính) | `#64748B` (`BtnResetBrush`) | Xóa form, bỏ chọn dòng, reset input |

### 3.3. Bảng màu bảng dữ liệu (DataGrid / DataGridView)

- **Header Background**: `#1E293B` (Xanh đen Slate)
- **Header Text**: `#FFFFFF` (Segoe UI Bold, căn lề trái với padding 10px)
- **Dòng chẵn (Even Rows)**: `#FFFFFF`
- **Dòng lẻ xen kẽ (Alternating Rows)**: `#F8FAFC` (Slate cực nhạt)
- **Dòng được chọn (Selected Row)**: Nền `#E0E7FF` (hoặc `#F1F5F9`), chữ xanh đậm `#1E3A8A`
- **Đường kẻ lưới (Grid Line)**: `#E2E8F0`

---

## 4. Quy Ước Đặt Tên (Naming Conventions)

### 4.1. Quy ước chung C# & Mã nguồn (.NET Guidelines)
- **Classes, Enums, Structs, Interfaces**: Dùng `PascalCase` (ví dụ: `TourModel`, `UITheme`, `UIHelper`).
- **Methods, Properties, Events**: Dùng `PascalCase` (ví dụ: `HienThiDanhSach()`, `ValidateFormInputs()`, `TenTour`).
- **Private Fields**: Bắt đầu bằng dấu gạch dưới kèm `_camelCase` (ví dụ: `_danhSachTour`, `_selectedTour`, `_viewCache`, `_isSidebarCollapsed`).
- **Local Variables, Parameters**: Dùng `camelCase` (ví dụ: `donGia`, `soCho`, `screenTitle`, `targetButton`).
- **Constants**: Dùng `PascalCase` bên trong class tĩnh (ví dụ: `UITheme.PrimaryDark`).

### 4.2. Quy ước tiền tố Controls trong Windows Forms (Hungarian/Semantic Prefix)

| Control Type | Tiền tố (Prefix) | Ví dụ trong dự án |
| :--- | :--- | :--- |
| **Form** | `frm` | `frmMain` |
| **UserControl** | `uc` | `ucDashboard`, `ucTourManagement`, `ucGenericModule` |
| **Button** | `btn` | `btnThem`, `btnLuu`, `btnXoa`, `btnLamMoi`, `btnMenuDashboard`, `btnDangXuat` |
| **TextBox** | `txt` | `txtMaTour`, `txtTenTour`, `txtDonGia`, `txtTimKiem`, `txtHeaderSearch` |
| **ComboBox** | `cbo` | `cboPhanLoai`, `cboTrangThai`, `cboLocTrangThai` |
| **DateTimePicker** | `dtp` | `dtpNgayKhoiHanh` |
| **Label** | `lbl` | `lblMaTour`, `lblTongBanGhi`, `lblCurrentScreenTitle`, `lblBreadcrumb` |
| **Panel / Container** | `pnl` | `pnlSidebar`, `pnlHeader`, `pnlContentArea`, `pnlTopCard`, `pnlBottomCard` |
| **TableLayoutPanel** | `tbl` | `tblInputLayout` |
| **FlowLayoutPanel** | `pnl` | `pnlActions` |
| **DataGridView** | `dgv` | `dgvDanhSach`, `dgvTopTours`, `dgvData` |
| **DataGridViewColumn** | `col` | `colMaTour`, `colTenTour`, `colDonGia`, `colNgayKhoiHanh`, `colSoCho` |
| **ErrorProvider** | `err` | `errProvider` |

### 4.3. Quy ước định danh Controls trong WPF (XAML & Code-behind)

| Element Type | Quy ước đặt `x:Name` | Ví dụ trong dự án |
| :--- | :--- | :--- |
| **Window** | `[Name]Window` | `MainWindow` |
| **View (UserControl)** | `[Name]View` | `DashboardView`, `TourRegistrationView`, `GenericModuleView` |
| **Action Button** | `btn[Action]` | `btnThem`, `btnCapNhat`, `btnXoa`, `btnLamMoi`, `btnToggleSidebar` |
| **Navigation Tab** | `btnMenu[Name]` | `btnMenuDashboard`, `btnMenuDangKyTour`, `btnMenuHDV`, `btnMenuKhachSan` |
| **Input TextBox** | `txt[FieldName]` | `txtMaTour`, `txtTenTour`, `txtDonGia`, `txtSoCho`, `txtGhiChu`, `txtTimKiem` |
| **Input ComboBox** | `cbo[FieldName]` | `cboPhanLoai`, `cboTrangThai`, `cboLocTrangThai` |
| **DatePicker** | `dp[FieldName]` | `dpNgayKhoiHanh` |
| **Text Display** | `lbl[Name]` / `txt[Name]` | `lblCurrentScreenTitle`, `lblBreadcrumb`, `lblTongBanGhi`, `txtTitle` |
| **DataGrid** | `dgv[Name]` | `dgvDanhSach`, `dgvTopTours`, `dgvModuleData` |
| **Layout Border/Grid** | `[name]Border` / `pnl[Name]` | `sidebarBorder`, `colSidebar`, `pnlBrand`, `pnlMenuContainer` |
| **ContentPresenter** | `uc[Name]` | `ucMainContentPresenter` |
| **Vector Geometry Key**| `Icon[Name]` | `IconDashboard`, `IconTour`, `IconUsers`, `IconHotel`, `IconRestaurant` |
| **Style Key** | `[Component]Style` / `Btn[Role]` | `SidebarMenuItemStyle`, `ModernTextBoxStyle`, `BtnPrimary`, `BtnDanger` |

---

## 5. Danh Sách Các Màn Hình Đã Tạo & Chức Năng Nghiệp Vụ

Hệ thống được cấu trúc thành **7 phân hệ chức năng hoàn chỉnh**, tập trung chuyên sâu cho ngành du lịch tỉnh Bạc Liêu:

### 5.1. Màn hình 1: Tổng Quan Điều Hành Doanh Nghiệp (Dashboard)
- **Tên Component**: `ucDashboard` (WinForms) / `DashboardView` (WPF).
- **Mục tiêu**: Bảng điều khiển trung tâm dành cho ban giám đốc và bộ phận điều hành tour.
- **Các thành phần chính**:
  1. **4 Thẻ KPI Cards**:
     - *Tổng số Tour*: 34 Tour (+12.4% so với tháng trước).
     - *Lượng du khách*: 2,150 khách (88% công suất lấp đầy, +18.5%).
     - *Doanh thu tháng*: 1,850,000,000 đ (+24.2%).
     - *Đối tác dịch vụ liên kết*: 48 cơ sở lưu trú, nhà hàng, vận tải tại Bạc Liêu.
  2. **Bảng xếp hạng Top 5 Tour được ưa chuộng nhất**:
     - Xếp hạng theo doanh thu và số khách đặt.
     - Dẫn đầu: *Tour Nhà Công Tử Bạc Liêu - Cánh Đồng Điện Gió - Mẹ Nam Hải*.
  3. **Bảng điều phối dịch vụ liên kết thời gian thực**: Theo dõi tình trạng xe, phòng khách sạn, suất ăn.
  4. **Bản tin văn hóa - sự kiện du lịch Bạc Liêu**: Lễ hội Dạ cổ hoài lang (Rằm tháng 8 ÂL), Lễ hội Quán Âm Nam Hải (22-24 tháng 3 ÂL), Cánh đồng điện gió ven biển, ẩm thực đặc sản bánh xèo Giồng Nhãn.

### 5.2. Màn hình 2: Đăng Ký & Thiết Kế Tour Du Lịch (Tour Management / Registration)
- **Tên Component**: `ucTourManagement` (WinForms) / `TourRegistrationView` (WPF).
- **Mục tiêu**: Nghiệp vụ nòng cốt - Tiếp nhận đăng ký, thiết lập lịch trình, định giá và quản lý chỗ ngồi cho tour du lịch.
- **Các thành phần chính**:
  1. **Form nhập liệu 2 cột hiện đại**:
     - *Mã Tour*: Tự động sinh mã chuẩn `BL-xxx` (khóa khi cập nhật).
     - *Tên Tour*: Bắt buộc, tối thiểu 5 ký tự.
     - *Phân loại*: ComboBox đa dạng (Văn hóa - Lịch sử, Sinh thái - Rừng ngập mặn, Tâm linh - Hành hương, Tour 1 ngày, Tour Tuyến liên tỉnh 2N1Đ - 3N2Đ).
     - *Đơn giá (VNĐ)*: Bắt buộc số dương, tự động format tiền tệ phân tách dấu phẩy.
     - *Ngày khởi hành*: Chọn qua DatePicker.
     - *Số chỗ tối đa*: Ràng buộc nguyên dương từ 1 đến 120 khách.
     - *Trạng thái tiếp nhận*: Sẵn sàng nhận khách, Đang nhận khách, Đã đủ chỗ, Đã hoàn thành, Đã hủy.
     - *Điểm tham quan / Ghi chú*: Mô tả các điểm dừng chân nổi bật tại Bạc Liêu.
  2. **Cụm nút CRUD đầy đủ**: Thêm mới (`btnThem`), Cập nhật / Lưu (`btnLuu` / `btnCapNhat`), Xóa (`btnXoa`), Làm mới form (`btnLamMoi`).
  3. **Thanh tìm kiếm & Lọc động**:
     - Tìm kiếm tức thời (real-time filter) theo từ khóa Mã Tour, Tên Tour, Phân loại.
     - Lọc dữ liệu theo Trạng thái tiếp nhận.
     - Hiển thị badge tổng số bản ghi phù hợp (`lblTongBanGhi`).
  4. **Bảng dữ liệu DataGrid chuẩn Enterprise**: Header xanh than, dòng xen kẽ, căn phải cột tiền, badge màu cho trạng thái.

### 5.3. Màn hình 3: Quản Lý & Phân Công Hướng Dẫn Viên (HDV)
- **Tên Component**: Tạo từ `ucGenericModule` (WinForms) / `GenericModuleView` (WPF).
- **Mục tiêu**: Điều phối đội ngũ thuyết minh viên, hướng dẫn viên dẫn đoàn du lịch thực địa tại các điểm đến Bạc Liêu.
- **Dữ liệu quản lý**:
  - Mã HDV (`HDV-01` đến `HDV-04`).
  - Họ và tên: Trần Quốc Toàn, Nguyễn Mỹ Duyên, Lê Hoàng Kha, Phạm Thị Bích Trâm.
  - Số điện thoại liên hệ.
  - Khả năng ngoại ngữ: Tiếng Anh, Hoa, Pháp, tiếng Khmer.
  - Tuyến tour đang phụ trách và Trạng thái sẵn sàng dẫn đoàn.

### 5.4. Màn hình 4: Đặt Phòng Khách Sạn & Khu Nghỉ Dưỡng Bạc Liêu
- **Tên Component**: Tạo từ `ucGenericModule` (WinForms) / `GenericModuleView` (WPF).
- **Mục tiêu**: Quản lý mạng lưới đối tác lưu trú, theo dõi liên kết đặt phòng khách sạn, homestay và resort.
- **Dữ liệu quản lý**:
  - Khách Sạn Bạc Liêu (Bac Lieu Hotel - 4 sao, Đường Hoàng Văn Thụ, P.3).
  - Resort Hồ Nam Bạc Liêu (4 sao, Đường Trần Đình Triều, P.1).
  - Khách Sạn Trần Vinh (3 sao, Đường Hai Bà Trưng, P.3).
  - Khách Sạn Sài Gòn Bạc Liêu (3 sao, Đường Hoàng Văn Thụ, P.3).
  - Giá phòng/đêm và số hotline liên hệ đặt phòng đoàn.

### 5.5. Màn hình 5: Đặt Bàn & Điều Phối Ẩm Thực Đặc Sản Bạc Liêu
- **Tên Component**: Tạo từ `ucGenericModule` (WinForms) / `GenericModuleView` (WPF).
- **Mục tiêu**: Quản lý dịch vụ ăn uống, liên kết nhà hàng phục vụ các bữa ăn chính/phụ cho du khách.
- **Dữ liệu quản lý**:
  - Ẩm thực Sinh thái Giồng Nhãn (Bánh xèo Bạc Liêu, gỏi bồn bồn tép bạc - 400 khách).
  - Nhà hàng Biển Nhân Tạo Nhà Mát (Hải sản cua Cà Mau, tôm sú, lẩu mắm - 600 khách).
  - Quán Bún Nước Lèo Bạc Liêu (Bún nước lèo cá lóc đồng, chả giò - 150 khách).
  - Nhà hàng Công Tử Bạc Liêu (Cơm niêu miền Tây, canh chua cá kho - 300 khách).

### 5.6. Màn hình 6: Danh Lam Thắng Cảnh & Di Tích Lịch Sử Bạc Liêu
- **Tên Component**: Tạo từ `ucGenericModule` (WinForms) / `GenericModuleView` (WPF).
- **Mục tiêu**: Cơ sở dữ liệu thông tin về các điểm tham quan văn hóa, sinh thái và di tích lịch sử quốc gia.
- **Dữ liệu quản lý**:
  - Dinh Thự Công Tử Bạc Liêu (Di tích kiến trúc nghệ thuật cấp quốc gia).
  - Cánh Đồng Điện Gió Bạc Liêu (Điểm đến sinh thái năng lượng xanh).
  - Chùa Quán Âm Phật Đài - Mẹ Nam Hải (Điểm đến tâm linh tín ngưỡng ven biển Nhà Mát).
  - Khu Lưu Niệm Nhạc Sĩ Cao Văn Lầu & Đờn Ca Tài Tử Nam Bộ.
  - Chùa Xiêm Cán (Công trình kiến trúc Phật giáo Nam tông Khmer đặc sắc).
  - Tháp Cổ Vĩnh Hưng (Di tích khảo cổ nền văn hóa Óc Eo cổ đại).

### 5.7. Màn hình 7: Báo Biểu Thống Kê Doanh Thu & Hiệu Suất Du Lịch
- **Tên Component**: Tạo từ `ucGenericModule` (WinForms) / `GenericModuleView` (WPF).
- **Mục tiêu**: Báo cáo tổng hợp số liệu kinh doanh định kỳ phục vụ phân tích tài chính.
- **Dữ liệu quản lý**:
  - Dữ liệu theo Tháng 01/2026, Tháng 02/2026 (Mùa du lịch Tết), Tháng 03/2026 (Mùa Lễ Mẹ Nam Hải), Dự kiến Tháng 04/2026.
  - Số lượng đoàn tổ chức, tổng lượt du khách.
  - Doanh thu bán tour, chi phí vận hành tour và lợi nhuận ròng đạt được.
  - Hỗ trợ xuất dữ liệu ra tệp tin báo cáo.

---

## 6. Hướng Dẫn Dành Cho AI Agents & Lập Trình Viên Khi Phát Triển Tiếp

1. **Khi thêm màn hình hoặc UserControl mới**:
   - Tuân thủ quy ước đặt tên: `uc[Name]` (WinForms) hoặc `[Name]View` (WPF).
   - Đăng ký factory vào Dictionary cache điều hướng trong `frmMain.NavigateTo` hoặc `MainWindow.NavigateTo`.
   - Luôn sử dụng màu từ `UITheme.cs` (WinForms) hoặc `Colors.xaml` (WPF), tuyệt đối **không hardcode** màu sắc cục bộ.
2. **Khi thao tác với DataGrid / DataGridView**:
   - Gọi `UIHelper.ApplyModernStyleToGrid(dgv)` trong WinForms để tự động áp dụng style chuẩn Header, Padding dòng và màu lựa chọn.
   - Sử dụng `Style="{StaticResource ModernDataGridStyle}"` trong WPF.
3. **Khi thêm Model nghiệp vụ**:
   - Khai báo model dạng POCO trong thư mục `Models/`.
   - Với WPF, nếu cần hiển thị chuỗi format tiền tệ hoặc ngày giờ, tạo các getter tính toán sẵn (ví dụ `DonGiaFormatted`, `NgayKhoiHanhFormatted`) để Binding mượt mà trong XAML.
4. **Biên dịch và chạy thử nghiệm**:
   - WinForms: Chạy lệnh `dotnet build QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1/QuanLyTourDuLich_Nhom1.csproj`
   - WPF: Chạy lệnh `dotnet build TourManagerPro/TourManagerPro.csproj`
   - Cả 2 dự án đều đang ở trạng thái build thành công trên .NET 8.0 Windows.
