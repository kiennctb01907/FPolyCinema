namespace FPolyCinema.Web.Domain.Constants;

/// <summary>Trạng thái ca bán hàng (cột PosShifts.Status).</summary>
public static class ShiftStatus
{
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";

    public static readonly string[] All = { Open, Closed };
}

/// <summary>Loại phiếu thu chi tiền mặt trong ca (cột CashMovements.Type, SPEC 3.16-01).</summary>
public static class CashMovementType
{
    /// <summary>Rút tiền từ ngăn kéo về két trung tâm.</summary>
    public const string SafeDrop = "SAFE_DROP";

    /// <summary>Bổ sung tiền lẻ từ két trung tâm vào ngăn kéo.</summary>
    public const string PaidIn = "PAID_IN";

    /// <summary>Chi tiền mặt từ ngăn kéo.</summary>
    public const string PaidOut = "PAID_OUT";

    public static readonly string[] All = { SafeDrop, PaidIn, PaidOut };
}

/// <summary>Số được điều chỉnh sau khi chốt ngày (cột DailyCloseAdjustments.Target, SPEC 3.16-14).</summary>
public static class AdjustmentTarget
{
    /// <summary>Số phải có.</summary>
    public const string Expected = "EXPECTED";

    /// <summary>Số thực nhận.</summary>
    public const string Actual = "ACTUAL";

    public static readonly string[] All = { Expected, Actual };
}

/// <summary>Loại yêu cầu phê duyệt (cột SupervisorApprovals.Type).</summary>
public static class ApprovalType
{
    public const string VoidBill = "VOID_BILL";

    public static readonly string[] All = { VoidBill };
}

/// <summary>Trạng thái yêu cầu phê duyệt (cột SupervisorApprovals.Status).</summary>
public static class ApprovalStatus
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Expired = "EXPIRED";

    public static readonly string[] All = { Pending, Approved, Rejected, Expired };
}

/// <summary>Cách duyệt (cột SupervisorApprovals.Method).</summary>
public static class ApprovalMethod
{
    public const string Pin = "PIN";
    public const string Remote = "REMOTE";

    public static readonly string[] All = { Pin, Remote };
}

/// <summary>Trạng thái phiếu hủy hàng (cột WastageLogs.Status).</summary>
public static class WastageStatus
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";

    public static readonly string[] All = { Pending, Approved, Rejected };
}

/// <summary>Loại giao dịch kho (cột InventoryTransactions.Type).</summary>
public static class InventoryTxnType
{
    public const string Import = "IMPORT";
    public const string Reserve = "RESERVE";
    public const string Release = "RELEASE";
    public const string Consume = "CONSUME";
    public const string Wastage = "WASTAGE";
    public const string Adjust = "ADJUST";

    public static readonly string[] All = { Import, Reserve, Release, Consume, Wastage, Adjust };
}

/// <summary>Loại hợp đồng doanh nghiệp (cột CorporateBookings.Type).</summary>
public static class CorporateType
{
    public const string PrivateScreening = "PRIVATE_SCREENING";
    public const string VoucherBatch = "VOUCHER_BATCH";

    public static readonly string[] All = { PrivateScreening, VoucherBatch };
}

/// <summary>Vị trí làm việc trong lịch (CONTRACTS C3-42, SPEC 3.17-01).</summary>
public static class WorkPosition
{
    public const string BoxOffice = "BOX_OFFICE";
    public const string Concession = "CONCESSION";
    public const string Gate = "GATE";
    public const string Supervisor = "SUPERVISOR";

    public static readonly string[] All = { BoxOffice, Concession, Gate, Supervisor };
}

/// <summary>Nguồn của lượt chấm công (CONTRACTS C3-43): nhân viên tự bấm hoặc quản lý thêm cho người quên.</summary>
public static class AttendanceSource
{
    public const string Self = "SELF";
    public const string Manual = "MANUAL";

    public static readonly string[] All = { Self, Manual };
}

/// <summary>Loại kiểm tra (CONTRACTS C3-44).</summary>
public static class ChecklistKind
{
    public const string Opening = "OPENING";
    public const string Closing = "CLOSING";

    public static readonly string[] All = { Opening, Closing };
}

/// <summary>Khu vực của mục kiểm tra (CONTRACTS C3-45).</summary>
public static class ChecklistArea
{
    public const string Safety = "SAFETY";
    public const string Auditorium = "AUDITORIUM";
    public const string Concession = "CONCESSION";
    public const string BoxOffice = "BOX_OFFICE";
    public const string Hygiene = "HYGIENE";

    public static readonly string[] All = { Safety, Auditorium, Concession, BoxOffice, Hygiene };
}

/// <summary>Phạm vi của mục kiểm tra (CONTRACTS C3-46): cả rạp hoặc từng phòng chiếu đang hoạt động.</summary>
public static class ChecklistScope
{
    public const string Cinema = "CINEMA";
    public const string Auditorium = "AUDITORIUM";

    public static readonly string[] All = { Cinema, Auditorium };
}
