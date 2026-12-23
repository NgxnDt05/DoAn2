using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TourManagerPro.Models;
using TourManagerPro.Services;
using TourManagerPro.Views;

namespace TourManagerPro.Helpers
{
    /// <summary>
    /// Tự động dựng Brochure Giới thiệu Tour có hình ảnh trực quan và Hóa đơn Khách hàng chuẩn A4 (WPF FlowDocument -> PDF).
    /// </summary>
    public static class PdfExportHelper
    {
        private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
        private static string Money(decimal v) => v.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        // =========================================================================
        // 1. BROCHURE PDF GIỚI THIỆU TỔNG QUAN TOUR DU LỊCH (TỰ ĐỘNG KÈM HÌNH ẢNH)
        // =========================================================================
        public static FlowDocument BuildTourBrochureDocument(
            TourModel tour,
            List<TourKhachSanModel> hotels,
            List<TourNhaHangModel> restaurants,
            List<TourDiaDiemModel> itinerary,
            string? tenHdvMacDinh = null)
        {
            var doc = new FlowDocument
            {
                PageWidth = 794,
                ColumnWidth = 794,
                PagePadding = new Thickness(38, 34, 38, 34),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11.5,
                Foreground = Brush("#0F172A"),
                Background = Brushes.White
            };

            // --- HERO HEADER BANNER ---
            var heroBorder = new Border
            {
                Background = Brush("#0F172A"),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 18, 22, 18),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftStack = new StackPanel();
            var brandRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var logoBmp = ImageAssetHelper.LoadAppLogoBitmap();
            if (logoBmp != null)
            {
                var logoHolder = new Border
                {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(17),
                    Background = Brushes.White,
                    Padding = new Thickness(3),
                    Margin = new Thickness(0, 0, 10, 0),
                    Child = new Image { Source = logoBmp, Stretch = Stretch.Uniform }
                };
                brandRow.Children.Add(logoHolder);
            }
            var brandTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            brandTextStack.Children.Add(new TextBlock { Text = "BẠC LIÊU TRAVEL • TOUR MANAGER PRO", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brush("#34D399") });
            brandTextStack.Children.Add(new TextBlock { Text = $"CẨM NANG GIỚI THIỆU CHƯƠNG TRÌNH TOUR • MÃ: {tour.MaTour}", FontSize = 9.5, Foreground = Brush("#CBD5E1") });
            brandRow.Children.Add(brandTextStack);
            leftStack.Children.Add(brandRow);

            leftStack.Children.Add(new TextBlock
            {
                Text = tour.TenTour.ToUpperInvariant(),
                FontSize = 17.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 16, 8)
            });

            var metaRow = new WrapPanel();
            metaRow.Children.Add(MakePill($"⏱ {tour.ThoiLuongDisplay}", "#1E293B", "#E2E8F0"));
            metaRow.Children.Add(MakePill($"🏷 {tour.PhanLoai}", "#1E293B", "#38BDF8"));
            metaRow.Children.Add(MakePill($"☀ {tour.MuaDuLich}", "#1E293B", "#F9A8D4"));
            metaRow.Children.Add(MakePill($"👥 Quy mô tối đa {tour.SoCho} khách", "#1E293B", "#FDE68A"));
            leftStack.Children.Add(metaRow);
            Grid.SetColumn(leftStack, 0);
            heroGrid.Children.Add(leftStack);

            // Price Highlight Card on Right
            var priceBox = new Border
            {
                Background = Brush("#10B981"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                VerticalAlignment = VerticalAlignment.Center
            };
            var priceStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            priceStack.Children.Add(new TextBlock { Text = "GIÁ VÉ TRỌN GÓI", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = Brush("#ECFDF5"), HorizontalAlignment = HorizontalAlignment.Center });
            priceStack.Children.Add(new TextBlock { Text = Money(tour.DonGia), FontSize = 18, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 2) });
            priceStack.Children.Add(new TextBlock { Text = "/ 01 Khách", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Brush("#D1FAE5"), HorizontalAlignment = HorizontalAlignment.Center });
            priceBox.Child = priceStack;
            Grid.SetColumn(priceBox, 1);
            heroGrid.Children.Add(priceBox);

            heroBorder.Child = heroGrid;
            doc.Blocks.Add(new BlockUIContainer(heroBorder) { Margin = new Thickness(0) });

