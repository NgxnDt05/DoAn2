using System;
using System.Text.RegularExpressions;

namespace TourManagerPro.Helpers
{
    /// <summary>
    /// Tiện ích kiểm tra hợp lệ ngày tháng theo ngữ cảnh Thêm mới và Cập nhật (Phương án 1):
    /// - Thêm mới: không cho phép ngày ở trong quá khứ (&lt; DateTime.Today).
    /// - Cập nhật: cho phép giữ nguyên ngày cũ của bản ghi (dù đã qua) để chỉnh sửa trạng thái/thanh toán/ghi chú;
    ///   chỉ báo lỗi nếu cố tình đổi sang một ngày quá khứ khác.
    /// </summary>
    public static class ValidationHelper
    {
        private static readonly Regex EmailRegex = new(
            @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9-]+(\.[a-zA-Z0-9-]+)*\.[a-zA-Z]{2,}$",
            RegexOptions.Compiled);

        private static readonly Regex PhoneRegex = new(@"^\d{10}$", RegexOptions.Compiled);

        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            string trimmed = email.Trim();
            if (trimmed.Contains("..")) return false;
            return EmailRegex.IsMatch(trimmed);
        }

        public static bool IsValidPhoneNumber(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            return PhoneRegex.IsMatch(phone.Trim());
        }
        public static bool ValidateDate(
            DateTime? selectedDate,
            string fieldLabel,
            DateTime? originalDate,
            out string errorMessage)
        {
            if (!selectedDate.HasValue)
            {
                errorMessage = $"Lỗi nhập liệu: Vui lòng chọn {fieldLabel}!";
                return false;
            }

            DateTime chosen = selectedDate.Value.Date;
            DateTime today = DateTime.Today;
            string capLabel = string.IsNullOrEmpty(fieldLabel)
                ? fieldLabel
                : char.ToUpper(fieldLabel[0]) + fieldLabel[1..];

            if (!originalDate.HasValue)
            {
                if (chosen < today)
                {
                    errorMessage = $"Lỗi {fieldLabel}: {capLabel} ({chosen:dd/MM/yyyy}) không được ở trong quá khứ! Vui lòng chọn từ ngày hôm nay ({today:dd/MM/yyyy}) trở đi.";
                    return false;
                }
            }
            else
            {
                DateTime original = originalDate.Value.Date;
                if (chosen != original && chosen < today)
                {
                    errorMessage = $"Lỗi {fieldLabel}: Không thể đổi {fieldLabel} sang một ngày quá khứ khác ({chosen:dd/MM/yyyy})! Bạn có thể giữ nguyên ngày cũ ({original:dd/MM/yyyy}) để cập nhật trạng thái/thông tin, hoặc chọn từ hôm nay ({today:dd/MM/yyyy}) trở đi.";
                    return false;
                }
            }

            errorMessage = string.Empty;
            return true;
        }

        public static bool ValidateDateRange(
            DateTime? startDate,
            DateTime? endDate,
            string startLabel,
            string endLabel,
            DateTime? originalStartDate,
            DateTime? originalEndDate,
            out string errorMessage,
            out bool focusEndDate)
        {
            focusEndDate = false;

            if (!ValidateDate(startDate, startLabel, originalStartDate, out errorMessage))
                return false;

            if (!ValidateDate(endDate, endLabel, originalEndDate, out errorMessage))
            {
                focusEndDate = true;
                return false;
            }

            if (endDate!.Value.Date < startDate!.Value.Date)
            {
                focusEndDate = true;
                string capEnd = string.IsNullOrEmpty(endLabel)
                    ? endLabel
                    : char.ToUpper(endLabel[0]) + endLabel[1..];
                errorMessage = $"Lỗi ngày: {capEnd} ({endDate.Value:dd/MM/yyyy}) phải sau hoặc bằng {startLabel} ({startDate.Value:dd/MM/yyyy})!";
                return false;
            }

            return true;
        }
    }
}
