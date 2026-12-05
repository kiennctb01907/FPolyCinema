namespace FPolyCinema.Web.Domain.Constants;

/// <summary>Tên policy phân quyền (CONTRACTS mục 2). Program.cs khai báo bằng AddPolicy với đúng tên này.</summary>
public static class Policies
{
    /// <summary>POSCashier, TicketInspector, ShiftManager, Manager – giữ đúng tên slide bài 4.</summary>
    public const string EmployeeOrManager = "EmployeeOrManager";

    /// <summary>Manager – giữ đúng tên slide bài 4.</summary>
    public const string ManagerOnly = "ManagerOnly";

    /// <summary>POSCashier, ShiftManager, Manager.</summary>
    public const string PosStaff = "PosStaff";

    /// <summary>TicketInspector, ShiftManager, Manager.</summary>
    public const string GateStaff = "GateStaff";

    /// <summary>ShiftManager, Manager.</summary>
    public const string SupervisorOrManager = "SupervisorOrManager";

    /// <summary>Customer.</summary>
    public const string CustomerOnly = "CustomerOnly";
}

/// <summary>Tên claim trong cookie đăng nhập (SPEC 2.5): ngoài NameIdentifier, Name, Email, Role của ClaimTypes.</summary>
public static class AppClaims
{
    /// <summary>Rạp của nhân viên; không có với khách và quản lý toàn chuỗi.</summary>
    public const string CinemaId = "CinemaId";

    /// <summary>"1" khi tài khoản đang dùng mật khẩu được cấp (Users.MustChangePassword = 1).</summary>
    public const string MustChangePassword = "MustChangePassword";

    /// <summary>Dấu của mật khẩu hiện tại; đổi mật khẩu thì các phiên mang dấu cũ bị đăng xuất.</summary>
    public const string PasswordStamp = "PasswordStamp";
}

/// <summary>Hành động ghi vào AuditLogs (CONTRACTS C3-39), mỗi phase thêm hành động của mình.</summary>
public static class AuditAction
{
    public const string UserLocked = "USER_LOCKED";
    public const string UserUnlocked = "USER_UNLOCKED";

    /// <summary>Sửa bảng giá: các dòng PricingRules của một rạp hoặc mức giảm AudienceDiscounts (SPEC 2.7).</summary>
    public const string PricingUpdated = "PRICING_UPDATED";

    /// <summary>Hủy hóa đơn đã thanh toán (VOIDED_BY_POS), quản lý duyệt (SPEC 2.7, 3.6).</summary>
    public const string VoidBill = "VOID_BILL";

    /// <summary>Nhân viên quầy bỏ qua luật ghế mồ côi kèm lý do (SPEC 2.7, 3.5).</summary>
    public const string OrphanSeatOverride = "ORPHAN_SEAT_OVERRIDE";

    /// <summary>Đổi hoặc nâng hạng ghế tại quầy (SPEC 2.7-07, 3.10).</summary>
    public const string SeatSwapped = "SEAT_SWAPPED";

    /// <summary>Giải phóng ghế nội bộ của một suất (SPEC 2.7-07, 3.2-07).</summary>
    public const string HouseSeatReleased = "HOUSE_SEAT_RELEASED";

    /// <summary>Hủy suất do sự cố (SPEC 2.7-07, 3.10).</summary>
    public const string ShowtimeCancelled = "SHOWTIME_CANCELLED";

    /// <summary>Duyệt phiếu hủy hàng hỏng (SPEC 2.7-07, 3.11-15).</summary>
    public const string WastageApproved = "WASTAGE_APPROVED";

    /// <summary>Từ chối phiếu hủy hàng hỏng.</summary>
    public const string WastageRejected = "WASTAGE_REJECTED";

    // ---------------------------------------------------------------- bổ sung 27/11/2026 (SPEC 3.15)
    /// <summary>Tạo voucher khuyến mãi (SPEC 3.15-01).</summary>
    public const string VoucherCreated = "VOUCHER_CREATED";

