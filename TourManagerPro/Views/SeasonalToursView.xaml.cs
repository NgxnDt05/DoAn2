using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class SeasonalToursView : UserControl
    {
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private readonly List<TourModel> _allTours = new();
        private Dictionary<string, (string CoverImage, int SpotCount)> _visualMap = new(StringComparer.OrdinalIgnoreCase);

        // null = Tất cả mùa; hoặc 1 trong 4 giá trị Mùa Xuân / Hè / Thu / Đông
        private string? _selectedSeason = null;
        private bool _isInitialized = false;
        private bool _canCreateTour = true;
        private bool _canBookTour = true;

        public SeasonalToursView()
        {
            InitializeComponent();
            ApplyRolePermissions();
            InitControls();
            RegisterEvents();
            LoadData();
            SelectSeason(null);
            _isInitialized = true;
        }

        private void ApplyRolePermissions()
        {
            string role = UserSession.CurrentUser?.VaiTro ?? "Admin";
            _canCreateTour = role is "Admin" or "DieuHanh" or "KinhDoanh";
            _canBookTour = role is "Admin" or "DieuHanh" or "KinhDoanh" or "KeToan";

            if (!_canCreateTour)
            {
                btnThemTourTheoMua.Visibility = Visibility.Collapsed;
            }
        }

        private void InitControls()
        {
            cboLocTrangThai.ItemsSource = new[]
            {
                "Tất cả trạng thái",
                "Sẵn sàng nhận khách",
                "Đang nhận khách",
                "Đã đủ chỗ",
                "Đã hoàn thành",
                "Đã ngưng nhận khách",
                "Đã hủy"
            };
            cboLocTrangThai.SelectedIndex = 0;

            string currentSeason = GetCurrentSeasonByMonth(DateTime.Today.Month);
            lblCurrentSeasonBadge.Text = $"GỢI Ý MÙA HIỆN TẠI (THÁNG {DateTime.Today.Month}): {currentSeason.ToUpperInvariant()}";
        }

        private void RegisterEvents()
        {
            cardSeasonAll.MouseLeftButtonUp += (s, e) => SelectSeason(null);
            cardSeasonSpring.MouseLeftButtonUp += (s, e) => SelectSeason(TourModel.DanhSachMuaDuLich[1]);
            cardSeasonSummer.MouseLeftButtonUp += (s, e) => SelectSeason(TourModel.DanhSachMuaDuLich[2]);
            cardSeasonAutumn.MouseLeftButtonUp += (s, e) => SelectSeason(TourModel.DanhSachMuaDuLich[3]);
            cardSeasonWinter.MouseLeftButtonUp += (s, e) => SelectSeason(TourModel.DanhSachMuaDuLich[4]);

            btnGoiYMuaNay.Click += (s, e) =>
            {
                chkBaoGomQuanhNam.IsChecked = false;
                SelectSeason(GetCurrentSeasonByMonth(DateTime.Today.Month));
            };

            btnThemTourTheoMua.Click += (s, e) =>
            {
                if (Window.GetWindow(this) is MainWindow mainWin)
                {
                    string targetSeason = _selectedSeason ?? GetCurrentSeasonByMonth(DateTime.Today.Month);
                    mainWin.OpenTourRegistrationForSeason(targetSeason);
                }
            };

            txtTimKiem.TextChanged += (s, e) => RenderTourCards();
            cboLocTrangThai.SelectionChanged += (s, e) => { if (_isInitialized) RenderTourCards(); };
            chkBaoGomQuanhNam.Checked += (s, e) => { if (_isInitialized) RenderTourCards(); };
            chkBaoGomQuanhNam.Unchecked += (s, e) => { if (_isInitialized) RenderTourCards(); };
            chkChiDangMo.Checked += (s, e) => { if (_isInitialized) RenderTourCards(); };
            chkChiDangMo.Unchecked += (s, e) => { if (_isInitialized) RenderTourCards(); };

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    LoadData();
                    UpdateSeasonCounts();
                    RenderTourCards();
                }
            };
        }

        private void LoadData()
        {
            _allTours.Clear();
            _allTours.AddRange(_dbService.GetAllTours(syncStatuses: false));
            _visualMap = _dbService.GetTourVisualMetadataMap();
            UpdateSeasonCounts();
        }

        private void UpdateSeasonCounts()
        {
            int cAll = _allTours.Count;
            int cSpring = _allTours.Count(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[1]));
            int cSummer = _allTours.Count(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[2]));
            int cAutumn = _allTours.Count(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[3]));
            int cWinter = _allTours.Count(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[4]));
            int cYearRound = _allTours.Count(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[0]));

            lblCountAll.Text = $"{cAll} tour";
            lblSubAll.Text = $"{cSpring + cSummer + cAutumn + cWinter} tour theo mùa • {cYearRound} quanh năm";
            lblCountSpring.Text = $"{cSpring} tour";
            lblCountSummer.Text = $"{cSummer} tour";
            lblCountAutumn.Text = $"{cAutumn} tour";
            lblCountWinter.Text = $"{cWinter} tour";
        }

        private void SelectSeason(string? season)
        {
            _selectedSeason = season;
            HighlightSeasonCards();
            UpdateSeasonGuideBanner();
            RenderTourCards();
        }

        private void HighlightSeasonCards()
        {
            SetTileSelected(cardSeasonAll, _selectedSeason == null, "#0F172A", "#F8FAFC");
            SetTileSelected(cardSeasonSpring, _selectedSeason == TourModel.DanhSachMuaDuLich[1], "#BE185D", "#FDF2F8");
            SetTileSelected(cardSeasonSummer, _selectedSeason == TourModel.DanhSachMuaDuLich[2], "#C2410C", "#FFF7ED");
            SetTileSelected(cardSeasonAutumn, _selectedSeason == TourModel.DanhSachMuaDuLich[3], "#B45309", "#FFFBEB");
            SetTileSelected(cardSeasonWinter, _selectedSeason == TourModel.DanhSachMuaDuLich[4], "#0369A1", "#F0F9FF");
        }

        private static void SetTileSelected(Border card, bool selected, string activeBorderHex, string activeBgHex)
        {
            card.BorderBrush = CreateBrush(selected ? activeBorderHex : "#E2E8F0");
            card.BorderThickness = new Thickness(selected ? 2.2 : 1.2);
            card.Background = CreateBrush(selected ? activeBgHex : "#FFFFFF");
        }

        private void UpdateSeasonGuideBanner()
        {
            if (_selectedSeason == TourModel.DanhSachMuaDuLich[1])
            {
                pnlSeasonGuide.Background = CreateBrush("#FDF2F8");
                pnlSeasonGuide.BorderBrush = CreateBrush("#FBCFE8");
                lblSeasonGuideTitle.Foreground = CreateBrush("#BE185D");
                lblSeasonGuideTitle.Text = "MÙA XUÂN BẠC LIÊU (THÁNG 1 – 3) • MÙA LỄ HỘI & HÀNH HƯƠNG ĐẦU NĂM";
                lblSeasonGuideDesc.Text = "Thời điểm cao điểm du xuân lễ hội Quán Âm Nam Hải, hành hương Nhà thờ Cha Diệp Tắc Sậy, viếng Đền thờ Bác Hồ và thưởng thức ẩm thực đầu năm.";
            }
            else if (_selectedSeason == TourModel.DanhSachMuaDuLich[2])
            {
                pnlSeasonGuide.Background = CreateBrush("#FFF7ED");
                pnlSeasonGuide.BorderBrush = CreateBrush("#FED7AA");
                lblSeasonGuideTitle.Foreground = CreateBrush("#C2410C");
                lblSeasonGuideTitle.Text = "MÙA HÈ BẠC LIÊU (THÁNG 4 – 6) • BIỂN NHÀ MÁT, ĐIỆN GIÓ & MÙA NHÃN CỔ";
                lblSeasonGuideDesc.Text = "Trời nắng trong xanh lý tưởng để check-in Cánh đồng Điện gió, giải nhiệt tại biển nhân tạo Nhà Mát và vào vườn hái nhãn cổ trăm năm chín rộ.";
            }
            else if (_selectedSeason == TourModel.DanhSachMuaDuLich[3])
            {
                pnlSeasonGuide.Background = CreateBrush("#FFFBEB");
                pnlSeasonGuide.BorderBrush = CreateBrush("#FDE68A");
                lblSeasonGuideTitle.Foreground = CreateBrush("#B45309");
                lblSeasonGuideTitle.Text = "MÙA THU BẠC LIÊU (THÁNG 7 – 10) • MÙA NƯỚC NỔI, VƯỜN CHIM & LỄ HỘI KHMER";
                lblSeasonGuideDesc.Text = "Mùa chim về làm tổ đông nhất tại Vườn Chim Bạc Liêu kết hợp lễ hội Sene Dolta / Ok Om Bok tại Chùa Xiêm Cán, Ghositaram và các chương trình ưu đãi kích cầu.";
            }
            else if (_selectedSeason == TourModel.DanhSachMuaDuLich[4])
            {
                pnlSeasonGuide.Background = CreateBrush("#F0F9FF");
                pnlSeasonGuide.BorderBrush = CreateBrush("#BAE6FD");
                lblSeasonGuideTitle.Foreground = CreateBrush("#0369A1");
                lblSeasonGuideTitle.Text = "MÙA ĐÔNG BẠC LIÊU (THÁNG 11 – 12) • MÙA MUỐI TRẮNG HÒA BÌNH & GALA CUỐI NĂM";
                lblSeasonGuideDesc.Text = "Khí hậu mát mẻ nhất trong năm, mở đầu vụ làm muối trắng Di sản Quốc gia tại Hòa Bình — rất phù hợp đoàn doanh nghiệp nghỉ dưỡng và tiệc Gala Dinner.";
            }
            else
            {
                pnlSeasonGuide.Background = CreateBrush("#F8FAFC");
                pnlSeasonGuide.BorderBrush = CreateBrush("#CBD5E1");
                lblSeasonGuideTitle.Foreground = CreateBrush("#0F172A");
                lblSeasonGuideTitle.Text = "TOÀN CẢNH TOUR DU LỊCH BẠC LIÊU BỐN MÙA";
                lblSeasonGuideDesc.Text = "Hiển thị tất cả chương trình Tour theo mùa (Xuân – Hè – Thu – Đông) và Tour Quanh năm. Nhấn vào từng thẻ mùa ở trên để lọc nhanh theo thời điểm khởi hành.";
            }
        }

        private void RenderTourCards()
        {
            wrapTourCards.Children.Clear();

            string kw = (txtTimKiem.Text ?? "").Trim().ToLowerInvariant();
            string statusFilter = cboLocTrangThai.SelectedItem?.ToString() ?? "Tất cả trạng thái";
            bool includeYearRound = chkBaoGomQuanhNam.IsChecked == true;
            bool onlyOpen = chkChiDangMo.IsChecked == true;

            var filtered = _allTours.Where(t =>
            {
                bool seasonOk;
                if (_selectedSeason == null)
                {
                    seasonOk = includeYearRound || !IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[0]);
                }
                else
                {
                    seasonOk = IsSeasonMatch(t.MuaDuLich, _selectedSeason)
                               || (includeYearRound && IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[0]));
                }

                if (!seasonOk) return false;

                if (statusFilter != "Tất cả trạng thái" && !string.Equals(t.TrangThai, statusFilter, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (onlyOpen && t.TrangThai != "Sẵn sàng nhận khách" && t.TrangThai != "Đang nhận khách")
                    return false;

                if (!string.IsNullOrEmpty(kw))
                {
                    bool hit = t.MaTour.ToLowerInvariant().Contains(kw)
                            || t.TenTour.ToLowerInvariant().Contains(kw)
                            || t.PhanLoai.ToLowerInvariant().Contains(kw)
                            || t.MuaDuLich.ToLowerInvariant().Contains(kw)
                            || t.DiemNhanMua.ToLowerInvariant().Contains(kw)
                            || t.GhiChu.ToLowerInvariant().Contains(kw);
                    if (!hit) return false;
                }

                return true;
            })
            .OrderBy(t => IsSeasonMatch(t.MuaDuLich, TourModel.DanhSachMuaDuLich[0]) ? 1 : 0)
            .ThenBy(t => t.TrangThai == "Sẵn sàng nhận khách" || t.TrangThai == "Đang nhận khách" ? 0 : 1)
            .ThenBy(t => t.NgayKhoiHanh)
            .ToList();

            lblFilteredSummary.Text = $"Hiển thị: {filtered.Count} tour";
            pnlEmptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            foreach (var tour in filtered)
            {
                wrapTourCards.Children.Add(BuildTourCard(tour));
            }
        }

        private Border BuildTourCard(TourModel tour)
        {
            _visualMap.TryGetValue(tour.MaTour, out var visual);
            string coverImg = string.IsNullOrWhiteSpace(visual.CoverImage) ? GetFallbackImageBySeason(tour.MuaDuLich) : visual.CoverImage;
            int spotCount = visual.SpotCount;

            var card = new Border
            {
                Width = 352,
                Background = Brushes.White,
                BorderBrush = CreateBrush("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 0, 16, 16),
                ClipToBounds = true,
                Effect = (System.Windows.Media.Effects.Effect)FindResource("CardDropShadow")
            };

            var rootStack = new StackPanel();

            // 1. Cover Image + Season & Status Overlay Badges
            var imgGrid = new Grid { Height = 162, Background = CreateBrush("#0F172A") };
            var bmp = ImageAssetHelper.LoadBitmapSafe(coverImg, decodePixelWidth: 520);
            if (bmp != null)
            {
                imgGrid.Children.Add(new Image
                {
                    Source = bmp,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            // Subtle dark gradient at bottom of cover
            var gradientOverlay = new Border
            {
                Background = new LinearGradientBrush(
                    Color.FromArgb(40, 15, 23, 42),
                    Color.FromArgb(160, 15, 23, 42),
                    new Point(0, 0),
                    new Point(0, 1))
            };
            imgGrid.Children.Add(gradientOverlay);

            // Top-left Season Badge
            var seasonBadge = new Border
            {
                Background = CreateBrush(tour.MuaBgColor),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(10, 10, 0, 0),
                Child = new TextBlock
                {
                    Text = tour.MuaDuLich,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = CreateBrush(tour.MuaTextColor)
                }
            };
            imgGrid.Children.Add(seasonBadge);

            // Top-right Status Badge
            var statusBadge = new Border
            {
                Background = CreateBrush(tour.TrangThaiBgColor),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 4, 9, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 10, 10, 0),
                Child = new TextBlock
                {
                    Text = tour.TrangThai,
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = CreateBrush(tour.TrangThaiTextColor)
                }
            };
            imgGrid.Children.Add(statusBadge);

            // Bottom-left meta strip on image
            var imgMeta = new TextBlock
            {
                Text = $"{tour.MaTour} • {tour.ThoiLuongDisplay} • {spotCount} điểm tham quan",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(12, 0, 12, 9)
            };
            imgGrid.Children.Add(imgMeta);
            rootStack.Children.Add(imgGrid);

            // 2. Card Body
            var body = new StackPanel { Margin = new Thickness(14, 12, 14, 14) };

            // Category
            body.Children.Add(new TextBlock
            {
                Text = tour.PhanLoai.ToUpperInvariant(),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = CreateBrush("#0284C7"),
                Margin = new Thickness(0, 0, 0, 4)
            });

            // Tour Title
            body.Children.Add(new TextBlock
            {
                Text = tour.TenTour,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = CreateBrush("#0F172A"),
                TextWrapping = TextWrapping.Wrap,
                Height = 40,
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = tour.TenTour
            });

            // Seasonal highlight box
            string highlight = tour.DiemNhanMua != "không có"
                ? tour.DiemNhanMua
                : (tour.GhiChu != "không có" ? tour.GhiChu : "Hành trình trọn gói đặc sắc khám phá văn hóa và ẩm thực Bạc Liêu.");
            var highlightBox = new Border
            {
                Background = CreateBrush(tour.MuaBgColor),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 8, 0, 10),
                Child = new TextBlock
                {
                    Text = highlight,
                    FontSize = 11.5,
                    Foreground = CreateBrush("#1E293B"),
                    TextWrapping = TextWrapping.Wrap,
                    Height = 34,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    ToolTip = highlight
                }
            };
            body.Children.Add(highlightBox);

            // Dates & Seats Progress
            var scheduleGrid = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            scheduleGrid.Children.Add(new TextBlock
            {
                Text = $"Khởi hành: {tour.NgayKhoiHanhFormatted} – {tour.NgayKetThucFormatted}",
                FontSize = 11.5,
                Foreground = CreateBrush("#475569"),
                HorizontalAlignment = HorizontalAlignment.Left
            });
            scheduleGrid.Children.Add(new TextBlock
            {
                Text = $"{tour.SoChoDaDangKy}/{tour.SoCho} chỗ",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = CreateBrush(tour.SoChoDaDangKy >= tour.SoCho ? "#D97706" : "#059669"),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            body.Children.Add(scheduleGrid);

            var progressBar = new ProgressBar
            {
                Height = 6,
                Minimum = 0,
                Maximum = 100,
                Value = tour.TyLeLapDay,
                Background = CreateBrush("#E2E8F0"),
                Foreground = CreateBrush(tour.SoChoDaDangKy >= tour.SoCho ? "#D97706" : "#10B981"),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 12)
            };
            body.Children.Add(progressBar);

            // Price & Season Adjustment
            var priceGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            var priceStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            priceStack.Children.Add(new TextBlock
            {
                Text = tour.DonGiaFormatted,
                FontSize = 16.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = CreateBrush("#0284C7")
            });
            priceStack.Children.Add(new TextBlock
            {
                Text = " / khách",
                FontSize = 11,
                Foreground = CreateBrush("#64748B"),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(2, 0, 0, 2)
            });
            priceGrid.Children.Add(priceStack);

            if (tour.DieuChinhGiaMua != 0)
            {
                bool isDiscount = tour.DieuChinhGiaMua < 0;
                var adjBadge = new Border
                {
                    Background = CreateBrush(isDiscount ? "#DCFCE7" : "#FEF3C7"),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(8, 3, 8, 3),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = tour.DieuChinhGiaMuaDisplay,
                        FontSize = 10.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = CreateBrush(isDiscount ? "#059669" : "#B45309")
                    }
                };
                priceGrid.Children.Add(adjBadge);
            }
            body.Children.Add(priceGrid);

            // Action Buttons
            var btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var btnDetail = new Button
            {
                Content = "Xem Chi Tiết",
                Height = 36,
                Background = CreateBrush("#F1F5F9"),
                Foreground = CreateBrush("#0F172A"),
                BorderBrush = CreateBrush("#CBD5E1"),
                BorderThickness = new Thickness(1),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            btnDetail.Click += (s, e) =>
            {
                if (Window.GetWindow(this) is MainWindow mainWin)
                    mainWin.OpenTourDetail(tour.MaTour);
            };
            Grid.SetColumn(btnDetail, 0);
            btnGrid.Children.Add(btnDetail);

            bool isBookable = tour.TrangThai == "Sẵn sàng nhận khách" || tour.TrangThai == "Đang nhận khách";
            var btnBook = new Button
            {
                Content = isBookable ? "Đặt Tour Ngay" : "Chưa mở đặt",
                Height = 36,
                Background = CreateBrush(isBookable ? "#10B981" : "#94A3B8"),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Cursor = isBookable ? Cursors.Hand : Cursors.Arrow,
                IsEnabled = isBookable,
                Visibility = _canBookTour ? Visibility.Visible : Visibility.Collapsed
            };
            btnBook.Click += (s, e) =>
            {
                if (Window.GetWindow(this) is MainWindow mainWin)
                    mainWin.OpenBookingForTour(tour.MaTour);
            };
            Grid.SetColumn(btnBook, 2);
            btnGrid.Children.Add(btnBook);

            if (!_canBookTour)
            {
                Grid.SetColumnSpan(btnDetail, 3);
            }

            body.Children.Add(btnGrid);
            rootStack.Children.Add(body);

            card.Child = rootStack;
            return card;
        }

        private static string GetCurrentSeasonByMonth(int month)
        {
            if (month >= 1 && month <= 3) return TourModel.DanhSachMuaDuLich[1];
            if (month >= 4 && month <= 6) return TourModel.DanhSachMuaDuLich[2];
            if (month >= 7 && month <= 10) return TourModel.DanhSachMuaDuLich[3];
            return TourModel.DanhSachMuaDuLich[4];
        }

        private static bool IsSeasonMatch(string tourSeason, string targetSeason)
        {
            string a = (tourSeason ?? "").Trim();
            string b = (targetSeason ?? "").Trim();
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;

            string la = a.ToLowerInvariant();
            string lb = b.ToLowerInvariant();
            if (lb.Contains("xuân")) return la.Contains("xuân") || la.Contains("xuan");
            if (lb.Contains("hè")) return la.Contains("hè") || la.Contains("he") || la.Contains("hạ");
            if (lb.Contains("thu")) return la.Contains("thu");
            if (lb.Contains("đông")) return la.Contains("đông") || la.Contains("dong");
            return la.Contains("quanh năm") || la.Contains("quanh nam") || string.IsNullOrEmpty(la);
        }

        private static string GetFallbackImageBySeason(string season)
        {
            string s = (season ?? "").ToLowerInvariant();
            if (s.Contains("xuân")) return "me_nam_hai.jpg";
            if (s.Contains("hè")) return "kdl_nha_mat.jpg";
            if (s.Contains("thu")) return "vuon_chim.jpg";
            if (s.Contains("đông")) return "canh_dong_muoi.jpg";
            return "dien_gio.jpg";
        }

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
