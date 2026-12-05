using FPolyCinema.Web.DAL;
using FPolyCinema.Web.Domain;
using FPolyCinema.Web.Domain.Constants;
using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Infrastructure;
using FPolyCinema.Web.Utils;
using Microsoft.Data.SqlClient;

namespace FPolyCinema.Web.Services;

/// <summary>Một dòng chấm công: một ca (có hoặc chưa có lượt) hoặc một lượt ngoài lịch.</summary>
public sealed record AttendanceLine(int UserId, string UserName, string Role, ShiftSlot? Shift, Attendance? Attendance, AttendanceVerdict Verdict, string? AdjusterName)
{
    public AttendanceTimes? Times => Attendance == null ? null : AttendanceService.Effective(Attendance);
}

/// <summary>Trang chấm công của chính nhân viên (UI P9).</summary>
public sealed record MyAttendance(int CinemaId, string CinemaName, Attendance? Open, bool OpenIsStale, PosShift? CashShift, List<AttendanceLine> Today,
    List<(ShiftSlot Shift, string CinemaName)> Upcoming, List<AttendanceLine> Month);

/// <summary>Một dòng bảng công tháng (SPEC 3.17-11).</summary>
public sealed record AttendanceSummaryRow(int UserId, string UserName, string Role, int Shifts, int ScheduledMinutes, int WorkedMinutes, int NightMinutes,
    int Late, int LeftEarly, int Absent, int ForgotOut, int Unscheduled);

/// <summary>Số người theo trạng thái hôm nay ở trang Vận hành ca (SPEC 3.17-17).</summary>
public sealed record AttendanceCounts(int Working, int NotIn, int ForgotOut, int Absent);

/// <summary>
/// Chấm công (SPEC 3.17-06..11). Giờ bấm gốc không đổi; quản lý sửa thì ghi giờ sửa, lý do, người sửa. Lịch không chặn vào ca;
/// thao tác bán, soát vé, bếp thì đòi đang chấm công (RequireClockedIn).
/// </summary>
public class AttendanceService
{
    private readonly IClock _clock;
    private readonly CinemaRules _rules;

    public AttendanceService(IClock clock, CinemaRules rules)
    {
        _clock = clock;
        _rules = rules;
    }

    public static AttendanceTimes Effective(Attendance a) => new(a.AdjustedInAt ?? a.ClockInAt, a.AdjustedOutAt ?? a.ClockOutAt);

    private static ShiftSlot Slot(WorkShift s) => new(s.Id, s.CinemaId, s.UserId, s.Position, s.StartAt, s.EndAt);

    /// <summary>Khoảng của ngày vận hành [06:00, 06:00 hôm sau).</summary>
    public static (DateTime From, DateTime Until) DayWindow(DateTime date) => (BusinessDayRules.DayStart(date), BusinessDayRules.DayStart(date.Date.AddDays(1)));

    /// <summary>
    /// Người thao tác phải đang chấm công ở rạp này (SPEC 3.17-07). Gọi trong transaction thì khóa lượt chấm công, nên không ra ca chen giữa được.
    /// </summary>
    public static void RequireClockedIn(int userId, int cinemaId, DateTime now, CinemaRules rules, string action, SqlConnection? conn = null, SqlTransaction? tx = null)
    {
        var open = AttendanceDAL.GetOpenByUser(userId, conn, tx);
        if (open != null && open.CinemaId == cinemaId && !AttendanceRules.IsStale(Effective(open).In, now, rules)) return;
        string message = open == null || open.CinemaId != cinemaId
            ? $"Bạn cần vào ca (chấm công) ở rạp này trước khi {action}. Mở trang Chấm công và bấm Vào ca."
            : $"Lượt chấm công từ {Fmt.DateTime(Effective(open).In)} đã quá {rules.AttendanceStaleHours} giờ. Bạn bấm Ra ca rồi Vào ca lại trước khi {action}.";
        throw new BusinessRuleException(ErrorCodes.ClockInRequired, message);
    }

    // ------------------------------------------------------------------ nhân viên tự chấm

