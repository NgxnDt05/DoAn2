using System.Drawing;

namespace QuanLyTourDuLich_BacLieu.Constants
{
    /// <summary>
    /// Hệ thống Design Tokens (Màu sắc, Phông chữ, Kích thước) chuẩn Hiện đại (Slate / Dark-blue & Light Gray)
    /// </summary>
    public static class UITheme
    {
        // === BẢNG MÀU CHỦ ĐẠO (SLATE & LIGHT GRAY) ===
        public static readonly Color PrimaryDark       = Color.FromArgb(15, 23, 42);    // #0F172A: Nền Sidebar chính
        public static readonly Color SidebarCardBg      = Color.FromArgb(30, 41, 59);    // #1E293B: Panel nổi trên Sidebar
        public static readonly Color SidebarItemHover   = Color.FromArgb(51, 65, 85);    // #334155: Màu rê chuột Menu
        public static readonly Color SidebarItemActive  = Color.FromArgb(37, 99, 235);   // #2563EB: Nút Menu đang chọn (Accent Blue)
        public static readonly Color SidebarTextMuted   = Color.FromArgb(148, 163, 184); // #94A3B8: Chữ Menu phụ
        
        // Nền làm việc chính (Content Workspace)
        public static readonly Color BackgroundLight    = Color.FromArgb(241, 245, 249); // #F1F5F9: Slate nhạt
        public static readonly Color CardBg             = Color.White;                   // #FFFFFF: Nền thẻ Card / Input form
        public static readonly Color BorderColor        = Color.FromArgb(226, 232, 240); // #E2E8F0: Viền thẻ, đường ngăn cách
        
        // Màu văn bản (Typography Colors)
        public static readonly Color TextDark           = Color.FromArgb(15, 23, 42);    // #0F172A: Chữ tiêu đề, nội dung chính
        public static readonly Color TextMuted          = Color.FromArgb(100, 116, 139); // #64748B: Chữ nhãn phụ, placeholder
        
        // Màu cụm nút hành động (Action Buttons)
        public static readonly Color BtnThemMoi         = Color.FromArgb(37, 99, 235);   // #2563EB: Xanh dương nổi bật
        public static readonly Color BtnLuuCapNhat      = Color.FromArgb(13, 148, 136);  // #0D9488: Xanh Teal tin cậy / Lưu
        public static readonly Color BtnXoa             = Color.FromArgb(239, 68, 68);   // #EF4444: Đỏ cảnh báo / Xóa
        public static readonly Color BtnLamMoi          = Color.FromArgb(100, 116, 139); // #64748B: Xám hiện đại / Reset
        
        // Bảng dữ liệu (DataGridView Colors)
        public static readonly Color GridHeaderBg       = Color.FromArgb(30, 41, 59);    // #1E293B: Header xanh than
        public static readonly Color GridHeaderFg       = Color.White;
        public static readonly Color GridRowWhite       = Color.White;
        public static readonly Color GridRowAlt         = Color.FromArgb(248, 250, 252); // #F8FAFC: Dòng xen kẽ
        public static readonly Color GridSelectedBg     = Color.FromArgb(224, 231, 255); // #E0E7FF: Dòng đang chọn
        public static readonly Color GridSelectedFg     = Color.FromArgb(30, 58, 138);   // #1E3A8A: Chữ xanh đậm khi chọn
        public static readonly Color GridLineColor      = Color.FromArgb(226, 232, 240);

        // === HỆ THỐNG PHÔNG CHỮ (SEGOE UI HIERARCHY) ===
        public static readonly Font FontAppTitle        = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        public static readonly Font FontHeaderTitle     = new Font("Segoe UI", 16.5f, FontStyle.Bold);
        public static readonly Font FontSectionTitle    = new Font("Segoe UI", 12.0f, FontStyle.Bold);
        public static readonly Font FontLabel           = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font FontBody            = new Font("Segoe UI", 10.0f, FontStyle.Regular);
        public static readonly Font FontBodyBold        = new Font("Segoe UI", 10.0f, FontStyle.Bold);
        public static readonly Font FontSmall           = new Font("Segoe UI", 9.0f, FontStyle.Regular);
        public static readonly Font FontGridHeader      = new Font("Segoe UI", 10.0f, FontStyle.Bold);
    }
}