            // --- I. GIỚI THIỆU TỔNG QUAN HÀNH TRÌNH ---
            doc.Blocks.Add(MakeSectionHeading("I. GIỚI THIỆU TỔNG QUAN HÀNH TRÌNH"));
            string descText = tour.GhiChu == "không có"
                ? $"Hành trình {tour.TenTour} ({tour.ThoiLuongDisplay}) đưa du khách khám phá vẻ đẹp văn hóa, ẩm thực và cảnh sắc đặc trưng của vùng đất Bạc Liêu cùng đội ngũ hướng dẫn viên chuyên nghiệp và hệ thống dịch vụ đối tác được tuyển chọn kỹ lưỡng."
                : $"{tour.GhiChu} Chuyến đi kéo dài {tour.ThoiLuongDisplay} được thiết kế trọn gói từ lưu trú, ẩm thực đặc sản địa phương đến phương tiện đưa đón tiện nghi, mang lại trải nghiệm trọn vẹn và thoải mái nhất cho du khách.";
            if (tour.DiemNhanMua != "không có")
            {
                descText += $"\n★ Điểm nhấn {tour.MuaDuLich}: {tour.DiemNhanMua}.";
            }

            var introBorder = new Border
            {
                Background = Brush("#F8FAFC"),
                BorderBrush = Brush("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 10, 14, 10),
                Child = new TextBlock
                {
                    Text = descText,
                    FontSize = 11.5,
                    Foreground = Brush("#334155"),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 19
                }
            };
            doc.Blocks.Add(new BlockUIContainer(introBorder) { Margin = new Thickness(0, 0, 0, 14) });

            // --- II. KHÁM PHÁ ĐIỂM ĐẾN & HÌNH ẢNH TRỰC QUAN ---
            doc.Blocks.Add(MakeSectionHeading($"II. ĐIỂM ĐẾN NỔI BẬT TRONG HÀNH TRÌNH ({itinerary.Count} ĐIỂM THAM QUAN)"));

            if (itinerary.Count == 0)
            {
                doc.Blocks.Add(new Paragraph(new Run("Lộ trình điểm tham quan đang được cập nhật.")) { FontStyle = FontStyles.Italic, Foreground = Brush("#64748B") });
            }
            else
            {
                var ordered = itinerary.OrderBy(x => x.ThuTuThamQuan).ToList();
                // Render từng cặp 2 thẻ ảnh trực quan trên 1 hàng để ngắt trang PDF tự nhiên và đẹp mắt
                for (int i = 0; i < ordered.Count; i += 2)
                {
                    var rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var cardLeft = BuildAttractionVisualCard(ordered[i]);
                    Grid.SetColumn(cardLeft, 0);
                    rowGrid.Children.Add(cardLeft);

                    if (i + 1 < ordered.Count)
                    {
                        var cardRight = BuildAttractionVisualCard(ordered[i + 1]);
                        Grid.SetColumn(cardRight, 2);
                        rowGrid.Children.Add(cardRight);
                    }

                    doc.Blocks.Add(new BlockUIContainer(rowGrid) { Margin = new Thickness(0) });
                }
            }

            // --- III. TIÊU CHUẨN DỊCH VỤ TRỌN GÓI CỦA TOUR ---
            doc.Blocks.Add(MakeSectionHeading("III. TIÊU CHUẨN DỊCH VỤ TRỌN GÓI BAO GỒM"));

            var svcTable = new Table { CellSpacing = 0, BorderBrush = Brush("#CBD5E1"), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 14) };
            svcTable.Columns.Add(new TableColumn { Width = new GridLength(145) });
            svcTable.Columns.Add(new TableColumn { Width = new GridLength(385) });
            svcTable.Columns.Add(new TableColumn { Width = new GridLength(180) });

            var rg = new TableRowGroup();
            var hdrRow = new TableRow { Background = Brush("#0F172A") };
            hdrRow.Cells.Add(MakeCell("Hạng mục dịch vụ", true, Brushes.White));
            hdrRow.Cells.Add(MakeCell("Tiêu chuẩn phục vụ trong gói Tour", true, Brushes.White));
            hdrRow.Cells.Add(MakeCell("Ghi chú / Quy cách", true, Brushes.White));
            rg.Rows.Add(hdrRow);

