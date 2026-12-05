namespace FPolyCinema.Web.Entities;

/// <summary>Một dòng của bảng Attendances: một lượt chấm công vào ca, ra ca (SPEC 3.17-06..10). Giờ bấm gốc không đổi; giờ sửa ghi ở AdjustedInAt, AdjustedOutAt.</summary>
public class Attendance
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CinemaId { get; set; }
    public int? WorkShiftId { get; set; }
    public DateTime ClockInAt { get; set; }
    public DateTime? ClockOutAt { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime? AdjustedInAt { get; set; }
    public DateTime? AdjustedOutAt { get; set; }
    public string? AdjustReason { get; set; }
    public int? AdjustedBy { get; set; }
    public DateTime? AdjustedAt { get; set; }
}
