using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TourManagerPro.Helpers;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class TourDetailView : UserControl
    {
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private readonly List<TourModel> _tours = new();
        private readonly List<HuongDanVienModel> _hdvs = new();
        private readonly List<KhachSanModel> _hotels = new();
        private readonly List<NhaHangModel> _restaurants = new();

        private TourModel? _currentTour;
        private List<TourKhachSanModel> _tourHotels = new();
        private List<TourNhaHangModel> _tourRestaurants = new();
        private List<TourDiaDiemModel> _tourItinerary = new();
        private decimal _lastComputedUnitCost = 0m;
        private decimal _lastRecommendedPrice = 0m;

        private bool _isLoadingTour = false;
        private bool _isInitialized = false;
        private DispatcherTimer? _toastTimer;

        public TourDetailView()
        {
            InitializeComponent();
            InitControls();
            ApplyRolePermissions();
            LoadMasterData();
            RegisterEvents();
            _isInitialized = true;
            if (_tours.Count > 0)
            {
                cboChonTour.SelectedIndex = 0;
                LoadSelectedTourDetails();
            }
        }

        private void ApplyRolePermissions()
        {
            string role = UserSession.CurrentUser?.VaiTro ?? "Admin";
            bool canEditPackage = role is "Admin" or "DieuHanh";
            bool canBookTour = role is "Admin" or "DieuHanh" or "KinhDoanh" or "KeToan";

            if (!canEditPackage)
            {
                tabCauHinh.Visibility = Visibility.Collapsed;
                pnlTabCauHinh.Visibility = Visibility.Collapsed;
                btnLuuGiaTour.Visibility = Visibility.Collapsed;
                btnDungGiaDeXuat.IsEnabled = false;
                btnReset70Pct.IsEnabled = false;

                txtSoKhachTieuChuan.IsReadOnly = true;
                cboHdvMacDinh.IsEnabled = false;
                txtThuLaoHdvNgay.IsReadOnly = true;
                cboPhuongTienMacDinh.IsEnabled = false;
                txtChiPhiXeNgay.IsReadOnly = true;
                txtTyLeLoiNhuan.IsReadOnly = true;
                txtDieuChinhGiaMua.IsReadOnly = true;
                txtGiaBanApDung.IsReadOnly = true;
            }

            if (!canBookTour)
            {
                btnDatTourNay.Visibility = Visibility.Collapsed;
            }
        }

        public void SelectTourByCode(string maTour)
        {
            RefreshToursAndPreserve(maTour);
        }

        private void InitControls()
        {
            cboPhuongTienMacDinh.ItemsSource = DangKyTourModel.DanhSachPhuongTien;
            cboGoiBuaAn.ItemsSource = new[] { "Sáng", "Trưa", "Tối", "Tiệc Gala" };
            cboGoiBuaAn.SelectedIndex = 1;
        }

        private void LoadMasterData()
        {
            _tours.Clear();
            _tours.AddRange(_dbService.GetAllTours(syncStatuses: false));
            cboChonTour.ItemsSource = null;
            cboChonTour.ItemsSource = _tours;
            cboChonTour.DisplayMemberPath = "DisplayCombo";

            _hdvs.Clear();
            _hdvs.AddRange(_dbService.GetAllHuongDanVien());
            cboHdvMacDinh.ItemsSource = null;
            cboHdvMacDinh.ItemsSource = _hdvs;
            cboHdvMacDinh.DisplayMemberPath = "HoTen";

            _hotels.Clear();
            _hotels.AddRange(_dbService.GetAllKhachSan());
            cboGoiKhachSan.ItemsSource = null;
            cboGoiKhachSan.ItemsSource = _hotels;
            cboGoiKhachSan.DisplayMemberPath = "DisplayCombo";
            if (_hotels.Count > 0)
            {
                cboGoiKhachSan.SelectedIndex = 0;
                SyncRoomComboForSelectedHotel();
            }

            _restaurants.Clear();
            _restaurants.AddRange(_dbService.GetAllNhaHang());
            cboGoiNhaHang.ItemsSource = null;
            cboGoiNhaHang.ItemsSource = _restaurants;
            cboGoiNhaHang.DisplayMemberPath = "TenNH";
            if (_restaurants.Count > 0)
            {
                cboGoiNhaHang.SelectedIndex = 0;
                txtGoiDonGiaSuat.Text = _restaurants[0].GiaSuatAn.ToString("#,##0");
            }
        }

        private void RegisterEvents()
        {
            cboChonTour.SelectionChanged += (s, e) =>
            {
                if (_isInitialized && !_isLoadingTour) LoadSelectedTourDetails();
            };

            tabTongQuan.Checked += (s, e) =>
            {
                if (pnlTabTongQuan == null || pnlTabCauHinh == null) return;
                pnlTabTongQuan.Visibility = Visibility.Visible;
                pnlTabCauHinh.Visibility = Visibility.Collapsed;
            };
            tabCauHinh.Checked += (s, e) =>
            {
                if (pnlTabTongQuan == null || pnlTabCauHinh == null) return;
                pnlTabTongQuan.Visibility = Visibility.Collapsed;
                pnlTabCauHinh.Visibility = Visibility.Visible;
            };

            cboHdvMacDinh.SelectionChanged += (s, e) =>
            {
                if (_isLoadingTour) return;
                if (cboHdvMacDinh.SelectedItem is HuongDanVienModel hdv)
                {
                    txtThuLaoHdvNgay.Text = hdv.ThuLaoNgay.ToString("#,##0");
                    RecalculateCostBreakdown();
                }
            };

            cboPhuongTienMacDinh.SelectionChanged += (s, e) =>
            {
                if (_isLoadingTour) return;
                string? pt = cboPhuongTienMacDinh.SelectedItem?.ToString();
                txtChiPhiXeNgay.Text = DangKyTourModel.GetDonGiaPhuongTienNgay(pt).ToString("#,##0");
                RecalculateCostBreakdown();
            };

            txtSoKhachTieuChuan.TextChanged += (s, e) => { if (!_isLoadingTour) RecalculateCostBreakdown(); };
            txtThuLaoHdvNgay.TextChanged += (s, e) => { if (!_isLoadingTour) RecalculateCostBreakdown(); };
            txtChiPhiXeNgay.TextChanged += (s, e) => { if (!_isLoadingTour) RecalculateCostBreakdown(); };
            txtTyLeLoiNhuan.TextChanged += (s, e) => { if (!_isLoadingTour) RecalculateCostBreakdown(); };
            txtDieuChinhGiaMua.TextChanged += (s, e) => { if (!_isLoadingTour) RecalculateCostBreakdown(); };
            txtGiaBanApDung.TextChanged += (s, e) => { if (!_isLoadingTour) UpdateProfitHighlightOnly(); };

            btnReset70Pct.Click += (s, e) =>
            {
                if (_currentTour == null) return;
                int std70 = Math.Max(1, (int)Math.Ceiling(_currentTour.SoCho * 0.7));
                txtSoKhachTieuChuan.Text = std70.ToString();
            };

            btnDungGiaDeXuat.Click += (s, e) =>
            {
                txtGiaBanApDung.Text = _lastRecommendedPrice.ToString("#,##0");
                UpdateProfitHighlightOnly();
            };

            btnLuuGiaTour.Click += BtnLuuGiaTour_Click;
            btnInBrochurePdf.Click += BtnInBrochurePdf_Click;
            btnDatTourNay.Click += BtnDatTourNay_Click;

            // Sub-tab 2: Hotel & Restaurant package configuration
            cboGoiKhachSan.SelectionChanged += (s, e) => SyncRoomComboForSelectedHotel();
            cboGoiLoaiPhong.SelectionChanged += (s, e) =>
            {
                if (cboGoiLoaiPhong.SelectedItem is LoaiPhongKsModel lp)
                    txtGoiDonGiaPhong.Text = lp.GiaDem.ToString("#,##0");
            };
            cboGoiNhaHang.SelectionChanged += (s, e) =>
            {
                if (cboGoiNhaHang.SelectedItem is NhaHangModel nh)
                    txtGoiDonGiaSuat.Text = nh.GiaSuatAn.ToString("#,##0");
            };

            btnThemGoiKS.Click += BtnThemGoiKS_Click;
            btnXoaGoiKS.Click += BtnXoaGoiKS_Click;
            btnThemGoiNH.Click += BtnThemGoiNH_Click;
            btnXoaGoiNH.Click += BtnXoaGoiNH_Click;

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    RefreshToursAndPreserve(_currentTour?.MaTour);
                }
            };
        }

        private void RefreshToursAndPreserve(string? targetMaTour)
        {
            _isLoadingTour = true;
            try
            {
                LoadMasterData();
                var match = !string.IsNullOrWhiteSpace(targetMaTour)
                    ? _tours.FirstOrDefault(t => t.MaTour.Equals(targetMaTour, StringComparison.OrdinalIgnoreCase))
                    : null;
                cboChonTour.SelectedItem = match ?? _tours.FirstOrDefault();
            }
            finally
            {
                _isLoadingTour = false;
            }
            LoadSelectedTourDetails();
        }

        private void SyncRoomComboForSelectedHotel()
        {
            if (cboGoiKhachSan.SelectedItem is KhachSanModel ks)
            {
                cboGoiLoaiPhong.ItemsSource = null;
                cboGoiLoaiPhong.ItemsSource = ks.DanhSachLoaiPhong;
                cboGoiLoaiPhong.DisplayMemberPath = "DisplayCombo";
                if (ks.DanhSachLoaiPhong.Count > 0)
                {
                    cboGoiLoaiPhong.SelectedIndex = 0;
                    txtGoiDonGiaPhong.Text = ks.DanhSachLoaiPhong[0].GiaDem.ToString("#,##0");
                }
            }
        }

        private void LoadSelectedTourDetails()
        {
            if (cboChonTour.SelectedItem is not TourModel tour) return;
            _currentTour = tour;

            _isLoadingTour = true;
            try
            {
                _tourHotels = _dbService.GetTourKhachSan(tour.MaTour);
                _tourRestaurants = _dbService.GetTourNhaHang(tour.MaTour);
                _tourItinerary = _dbService.GetLoTrinhTour(tour.MaTour);

                dgvTourKhachSan.ItemsSource = null;
                dgvTourKhachSan.ItemsSource = _tourHotels;
                dgvTourNhaHang.ItemsSource = null;
                dgvTourNhaHang.ItemsSource = _tourRestaurants;

                lblTourTitleBig.Text = $"[{tour.MaTour}] {tour.TenTour}";
                lblTourMoTa.Text = tour.GhiChu == "không có"
                    ? $"Chương trình {tour.PhanLoai} kéo dài {tour.ThoiLuongDisplay}, trọn gói khách sạn, ẩm thực đặc sản, phương tiện và vé tham quan."
                    : tour.GhiChu;
                lblTourStatusBadge.Text = tour.TrangThai;
                badgeTourStatus.Background = CreateBrush(tour.TrangThaiBgColor);
                lblTourStatusBadge.Foreground = CreateBrush(tour.TrangThaiTextColor);
                lblTourSeasonBadge.Text = tour.MuaDuLich;
                badgeTourSeason.Background = CreateBrush(tour.MuaBgColor);
                lblTourSeasonBadge.Foreground = CreateBrush(tour.MuaTextColor);
                if (tour.DiemNhanMua != "không có")
                {
                    pnlTourSeasonHighlight.Visibility = Visibility.Visible;
                    pnlTourSeasonHighlight.Background = CreateBrush(tour.MuaBgColor);
                    lblTourSeasonHighlight.Foreground = CreateBrush(tour.MuaTextColor);
                    lblTourSeasonHighlight.Text = $"Điểm nhấn {tour.MuaShortDisplay}: {tour.DiemNhanMua}";
                }
                else
                {
                    pnlTourSeasonHighlight.Visibility = Visibility.Collapsed;
                }
                lblTourThoiLuong.Text = $"{tour.ThoiLuongDisplay} • Tối đa {tour.SoCho} chỗ";

                txtSoKhachTieuChuan.Text = tour.SoKhachTieuChuanEffective.ToString();
                txtThuLaoHdvNgay.Text = tour.ThuLaoHdvNgay.ToString("#,##0");
                txtChiPhiXeNgay.Text = tour.ChiPhiXeNgay.ToString("#,##0");
                txtTyLeLoiNhuan.Text = tour.TyLeLoiNhuan.ToString("0.#", CultureInfo.InvariantCulture);
                txtDieuChinhGiaMua.Text = tour.DieuChinhGiaMua.ToString("0.#", CultureInfo.InvariantCulture);
                txtGiaBanApDung.Text = tour.DonGia.ToString("#,##0");

                var matchHdv = _hdvs.FirstOrDefault(h => h.MaHDV.Equals(tour.MaHDVMacDinh, StringComparison.OrdinalIgnoreCase));
                cboHdvMacDinh.SelectedItem = matchHdv ?? _hdvs.FirstOrDefault();

                var matchPt = DangKyTourModel.DanhSachPhuongTien.FirstOrDefault(p => p.Equals(tour.LoaiPhuongTienMacDinh, StringComparison.OrdinalIgnoreCase));
                cboPhuongTienMacDinh.SelectedItem = matchPt ?? DangKyTourModel.GoiYPhuongTienTheoSoKhach(tour.SoCho);

                txtGoiSoDem.Text = Math.Max(1, tour.SoDem).ToString();

                RenderAttractionGallery();
            }
            finally
            {
                _isLoadingTour = false;
            }

            RecalculateCostBreakdown();
        }

        private void RenderAttractionGallery()
        {
            wrapGalleryPlaces.Children.Clear();
            lblNoGalleryHint.Visibility = _tourItinerary.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            foreach (var spot in _tourItinerary.OrderBy(x => x.ThuTuThamQuan))
            {
                var card = new Border
                {
                    Width = 215,
                    Background = CreateBrush("#F8FAFC"),
                    BorderBrush = CreateBrush("#E2E8F0"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(0, 0, 12, 12),
                    Padding = new Thickness(8)
                };

                var sp = new StackPanel();
                var imgFrame = new Border
                {
                    Height = 112,
                    CornerRadius = new CornerRadius(7),
                    Background = CreateBrush("#E2E8F0"),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 7)
                };

                var bmp = ImageAssetHelper.LoadBitmapSafe(spot.HinhAnh, decodePixelWidth: 400);
                if (bmp != null)
                {
                    imgFrame.Child = new Image
                    {
                        Source = bmp,
                        Stretch = Stretch.UniformToFill,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                else
                {
                    imgFrame.Child = new TextBlock
                    {
                        Text = "Chưa có ảnh",
                        FontSize = 11,
                        Foreground = CreateBrush("#64748B"),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                sp.Children.Add(imgFrame);

                sp.Children.Add(new TextBlock
                {
                    Text = $"#{spot.ThuTuThamQuan}. {spot.TenDiaDiem}",
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = CreateBrush("#0F172A"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    ToolTip = spot.TenDiaDiem
                });

                sp.Children.Add(new TextBlock
                {
                    Text = spot.GiaVe <= 0 ? "Vé: 0 đ (Miễn phí)" : $"Vé: {spot.GiaVe:#,##0} đ/khách",
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = CreateBrush(spot.GiaVe <= 0 ? "#059669" : "#0284C7"),
                    Margin = new Thickness(0, 2, 0, 0)
                });

                card.Child = sp;
                wrapGalleryPlaces.Children.Add(card);
            }
        }

        private void RecalculateCostBreakdown()
        {
            if (_currentTour == null) return;

            int soKhachTC = int.TryParse(txtSoKhachTieuChuan.Text.Trim(), out int k) && k > 0 ? k : _currentTour.SoKhachTieuChuanEffective;
            decimal thuLaoHdv = ParseMoney(txtThuLaoHdvNgay.Text);
            decimal chiPhiXeNgay = ParseMoney(txtChiPhiXeNgay.Text);
            decimal tyLeLN = decimal.TryParse(txtTyLeLoiNhuan.Text.Replace(',', '.').Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal pct) && pct >= 0 ? pct : 25m;
            decimal dieuChinhMua = decimal.TryParse(txtDieuChinhGiaMua.Text.Replace("%", "").Replace(',', '.').Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal adj) ? Math.Clamp(adj, -50m, 100m) : 0m;
            int soNgay = Math.Max(1, _currentTour.SoNgay);

            var rows = new List<TourCostBreakdownRow>();

            // 1. Khách sạn / Resort
            foreach (var ks in _tourHotels)
            {
                rows.Add(new TourCostBreakdownRow
                {
                    NhomDichVu = "Khách sạn",
                    TenDichVu = $"{ks.TenKS} ({ks.HangSaoDisplay})",
                    QuyCachTinh = $"{ks.TenLoaiPhong} • {ks.SoDem} đêm • {ks.SoKhachMoiPhong} khách/phòng",
                    DonGiaGoc = ks.DonGiaDem,
                    ChiPhiMoiKhach = ks.ChiPhiMoiKhach,
                    GhiChu = ks.GhiChu
                });
            }

            // 2. Nhà hàng ăn uống
            foreach (var nh in _tourRestaurants)
            {
                rows.Add(new TourCostBreakdownRow
                {
                    NhomDichVu = "Nhà hàng",
                    TenDichVu = nh.TenNH,
                    QuyCachTinh = $"{nh.SoBuaAn} bữa ({nh.BuaAn}) × {nh.DonGiaSuat:#,##0} đ/suất",
                    DonGiaGoc = nh.DonGiaSuat,
                    ChiPhiMoiKhach = nh.ChiPhiMoiKhach,
                    GhiChu = nh.GhiChu
                });
            }

            // 3. Di tích & Thắng cảnh (miễn phí hiển thị rõ 0 đ)
            foreach (var dd in _tourItinerary.OrderBy(x => x.ThuTuThamQuan))
            {
                rows.Add(new TourCostBreakdownRow
                {
                    NhomDichVu = "Thắng cảnh",
                    TenDichVu = $"#{dd.ThuTuThamQuan}. {dd.TenDiaDiem}",
                    QuyCachTinh = dd.GiaVe <= 0 ? "Miễn phí vé vào cổng (0 đ)" : "1 vé tham quan / khách",
                    DonGiaGoc = dd.GiaVe,
                    ChiPhiMoiKhach = dd.GiaVe,
                    GhiChu = dd.GhiChu
                });
            }

            // 4. Tiền công HDV phân bổ theo số khách tiêu chuẩn (mặc định 70% sức chứa, tự tính % thực tế)
            double actualPct = _currentTour.SoCho > 0 ? Math.Round(soKhachTC * 100.0 / _currentTour.SoCho, 0) : 70;
            decimal tongCongHdv = thuLaoHdv * soNgay;
            decimal hdvPerGuest = Math.Round(tongCongHdv / soKhachTC, 0, MidpointRounding.AwayFromZero);
            string hdvName = (cboHdvMacDinh.SelectedItem as HuongDanVienModel)?.HoTen ?? "Hướng dẫn viên chuẩn tuyến";
            rows.Add(new TourCostBreakdownRow
            {
                NhomDichVu = "Hướng dẫn viên",
                TenDichVu = $"Tiền công HDV ({hdvName})",
                QuyCachTinh = $"{soNgay} ngày × {thuLaoHdv:#,##0} đ ÷ {soKhachTC} khách ({actualPct:0}%)",
                DonGiaGoc = tongCongHdv,
                ChiPhiMoiKhach = hdvPerGuest,
                GhiChu = $"Phân bổ định phí theo {soKhachTC}/{_currentTour.SoCho} chỗ"
            });

            // 5. Phương tiện di chuyển phân bổ theo số khách tiêu chuẩn
            decimal tongTienXe = chiPhiXeNgay * soNgay;
            decimal xePerGuest = Math.Round(tongTienXe / soKhachTC, 0, MidpointRounding.AwayFromZero);
            string loaiPt = cboPhuongTienMacDinh.SelectedItem?.ToString() ?? _currentTour.LoaiPhuongTienMacDinh;
            rows.Add(new TourCostBreakdownRow
            {
                NhomDichVu = "Phương tiện",
                TenDichVu = loaiPt,
                QuyCachTinh = $"{soNgay} ngày × {chiPhiXeNgay:#,##0} đ ÷ {soKhachTC} khách ({actualPct:0}%)",
                DonGiaGoc = tongTienXe,
                ChiPhiMoiKhach = xePerGuest,
                GhiChu = "Xe đưa đón máy lạnh suốt tuyến"
            });

            dgvBangChiTietDichVu.ItemsSource = null;
            dgvBangChiTietDichVu.ItemsSource = rows;

            decimal tongGiaVon = rows.Sum(r => r.ChiPhiMoiKhach);
            decimal rawDeXuat = tongGiaVon * (1m + tyLeLN / 100m) * (1m + dieuChinhMua / 100m);
            // Làm tròn lên bội số 10.000 đ cho giá vé đẹp và luôn đạt >= biên lợi nhuận mục tiêu
            decimal giaDeXuat = rawDeXuat > 0 ? Math.Ceiling(rawDeXuat / 10_000m) * 10_000m : 0m;

            _lastComputedUnitCost = tongGiaVon;
            _lastRecommendedPrice = giaDeXuat;

            lblGiaBanHienTai.Text = FormatCurrency(_currentTour.DonGia);
            lblTongGiaVon.Text = FormatCurrency(tongGiaVon);
            lblCoCauGiaVon.Text = $"Phân bổ định phí theo {soKhachTC}/{_currentTour.SoCho} khách";
            lblGiaDeXuat.Text = FormatCurrency(giaDeXuat);
            lblBienLaiMucTieu.Text = dieuChinhMua == 0m
                ? $"Đã cộng {tyLeLN:0.#}% lợi nhuận & làm tròn"
                : $"Lãi {tyLeLN:0.#}% {(dieuChinhMua > 0 ? "+" : "")}{dieuChinhMua:0.#}% giá mùa";

            lblBreakdownCount.Text = $"Tổng hợp: {rows.Count} hạng mục ({_tourHotels.Count} KS • {_tourRestaurants.Count} NH • {_tourItinerary.Count} Thắng cảnh • HDV & Xe)";
            lblBreakdownTotal.Text = $"TỔNG GIÁ VỐN / 1 KHÁCH: {FormatCurrency(tongGiaVon)}";

            UpdateProfitHighlightOnly();
        }

        private void UpdateProfitHighlightOnly()
        {
            if (_currentTour == null) return;
            int soKhachTC = int.TryParse(txtSoKhachTieuChuan.Text.Trim(), out int k) && k > 0 ? k : _currentTour.SoKhachTieuChuanEffective;
            decimal giaApDung = ParseMoney(txtGiaBanApDung.Text);
            decimal laiMoiKhach = giaApDung - _lastComputedUnitCost;
            decimal bienThucTe = giaApDung > 0 ? (laiMoiKhach / giaApDung) * 100m : 0m;
            decimal laiCaTour = laiMoiKhach * soKhachTC;

            lblLoiNhuanMoiKhach.Text = $"{FormatCurrency(laiMoiKhach)} ({bienThucTe:F1}%)";
            lblLoiNhuanCaTour.Text = $"Cả Tour ({soKhachTC} khách): {FormatCurrency(laiCaTour)}";

            bool isLoss = laiMoiKhach <= 0;
            Brush profitColor = CreateBrush(isLoss ? "#DC2626" : "#059669");
            lblLoiNhuanMoiKhach.Foreground = profitColor;
            lblLoiNhuanCaTour.Foreground = profitColor;

            if (isLoss && _lastComputedUnitCost > 0)
            {
                pnlCanhBaoGia.Visibility = Visibility.Visible;
                lblCanhBaoGia.Text = $"Cảnh báo: Giá vé áp dụng ({FormatCurrency(giaApDung)}) chưa cao hơn tổng giá vốn/khách ({FormatCurrency(_lastComputedUnitCost)})! Nên dùng giá đề xuất {FormatCurrency(_lastRecommendedPrice)} để có lãi.";
            }
            else
            {
                pnlCanhBaoGia.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnLuuGiaTour_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTour == null) return;

            if (!int.TryParse(txtSoKhachTieuChuan.Text.Trim(), out int soKhachTC) || soKhachTC <= 0 || soKhachTC > _currentTour.SoCho)
            {
                ShowToast($"Số khách tiêu chuẩn phải từ 1 đến {_currentTour.SoCho} (không vượt sức chứa tối đa của Tour)!", isError: true);
                txtSoKhachTieuChuan.Focus();
                return;
            }

            if (!decimal.TryParse(txtTyLeLoiNhuan.Text.Replace(',', '.').Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tyLeLN) || tyLeLN < 0)
            {
                ShowToast("Tỷ lệ lợi nhuận mục tiêu phải là số không âm!", isError: true);
                txtTyLeLoiNhuan.Focus();
                return;
            }

            decimal dieuChinhMua = 0m;
            string rawAdj = (txtDieuChinhGiaMua.Text ?? "").Replace("%", "").Replace(',', '.').Trim();
            if (!string.IsNullOrWhiteSpace(rawAdj) &&
                (!decimal.TryParse(rawAdj, NumberStyles.Any, CultureInfo.InvariantCulture, out dieuChinhMua) || dieuChinhMua < -50m || dieuChinhMua > 100m))
            {
                ShowToast("% Điều chỉnh giá theo mùa phải nằm trong khoảng -50% đến +100%!", isError: true);
                txtDieuChinhGiaMua.Focus();
                return;
            }

            decimal giaApDung = ParseMoney(txtGiaBanApDung.Text);
            if (giaApDung <= 0)
            {
                ShowToast("Giá vé áp dụng phải lớn hơn 0 đ!", isError: true);
                txtGiaBanApDung.Focus();
                return;
            }

            if (giaApDung <= _lastComputedUnitCost)
            {
                var confirm = MessageBox.Show(
                    $"Giá vé áp dụng ({FormatCurrency(giaApDung)}) đang thấp hơn hoặc bằng giá vốn ({FormatCurrency(_lastComputedUnitCost)}) — Tour sẽ không có lợi nhuận!\n\nBạn có chắc chắn vẫn muốn lưu mức giá này?",
                    "Cảnh báo biên lợi nhuận",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes) return;
            }

            decimal thuLaoHdv = ParseMoney(txtThuLaoHdvNgay.Text);
            decimal chiPhiXe = ParseMoney(txtChiPhiXeNgay.Text);
            string? maHdv = (cboHdvMacDinh.SelectedItem as HuongDanVienModel)?.MaHDV;
            string loaiPt = cboPhuongTienMacDinh.SelectedItem?.ToString() ?? _currentTour.LoaiPhuongTienMacDinh;

            var (ok, msg) = _dbService.UpdateTourPackageCosting(
                _currentTour.MaTour, giaApDung, soKhachTC, maHdv, thuLaoHdv, loaiPt, chiPhiXe, tyLeLN, dieuChinhMua);

            if (ok)
            {
                string currentCode = _currentTour.MaTour;
                RefreshToursAndPreserve(currentCode);
                ShowToast(msg, isError: false);
            }
            else
            {
                ShowToast($"Lỗi lưu giá vé: {msg}", isError: true);
            }
        }

        private void BtnInBrochurePdf_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTour == null)
            {
                ShowToast("Vui lòng chọn 1 chương trình Tour để in Brochure!", isError: true);
                return;
            }

            string? tenHdv = (cboHdvMacDinh.SelectedItem as HuongDanVienModel)?.HoTen;
            var doc = PdfExportHelper.BuildTourBrochureDocument(_currentTour, _tourHotels, _tourRestaurants, _tourItinerary, tenHdv);
            PdfExportHelper.ShowPreview(
                doc,
                $"BROCHURE GIỚI THIỆU TOUR — [{_currentTour.MaTour}] {_currentTour.TenTour}",
                $"Brochure_Tour_{_currentTour.MaTour}",
                Window.GetWindow(this));
        }

        private void BtnDatTourNay_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTour == null) return;
            if (Window.GetWindow(this) is MainWindow mainWin)
            {
                mainWin.OpenBookingForTour(_currentTour.MaTour);
            }
        }

        private void BtnThemGoiKS_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTour == null) return;
            if (cboGoiKhachSan.SelectedItem is not KhachSanModel ks)
            {
                ShowToast("Vui lòng chọn Khách sạn / Resort!", isError: true);
                return;
            }

            var lp = cboGoiLoaiPhong.SelectedItem as LoaiPhongKsModel;
            decimal donGia = ParseMoney(txtGoiDonGiaPhong.Text);
            if (donGia <= 0)
            {
                ShowToast("Đơn giá phòng/đêm phải lớn hơn 0 đ!", isError: true);
                txtGoiDonGiaPhong.Focus();
                return;
            }
            if (!int.TryParse(txtGoiSoDem.Text.Trim(), out int soDem) || soDem <= 0)
            {
                ShowToast("Số đêm lưu trú phải > 0!", isError: true);
                return;
            }
            int maxTourNights = Math.Max(0, _currentTour.SoDem);
            if (maxTourNights == 0)
            {
                ShowToast("Tour đi về trong ngày (0 đêm) không cần lưu trú khách sạn!", isError: true);
                return;
            }
            int currentNights = _tourHotels.Sum(x => x.SoDem);
            if (currentNights + soDem > maxTourNights)
            {
                ShowToast($"Tổng số đêm khách sạn ({currentNights + soDem} đêm) vượt quá số đêm của Tour ({maxTourNights} đêm)!", isError: true);
                return;
            }
            if (!int.TryParse(txtGoiKhachMoiPhong.Text.Trim(), out int khachPhong) || khachPhong <= 0)
            {
                ShowToast("Số khách/phòng phải >= 1!", isError: true);
                return;
            }

            var item = new TourKhachSanModel
            {
                MaTour = _currentTour.MaTour,
                MaKS = ks.MaKS,
                TenKS = ks.TenKS,
                HangSao = ks.HangSao,
                MaLoaiPhong = lp?.MaLoaiPhong ?? "",
                TenLoaiPhong = lp?.TenLoaiPhong ?? "Standard",
                DonGiaDem = donGia,
                SoDem = soDem,
                SoKhachMoiPhong = khachPhong,
                GhiChu = $"Tiêu chuẩn {ks.HangSao} sao ({khachPhong} khách/phòng)"
            };

            var (ok, msg) = _dbService.AddTourKhachSan(item);
            if (ok)
            {
                LoadSelectedTourDetails();
                ShowToast(msg, isError: false);
            }
            else
            {
                ShowToast($"Lỗi thêm KS: {msg}", isError: true);
            }
        }

        private void BtnXoaGoiKS_Click(object sender, RoutedEventArgs e)
        {
            if (dgvTourKhachSan.SelectedItem is not TourKhachSanModel sel)
            {
                ShowToast("Vui lòng chọn 1 dòng Khách sạn trên bảng để xóa!", isError: true);
                return;
            }
            if (_dbService.DeleteTourKhachSan(sel.MaTourKS))
            {
                LoadSelectedTourDetails();
                ShowToast($"Đã xóa [{sel.TenKS}] khỏi gói Tour!", isError: false);
            }
        }

        private void BtnThemGoiNH_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTour == null) return;
            if (cboGoiNhaHang.SelectedItem is not NhaHangModel nh)
            {
                ShowToast("Vui lòng chọn Nhà hàng đối tác!", isError: true);
                return;
            }
            if (!int.TryParse(txtGoiSoBua.Text.Trim(), out int soBua) || soBua <= 0)
            {
                ShowToast("Số bữa ăn phải > 0!", isError: true);
                return;
            }
            decimal donGia = ParseMoney(txtGoiDonGiaSuat.Text);
            if (donGia <= 0)
            {
                ShowToast("Đơn giá suất ăn phải lớn hơn 0 đ!", isError: true);
                txtGoiDonGiaSuat.Focus();
                return;
            }

            var item = new TourNhaHangModel
            {
                MaTour = _currentTour.MaTour,
                MaNH = nh.MaNH,
                TenNH = nh.TenNH,
                BuaAn = cboGoiBuaAn.SelectedItem?.ToString() ?? "Trưa",
                SoBuaAn = soBua,
                DonGiaSuat = donGia,
                GhiChu = string.IsNullOrWhiteSpace(nh.DacSan) ? "Thực đơn đoàn đặc sản Bạc Liêu" : nh.DacSan
            };

            var (ok, msg) = _dbService.AddTourNhaHang(item);
            if (ok)
            {
                LoadSelectedTourDetails();
                ShowToast(msg, isError: false);
            }
            else
            {
                ShowToast($"Lỗi thêm Nhà hàng: {msg}", isError: true);
            }
        }

        private void BtnXoaGoiNH_Click(object sender, RoutedEventArgs e)
        {
            if (dgvTourNhaHang.SelectedItem is not TourNhaHangModel sel)
            {
                ShowToast("Vui lòng chọn 1 dòng Nhà hàng trên bảng để xóa!", isError: true);
                return;
            }
            if (_dbService.DeleteTourNhaHang(sel.MaTourNH))
            {
                LoadSelectedTourDetails();
                ShowToast($"Đã xóa [{sel.TenNH}] khỏi gói Tour!", isError: false);
            }
        }

        private void ShowToast(string message, bool isError)
        {
            _toastTimer?.Stop();
            toastMessage.Text = message;
            pnlToast.Visibility = Visibility.Visible;

            if (isError)
            {
                pnlToast.Background = CreateBrush("#FEF2F2");
                pnlToast.BorderBrush = CreateBrush("#EF4444");
                toastMessage.Foreground = CreateBrush("#991B1B");
                toastIcon.Fill = CreateBrush("#EF4444");
            }
            else
            {
                pnlToast.Background = CreateBrush("#ECFDF5");
                pnlToast.BorderBrush = CreateBrush("#10B981");
                toastMessage.Foreground = CreateBrush("#065F46");
                toastIcon.Fill = CreateBrush("#10B981");
            }

            toastTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-22, 0, TimeSpan.FromMilliseconds(220)));
            pnlToast.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
                fadeOut.Completed += (s2, e2) => pnlToast.Visibility = Visibility.Collapsed;
                pnlToast.BeginAnimation(OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }

        private static decimal ParseMoney(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return 0m;
            string cleaned = raw.Replace(",", "").Replace(".", "").Replace("đ", "").Trim();
            return decimal.TryParse(cleaned, out decimal val) && val >= 0 ? val : 0m;
        }

        private static string FormatCurrency(decimal v)
            => v.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