            // 1. Lưu trú
            if (hotels.Count > 0)
            {
                foreach (var ks in hotels)
                {
                    var r = new TableRow { Background = Brush("#FFFFFF") };
                    r.Cells.Add(MakeCell("Lưu trú Khách sạn", true, Brush("#0369A1")));
                    r.Cells.Add(MakeCell($"{ks.TenKS} ({ks.HangSaoDisplay}) — Hạng phòng: {ks.TenLoaiPhong}", false, Brush("#0F172A")));
                    r.Cells.Add(MakeCell($"{ks.SoDem} đêm • {ks.SoKhachMoiPhong} khách/phòng", false, Brush("#475569")));
                    rg.Rows.Add(r);
                }
            }
            else
            {
                var r = new TableRow { Background = Brush("#FFFFFF") };
                r.Cells.Add(MakeCell("Lưu trú Khách sạn", true, Brush("#0369A1")));
                r.Cells.Add(MakeCell("Tour đi về trong ngày (không lưu trú đêm)", false, Brush("#475569")));
                r.Cells.Add(MakeCell("—", false, Brush("#64748B")));
                rg.Rows.Add(r);
            }

            // 2. Ẩm thực
            if (restaurants.Count > 0)
            {
                foreach (var nh in restaurants)
                {
                    var r = new TableRow { Background = Brush("#F8FAFC") };
                    r.Cells.Add(MakeCell("Ẩm thực Nhà hàng", true, Brush("#B45309")));
                    r.Cells.Add(MakeCell($"{nh.TenNH} ({nh.SoBuaAn} bữa {nh.BuaAn})", false, Brush("#0F172A")));
                    r.Cells.Add(MakeCell(string.IsNullOrWhiteSpace(nh.DacSan) ? "Thực đơn đặc sản Bạc Liêu" : nh.DacSan, false, Brush("#475569")));
                    rg.Rows.Add(r);
                }
            }

            // 3. Phương tiện
            var ptRow = new TableRow { Background = Brush("#FFFFFF") };
            ptRow.Cells.Add(MakeCell("Phương tiện đưa đón", true, Brush("#047857")));
            ptRow.Cells.Add(MakeCell($"{tour.LoaiPhuongTienMacDinh} đời mới, máy lạnh suốt tuyến", false, Brush("#0F172A")));
            ptRow.Cells.Add(MakeCell($"Phục vụ {Math.Max(1, tour.SoNgay)} ngày", false, Brush("#475569")));
            rg.Rows.Add(ptRow);

            // 4. Hướng dẫn viên
            var hdvRow = new TableRow { Background = Brush("#F8FAFC") };
            hdvRow.Cells.Add(MakeCell("Hướng dẫn viên", true, Brush("#7C3AED")));
            hdvRow.Cells.Add(MakeCell(string.IsNullOrWhiteSpace(tenHdvMacDinh) ? "HDV chuyên tuyến Bạc Liêu giàu kinh nghiệm, thuyết minh suốt tuyến" : $"HDV phụ trách: {tenHdvMacDinh} — nhiệt tình, am hiểu văn hóa địa phương", false, Brush("#0F172A")));
            hdvRow.Cells.Add(MakeCell("Chăm sóc đoàn 24/7", false, Brush("#475569")));
            rg.Rows.Add(hdvRow);

            // 5. Vé tham quan
            decimal tongVe = itinerary.Sum(x => x.GiaVe);
            var veRow = new TableRow { Background = Brush("#FFFFFF") };
            veRow.Cells.Add(MakeCell("Vé thắng cảnh", true, Brush("#BE185D")));
            veRow.Cells.Add(MakeCell($"Bao gồm vé vào cổng toàn bộ {itinerary.Count} điểm tham quan theo lộ trình", false, Brush("#0F172A")));
            veRow.Cells.Add(MakeCell(tongVe <= 0 ? "Miễn phí vào cổng" : $"Trị giá {Money(tongVe)}/khách", false, Brush("#475569")));
            rg.Rows.Add(veRow);

            svcTable.RowGroups.Add(rg);
            doc.Blocks.Add(svcTable);