    public Attendance ClockIn(int userId, int cinemaId)
    {
        return DBUtil.InTransaction((conn, tx) =>
        {
            var now = _clock.Now;
            if (AttendanceDAL.GetOpenByUser(userId, conn, tx) is { } open)
            {
                var t = Effective(open);
                throw new BusinessRuleException(ErrorCodes.InvalidTransition, AttendanceRules.IsStale(t.In, now, _rules)
                    ? $"Bạn còn lượt chấm công chưa ra ca từ {Fmt.DateTime(t.In)}. Bấm Ra ca trước; quản lý sẽ sửa giờ ra đúng."
                    : $"Bạn đang trong ca từ {Fmt.DateTime(t.In)}.");
            }
            var shifts = WorkShiftDAL.ByUserBetween(userId, now.AddHours(-24), now.AddHours(24), conn, tx).Where(s => s.CinemaId == cinemaId).Select(Slot);
            var a = new Attendance
            {
                UserId = userId, CinemaId = cinemaId, WorkShiftId = AttendanceRules.MatchShift(now, shifts, _rules)?.Id, ClockInAt = now, Source = AttendanceSource.Self,
            };
            AttendanceDAL.Insert(a, conn, tx);
            return a;
        });
    }

    public Attendance ClockOut(int userId)
    {
        return DBUtil.InTransaction((conn, tx) =>
        {
            var a = AttendanceDAL.GetOpenByUser(userId, conn, tx) ?? throw new BusinessRuleException(ErrorCodes.InvalidTransition, "Bạn chưa vào ca nên không có gì để ra ca.");
            if (PosShiftDAL.GetOpenByUser(userId, conn, tx) is { } cash)
                throw new BusinessRuleException(ErrorCodes.CashShiftStillOpen,
                    $"Bạn đang giữ ca két ở máy {cash.TerminalCode}. Đóng ca két (đếm và bàn giao tiền) trước khi ra ca.", new { closeUrl = "/pos/close-shift" });
            a.ClockOutAt = _clock.Now;
            AttendanceDAL.Update(a, conn, tx);
            return a;
        });
    }

    public MyAttendance Me(int userId, int cinemaId)
    {
        var now = _clock.Now;
        var open = AttendanceDAL.GetOpenByUser(userId);
        var today = PricingCalculator.OperatingDate(now).Date;
        var (from, until) = DayWindow(today);
        var cinemas = CinemaDAL.GetAll().ToDictionary(c => c.Id, c => c.Name);
        var monthFrom = BusinessDayRules.DayStart(new DateTime(today.Year, today.Month, 1));
        var me = UserDAL.GetById(userId)!;
        var lines = Lines(WorkShiftDAL.ByUserBetween(userId, monthFrom, until).Where(s => s.StartAt >= monthFrom).ToList(),
            AttendanceDAL.InBetween(null, userId, monthFrom, until), new Dictionary<int, User> { [me.Id] = me }, now);
        var upcoming = WorkShiftDAL.ByUserBetween(userId, now, now.AddDays(14)).Where(s => s.StartAt >= until)
            .Select(s => (Slot(s), cinemas.GetValueOrDefault(s.CinemaId, string.Empty))).ToList();
        return new MyAttendance(cinemaId, cinemas.GetValueOrDefault(cinemaId, string.Empty), open, open != null && AttendanceRules.IsStale(Effective(open).In, now, _rules),
            PosShiftDAL.GetOpenByUser(userId),
            lines.Where(l => (l.Shift?.StartAt ?? l.Times!.In) >= from).ToList(), upcoming,
            lines.OrderByDescending(l => l.Shift?.StartAt ?? l.Times!.In).ToList());
    }

    // ------------------------------------------------------------------ quản lý xem và sửa

    /// <summary>Ghép ca với lượt chấm công: lượt gắn ca thì đi cùng ca; lượt không gắn ca là ngoài lịch.</summary>
    private List<AttendanceLine> Lines(List<WorkShift> shifts, List<Attendance> attendances, IReadOnlyDictionary<int, User> users, DateTime now)
    {
        string Name(int id) => users.TryGetValue(id, out var u) ? u.FullName : UserDAL.GetById(id)?.FullName ?? $"#{id}";
        string Role(int id) => users.TryGetValue(id, out var u) ? u.Role : string.Empty;
        var lines = new List<AttendanceLine>();
        var used = new HashSet<int>();
        foreach (var s in shifts)
        {
            var mine = attendances.Where(a => a.WorkShiftId == s.Id).ToList();
            if (mine.Count == 0) lines.Add(new AttendanceLine(s.UserId, Name(s.UserId), Role(s.UserId), Slot(s), null, AttendanceRules.Judge(Slot(s), null, now, _rules), null));
            foreach (var a in mine)
            {
                used.Add(a.Id);
                lines.Add(new AttendanceLine(s.UserId, Name(s.UserId), Role(s.UserId), Slot(s), a, AttendanceRules.Judge(Slot(s), Effective(a), now, _rules),
                    a.AdjustedBy is int by ? Name(by) : null));
            }
        }
        foreach (var a in attendances.Where(a => !used.Contains(a.Id)))
            lines.Add(new AttendanceLine(a.UserId, Name(a.UserId), Role(a.UserId), null, a, AttendanceRules.Judge(null, Effective(a), now, _rules), a.AdjustedBy is int by ? Name(by) : null));
        return lines;
    }

