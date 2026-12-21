using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace TourManagerPro.Views
{
    public partial class PdfPreviewWindow : Window
    {
        private readonly FlowDocument _document;
        private readonly string _jobName;

        public PdfPreviewWindow(FlowDocument document, string title, string jobName)
        {
            InitializeComponent();
            _document = document;
            _jobName = jobName;

            Title = title;
            lblPreviewTitle.Text = title;
            docViewer.Document = _document;

            btnClosePreview.Click += (s, e) => Close();
            btnPrintPdf.Click += BtnPrintPdf_Click;
        }

        private void BtnPrintPdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new PrintDialog();
                if (dlg.ShowDialog() == true)
                {
                    // Thiết lập khổ trang in thực tế rồi in FlowDocument
                    double prevWidth = _document.PageWidth;
                    double prevHeight = _document.PageHeight;
                    Thickness prevPadding = _document.PagePadding;

                    try
                    {
                        _document.PageWidth = dlg.PrintableAreaWidth;
                        _document.PageHeight = dlg.PrintableAreaHeight;
                        _document.ColumnWidth = dlg.PrintableAreaWidth;
                        _document.PagePadding = new Thickness(34);

                        IDocumentPaginatorSource paginatorSource = _document;
                        dlg.PrintDocument(paginatorSource.DocumentPaginator, _jobName);
                    }
                    finally
                    {
                        // Luôn khôi phục lại khổ xem trước A4 trên màn hình kể cả khi hủy hộp thoại lưu PDF
                        _document.PageWidth = prevWidth;
                        _document.PageHeight = prevHeight;
                        _document.ColumnWidth = prevWidth;
                        _document.PagePadding = prevPadding;
                    }

                    MessageBox.Show("Đã gửi lệnh In / Xuất PDF thành công!", "Hoàn tất xuất PDF", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi in / xuất PDF: {ex.Message}", "Lỗi xuất PDF", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