            // --- IV. THÔNG TIN LIÊN HỆ & ĐĂNG KÝ ---
            var footerBorder = new Border
            {
                Background = Brush("#ECFDF5"),
                BorderBrush = Brush("#A7F3D0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var fStack = new StackPanel();
            fStack.Children.Add(new TextBlock { Text = "THÔNG TIN TƯ VẤN & ĐĂNG KÝ TOUR — CÔNG TY DU LỊCH BẠC LIÊU (TOUR MANAGER PRO)", FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = Brush("#065F46") });
            fStack.Children.Add(new TextBlock
            {
                Text = $"• Địa chỉ: Trung tâm TP. Bạc Liêu, Tỉnh Bạc Liêu   • Hotline đặt tour: 0912.000.111   • Email: admin@baclieutour.vn\n• Chính sách: Đặt cọc tối thiểu 30% giá trị hợp đồng khi đăng ký; thanh toán đủ 100% trước ngày khởi hành. Ngày xuất brochure: {DateTime.Now:dd/MM/yyyy}.",
                FontSize = 10,
                Foreground = Brush("#047857"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            footerBorder.Child = fStack;
            doc.Blocks.Add(new BlockUIContainer(footerBorder) { Margin = new Thickness(0) });

            return doc;
        }

        private static Border BuildAttractionVisualCard(TourDiaDiemModel spot)
        {
            var card = new Border
            {
                Background = Brushes.White,
                BorderBrush = Brush("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8)
            };
            var sp = new StackPanel();

            // Image Frame (16:9 visual preview)
            var imgContainer = new Border
            {
                Height = 148,
                CornerRadius = new CornerRadius(7),
                Background = Brush("#E2E8F0"),
                ClipToBounds = true,
                Margin = new Thickness(0, 0, 0, 8)
            };
            var bmp = ImageAssetHelper.LoadBitmapSafe(spot.HinhAnh, decodePixelWidth: 520);
            if (bmp != null)
            {
                imgContainer.Child = new Image
                {
                    Source = bmp,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else
            {
                imgContainer.Child = new TextBlock
                {
                    Text = spot.TenDiaDiem,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brush("#475569"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(10)
                };
            }
            sp.Children.Add(imgContainer);

            // Title + Step Badge
            var titleRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var stepBadge = new Border
            {
                Background = Brush("#0284C7"),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = $"#{spot.ThuTuThamQuan}", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White }
            };
            Grid.SetColumn(stepBadge, 0);
            titleRow.Children.Add(stepBadge);

            var nameTxt = new TextBlock
            {
                Text = spot.TenDiaDiem,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#0F172A"),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(nameTxt, 1);
            titleRow.Children.Add(nameTxt);
            sp.Children.Add(titleRow);

            // Description / Activity Note
            string body = !string.IsNullOrWhiteSpace(spot.MoTa) && spot.MoTa != "không có"
                ? spot.MoTa
                : (spot.GhiChu != "không có" ? spot.GhiChu : "Điểm dừng chân tham quan, chụp hình và tìm hiểu văn hóa địa phương Bạc Liêu.");
            sp.Children.Add(new TextBlock
            {
                Text = body,
                FontSize = 9.8,
                Foreground = Brush("#475569"),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 14.5,
                Margin = new Thickness(0, 0, 0, 5)
            });

            // Ticket info footer
            sp.Children.Add(new TextBlock
            {
                Text = spot.GiaVe <= 0 ? "✓ Tham quan miễn phí vé vào cổng" : $"✓ Đã gồm vé vào cổng ({Money(spot.GiaVe)}/khách)",
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush("#059669")
            });

            card.Child = sp;
            return card;
        }

        // =========================================================================
        // 2. HÓA ĐƠN THANH TOÁN / BIÊN NHẬN ĐẶT TOUR CHO KHÁCH HÀNG (PDF)
        // =========================================================================
        public static FlowDocument BuildCustomerInvoiceDocument(
            DangKyTourModel booking,
            TourModel? tour,
            List<TourKhachSanModel> tourHotels,
            List<TourNhaHangModel> tourRestaurants,
            List<TourDiaDiemModel> tourPlaces)
        {
            var doc = new FlowDocument
            {
                PageWidth = 794,
                ColumnWidth = 794,
                PagePadding = new Thickness(42, 36, 42, 36),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11.5,
                Foreground = Brush("#0F172A"),
                Background = Brushes.White
            };

            // --- 1. COMPANY HEADER ---
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var logoBmp = ImageAssetHelper.LoadAppLogoBitmap();
            if (logoBmp != null)
            {
                var logoBox = new Border
                {
                    Width = 54,
                    Height = 54,
                    CornerRadius = new CornerRadius(27),
                    BorderBrush = Brush("#CBD5E1"),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(4),
                    Margin = new Thickness(0, 0, 14, 0),
                    Child = new Image { Source = logoBmp, Stretch = Stretch.Uniform }
                };
                Grid.SetColumn(logoBox, 0);
                headerGrid.Children.Add(logoBox);
            }

            var compStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            compStack.Children.Add(new TextBlock { Text = "CÔNG TY DU LỊCH BẠC LIÊU — TOUR MANAGER PRO", FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = Brush("#0F172A") });
            compStack.Children.Add(new TextBlock { Text = "Địa chỉ: Trung tâm TP. Bạc Liêu, Tỉnh Bạc Liêu", FontSize = 10, Foreground = Brush("#475569") });
            compStack.Children.Add(new TextBlock { Text = "Hotline: 0912.000.111  •  Email: admin@baclieutour.vn  •  MST: 1900686868", FontSize = 10, Foreground = Brush("#475569") });
            Grid.SetColumn(compStack, 1);
            headerGrid.Children.Add(compStack);

            var invMeta = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            invMeta.Children.Add(new TextBlock { Text = $"Số HĐ: HD-{booking.MaDK}", FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Brush("#0284C7"), HorizontalAlignment = HorizontalAlignment.Right });
            invMeta.Children.Add(new TextBlock { Text = $"Ngày lập phiếu: {booking.NgayTao:dd/MM/yyyy} • In lúc: {DateTime.Now:dd/MM/yyyy HH:mm}", FontSize = 9.5, Foreground = Brush("#475569"), HorizontalAlignment = HorizontalAlignment.Right });
            invMeta.Children.Add(new TextBlock { Text = $"Trạng thái: {booking.TrangThaiDisplay}", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Brush(booking.TrangThaiTextColor), HorizontalAlignment = HorizontalAlignment.Right });
            Grid.SetColumn(invMeta, 2);
            headerGrid.Children.Add(invMeta);

            doc.Blocks.Add(new BlockUIContainer(headerGrid) { Margin = new Thickness(0) });
            doc.Blocks.Add(new BlockUIContainer(new Border { Height = 2, Background = Brush("#0F172A"), Margin = new Thickness(0, 0, 0, 14) }) { Margin = new Thickness(0) });

            // --- 2. INVOICE TITLE ---
            string invoiceTitle = booking.TrangThaiDisplay switch
            {
                "Đã thanh toán đủ" => "HÓA ĐƠN THANH TOÁN DỊCH VỤ TOUR DU LỊCH",
                "Đã hủy" => "PHIẾU XÁC NHẬN HỦY ĐĂNG KÝ TOUR DU LỊCH",
                _ => "PHIẾU XÁC NHẬN ĐẶT TOUR & BIÊN NHẬN ĐẶT CỌC"
            };
            doc.Blocks.Add(new Paragraph(new Run(invoiceTitle))
            {
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#0F172A"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });
            doc.Blocks.Add(new Paragraph(new Run($"(Liên giao cho Khách hàng — Mã phiếu đăng ký: {booking.MaDK})"))
            {
                FontSize = 10.5,
                FontStyle = FontStyles.Italic,
                Foreground = Brush("#64748B"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 16)
            });

            // --- 3. CUSTOMER INFO BOX ---
            var custBorder = new Border
            {
                Background = Brush("#F8FAFC"),
                BorderBrush = Brush("#CBD5E1"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 16)
            };
            var custGrid = new Grid();
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            custGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var cLeft = new StackPanel();
            cLeft.Children.Add(MakeKeyValueLine("Khách hàng đại diện:", booking.TenKhach));
            cLeft.Children.Add(MakeKeyValueLine("Đoàn / Doanh nghiệp:", string.IsNullOrWhiteSpace(booking.TenDoan) ? booking.TenKhach : booking.TenDoan));
            cLeft.Children.Add(MakeKeyValueLine("Số điện thoại:", booking.SoDienThoai));
            Grid.SetColumn(cLeft, 0);
            custGrid.Children.Add(cLeft);

            var cRight = new StackPanel();
            string creatorName = !string.IsNullOrWhiteSpace(booking.NguoiTao)
                ? booking.NguoiTao
                : (UserSession.CurrentUser?.HoTen ?? "Nhân viên kinh doanh");
            cRight.Children.Add(MakeKeyValueLine("Email liên hệ:", string.IsNullOrWhiteSpace(booking.Email) ? "không có" : booking.Email));
            cRight.Children.Add(MakeKeyValueLine("Hình thức thanh toán:", booking.PhuongThucThanhToan));
            cRight.Children.Add(MakeKeyValueLine("Nhân viên lập phiếu:", creatorName));
            Grid.SetColumn(cRight, 2);
            custGrid.Children.Add(cRight);

            custBorder.Child = custGrid;
            doc.Blocks.Add(new BlockUIContainer(custBorder) { Margin = new Thickness(0) });

            // --- 4. BILLING TABLE ---
            var table = new Table { CellSpacing = 0, BorderBrush = Brush("#CBD5E1"), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 14) };
            table.Columns.Add(new TableColumn { Width = new GridLength(42) });
            table.Columns.Add(new TableColumn { Width = new GridLength(270) });
            table.Columns.Add(new TableColumn { Width = new GridLength(120) });
            table.Columns.Add(new TableColumn { Width = new GridLength(60) });
            table.Columns.Add(new TableColumn { Width = new GridLength(105) });
            table.Columns.Add(new TableColumn { Width = new GridLength(110) });

            var rg = new TableRowGroup();
            var hRow = new TableRow { Background = Brush("#0F172A") };
            hRow.Cells.Add(MakeCell("STT", true, Brushes.White, TextAlignment.Center));
            hRow.Cells.Add(MakeCell("Tên chương trình Tour & Lịch trình", true, Brushes.White));
            hRow.Cells.Add(MakeCell("Phương tiện", true, Brushes.White));
            hRow.Cells.Add(MakeCell("SL", true, Brushes.White, TextAlignment.Center));
            hRow.Cells.Add(MakeCell("Đơn giá", true, Brushes.White, TextAlignment.Right));
            hRow.Cells.Add(MakeCell("Thành tiền", true, Brushes.White, TextAlignment.Right));
            rg.Rows.Add(hRow);

            var itemRow = new TableRow { Background = Brushes.White };
            itemRow.Cells.Add(MakeCell("01", true, Brush("#0F172A"), TextAlignment.Center));
            itemRow.Cells.Add(MakeCell($"[{booking.MaTour}] {booking.TenTour}\nKhởi hành: {booking.NgayKhoiHanhFormatted} → Kết thúc: {booking.NgayKetThucFormatted}", false, Brush("#0F172A")));
            itemRow.Cells.Add(MakeCell(booking.LoaiPhuongTien, false, Brush("#0369A1")));
            itemRow.Cells.Add(MakeCell($"{booking.SoLuongKhach} khách", true, Brush("#0F172A"), TextAlignment.Center));
            itemRow.Cells.Add(MakeCell(Money(booking.DonGia), false, Brush("#0F172A"), TextAlignment.Right));
            itemRow.Cells.Add(MakeCell(Money(booking.TongTien), true, Brush("#0284C7"), TextAlignment.Right));
            rg.Rows.Add(itemRow);

            table.RowGroups.Add(rg);
            doc.Blocks.Add(table);

            // --- 5. INCLUDED PACKAGE SERVICES SUMMARY ---
            var pkgLines = new List<string>();
            if (tourHotels.Count > 0)
                pkgLines.Add("• Lưu trú: " + string.Join("; ", tourHotels.Select(k => $"{k.TenKS} ({k.TenLoaiPhong}, {k.SoDem} đêm)")));
            if (tourRestaurants.Count > 0)
                pkgLines.Add("• Ẩm thực: " + string.Join("; ", tourRestaurants.Select(n => $"{n.TenNH} ({n.SoBuaAn} bữa {n.BuaAn})")));
            if (tourPlaces.Count > 0)
                pkgLines.Add("• Điểm tham quan: " + string.Join(" → ", tourPlaces.OrderBy(p => p.ThuTuThamQuan).Select(p => p.TenDiaDiem)));
            if (booking.GhiChu != "không có")
                pkgLines.Add($"• Yêu cầu riêng của khách: {booking.GhiChu}");

            if (pkgLines.Count > 0)
            {
                var pkgBox = new Border
                {
                    Background = Brush("#F0F9FF"),
                    BorderBrush = Brush("#BAE6FD"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(0, 0, 0, 14)
                };
                var pStack = new StackPanel();
                pStack.Children.Add(new TextBlock { Text = "DỊCH VỤ TRỌN GÓI BAO GỒM TRONG VÉ TOUR:", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brush("#0369A1"), Margin = new Thickness(0, 0, 0, 4) });
                pStack.Children.Add(new TextBlock { Text = string.Join("\n", pkgLines), FontSize = 10, Foreground = Brush("#334155"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
                pkgBox.Child = pStack;
                doc.Blocks.Add(new BlockUIContainer(pkgBox) { Margin = new Thickness(0) });
            }

            // --- 6. TOTALS & AMOUNT IN WORDS ---
            var totBorder = new Border
            {
                Background = Brush("#FFFFFF"),
                BorderBrush = Brush("#CBD5E1"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 22)
            };
            var totStack = new StackPanel();
            totStack.Children.Add(MakeMoneyRow("TỔNG GIÁ TRỊ HỢP ĐỒNG TOUR:", Money(booking.TongTien), "#0F172A", 12.5, true));
            totStack.Children.Add(MakeMoneyRow("Số tiền khách đã thanh toán / đặt cọc:", Money(booking.TienCoc), "#059669", 12, true));
            totStack.Children.Add(new Border { Height = 1, Background = Brush("#E2E8F0"), Margin = new Thickness(0, 6, 0, 6) });
            totStack.Children.Add(MakeMoneyRow("SỐ TIỀN CÒN LẠI PHẢI THANH TOÁN:", Money(booking.ConLai), booking.ConLai > 0 ? "#D97706" : "#059669", 13.5, true));

            totStack.Children.Add(new TextBlock
            {
                Text = $"Bằng chữ (Tổng giá trị): {NumberToVietnameseWords((long)Math.Round(booking.TongTien))}.",
                FontSize = 10.5,
                FontStyle = FontStyles.Italic,
                Foreground = Brush("#475569"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            });
            totBorder.Child = totStack;
            doc.Blocks.Add(new BlockUIContainer(totBorder) { Margin = new Thickness(0) });

            // --- 7. SIGNATURES ---
            var sigGrid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            sigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var sigCust = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sigCust.Children.Add(new TextBlock { Text = "ĐẠI DIỆN KHÁCH HÀNG", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            sigCust.Children.Add(new TextBlock { Text = "(Ký và ghi rõ họ tên)", FontSize = 9.5, FontStyle = FontStyles.Italic, Foreground = Brush("#64748B"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 48) });
            sigCust.Children.Add(new TextBlock { Text = booking.TenKhach, FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
            Grid.SetColumn(sigCust, 0);
            sigGrid.Children.Add(sigCust);

            var sigComp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sigComp.Children.Add(new TextBlock { Text = "ĐẠI DIỆN CÔNG TY / NGƯỜI LẬP HÓA ĐƠN", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            sigComp.Children.Add(new TextBlock { Text = "(Ký, đóng dấu và ghi rõ họ tên)", FontSize = 9.5, FontStyle = FontStyles.Italic, Foreground = Brush("#64748B"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 48) });
            sigComp.Children.Add(new TextBlock { Text = UserSession.CurrentUser?.HoTen ?? "Quản Trị Viên Hệ Thống", FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
            Grid.SetColumn(sigComp, 1);
            sigGrid.Children.Add(sigComp);

            doc.Blocks.Add(new BlockUIContainer(sigGrid) { Margin = new Thickness(0) });

            return doc;
        }

        public static void ShowPreview(FlowDocument doc, string title, string jobName, Window? owner)
        {
            var win = new PdfPreviewWindow(doc, title, jobName);
            if (owner != null) win.Owner = owner;
            win.ShowDialog();
        }

        // =========================================================================
        // UI & FORMATTING HELPERS
        // =========================================================================
        private static Paragraph MakeSectionHeading(string text)
        {
            return new Paragraph(new Run(text))
            {
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Brush("#0F172A"),
                BorderBrush = Brush("#10B981"),
                BorderThickness = new Thickness(4, 0, 0, 0),
                Padding = new Thickness(8, 2, 0, 2),
                Margin = new Thickness(0, 4, 0, 8)
            };
        }

        private static Border MakePill(string text, string bgHex, string fgHex)
        {
            return new Border
            {
                Background = Brush(bgHex),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 6, 4),
                Child = new TextBlock { Text = text, FontSize = 9.8, FontWeight = FontWeights.SemiBold, Foreground = Brush(fgHex) }
            };
        }

        private static TableCell MakeCell(string text, bool isBold, Brush fg, TextAlignment align = TextAlignment.Left)
        {
            return new TableCell(new Paragraph(new Run(text))
            {
                FontSize = 10.5,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = fg,
                TextAlignment = align,
                Margin = new Thickness(0)
            })
            {
                Padding = new Thickness(8, 6, 8, 6),
                BorderBrush = Brush("#E2E8F0"),
                BorderThickness = new Thickness(0, 0, 1, 1)
            };
        }

        private static Grid MakeKeyValueLine(string key, string value)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tKey = new TextBlock { Text = key, FontSize = 10.5, Foreground = Brush("#64748B") };
            var tVal = new TextBlock { Text = value, FontSize = 10.8, FontWeight = FontWeights.SemiBold, Foreground = Brush("#0F172A"), TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(tKey, 0);
            Grid.SetColumn(tVal, 1);
            g.Children.Add(tKey);
            g.Children.Add(tVal);
            return g;
        }

        private static Grid MakeMoneyRow(string label, string amount, string colorHex, double fontSize, bool bold)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lbl = new TextBlock { Text = label, FontSize = fontSize - 0.5, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, Foreground = Brush("#334155") };
            var val = new TextBlock { Text = amount, FontSize = fontSize, FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold, Foreground = Brush(colorHex) };
            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(val, 1);
            g.Children.Add(lbl);
            g.Children.Add(val);
            return g;
        }

        public static string NumberToVietnameseWords(long number)
        {
            if (number == 0) return "Không đồng";
            if (number < 0) return "Âm " + NumberToVietnameseWords(-number);

            string[] digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
            string[] subUnits = { "", "nghìn", "triệu" };

            var groups = new List<int>();
            long temp = number;
            while (temp > 0)
            {
                groups.Add((int)(temp % 1000));
                temp /= 1000;
            }

            var sb = new StringBuilder();
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                int g = groups[i];
                int unitIdx = i % 3;
                int billionCount = i / 3;

                if (g == 0)
                {
                    // Vẫn gắn chữ "tỷ" nếu cả nhóm tỷ phía trên có giá trị (vd: 1.000.000.000.000 = một nghìn tỷ)
                    if (unitIdx == 0 && billionCount > 0 && sb.Length > 0 &&
                        (i + 1 < groups.Count && groups[i + 1] > 0 || i + 2 < groups.Count && groups[i + 2] > 0))
                    {
                        for (int b = 0; b < billionCount; b++) sb.Append("tỷ ");
                    }
                    continue;
                }

                int tram = g / 100;
                int chuc = (g % 100) / 10;
                int donvi = g % 10;
                bool hasHigherGroup = i < groups.Count - 1;

                if (tram > 0 || hasHigherGroup)
                {
                    sb.Append(digits[tram]).Append(" trăm ");
                    if (chuc == 0 && donvi > 0) sb.Append("lẻ ");
                }

                if (chuc > 1)
                {
                    sb.Append(digits[chuc]).Append(" mươi ");
                    if (donvi == 1) sb.Append("mốt ");
                    else if (donvi == 5) sb.Append("lăm ");
                    else if (donvi > 0) sb.Append(digits[donvi]).Append(' ');
                }
                else if (chuc == 1)
                {
                    sb.Append("mười ");
                    if (donvi == 5) sb.Append("lăm ");
                    else if (donvi > 0) sb.Append(digits[donvi]).Append(' ');
                }
                else if (donvi > 0)
                {
                    sb.Append(digits[donvi]).Append(' ');
                }

                if (!string.IsNullOrEmpty(subUnits[unitIdx]))
                {
                    sb.Append(subUnits[unitIdx]).Append(' ');
                }
                if (unitIdx == 0 && billionCount > 0)
                {
                    for (int b = 0; b < billionCount; b++) sb.Append("tỷ ");
                }
            }

            string suffix = number % 1000 == 0 ? " đồng chẵn" : " đồng";
            string result = sb.ToString().Trim() + suffix;
            return char.ToUpper(result[0]) + result.Substring(1);
        }
    }
}
