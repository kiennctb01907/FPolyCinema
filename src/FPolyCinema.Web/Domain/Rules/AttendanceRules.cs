using FPolyCinema.Web.Infrastructure;

namespace FPolyCinema.Web.Domain.Rules;

/// <summary>Trạng thái chấm công hiển thị (tính ra, không lưu): khóa trong StatusDisplay nhóm "attendance".</summary>
public static class AttendanceState
{
    public const string Scheduled = "SCHEDULED";
    public const string NotIn = "NOT_IN";
    public const string Working = "WORKING";
    public const string OnTime = "ON_TIME";
    public const string Late = "LATE";
    public const string LeftEarly = "LEFT_EARLY";
    public const string Unscheduled = "UNSCHEDULED";
    public const string ForgotOut = "FORGOT_OUT";
    public const string Absent = "ABSENT";
}

/// <summary>Giờ vào, giờ ra đang có hiệu lực của một lượt (giờ sửa nếu có, không thì giờ bấm).</summary>
public sealed record AttendanceTimes(DateTime In, DateTime? Out);

/// <summary>Kết quả xét một người trong một ca hoặc một lượt chấm công ngoài lịch.</summary>
public sealed record AttendanceVerdict(string State, int LateMinutes, int EarlyMinutes, int WorkedMinutes, int NightMinutes);

/// <summary>
/// Chấm công (SPEC 3.17-06..10). Logic thuần, có unit test. Giờ làm và giờ đêm tính theo phút, từ giờ có hiệu lực.
/// </summary>
public static class AttendanceRules
{
    /// <summary>Còn mở sau giờ kết thúc ca quá số giờ này thì coi là quên ra ca.</summary>
    public const int ForgotAfterShiftEndHours = 2;

    public const int MaxSpanHours = 24;

    /// <summary>Ca được gắn khi vào ca lúc now: từ AttendanceEarlyMinutes trước giờ bắt đầu tới trước giờ kết thúc; nhiều ca thì lấy ca bắt đầu sớm nhất.</summary>
    public static ShiftSlot? MatchShift(DateTime now, IEnumerable<ShiftSlot> shifts, CinemaRules rules) =>
        shifts.Where(s => now >= s.StartAt.AddMinutes(-rules.AttendanceEarlyMinutes) && now < s.EndAt).OrderBy(s => s.StartAt).FirstOrDefault();

    /// <summary>Lượt mở quá lâu không còn dùng để thao tác (SPEC 3.17-07).</summary>
    public static bool IsStale(DateTime clockIn, DateTime now, CinemaRules rules) => (now - clockIn).TotalHours > rules.AttendanceStaleHours;

    public static int Minutes(DateTime from, DateTime until) => until > from ? (int)Math.Round((until - from).TotalMinutes) : 0;

    /// <summary>Xét một ca (có thể không có lượt chấm công) hoặc một lượt ngoài lịch (shift rỗng).</summary>
    public static AttendanceVerdict Judge(ShiftSlot? shift, AttendanceTimes? a, DateTime now, CinemaRules rules)
    {
        int grace = rules.AttendanceGraceMinutes;
        if (a == null)
        {
            if (shift == null) return new AttendanceVerdict(AttendanceState.Scheduled, 0, 0, 0, 0);
            if (now >= shift.EndAt) return new AttendanceVerdict(AttendanceState.Absent, 0, 0, 0, 0);
            if (now > shift.StartAt.AddMinutes(grace)) return new AttendanceVerdict(AttendanceState.NotIn, Minutes(shift.StartAt, now), 0, 0, 0);
            return new AttendanceVerdict(AttendanceState.Scheduled, 0, 0, 0, 0);
        }
        var until = a.Out ?? now;
        int worked = Minutes(a.In, until), night = WorkShiftRules.NightMinutes(a.In, until);
        int late = shift != null && a.In > shift.StartAt.AddMinutes(grace) ? Minutes(shift.StartAt, a.In) : 0;
        int early = shift != null && a.Out is DateTime o && o < shift.EndAt.AddMinutes(-grace) ? Minutes(o, shift.EndAt) : 0;
        string state;
        if (a.Out == null)
        {
            bool forgot = IsStale(a.In, now, rules) || (shift != null && now > shift.EndAt.AddHours(ForgotAfterShiftEndHours));
            state = forgot ? AttendanceState.ForgotOut : AttendanceState.Working;
        }
        else if (shift == null) state = AttendanceState.Unscheduled;
        else if (late > 0) state = AttendanceState.Late;
        else if (early > 0) state = AttendanceState.LeftEarly;
        else state = AttendanceState.OnTime;
        return new AttendanceVerdict(state, late, early, worked, night);
    }

    /// <summary>Lỗi theo ô khi quản lý sửa hoặc thêm lượt chấm công (SPEC 3.17-10).</summary>
    public static Dictionary<string, string> ValidateAdjust(DateTime? clockIn, DateTime? clockOut, string? reason, DateTime now)
    {
        var e = new Dictionary<string, string>();
        if (clockIn == null) e["clockInAt"] = "Bạn nhập giờ vào.";
        else if (clockIn > now) e["clockInAt"] = "Giờ vào không được ở tương lai.";
        if (clockOut != null && clockIn != null)
        {
            if (clockOut <= clockIn) e["clockOutAt"] = "Giờ ra phải sau giờ vào.";
            else if ((clockOut.Value - clockIn.Value).TotalHours > MaxSpanHours) e["clockOutAt"] = $"Giờ ra cách giờ vào không quá {MaxSpanHours} giờ.";
            else if (clockOut > now) e["clockOutAt"] = "Giờ ra không được ở tương lai.";
        }
        var r = (reason ?? string.Empty).Trim();
        if (r.Length is < 5 or > 300) e["reason"] = "Bạn ghi lý do sửa (5–300 ký tự).";
        return e;
    }

    /// <summary>"7:30" cho bảng công.</summary>
    public static string HoursText(int minutes) => $"{minutes / 60}:{minutes % 60:00}";
}
