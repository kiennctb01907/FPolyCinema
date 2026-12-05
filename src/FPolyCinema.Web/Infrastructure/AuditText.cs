using FPolyCinema.Web.Domain.Constants;

namespace FPolyCinema.Web.Infrastructure;

/// <summary>Nhãn tiếng Việt và tông màu của hành động, loại đối tượng trong nhật ký thao tác (UI A13).</summary>
public static class AuditText
{
    public static (string Label, string Tone) Action(string action) => action switch
    {
        AuditAction.UserLocked => ("Khóa tài khoản nhân viên", "danger"),
        AuditAction.UserUnlocked => ("Mở tài khoản nhân viên", "success"),
        AuditAction.PricingUpdated => ("Sửa bảng giá", "info"),
        AuditAction.VoidBill => ("Hủy hóa đơn đã thanh toán", "danger"),
        AuditAction.OrphanSeatOverride => ("Bỏ qua luật ghế mồ côi", "warning"),
        AuditAction.SeatSwapped => ("Đổi ghế", "info"),
        AuditAction.HouseSeatReleased => ("Giải phóng ghế nội bộ", "info"),
        AuditAction.ShowtimeCancelled => ("Hủy suất do sự cố", "danger"),
        AuditAction.WastageApproved => ("Duyệt phiếu hủy hàng", "success"),
        AuditAction.WastageRejected => ("Từ chối phiếu hủy hàng", "warning"),
        AuditAction.VoucherCreated => ("Tạo voucher", "success"),
        AuditAction.VoucherUpdated => ("Sửa voucher", "info"),
        AuditAction.VoucherDeleted => ("Xóa voucher", "danger"),
        AuditAction.CustomerViewed => ("Xem hồ sơ khách", "neutral"),
        AuditAction.CustomerLocked => ("Khóa tài khoản khách", "danger"),
        AuditAction.CustomerUnlocked => ("Mở tài khoản khách", "success"),
        AuditAction.CustomerCreated => ("Thêm khách hàng", "success"),
        AuditAction.CustomerUpdated => ("Sửa thông tin khách", "info"),
        AuditAction.CustomerDeleted => ("Xóa khách hàng", "danger"),
        AuditAction.CashMovementCreated => ("Thu chi tiền mặt trong ca", "info"),
        AuditAction.CashMovementVoided => ("Hủy phiếu thu chi", "warning"),
        AuditAction.DayClosed => ("Chốt sổ ngày", "success"),
        AuditAction.DayCloseAdjusted => ("Điều chỉnh sau chốt ngày", "warning"),
        AuditAction.WorkShiftCreated => ("Thêm ca làm việc", "info"),
        AuditAction.WorkShiftUpdated => ("Sửa ca làm việc", "info"),
        AuditAction.WorkShiftDeleted => ("Xóa ca làm việc", "warning"),
        AuditAction.AttendanceAdjusted => ("Sửa chấm công", "warning"),
        AuditAction.ChecklistCompleted => ("Hoàn tất kiểm tra rạp", "success"),
        _ => (action, "neutral"),
    };

    public static string Entity(string entityType) => entityType switch
    {
        "Users" => "Người dùng",
        "Bills" => "Hóa đơn",
        "Vouchers" => "Voucher",
        "Showtimes" => "Suất chiếu",
        "PricingRules" => "Bảng giá",
        "AudienceDiscounts" => "Đối tượng ưu đãi",
        "WastageLogs" => "Phiếu hủy hàng",
        "Tickets" => "Vé",
        _ => entityType,
    };
}
