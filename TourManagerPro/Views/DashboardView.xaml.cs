using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TourManagerPro.Models;
using TourManagerPro.Services;

namespace TourManagerPro.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly DatabaseService _dbService = DatabaseService.Instance;
        private bool _isInitialized = false;

        public DashboardView()
        {
            InitializeComponent();
            RegisterEvents();
            LoadDashboardData();
            _isInitialized = true;
        }

        private void RegisterEvents()
        {
            cardKpiTour.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.Tour);
            cardKpiKhach.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.Khach);
            cardKpiDoanhThu.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.DoanhThu);
            cardKpiHDV.MouseLeftButtonUp += (s, e) => OpenKpiDetail(KpiDetailWindow.KpiType.HDV);

            IsVisibleChanged += (s, e) =>
            {
                if (_isInitialized && e.NewValue is bool visible && visible)
                {
                    LoadDashboardData();
                }
            };
        }

        public void RefreshData() => LoadDashboardData();

        private void OpenKpiDetail(KpiDetailWindow.KpiType type)
        {
            LoadDashboardData();
            var win = new KpiDetailWindow(type);
            var parent = Window.GetWindow(this);
            if (parent != null)
            {
                win.Owner = parent;
            }
            win.ShowDialog();
            LoadDashboardData();
        }

        private void LoadDashboardData()
        {
            // 1. Nạp dữ liệu thực tế từ SQL Server (đồng bộ trạng thái Tour mới nhất)
            var dbTours = _dbService.GetAllTours(syncStatuses: true);
            var cancelledTourCodes = new HashSet<string>(
                dbTours.Where(t => t.TrangThai == "Đã hủy").Select(t => t.MaTour),
                StringComparer.OrdinalIgnoreCase);
            var dayTourCodes = new HashSet<string>(
                dbTours.Where(t => t.SoDem <= 0).Select(t => t.MaTour),
                StringComparer.OrdinalIgnoreCase);

            var allBookings = _dbService.GetAllDangKyTour();
            var activeBookings = allBookings
                .Where(d => !string.Equals(d.TrangThaiDisplay, "Đã hủy", StringComparison.OrdinalIgnoreCase)
                         && !cancelledTourCodes.Contains(d.MaTour))
                .ToList();
            var activeBookingCodes = new HashSet<string>(activeBookings.Select(b => b.MaDK), StringComparer.OrdinalIgnoreCase);
            var baoCao = _dbService.GetBaoCaoDoanhThuVaLoiNhuan(null, null, includeCancelled: false);
            var hdvs = _dbService.GetAllHuongDanVien();
            var phanCongs = _dbService.GetAllPhanCongHdv()
                .Where(p => activeBookingCodes.Contains(p.MaDK))
                .ToList();
            var datPhongs = _dbService.GetAllDatPhongKs();
            var datBans = _dbService.GetAllDatBanNh();

            // 2. Cập nhật 4 Thẻ KPI (100% số liệu thật, khớp tuyệt đối với 4 bảng phân tích KpiDetailWindow)
            int openTours = dbTours.Count(t => t.TrangThai == "Sẵn sàng nhận khách" || t.TrangThai == "Đang nhận khách");
            int fullTours = dbTours.Count(t => t.TrangThai == "Đã đủ chỗ");
            int doneTours = dbTours.Count(t => t.TrangThai == "Đã hoàn thành");
            lblKpiTourCount.Text = $"{dbTours.Count} Tour";
            lblKpiTourHeaderSub.Text = $"{dbTours.Count(t => t.TrangThai != "Đã hủy")} chương trình hoạt động";
            lblKpiTourSub.Text = $"{openTours} đang mở • {fullTours} đủ chỗ • {doneTours} hoàn thành";

            int tongKhach = activeBookings.Sum(b => b.SoLuongKhach);
            int tongChoToiDa = dbTours.Where(t => t.TrangThai != "Đã hủy").Sum(t => t.SoCho);
            double tyLeLapDay = tongChoToiDa > 0 ? Math.Min(100d, (double)tongKhach / tongChoToiDa * 100d) : 0d;
            lblKpiKhachCount.Text = $"{tongKhach:#,##0} Khách";
            lblKpiKhachFillRate.Text = $"{tyLeLapDay:F1}% Công suất lấp đầy";
            lblKpiKhachSub.Text = $"{activeBookings.Count} đoàn đang hoạt động";

            decimal tongDoanhThu = baoCao.Sum(x => x.DoanhThu);
            decimal tongDaThu = baoCao.Sum(x => x.DaThu);
            decimal tongConLai = baoCao.Sum(x => x.ConLai);
            lblKpiDoanhThu.Text = FormatCurrency(tongDoanhThu);
            lblKpiDoanhThuDaThu.Text = $"Đã thu: {FormatCurrency(tongDaThu)}";
            lblKpiDoanhThuSub.Text = $"Còn phải thu: {FormatCurrency(tongConLai)}";
            lblKpiDoanhThuSub.Foreground = CreateBrush(tongConLai > 0 ? "#D97706" : "#059669");

            DateTime today = DateTime.Today;
            var leadingTodayIds = new HashSet<string>(
                phanCongs.Where(p => p.NgayBatDau.Date <= today && today <= p.NgayKetThuc.Date).Select(p => p.MaHDV),
                StringComparer.OrdinalIgnoreCase);
            int hdvDangDi = 0, hdvNghiPhep = 0, hdvSanSang = 0;
            foreach (var h in hdvs)
            {
                if (leadingTodayIds.Contains(h.MaHDV) || string.Equals(h.TrangThai, "dang_di_tour", StringComparison.OrdinalIgnoreCase))
                    hdvDangDi++;
                else if (string.Equals(h.TrangThai, "nghi_phep", StringComparison.OrdinalIgnoreCase))
                    hdvNghiPhep++;
                else
                    hdvSanSang++;
            }
            lblKpiHdvCount.Text = $"{hdvs.Count} HDV";
            lblKpiHdvHeaderSub.Text = hdvNghiPhep > 0
                ? $"{hdvSanSang} sẵn sàng • {hdvDangDi} đang dẫn • {hdvNghiPhep} nghỉ phép"
                : $"{hdvSanSang} sẵn sàng • {hdvDangDi} đang dẫn";
            lblKpiHdvSub.Text = $"{phanCongs.Count} lượt phân công thực địa";

            // 3. Khối Cảnh báo điều hành cần rà soát ngay (Nhóm 2)
            UpdateOperationalAlerts(activeBookings, dayTourCodes, baoCao, phanCongs, datPhongs, datBans);

            // 4. Bảng trái: Sắp xếp ưu tiên Tour đang mở/sắp khởi hành lên đầu
            var orderedTours = dbTours
                .OrderBy(GetTourDisplayPriority)
                .ThenBy(t => t.NgayKhoiHanh)
                .ToList();
            dgvTourSapKhoiHanh.ItemsSource = null;
            dgvTourSapKhoiHanh.ItemsSource = orderedTours;

            // 5. Bảng phải: Tổng hợp Điều phối dịch vụ thật (HDV, Phương tiện theo phiếu ĐK, KS, NH)
            var serviceList = new List<ServiceCoordinationModel>();

            foreach (var pc in phanCongs.Where(p => activeBookingCodes.Contains(p.MaDK)))
            {
                serviceList.Add(new ServiceCoordinationModel
                {
                    MaPhieu = pc.MaPhanCong,
                    LoaiDichVu = "Hướng dẫn viên",
                    TenDoiTac = pc.TenHDV,
                    TourLienKet = pc.TenDoan,
                    QuyMo = pc.VaiTroDisplay,
                    NgayThucHien = pc.NgayBatDau,
                    TrangThai = "Đã phân công"
                });
            }

            foreach (var dk in activeBookings)
            {
                serviceList.Add(new ServiceCoordinationModel
                {
                    MaPhieu = dk.MaDK,
                    LoaiDichVu = "Phương tiện",
                    TenDoiTac = dk.LoaiPhuongTien,
                    TourLienKet = dk.TenDoan,
                    QuyMo = $"{dk.SoLuongKhach} khách • {dk.ChiPhiPhuongTienFormatted}",
                    NgayThucHien = dk.NgayKhoiHanh,
                    TrangThai = "Theo phiếu ĐK"
                });
            }

            foreach (var dp in datPhongs.Where(p => activeBookingCodes.Contains(p.MaDK)))
            {
                serviceList.Add(new ServiceCoordinationModel
                {
                    MaPhieu = dp.MaDatPhong,
                    LoaiDichVu = "Khách sạn",
                    TenDoiTac = dp.TenKS,
                    TourLienKet = dp.TenDoan,
                    QuyMo = $"{dp.SoLuongPhong} phòng × {dp.SoDem} đêm",
                    NgayThucHien = dp.NgayNhan,
                    TrangThai = dp.TrangThaiDisplay
                });
            }

            foreach (var db in datBans.Where(b => activeBookingCodes.Contains(b.MaDK)))
            {
                serviceList.Add(new ServiceCoordinationModel
                {
                    MaPhieu = db.MaDatBan,
                    LoaiDichVu = "Nhà hàng",
                    TenDoiTac = db.TenNH,
                    TourLienKet = db.TenDoan,
                    QuyMo = $"{db.SoSuatAn} suất ({db.BuaAn})",
                    NgayThucHien = db.NgayAn,
                    TrangThai = db.TrangThaiDisplay
                });
            }

            dgvDieuPhoiDichVu.ItemsSource = null;
            dgvDieuPhoiDichVu.ItemsSource = serviceList
                .OrderByDescending(x => x.NgayThucHien)
                .Take(30)
                .ToList();
        }

        private void UpdateOperationalAlerts(
            List<DangKyTourModel> activeBookings,
            HashSet<string> dayTourCodes,
            List<BaoCaoLoiNhuanModel> baoCao,
            List<PhanCongHdvModel> phanCongs,
            List<DatPhongKsModel> datPhongs,
            List<DatBanNhModel> datBans)
        {
            lblAlertUpdatedAt.Text = $"Cập nhật lúc {DateTime.Now:HH:mm:ss} • {activeBookings.Count} đoàn hoạt động";

            // Alert 1: Rà soát dịch vụ còn thiếu cho các đoàn đang hoạt động (HDV, Khách sạn với Tour có lưu trú đêm, Nhà hàng)
            var dkHasHdv = new HashSet<string>(phanCongs.Select(x => x.MaDK), StringComparer.OrdinalIgnoreCase);
            var dkHasKs = new HashSet<string>(datPhongs.Where(x => x.TrangThaiDisplay != "Đã hủy").Select(x => x.MaDK), StringComparer.OrdinalIgnoreCase);
            var dkHasNh = new HashSet<string>(datBans.Where(x => x.TrangThaiDisplay != "Đã hủy").Select(x => x.MaDK), StringComparer.OrdinalIgnoreCase);

            int thieuHdv = activeBookings.Count(b => !dkHasHdv.Contains(b.MaDK));
            int thieuKs = activeBookings.Count(b => !dayTourCodes.Contains(b.MaTour) && !dkHasKs.Contains(b.MaDK));
            int thieuNh = activeBookings.Count(b => !dkHasNh.Contains(b.MaDK));

            var missingParts = new List<string>();
            if (thieuHdv > 0) missingParts.Add($"{thieuHdv} đoàn chưa có HDV");
            if (thieuKs > 0) missingParts.Add($"{thieuKs} chưa đặt KS");
            if (thieuNh > 0) missingParts.Add($"{thieuNh} chưa đặt NH");

            if (missingParts.Count > 0)
            {
                StyleAlertCard(pnlAlertDichVu, icoAlertDichVu, lblAlertDichVuTitle, lblAlertDichVuDesc, isWarning: true, isDanger: false);
                lblAlertDichVuDesc.Text = string.Join(" • ", missingParts);
            }
            else
            {
                StyleAlertCard(pnlAlertDichVu, icoAlertDichVu, lblAlertDichVuTitle, lblAlertDichVuDesc, isWarning: false, isDanger: false);
                lblAlertDichVuDesc.Text = "Toàn bộ các đoàn đang hoạt động đã được bố trí đầy đủ 3 nhóm dịch vụ (HDV, Khách sạn, Nhà hàng).";
            }

            // Alert 2: Công nợ chưa quyết toán
            var noList = baoCao.Where(x => x.ConLai > 0).ToList();
            if (noList.Count > 0)
            {
                decimal tongNo = noList.Sum(x => x.ConLai);
                StyleAlertCard(pnlAlertCongNo, icoAlertCongNo, lblAlertCongNoTitle, lblAlertCongNoDesc, isWarning: true, isDanger: false);
                lblAlertCongNoDesc.Text = $"{noList.Count} đoàn chưa thanh toán đủ • Tổng công nợ: {FormatCurrency(tongNo)}";
            }
            else
            {
                StyleAlertCard(pnlAlertCongNo, icoAlertCongNo, lblAlertCongNoTitle, lblAlertCongNoDesc, isWarning: false, isDanger: false);
                lblAlertCongNoDesc.Text = "Tất cả các đoàn đang hoạt động đã quyết toán đủ 100%.";
            }

            // Alert 3: Cảnh báo đoàn bị lỗ vốn
            var loList = baoCao.Where(x => x.LoiNhuanGop < 0).ToList();
            if (loList.Count > 0)
            {
                decimal tongLo = loList.Sum(x => x.LoiNhuanGop);
                string maLo = string.Join(", ", loList.Take(3).Select(x => x.MaDK));
                StyleAlertCard(pnlAlertLoVon, icoAlertLoVon, lblAlertLoVonTitle, lblAlertLoVonDesc, isWarning: false, isDanger: true);
                lblAlertLoVonDesc.Text = $"{loList.Count} đoàn đang lỗ ({maLo}) • Mức lỗ: {FormatCurrency(tongLo)}";
            }
            else
            {
                decimal tongLn = baoCao.Sum(x => x.LoiNhuanGop);
                StyleAlertCard(pnlAlertLoVon, icoAlertLoVon, lblAlertLoVonTitle, lblAlertLoVonDesc, isWarning: false, isDanger: false);
                lblAlertLoVonDesc.Text = $"Không có đoàn lỗ vốn • Tổng lợi nhuận gộp: {FormatCurrency(tongLn)}";
            }
        }

        private void StyleAlertCard(Border card, System.Windows.Shapes.Path icon, TextBlock title, TextBlock desc, bool isWarning, bool isDanger)
        {
            if (isDanger)
            {
                card.SetResourceReference(Border.BackgroundProperty, "BadgeDangerBgBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BadgeDangerBorderBrush");
                icon.Fill = CreateBrush("#EF4444");
                icon.Data = (Geometry)FindResource("IconAlertCircle");
                title.SetResourceReference(TextBlock.ForegroundProperty, "BadgeDangerTextBrush");
                desc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            }
            else if (isWarning)
            {
                card.SetResourceReference(Border.BackgroundProperty, "BadgeWarnBgBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BadgeWarnBorderBrush");
                icon.Fill = CreateBrush("#F59E0B");
                icon.Data = (Geometry)FindResource("IconAlertCircle");
                title.SetResourceReference(TextBlock.ForegroundProperty, "BadgeWarnTextBrush");
                desc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            }
            else
            {
                card.SetResourceReference(Border.BackgroundProperty, "BadgeSuccessBgBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BadgeSuccessBorderBrush");
                icon.Fill = CreateBrush("#10B981");
                icon.Data = (Geometry)FindResource("IconCheckCircle");
                title.SetResourceReference(TextBlock.ForegroundProperty, "BadgeSuccessTextBrush");
                desc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            }
        }

        private static int GetTourDisplayPriority(TourModel t) => t.TrangThai switch
        {
            "Đang nhận khách" => 1,
            "Sẵn sàng nhận khách" => 2,
            "Đã đủ chỗ" => 3,
            "Đã ngưng nhận khách" => 4,
            "Đã hoàn thành" => 5,
            _ => 6
        };

        private static string FormatCurrency(decimal amount)
            => amount.ToString("#,##0", CultureInfo.InvariantCulture) + " đ";

        private static SolidColorBrush CreateBrush(string hex)
            => new((Color)ColorConverter.ConvertFromString(hex));
    }
}