    /// <summary>Sửa hoặc bật tắt voucher (SPEC 3.15-02).</summary>
    public const string VoucherUpdated = "VOUCHER_UPDATED";

    /// <summary>Xóa voucher chưa dùng lần nào (SPEC 3.15-04).</summary>
    public const string VoucherDeleted = "VOUCHER_DELETED";

    /// <summary>Nhân viên mở trang chi tiết khách hàng có đầy đủ dữ liệu cá nhân (SPEC 3.15-05).</summary>
    public const string CustomerViewed = "CUSTOMER_VIEWED";

    /// <summary>Khóa tài khoản khách kèm lý do (SPEC 3.15-07).</summary>
    public const string CustomerLocked = "CUSTOMER_LOCKED";

    /// <summary>Mở lại tài khoản khách kèm lý do (SPEC 3.15-07).</summary>
    public const string CustomerUnlocked = "CUSTOMER_UNLOCKED";

    /// <summary>Quản lý rạp thêm khách hàng (SPEC 3.15-17).</summary>
    public const string CustomerCreated = "CUSTOMER_CREATED";

    /// <summary>Sửa họ tên, email, số điện thoại, ngày sinh của khách (SPEC 3.15-18).</summary>
    public const string CustomerUpdated = "CUSTOMER_UPDATED";

    /// <summary>Xóa khách chưa có giao dịch nào (SPEC 3.14-08, 3.15-18).</summary>
    public const string CustomerDeleted = "CUSTOMER_DELETED";

    // ---------------------------------------------------------------- bổ sung 01/12/2026 (SPEC 3.16)
    /// <summary>Lập phiếu rút tiền, thu, chi trong ca (SPEC 3.16-02).</summary>
    public const string CashMovementCreated = "CASH_MOVEMENT_CREATED";

    /// <summary>Hủy phiếu thu chi trong ca (SPEC 3.16-03).</summary>
    public const string CashMovementVoided = "CASH_MOVEMENT_VOIDED";

    /// <summary>Chốt sổ ngày (SPEC 3.16-13).</summary>
    public const string DayClosed = "DAY_CLOSED";

    /// <summary>Điều chỉnh sau khi chốt ngày (SPEC 3.16-14).</summary>
    public const string DayCloseAdjusted = "DAY_CLOSE_ADJUSTED";

    /// <summary>Thêm, sửa, xóa ca trong lịch làm việc (SPEC 3.17-01).</summary>
    public const string WorkShiftCreated = "WORK_SHIFT_CREATED";
    public const string WorkShiftUpdated = "WORK_SHIFT_UPDATED";
    public const string WorkShiftDeleted = "WORK_SHIFT_DELETED";

    /// <summary>Quản lý sửa hoặc thêm lượt chấm công (SPEC 3.17-10).</summary>
    public const string AttendanceAdjusted = "ATTENDANCE_ADJUSTED";

    /// <summary>Hoàn tất kiểm tra mở hoặc đóng rạp (SPEC 3.17-13).</summary>
    public const string ChecklistCompleted = "CHECKLIST_COMPLETED";

    /// <summary>Mọi hành động, theo thứ tự hiện ở bộ lọc nhật ký thao tác (UI A13).</summary>
    public static readonly string[] All =
    {
        UserLocked, UserUnlocked, PricingUpdated, VoidBill, OrphanSeatOverride, SeatSwapped, HouseSeatReleased, ShowtimeCancelled, WastageApproved, WastageRejected,
        VoucherCreated, VoucherUpdated, VoucherDeleted, CustomerViewed, CustomerLocked, CustomerUnlocked, CustomerCreated, CustomerUpdated, CustomerDeleted,
        CashMovementCreated, CashMovementVoided, DayClosed, DayCloseAdjusted,
        WorkShiftCreated, WorkShiftUpdated, WorkShiftDeleted, AttendanceAdjusted, ChecklistCompleted,
    };
}
