using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Services;

namespace FPolyCinema.Web.ViewModels;

/// <summary>Chấm công của chính mình (UI P9).</summary>
public sealed class MyAttendanceVm
{
    public MyAttendance Data { get; init; } = null!;
    public DateTime Now { get; init; }
}

/// <summary>Bảng chấm công dùng chung (_AttendanceTable). SelfId: dòng của người này không có nút sửa.</summary>
public sealed record AttendanceTableVm(List<AttendanceLine> Lines, bool CanAdjust, bool ShowDate, int SelfId = 0);

/// <summary>Lịch làm việc một tuần (UI A16).</summary>
public sealed class WorkShiftWeekVm
{
    public List<Cinema> Cinemas { get; init; } = new();
    public Cinema Cinema { get; init; } = null!;
    public WeekView Data { get; init; } = null!;
    public List<StaffInfo> Users { get; init; } = new();
    public DateTime Now { get; init; }
    public bool CanEdit { get; init; }
}

/// <summary>Chấm công trong ngày của rạp (UI A17).</summary>
public sealed class AttendanceDayVm
{
    public List<Cinema> Cinemas { get; init; } = new();
    public Cinema Cinema { get; init; } = null!;
    public DateTime Date { get; init; }
    public List<AttendanceLine> Lines { get; init; } = new();

    /// <summary>Nhân viên thêm lượt được (đã bỏ chính người xem).</summary>
    public List<User> Staff { get; init; } = new();
    public DateTime Now { get; init; }
}

/// <summary>Bảng công tháng (UI A17-02).</summary>
public sealed class AttendanceSummaryVm
{
    public List<Cinema> Cinemas { get; init; } = new();
    public Cinema Cinema { get; init; } = null!;
    public DateTime Month { get; init; }
    public List<AttendanceSummaryRow> Rows { get; init; } = new();
}

/// <summary>Kiểm tra mở và đóng rạp (UI A18).</summary>
public sealed class ChecklistVm
{
    public List<Cinema> Cinemas { get; init; } = new();
    public Cinema Cinema { get; init; } = null!;
    public ChecklistView Data { get; init; } = null!;
    public bool IsManager { get; init; }
}

/// <summary>Một kết quả gửi từ form kiểm tra: results[i].itemId, results[i].auditoriumId, results[i].passed, results[i].value, results[i].note.</summary>
public sealed class ChecklistResultForm
{
    public int ItemId { get; set; }
    public int? AuditoriumId { get; set; }
    public bool? Passed { get; set; }
    public decimal? Value { get; set; }
    public string? Note { get; set; }
}

/// <summary>Danh mục kiểm tra (UI A19).</summary>
public sealed class ChecklistItemsVm
{
    public List<Cinema> Cinemas { get; init; } = new();
    public Cinema Cinema { get; init; } = null!;
    public string? Kind { get; init; }
    public List<ChecklistItem> Items { get; init; } = new();
    public bool HasAny { get; init; }
}

/// <summary>Form thêm, sửa mục kiểm tra (UI A19).</summary>
public sealed class ChecklistItemFormVm
{
    public int? Id { get; set; }
    public int CinemaId { get; set; }
    public string CinemaName { get; set; } = string.Empty;
    public string? Kind { get; set; }
    public string? Area { get; set; }
    public string? Name { get; set; }
    public string? Scope { get; set; }
    public bool Required { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public string? Unit { get; set; }
    public int SortOrder { get; set; }

    /// <summary>Mục đã có kết quả: không đổi loại hay phạm vi.</summary>
    public bool Used { get; set; }
}