    /// <summary>Mọi ca và lượt chấm công của rạp trong một ngày vận hành; kèm lượt còn mở từ những ngày trước.</summary>
    public List<AttendanceLine> Day(int cinemaId, DateTime date, int? scopeCinemaId)
    {
        CinemaScopeRules.EnsureAccess(scopeCinemaId, cinemaId);
        var (from, until) = DayWindow(date);
        var attendances = AttendanceDAL.InBetween(cinemaId, null, from, until);
        if (date.Date == PricingCalculator.OperatingDate(_clock.Now).Date)
            attendances.AddRange(AttendanceDAL.OpenAt(cinemaId).Where(o => attendances.All(a => a.Id != o.Id)));
        var users = UserDAL.GetAll().ToDictionary(u => u.Id);
        return Lines(WorkShiftDAL.StartingBetween(cinemaId, from, until), attendances, users, _clock.Now)
            .OrderBy(l => l.Shift?.StartAt ?? l.Times!.In).ThenBy(l => l.UserName).ToList();
    }

    public AttendanceCounts TodayCounts(int cinemaId)
    {
        var lines = Day(cinemaId, PricingCalculator.OperatingDate(_clock.Now).Date, null);
        int Count(string state) => lines.Count(l => l.Verdict.State == state);
        return new AttendanceCounts(Count(AttendanceState.Working), Count(AttendanceState.NotIn), Count(AttendanceState.ForgotOut), Count(AttendanceState.Absent));
    }

    /// <summary>Sửa giờ vào, giờ ra của một lượt (SPEC 3.17-10).</summary>
    public void Adjust(int attendanceId, DateTime? clockIn, DateTime? clockOut, string? reason, int adjustedBy, int? scopeCinemaId)
    {
        var a0 = AttendanceDAL.GetById(attendanceId);
        if (a0 == null || !CinemaScopeRules.CanAccess(scopeCinemaId, a0.CinemaId)) throw CategoryService.NotFound("Không tìm thấy lượt chấm công.");
        ApprovalRules.EnsureDifferentApprover(a0.UserId, adjustedBy);
        var now = _clock.Now;
        var errors = AttendanceRules.ValidateAdjust(clockIn, clockOut, reason, now);
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        DBUtil.InTransaction((conn, tx) =>
        {
            var a = AttendanceDAL.GetById(attendanceId, conn, tx)!;
            bool closing = clockOut != null && a.ClockOutAt == null && a.AdjustedOutAt == null;
            if (closing && PosShiftDAL.GetOpenByUser(a.UserId, conn, tx) is { } cash)
                throw new BusinessRuleException(ErrorCodes.CashShiftStillOpen, $"Nhân viên đang giữ ca két ở máy {cash.TerminalCode}; đóng ca két trước rồi mới điền giờ ra.");
            var before = Effective(a);
            if (before.In == clockIn && before.Out == clockOut) throw FieldErrors.Of("clockInAt", "Giờ vào và giờ ra chưa thay đổi.");
            a.AdjustedInAt = clockIn == a.ClockInAt ? null : clockIn;
            a.AdjustedOutAt = clockOut == a.ClockOutAt ? null : clockOut;
            if (a.ClockOutAt != null && clockOut == null) throw FieldErrors.Of("clockOutAt", "Lượt này đã có giờ ra; bạn nhập giờ ra đúng.");
            a.AdjustReason = reason!.Trim();
            a.AdjustedBy = adjustedBy;
            a.AdjustedAt = now;
            AttendanceDAL.Update(a, conn, tx);
            Audit(a, adjustedBy, $"Sửa chấm công của {UserDAL.GetById(a.UserId, conn, tx)!.FullName}: {Fmt.DateTime(before.In)} – {Fmt.DateTime(before.Out)} thành " +
                                 $"{Fmt.DateTime(clockIn)} – {Fmt.DateTime(clockOut)}; lý do: {a.AdjustReason}", now, conn, tx);
        });
    }

