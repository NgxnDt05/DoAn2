using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Helpers
{
    /// <summary>
    /// Dựng các mẫu Báo biểu Tài chính & Bảng kê Chi tiết từng Khoản Phí chuẩn A4 (FlowDocument) để xem trước & xuất PDF qua PdfPreviewWindow.
    /// </summary>
    public static class PdfReportBuilder
    {
        private static readonly (string Key, string Title, string AccentHex, string SoftBgHex)[] CostGroups =
        {
            ("Khách sạn", "1. Chi phí Lưu trú Khách sạn / Resort", "#0369A1", "#F0F9FF"),
            ("Nhà hàng", "2. Chi phí Ẩm thực & Nhà hàng", "#B45309", "#FFFBEB"),
            ("Hướng dẫn viên", "3. Thù lao Hướng dẫn viên dẫn đoàn", "#6D28D9", "#F5F3FF"),
            ("Phương tiện xe", "4. Chi phí Phương tiện Vận chuyển", "#047857", "#ECFDF5"),
            ("Vé thắng cảnh", "5. Chi phí Vé Thắng cảnh & Di tích", "#BE185D", "#FDF2F8")
        };

        private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
        private static string Money(decimal v) => v.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";
        private static string ShortMoney(decimal v) => v.ToString("#,##0", CultureInfo.InvariantCulture);

        // =========================================================================
        // 1. BÁO BIỂU TỔNG HỢP DOANH THU, 5 KHOẢN PHÍ & BẢNG KÊ CHI TIẾT (TAB 1)
        // =========================================================================
        public static FlowDocument BuildFullFinancialReportDocument(
            List<BaoCaoLoiNhuanModel> bookings,
            List<ChiTietChiPhiDichVuItem> allCostItems,
            string filterSubtitle)
        {
            var doc = CreateBaseDoc();
            doc.Blocks.Add(BuildBanner(
                "BÁO BIỂU DOANH THU, CÔNG NỢ & CHI TIẾT CHI PHÍ VẬN HÀNH",
                filterSubtitle));

            var activeBookings = bookings.Where(x => !x.IsDaHuy).ToList();
            int cancelledCount = bookings.Count - activeBookings.Count;
            int activeGuests = activeBookings.Sum(x => x.SoLuongKhach);
            decimal sumDt = bookings.Sum(x => x.DoanhThu);
            decimal sumDaThu = bookings.Sum(x => x.DaThu);
            decimal sumConLai = bookings.Sum(x => x.ConLai);
            decimal sumCp = bookings.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;
            decimal sumCk = activeBookings.Where(x => x.PhuongThucThanhToan.Contains("Chuyển khoản", StringComparison.OrdinalIgnoreCase)).Sum(x => x.DaThu);
            decimal sumTm = sumDaThu - sumCk;

            // I. KPI TỔNG QUAN
            doc.Blocks.Add(MakeSectionHeading("I. TỔNG QUAN DOANH THU, DÒNG TIỀN & HIỆU QUẢ KINH DOANH"));
            string bookingMeta = cancelledCount > 0
                ? $"{activeBookings.Count} đoàn hoạt động ({cancelledCount} hủy) • {activeGuests} khách"
                : $"{activeBookings.Count} đoàn • {activeGuests} lượt khách";
            doc.Blocks.Add(BuildFourKpiRow(
                ("DOANH THU HỢP ĐỒNG", Money(sumDt), bookingMeta, "#0284C7", "#F0F9FF"),
                ("THỰC THU / CÔNG NỢ", Money(sumDaThu), $"Nợ: {Money(sumConLai)} | CK: {ShortMoney(sumCk)} • TM: {ShortMoney(sumTm)}", "#7C3AED", "#F5F3FF"),
                ("TỔNG CHI PHÍ VẬN HÀNH", Money(sumCp), $"{(sumDt > 0 ? sumCp / sumDt * 100m : 0m):F1}% DT • TB {(activeGuests > 0 ? Money(sumCp / activeGuests) : "0 đ")}/khách", "#D97706", "#FFFBEB"),
                ("LỢI NHUẬN GỘP", Money(sumLn), $"Tỷ suất: {sumTs:F1}% • TB {(activeGuests > 0 ? Money(sumLn / activeGuests) : "0 đ")}/khách", sumLn < 0 ? "#DC2626" : "#059669", sumLn < 0 ? "#FEF2F2" : "#ECFDF5")
            ));

            // II. CƠ CẤU 5 HẠNG MỤC CHI PHÍ
            doc.Blocks.Add(MakeSectionHeading("II. CƠ CẤU 5 HẠNG MỤC CHI PHÍ VẬN HÀNH"));
            doc.Blocks.Add(BuildFiveCostSummaryTable(allCostItems, sumDt, sumCp, activeGuests));

            // III. BẢNG TỔNG HỢP THEO ĐOÀN (CÓ ĐỦ 5 CỘT CHI PHÍ)
            doc.Blocks.Add(MakeSectionHeading($"III. TỔNG HỢP DOANH THU & 5 KHOẢN CHI PHÍ THEO ĐOÀN ({bookings.Count} ĐOÀN)"));
            doc.Blocks.Add(BuildBookingsSummaryTable(bookings, activeBookings.Count, activeGuests, sumDt, sumDaThu, sumConLai, sumCp, sumLn, sumTs));

            // IV. BẢNG KÊ CHI TIẾT TỪNG KHOẢN PHÍ THEO 5 NHÓM
            doc.Blocks.Add(MakeSectionHeading($"IV. BẢNG KÊ CHI TIẾT TỪNG KHOẢN PHÍ VẬN HÀNH ({allCostItems.Count} KHOẢN MỤC)"));
            AppendGroupedCostLedgerBlocks(doc, allCostItems, includeBookingColumn: true);

            doc.Blocks.Add(BuildSignatureBlock());
            return doc;
        }

        // =========================================================================
        // 2. BÁO BIỂU CHUYÊN ĐỀ BẢNG KÊ CHI TIẾT TỪNG KHOẢN PHÍ (TAB 2)
        // =========================================================================
        public static FlowDocument BuildDetailedCostLedgerDocument(
            List<ChiTietChiPhiDichVuItem> costItems,
            decimal totalRevenue,
            int activeGuests,
            string filterSubtitle)
        {
            var doc = CreateBaseDoc();
            doc.Blocks.Add(BuildBanner(
                "BẢNG KÊ CHI TIẾT TỪNG KHOẢN CHI PHÍ VẬN HÀNH TOUR",
                filterSubtitle));

            decimal totalCost = costItems.Sum(x => x.ThanhTien);
            int activeItems = costItems.Count(x => !x.IsDaHuy);
            int distinctBookings = costItems.Select(x => x.MaDK).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().Count();

            doc.Blocks.Add(MakeSectionHeading("I. TỔNG HỢP THEO 5 HẠNG MỤC CHI PHÍ ĐANG LỌC"));
            doc.Blocks.Add(BuildFourKpiRow(
                ("TỔNG CHI PHÍ BẢNG KÊ", Money(totalCost), $"{costItems.Count} dòng ({activeItems} hiệu lực)", "#D97706", "#FFFBEB"),
                ("SỐ ĐOÀN LIÊN QUAN", $"{distinctBookings} đoàn", $"{activeGuests} lượt khách hoạt động", "#0284C7", "#F0F9FF"),
                ("BÌNH QUÂN / KHÁCH", activeGuests > 0 ? Money(totalCost / activeGuests) : "0 đ", totalRevenue > 0 ? $"Chiếm {(totalCost / totalRevenue * 100m):F1}% doanh thu" : "Theo bộ lọc hiện hành", "#7C3AED", "#F5F3FF"),
                ("KHOẢN CHI LỚN NHẤT", GetTopCostCategoryName(costItems), GetTopCostCategoryAmount(costItems, totalCost), "#059669", "#ECFDF5")
            ));

            doc.Blocks.Add(BuildFiveCostSummaryTable(costItems, totalRevenue, totalCost, activeGuests));

            doc.Blocks.Add(MakeSectionHeading("II. CHI TIẾT TỪNG PHIẾU DỊCH VỤ, ĐỐI TÁC & ĐIỂM THAM QUAN"));
            AppendGroupedCostLedgerBlocks(doc, costItems, includeBookingColumn: true);

            doc.Blocks.Add(BuildSignatureBlock());
            return doc;
        }

        // =========================================================================
        // 3. BÁO BIỂU PHÂN TÍCH HIỆU QUẢ THEO CHƯƠNG TRÌNH TOUR (TAB 3)
        // =========================================================================
        public static FlowDocument BuildTourEfficiencyReportDocument(
            List<BaoCaoTheoTourModel> tours,
            string filterSubtitle)
        {
            var doc = CreateBaseDoc();
            doc.Blocks.Add(BuildBanner(
                "BÁO BIỂU PHÂN TÍCH HIỆU QUẢ KINH DOANH THEO CHƯƠNG TRÌNH TOUR",
                filterSubtitle));

            int sumDoan = tours.Sum(x => x.SoDoan);
            int sumKhach = tours.Sum(x => x.TongKhach);
            decimal sumDt = tours.Sum(x => x.DoanhThu);
            decimal sumDaThu = tours.Sum(x => x.DaThu);
            decimal sumConLai = tours.Sum(x => x.ConLai);
            decimal sumKs = tours.Sum(x => x.ChiPhiKhachSan);
            decimal sumNh = tours.Sum(x => x.ChiPhiNhaHang);
            decimal sumHdv = tours.Sum(x => x.ChiPhiHDV);
            decimal sumXe = tours.Sum(x => x.ChiPhiXe);
            decimal sumVe = tours.Sum(x => x.ChiPhiVeThamQuan);
            decimal sumCp = tours.Sum(x => x.TongChiPhi);
            decimal sumLn = sumDt - sumCp;
            decimal sumTs = sumDt > 0 ? (sumLn / sumDt) * 100m : 0m;

            doc.Blocks.Add(MakeSectionHeading("I. CHỈ SỐ TỔNG HỢP TOÀN DANH MỤC TOUR"));
            doc.Blocks.Add(BuildFourKpiRow(
                ("CHƯƠNG TRÌNH TOUR", $"{tours.Count} tuyến Tour", $"{sumDoan} đoàn hoạt động • {sumKhach} khách", "#0284C7", "#F0F9FF"),
                ("TỔNG DOANH THU", Money(sumDt), $"Đã thu: {Money(sumDaThu)} • Nợ: {Money(sumConLai)}", "#7C3AED", "#F5F3FF"),
                ("TỔNG CHI PHÍ 5 HẠNG MỤC", Money(sumCp), $"{(sumDt > 0 ? sumCp / sumDt * 100m : 0m):F1}% doanh thu", "#D97706", "#FFFBEB"),
                ("LỢI NHUẬN GỘP", Money(sumLn), $"Tỷ suất: {sumTs:F1}% • TB {(sumKhach > 0 ? Money(sumLn / sumKhach) : "0 đ")}/khách", sumLn < 0 ? "#DC2626" : "#059669", sumLn < 0 ? "#FEF2F2" : "#ECFDF5")
            ));

            doc.Blocks.Add(MakeSectionHeading("II. BẢNG SO SÁNH DOANH THU, 5 KHOẢN CHI PHÍ & TỶ SUẤT LỢI NHUẬN THEO TOUR"));

            var table = CreateStyledTable(new[] { 165.0, 56.0, 92.0, 62.0, 62.0, 56.0, 62.0, 56.0, 64.0, 79.0 });
            AddHeaderRow(table, new[]
            {
                "Chương Trình Tour", "Đoàn /\nKhách", "Doanh Thu\n(% DT)", "Tiền KS\n(đ)", "Tiền NH\n(đ)",
                "HDV\n(đ)", "Tiền Xe\n(đ)", "Vé TC\n(đ)", "Tổng CP\n(đ)", "Lợi Nhuận\n(% / Khách)"
            });

            var body = new TableRowGroup();
            bool alt = false;
            foreach (var t in tours)
            {
                var row = new TableRow { Background = alt ? Brush("#F8FAFC") : Brushes.White };
                alt = !alt;
                Brush lnBrush = Brush(t.LoiNhuanTextColor);

                row.Cells.Add(CreateCell($"{t.MaTour} — {t.TenTour}\n({t.PhanLoai})", FontWeights.SemiBold, Brush("#0F172A"), TextAlignment.Left, 7.8));
                row.Cells.Add(CreateCell($"{t.SoDoanDisplay} đ\n{t.TongKhach} kh", FontWeights.SemiBold, Brush("#334155"), TextAlignment.Center, 7.8));
                row.Cells.Add(CreateCell($"{ShortMoney(t.DoanhThu)}\n({t.TyTrongFormatted})", FontWeights.Bold, Brush("#0284C7"), TextAlignment.Right, 7.8));
                row.Cells.Add(CreateCell(ShortMoney(t.ChiPhiKhachSan), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                row.Cells.Add(CreateCell(ShortMoney(t.ChiPhiNhaHang), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                row.Cells.Add(CreateCell(ShortMoney(t.ChiPhiHDV), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                row.Cells.Add(CreateCell(ShortMoney(t.ChiPhiXe), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                row.Cells.Add(CreateCell(ShortMoney(t.ChiPhiVeThamQuan), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                row.Cells.Add(CreateCell(ShortMoney(t.TongChiPhi), FontWeights.Bold, Brush("#D97706"), TextAlignment.Right, 7.8));
                row.Cells.Add(CreateCell($"{ShortMoney(t.LoiNhuanGop)}\n{t.TySuatFormatted}", FontWeights.Bold, lnBrush, TextAlignment.Right, 7.8));
                body.Rows.Add(row);
            }

            var totalRow = new TableRow { Background = Brush("#E2E8F0") };
            totalRow.Cells.Add(CreateCell($"TỔNG CỘNG ({tours.Count} TOUR)", FontWeights.Bold, Brush("#0F172A"), TextAlignment.Left, 8));
            totalRow.Cells.Add(CreateCell($"{sumDoan} đ\n{sumKhach} kh", FontWeights.Bold, Brush("#0F172A"), TextAlignment.Center, 7.8));
            totalRow.Cells.Add(CreateCell($"{ShortMoney(sumDt)}\n(100%)", FontWeights.Bold, Brush("#0284C7"), TextAlignment.Right, 7.8));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumKs), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.6));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumNh), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.6));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumHdv), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.6));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumXe), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.6));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumVe), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.6));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumCp), FontWeights.Bold, Brush("#D97706"), TextAlignment.Right, 7.8));
            totalRow.Cells.Add(CreateCell($"{ShortMoney(sumLn)}\n{sumTs:F1}%", FontWeights.Bold, Brush(sumLn < 0 ? "#DC2626" : "#059669"), TextAlignment.Right, 7.8));
            body.Rows.Add(totalRow);

            table.RowGroups.Add(body);
            doc.Blocks.Add(table);

            doc.Blocks.Add(BuildSignatureBlock());
            return doc;
        }

        // =========================================================================
        // 4. BẢNG KÊ CHI TIẾT CHI PHÍ & QUYẾT TOÁN 1 ĐOÀN (TỪ MODAL DRILL-DOWN)
        // =========================================================================
        public static FlowDocument BuildSingleBookingCostDetailDocument(
            BaoCaoLoiNhuanModel booking,
            List<ChiTietChiPhiDichVuItem> items)
        {
            var doc = CreateBaseDoc();
            doc.Blocks.Add(BuildBanner(
                $"BẢNG KÊ CHI TIẾT CHI PHÍ & QUYẾT TOÁN ĐOÀN [{booking.MaDK}]",
                $"Đoàn: {booking.TenDoan}  •  Tour: {booking.TenTour} ({booking.MaTour})"));

            // Thông tin hành chính đoàn
            var infoBorder = new Border
            {
                Background = Brush("#F8FAFC"),
                BorderBrush = Brush("#CBD5E1"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 12)
            };
            var infoGrid = new Grid();
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var leftInfo = new StackPanel();
            leftInfo.Children.Add(MakeInfoLine("Mã đăng ký:", booking.MaDK));
            leftInfo.Children.Add(MakeInfoLine("Tên đoàn / Đại diện:", booking.TenDoan));
            leftInfo.Children.Add(MakeInfoLine("Chương trình Tour:", $"{booking.TenTour} ({booking.PhanLoai})"));
            leftInfo.Children.Add(MakeInfoLine("Thời gian hành trình:", $"{booking.NgayKhoiHanhFormatted} → {booking.NgayKetThucFormatted} ({booking.SoNgay} ngày)"));
            Grid.SetColumn(leftInfo, 0);
            infoGrid.Children.Add(leftInfo);

            var rightInfo = new StackPanel();
            rightInfo.Children.Add(MakeInfoLine("Quy mô & Đơn giá:", $"{booking.SoLuongKhach} khách × {booking.DonGiaVeFormatted}"));
            rightInfo.Children.Add(MakeInfoLine("Phương tiện xe:", string.IsNullOrWhiteSpace(booking.LoaiPhuongTien) ? "Theo gói Tour" : booking.LoaiPhuongTien));
            rightInfo.Children.Add(MakeInfoLine("Trạng thái Tour / ĐK:", $"{booking.TrangThaiTour}  |  {booking.TrangThaiDangKy}"));
            rightInfo.Children.Add(MakeInfoLine("Thanh toán / Lập phiếu:", $"{booking.PhuongThucThanhToan}{(string.IsNullOrWhiteSpace(booking.NguoiTao) ? "" : $" • NV: {booking.NguoiTao}")}"));
            Grid.SetColumn(rightInfo, 2);
            infoGrid.Children.Add(rightInfo);

            infoBorder.Child = infoGrid;
            doc.Blocks.Add(new BlockUIContainer(infoBorder) { Margin = new Thickness(0) });

            // 4 KPI của đoàn
            doc.Blocks.Add(BuildFourKpiRow(
                ("DOANH THU HỢP ĐỒNG", booking.DoanhThuFormatted, $"{booking.SoLuongKhach} khách × {booking.DonGiaVeFormatted}", "#0284C7", "#F0F9FF"),
                ("ĐÃ THU / CÒN NỢ", booking.DaThuFormatted, $"Còn phải thu: {booking.ConLaiFormatted}", "#7C3AED", "#F5F3FF"),
                ("TỔNG CHI PHÍ ĐOÀN", booking.TongChiPhiFormatted, $"TB: {booking.ChiPhiKhachFormatted} / khách", "#D97706", "#FFFBEB"),
                ("LỢI NHUẬN GỘP", booking.LoiNhuanGopFormatted, $"Tỷ suất: {booking.TySuatFormatted} • TB {booking.LoiNhuanKhachFormatted}/khách", booking.LoiNhuanTextColor, booking.IsLoVon ? "#FEF2F2" : "#ECFDF5")
            ));

            doc.Blocks.Add(MakeSectionHeading("I. TỔNG HỢP 5 HẠNG MỤC CHI PHÍ CỦA ĐOÀN"));
            doc.Blocks.Add(BuildFiveCostSummaryTable(items, booking.DoanhThu, booking.TongChiPhi, booking.IsDaHuy ? 0 : booking.SoLuongKhach));

            doc.Blocks.Add(MakeSectionHeading("II. BẢNG KÊ CHI TIẾT TỪNG PHIẾU DỊCH VỤ & ĐIỂM THAM QUAN"));
            AppendGroupedCostLedgerBlocks(doc, items, includeBookingColumn: false);

            doc.Blocks.Add(BuildSignatureBlock());
            return doc;
        }

        // =========================================================================
        // SHARED BUILDING BLOCKS
        // =========================================================================
        private static FlowDocument CreateBaseDoc()
        {
            return new FlowDocument
            {
                PageWidth = 794,
                ColumnWidth = 794,
                PagePadding = new Thickness(28, 26, 28, 28),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 9.5,
                Foreground = Brush("#0F172A"),
                Background = Brushes.White
            };
        }

        private static BlockUIContainer BuildBanner(string title, string subtitle)
        {
            var banner = new Border
            {
                Background = Brush("#0F172A"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 12)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var logo = ImageAssetHelper.LoadAppLogoBitmap();
            if (logo != null)
            {
                var logoBox = new Border
                {
                    Width = 42,
                    Height = 42,
                    CornerRadius = new CornerRadius(21),
                    Background = Brushes.White,
                    Padding = new Thickness(3),
                    Margin = new Thickness(0, 0, 14, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new Image { Source = logo, Stretch = Stretch.Uniform }
                };
                Grid.SetColumn(logoBox, 0);
                grid.Children.Add(logoBox);
            }

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = "BẠC LIÊU TRAVEL • HỆ THỐNG QUẢN LÝ & ĐIỀU HÀNH TOUR DU LỊCH BẠC LIÊU",
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#34D399")
            });
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 4)
            });

            string creator = UserSession.CurrentUser?.HoTen ?? "Quản trị viên";
            stack.Children.Add(new TextBlock
            {
                Text = $"{subtitle}   |   Lập lúc: {DateTime.Now:dd/MM/yyyy HH:mm}   |   Người lập: {creator}",
                FontSize = 8.8,
                Foreground = Brush("#CBD5E1"),
                TextWrapping = TextWrapping.Wrap
            });
            Grid.SetColumn(stack, 1);
            grid.Children.Add(stack);

            banner.Child = grid;
            return new BlockUIContainer(banner) { Margin = new Thickness(0) };
        }

        private static Paragraph MakeSectionHeading(string text)
        {
            return new Paragraph(new Run(text)
            {
                FontSize = 10.8,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#0F172A")
            })
            {
                Margin = new Thickness(0, 12, 0, 6),
                Padding = new Thickness(8, 4, 8, 4),
                Background = Brush("#F1F5F9"),
                BorderBrush = Brush("#0284C7"),
                BorderThickness = new Thickness(3, 0, 0, 0)
            };
        }

        private static BlockUIContainer BuildFourKpiRow(
            (string Label, string Value, string Sub, string ColorHex, string BgHex) k1,
            (string Label, string Value, string Sub, string ColorHex, string BgHex) k2,
            (string Label, string Value, string Sub, string ColorHex, string BgHex) k3,
            (string Label, string Value, string Sub, string ColorHex, string BgHex) k4)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 6) };
            for (int i = 0; i < 7; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = i % 2 == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(8)
                });
            }

            var items = new[] { k1, k2, k3, k4 };
            for (int i = 0; i < 4; i++)
            {
                var k = items[i];
                var b = new Border
                {
                    Background = Brush(k.BgHex),
                    BorderBrush = Brush("#E2E8F0"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8)
                };
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = k.Label, FontSize = 7.8, FontWeight = FontWeights.Bold, Foreground = Brush("#475569") });
                sp.Children.Add(new TextBlock { Text = k.Value, FontSize = 12.8, FontWeight = FontWeights.Bold, Foreground = Brush(k.ColorHex), Margin = new Thickness(0, 3, 0, 2) });
                sp.Children.Add(new TextBlock { Text = k.Sub, FontSize = 7.8, Foreground = Brush("#475569"), TextWrapping = TextWrapping.Wrap });
                b.Child = sp;
                Grid.SetColumn(b, i * 2);
                g.Children.Add(b);
            }

            return new BlockUIContainer(g) { Margin = new Thickness(0) };
        }

        private static Table BuildFiveCostSummaryTable(
            List<ChiTietChiPhiDichVuItem> items,
            decimal totalRevenue,
            decimal totalCost,
            int activeGuests)
        {
            var table = CreateStyledTable(new[] { 230.0, 88.0, 128.0, 92.0, 92.0, 108.0 });
            AddHeaderRow(table, new[] { "Hạng Mục Chi Phí", "Số Khoản Mục", "Tổng Chi Phí", "% Tổng CP", "% Doanh Thu", "Bình Quân / Khách" });

            var body = new TableRowGroup();
            bool alt = false;
            int totalActiveLines = 0;
            foreach (var grp in CostGroups)
            {
                var groupItems = items.Where(x => IsInGroup(x.NhomDichVu, grp.Key)).ToList();
                int activeCount = groupItems.Count(x => !x.IsDaHuy);
                totalActiveLines += activeCount;
                decimal amt = groupItems.Sum(x => x.ThanhTien);
                double pctCost = totalCost > 0 ? (double)(amt / totalCost * 100m) : 0d;
                double pctRev = totalRevenue > 0 ? (double)(amt / totalRevenue * 100m) : 0d;
                decimal perGuest = activeGuests > 0 ? amt / activeGuests : 0m;

                var row = new TableRow { Background = alt ? Brush("#F8FAFC") : Brushes.White };
                alt = !alt;
                row.Cells.Add(CreateCell(grp.Title, FontWeights.SemiBold, Brush(grp.AccentHex), TextAlignment.Left, 8.5));
                row.Cells.Add(CreateCell($"{activeCount} khoản", FontWeights.Normal, Brush("#334155"), TextAlignment.Center, 8.5));
                row.Cells.Add(CreateCell(Money(amt), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 8.5));
                row.Cells.Add(CreateCell($"{pctCost:F1}%", FontWeights.SemiBold, Brush(grp.AccentHex), TextAlignment.Center, 8.5));
                row.Cells.Add(CreateCell($"{pctRev:F1}%", FontWeights.Normal, Brush("#475569"), TextAlignment.Center, 8.5));
                row.Cells.Add(CreateCell(Money(perGuest), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 8.5));
                body.Rows.Add(row);
            }

            var totalRow = new TableRow { Background = Brush("#FEF3C7") };
            totalRow.Cells.Add(CreateCell("TỔNG CỘNG CHI PHÍ VẬN HÀNH (5 HẠNG MỤC)", FontWeights.Bold, Brush("#92400E"), TextAlignment.Left, 8.6));
            totalRow.Cells.Add(CreateCell($"{totalActiveLines} khoản", FontWeights.Bold, Brush("#92400E"), TextAlignment.Center, 8.5));
            totalRow.Cells.Add(CreateCell(Money(totalCost), FontWeights.Bold, Brush("#B45309"), TextAlignment.Right, 8.8));
            totalRow.Cells.Add(CreateCell(totalCost > 0 ? "100.0%" : "0.0%", FontWeights.Bold, Brush("#92400E"), TextAlignment.Center, 8.5));
            totalRow.Cells.Add(CreateCell($"{(totalRevenue > 0 ? totalCost / totalRevenue * 100m : 0m):F1}%", FontWeights.Bold, Brush("#92400E"), TextAlignment.Center, 8.5));
            totalRow.Cells.Add(CreateCell(activeGuests > 0 ? Money(totalCost / activeGuests) : "0 đ", FontWeights.Bold, Brush("#92400E"), TextAlignment.Right, 8.5));
            body.Rows.Add(totalRow);

            table.RowGroups.Add(body);
            return table;
        }

        private static Table BuildBookingsSummaryTable(
            List<BaoCaoLoiNhuanModel> bookings,
            int activeCount,
            int activeGuests,
            decimal sumDt,
            decimal sumDaThu,
            decimal sumConLai,
            decimal sumCp,
            decimal sumLn,
            decimal sumTs)
        {
            var table = CreateStyledTable(new[] { 66.0, 148.0, 34.0, 86.0, 62.0, 62.0, 56.0, 62.0, 54.0, 108.0 });
            AddHeaderRow(table, new[]
            {
                "Mã ĐK /\nKhởi Hành", "Đoàn Khách & Tour\n(Trạng Thái)", "KH", "Doanh Thu /\nĐã Thu / Nợ",
                "Tiền KS\n(đ)", "Tiền NH\n(đ)", "HDV\n(đ)", "Tiền Xe\n(đ)", "Vé TC\n(đ)", "Tổng CP /\nLợi Nhuận (%)"
            });

            var body = new TableRowGroup();
            bool alt = false;
            foreach (var r in bookings)
            {
                var row = new TableRow { Background = r.IsDaHuy ? Brush("#FEF2F2") : (alt ? Brush("#F8FAFC") : Brushes.White) };
                alt = !alt;
                Brush lnBrush = Brush(r.LoiNhuanTextColor);

                row.Cells.Add(CreateCell($"{r.MaDK}\n{r.NgayKhoiHanhFormatted}", FontWeights.Bold, Brush("#0F172A"), TextAlignment.Center, 7.5));
                row.Cells.Add(CreateCell($"{r.TenDoan}\n{r.TenTour}\n[{r.TrangThaiTour} • {r.TrangThaiDangKy}]", FontWeights.Normal, Brush("#1E293B"), TextAlignment.Left, 7.4));
                row.Cells.Add(CreateCell(r.IsDaHuy ? $"({r.SoLuongKhach})" : r.SoLuongKhach.ToString(), FontWeights.SemiBold, r.IsDaHuy ? Brush("#DC2626") : Brush("#0F172A"), TextAlignment.Center, 7.6));
                row.Cells.Add(CreateCell($"DT: {ShortMoney(r.DoanhThu)}\nThu: {ShortMoney(r.DaThu)}\nNợ: {ShortMoney(r.ConLai)}", FontWeights.SemiBold, Brush("#0284C7"), TextAlignment.Right, 7.3));
                row.Cells.Add(CreateCell(ShortMoney(r.ChiPhiKhachSan), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.4));
                row.Cells.Add(CreateCell(ShortMoney(r.ChiPhiNhaHang), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.4));
                row.Cells.Add(CreateCell(ShortMoney(r.ChiPhiHDV), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.4));
                row.Cells.Add(CreateCell(ShortMoney(r.ChiPhiXe), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.4));
                row.Cells.Add(CreateCell(ShortMoney(r.ChiPhiVeThamQuan), FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.4));
                row.Cells.Add(CreateCell($"CP: {ShortMoney(r.TongChiPhi)}\nLN: {ShortMoney(r.LoiNhuanGop)} ({r.TySuatFormatted})", FontWeights.Bold, lnBrush, TextAlignment.Right, 7.4));
                body.Rows.Add(row);
            }

            decimal sumKs = bookings.Sum(x => x.ChiPhiKhachSan);
            decimal sumNh = bookings.Sum(x => x.ChiPhiNhaHang);
            decimal sumHdv = bookings.Sum(x => x.ChiPhiHDV);
            decimal sumXe = bookings.Sum(x => x.ChiPhiXe);
            decimal sumVe = bookings.Sum(x => x.ChiPhiVeThamQuan);

            var totalRow = new TableRow { Background = Brush("#E2E8F0") };
            totalRow.Cells.Add(CreateCell("TỔNG", FontWeights.Bold, Brush("#0F172A"), TextAlignment.Center, 7.8));
            totalRow.Cells.Add(CreateCell($"{activeCount} đoàn hoạt động", FontWeights.Bold, Brush("#0F172A"), TextAlignment.Left, 7.8));
            totalRow.Cells.Add(CreateCell(activeGuests.ToString(), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Center, 7.8));
            totalRow.Cells.Add(CreateCell($"DT: {ShortMoney(sumDt)}\nThu: {ShortMoney(sumDaThu)}\nNợ: {ShortMoney(sumConLai)}", FontWeights.Bold, Brush("#0284C7"), TextAlignment.Right, 7.4));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumKs), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.5));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumNh), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.5));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumHdv), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.5));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumXe), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.5));
            totalRow.Cells.Add(CreateCell(ShortMoney(sumVe), FontWeights.Bold, Brush("#0F172A"), TextAlignment.Right, 7.5));
            totalRow.Cells.Add(CreateCell($"CP: {ShortMoney(sumCp)}\nLN: {ShortMoney(sumLn)} ({sumTs:F1}%)", FontWeights.Bold, Brush(sumLn < 0 ? "#DC2626" : "#059669"), TextAlignment.Right, 7.5));
            body.Rows.Add(totalRow);

            table.RowGroups.Add(body);
            return table;
        }

        private static void AppendGroupedCostLedgerBlocks(
            FlowDocument doc,
            List<ChiTietChiPhiDichVuItem> items,
            bool includeBookingColumn)
        {
            if (items.Count == 0)
            {
                doc.Blocks.Add(new Paragraph(new Run("Không có khoản chi phí chi tiết nào theo bộ lọc hiện tại.")
                {
                    FontStyle = FontStyles.Italic,
                    Foreground = Brush("#64748B")
                })
                { Margin = new Thickness(0, 4, 0, 8) });
                return;
            }

            decimal grandTotal = items.Sum(x => x.ThanhTien);

            foreach (var grp in CostGroups)
            {
                var groupItems = items.Where(x => IsInGroup(x.NhomDichVu, grp.Key)).ToList();
                if (groupItems.Count == 0) continue;

                decimal subTotal = groupItems.Sum(x => x.ThanhTien);
                double pct = grandTotal > 0 ? (double)(subTotal / grandTotal * 100m) : 0d;

                doc.Blocks.Add(new Paragraph(new Run($"{grp.Title}   —   {groupItems.Count} khoản mục   •   Cộng nhóm: {Money(subTotal)} ({pct:F1}%)")
                {
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brush(grp.AccentHex)
                })
                {
                    Margin = new Thickness(0, 10, 0, 4),
                    Padding = new Thickness(8, 4, 8, 4),
                    Background = Brush(grp.SoftBgHex)
                });

                Table table;
                if (includeBookingColumn)
                {
                    table = CreateStyledTable(new[] { 108.0, 62.0, 184.0, 96.0, 98.0, 96.0, 94.0 });
                    AddHeaderRow(table, new[] { "Mã ĐK / Đoàn", "Mã Phiếu", "Đối Tác / Nội Dung", "Thời Gian", "SL / Quy Cách", "Đơn Giá", "Thành Tiền" });
                }
                else
                {
                    table = CreateStyledTable(new[] { 70.0, 218.0, 106.0, 114.0, 114.0, 116.0 });
                    AddHeaderRow(table, new[] { "Mã Phiếu", "Đối Tác / Nội Dung", "Thời Gian", "SL / Quy Cách", "Đơn Giá", "Thành Tiền" });
                }

                var body = new TableRowGroup();
                bool alt = false;
                foreach (var it in groupItems)
                {
                    var row = new TableRow { Background = it.IsDaHuy ? Brush("#FEF2F2") : (alt ? Brush("#F8FAFC") : Brushes.White) };
                    alt = !alt;

                    if (includeBookingColumn)
                    {
                        row.Cells.Add(CreateCell($"{it.MaDK}\n{it.TenDoan}", FontWeights.SemiBold, Brush("#0F172A"), TextAlignment.Left, 7.5));
                    }
                    row.Cells.Add(CreateCell(it.MaThamChieu, FontWeights.Bold, Brush("#0284C7"), TextAlignment.Center, 7.6));
                    string contentText = string.IsNullOrWhiteSpace(it.GhiChu) ? it.TenDichVu : $"{it.TenDichVu}\n({it.GhiChu})";
                    row.Cells.Add(CreateCell(contentText, FontWeights.SemiBold, Brush("#0F172A"), TextAlignment.Left, 7.6));
                    row.Cells.Add(CreateCell(it.ThoiGianThucHien, FontWeights.Normal, Brush("#334155"), TextAlignment.Center, 7.5));
                    row.Cells.Add(CreateCell(it.SoLuongQuyCach, FontWeights.Normal, Brush("#334155"), TextAlignment.Left, 7.6));
                    row.Cells.Add(CreateCell(it.DonGiaFormatted, FontWeights.Normal, Brush("#334155"), TextAlignment.Right, 7.6));
                    string amountDisplay = it.IsDaHuy ? "0 đ (Đã hủy)" : Money(it.ThanhTien);
                    row.Cells.Add(CreateCell(amountDisplay, FontWeights.Bold, it.IsDaHuy ? Brush("#DC2626") : Brush("#B45309"), TextAlignment.Right, 7.8));
                    body.Rows.Add(row);
                }

                // Dòng cộng nhóm
                int colCount = includeBookingColumn ? 7 : 6;
                var subRow = new TableRow { Background = Brush(grp.SoftBgHex) };
                var mergeCell = CreateCell($"Cộng {grp.Title} ({groupItems.Count} khoản mục)", FontWeights.Bold, Brush(grp.AccentHex), TextAlignment.Right, 8.2);
                mergeCell.ColumnSpan = colCount - 1;
                subRow.Cells.Add(mergeCell);
                subRow.Cells.Add(CreateCell(Money(subTotal), FontWeights.Bold, Brush(grp.AccentHex), TextAlignment.Right, 8.4));
                body.Rows.Add(subRow);

                table.RowGroups.Add(body);
                doc.Blocks.Add(table);
            }

            // Dải tổng cộng toàn bộ bảng kê
            var grandBox = new Border
            {
                Background = Brush("#0F172A"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 10, 0, 4)
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var leftTxt = new TextBlock
            {
                Text = $"TỔNG CỘNG BẢNG KÊ CHI PHÍ VẬN HÀNH ({items.Count} KHOẢN MỤC)",
                FontSize = 9.8,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };
            var rightTxt = new TextBlock
            {
                Text = Money(grandTotal),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#FCD34D"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(leftTxt, 0);
            Grid.SetColumn(rightTxt, 1);
            g.Children.Add(leftTxt);
            g.Children.Add(rightTxt);
            grandBox.Child = g;
            doc.Blocks.Add(new BlockUIContainer(grandBox) { Margin = new Thickness(0) });
        }

        private static BlockUIContainer BuildSignatureBlock()
        {
            var g = new Grid { Margin = new Thickness(0, 20, 0, 0) };
            for (int i = 0; i < 3; i++)
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            string creator = UserSession.CurrentUser?.HoTen ?? "";
            var cols = new[]
            {
                ("NGƯỜI LẬP BIỂU", "(Ký, ghi rõ họ tên)", creator),
                ("KẾ TOÁN TRƯỞNG", "(Ký, ghi rõ họ tên)", ""),
                ("GIÁM ĐỐC ĐIỀU HÀNH", "(Ký, đóng dấu)", "")
            };

            for (int i = 0; i < 3; i++)
            {
                var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                sp.Children.Add(new TextBlock { Text = cols[i].Item1, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush("#0F172A"), HorizontalAlignment = HorizontalAlignment.Center });
                sp.Children.Add(new TextBlock { Text = cols[i].Item2, FontSize = 8, FontStyle = FontStyles.Italic, Foreground = Brush("#64748B"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 34) });
                if (!string.IsNullOrWhiteSpace(cols[i].Item3))
                {
                    sp.Children.Add(new TextBlock { Text = cols[i].Item3, FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = Brush("#0F172A"), HorizontalAlignment = HorizontalAlignment.Center });
                }
                Grid.SetColumn(sp, i);
                g.Children.Add(sp);
            }

            return new BlockUIContainer(g) { Margin = new Thickness(0) };
        }

        private static Table CreateStyledTable(double[] weights)
        {
            var table = new Table
            {
                CellSpacing = 0,
                BorderBrush = Brush("#CBD5E1"),
                BorderThickness = new Thickness(0.6),
                Margin = new Thickness(0, 0, 0, 6)
            };
            double totalWeight = weights.Sum();
            double usableWidth = 738.0;
            foreach (double w in weights)
            {
                table.Columns.Add(new TableColumn { Width = new GridLength(usableWidth * (w / totalWeight)) });
            }
            return table;
        }

        private static void AddHeaderRow(Table table, string[] headers)
        {
            var headerGroup = new TableRowGroup();
            var headerRow = new TableRow { Background = Brush("#1E293B") };
            foreach (string h in headers)
            {
                headerRow.Cells.Add(CreateCell(h, FontWeights.Bold, Brushes.White, TextAlignment.Center, 7.8));
            }
            headerGroup.Rows.Add(headerRow);
            table.RowGroups.Add(headerGroup);
        }

        private static TableCell CreateCell(string text, FontWeight weight, Brush foreground, TextAlignment align, double fontSize = 8.2)
        {
            var p = new Paragraph(new Run(text) { FontWeight = weight, Foreground = foreground, FontSize = fontSize })
            {
                TextAlignment = align,
                Margin = new Thickness(3.5, 4, 3.5, 4),
                LineHeight = fontSize * 1.32
            };
            return new TableCell(p)
            {
                BorderBrush = Brush("#CBD5E1"),
                BorderThickness = new Thickness(0.4)
            };
        }

        private static Grid MakeInfoLine(string key, string value)
        {
            var g = new Grid { Margin = new Thickness(0, 1.5, 0, 1.5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(122) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var tKey = new TextBlock { Text = key, FontSize = 8.8, Foreground = Brush("#475569") };
            var tVal = new TextBlock { Text = value, FontSize = 8.8, FontWeight = FontWeights.SemiBold, Foreground = Brush("#0F172A"), TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(tKey, 0);
            Grid.SetColumn(tVal, 1);
            g.Children.Add(tKey);
            g.Children.Add(tVal);
            return g;
        }

        private static bool IsInGroup(string nhomDichVu, string groupKey)
        {
            if (string.Equals(nhomDichVu, groupKey, StringComparison.OrdinalIgnoreCase)) return true;
            if (groupKey == "Phương tiện xe" && nhomDichVu.Contains("xe", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string GetTopCostCategoryName(List<ChiTietChiPhiDichVuItem> items)
        {
            var top = CostGroups
                .Select(g => new { g.Key, Total = items.Where(x => IsInGroup(x.NhomDichVu, g.Key)).Sum(x => x.ThanhTien) })
                .OrderByDescending(x => x.Total)
                .FirstOrDefault();
            return top == null || top.Total == 0 ? "Chưa phát sinh" : top.Key;
        }

        private static string GetTopCostCategoryAmount(List<ChiTietChiPhiDichVuItem> items, decimal grandTotal)
        {
            var top = CostGroups
                .Select(g => new { g.Key, Total = items.Where(x => IsInGroup(x.NhomDichVu, g.Key)).Sum(x => x.ThanhTien) })
                .OrderByDescending(x => x.Total)
                .FirstOrDefault();
            if (top == null || top.Total == 0) return "0 đ (0.0%)";
            double pct = grandTotal > 0 ? (double)(top.Total / grandTotal * 100m) : 0d;
            return $"{Money(top.Total)} ({pct:F1}%)";
        }
    }
}