    /// <summary>Thêm lượt cho người quên chấm công (SPEC 3.17-10).</summary>
    public int AddManual(int cinemaId, int? userId, DateTime? clockIn, DateTime? clockOut, string? reason, int addedBy, int? scopeCinemaId)
    {
        CinemaScopeRules.EnsureAccess(scopeCinemaId, cinemaId);
        var staff = userId is int uid ? UserDAL.GetById(uid) : null;
        if (staff == null || staff.Role == Roles.Customer || (staff.CinemaId != null && staff.CinemaId != cinemaId)) throw FieldErrors.Of("userId", "Bạn chọn nhân viên của rạp này.");
        ApprovalRules.EnsureDifferentApprover(staff.Id, addedBy);
        var now = _clock.Now;
        var errors = AttendanceRules.ValidateAdjust(clockIn, clockOut, reason, now);
        if (clockOut == null) errors.TryAdd("clockOutAt", "Bạn nhập giờ ra.");
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        return DBUtil.InTransaction((conn, tx) =>
        {
            UserDAL.LockForSchedule(staff.Id, conn, tx);
            var overlap = AttendanceDAL.InBetween(null, staff.Id, clockIn!.Value.AddHours(-AttendanceRules.MaxSpanHours), clockOut!.Value, conn, tx)
                .FirstOrDefault(o => { var t = Effective(o); return t.In < clockOut && clockIn < (t.Out ?? now); });
            if (overlap != null) throw FieldErrors.Of("clockInAt", $"Trùng với lượt chấm công từ {Fmt.DateTime(Effective(overlap).In)}.");
            var shifts = WorkShiftDAL.ByUserBetween(staff.Id, clockIn.Value.AddHours(-24), clockIn.Value.AddHours(24), conn, tx).Where(s => s.CinemaId == cinemaId).Select(Slot);
            var a = new Attendance
            {
                UserId = staff.Id, CinemaId = cinemaId, WorkShiftId = AttendanceRules.MatchShift(clockIn.Value, shifts, _rules)?.Id, ClockInAt = clockIn.Value, ClockOutAt = clockOut,
                Source = AttendanceSource.Manual, AdjustReason = reason!.Trim(), AdjustedBy = addedBy, AdjustedAt = now,
            };
            AttendanceDAL.Insert(a, conn, tx);
            Audit(a, addedBy, $"Thêm lượt chấm công cho {staff.FullName}: {Fmt.DateTime(clockIn)} – {Fmt.DateTime(clockOut)}; lý do: {a.AdjustReason}", now, conn, tx);
            return a.Id;
        });
    }

    private static void Audit(Attendance a, int by, string detail, DateTime now, SqlConnection conn, SqlTransaction tx) =>
        AuditLogDAL.Insert(new AuditLog { UserId = by, Action = AuditAction.AttendanceAdjusted, EntityType = "Attendances", EntityId = a.Id.ToString(), Detail = detail, CreatedAt = now }, conn, tx);

    /// <summary>Bảng công tháng của rạp (SPEC 3.17-11).</summary>
    public List<AttendanceSummaryRow> Summary(int cinemaId, DateTime month, int? scopeCinemaId)
    {
        CinemaScopeRules.EnsureAccess(scopeCinemaId, cinemaId);
        var first = new DateTime(month.Year, month.Month, 1);
        DateTime from = BusinessDayRules.DayStart(first), until = BusinessDayRules.DayStart(first.AddMonths(1));
        var users = UserDAL.GetAll().ToDictionary(u => u.Id);
        var lines = Lines(WorkShiftDAL.StartingBetween(cinemaId, from, until), AttendanceDAL.InBetween(cinemaId, null, from, until), users, _clock.Now);
        return lines.GroupBy(l => l.UserId).Select(g => new AttendanceSummaryRow(g.Key, g.First().UserName, g.First().Role,
                g.Where(l => l.Shift != null).Select(l => l.Shift!.Id).Distinct().Count(),
                g.Where(l => l.Shift != null).GroupBy(l => l.Shift!.Id).Sum(x => AttendanceRules.Minutes(x.First().Shift!.StartAt, x.First().Shift!.EndAt)),
                g.Where(l => l.Attendance != null && l.Times!.Out != null).Sum(l => l.Verdict.WorkedMinutes),
                g.Where(l => l.Attendance != null && l.Times!.Out != null).Sum(l => l.Verdict.NightMinutes),
                g.Count(l => l.Verdict.LateMinutes > 0), g.Count(l => l.Verdict.EarlyMinutes > 0), g.Count(l => l.Verdict.State == AttendanceState.Absent),
                g.Count(l => l.Verdict.State == AttendanceState.ForgotOut), g.Count(l => l.Shift == null && l.Attendance != null)))
            .OrderBy(r => r.UserName).ToList();
    }
}
