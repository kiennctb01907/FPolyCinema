using FPolyCinema.Web.DAL;
using FPolyCinema.Web.Domain;
using FPolyCinema.Web.Domain.Constants;
using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Infrastructure;
using FPolyCinema.Web.Utils;

namespace FPolyCinema.Web.Services;

/// <summary>Một nhân viên trong bảng tuần kèm tổng giờ tuần.</summary>
public sealed record WeekStaffRow(StaffInfo Staff, double WeekHours);

/// <summary>Một ngày hoạt động và các khoảng giờ thiếu người theo vị trí (rỗng là đủ người).</summary>
public sealed record CoverageDay(DateTime Day, DateTime Open, DateTime Close, Dictionary<string, List<(DateTime From, DateTime Until)>> Gaps)
{
    public bool Complete => Gaps.Values.All(g => g.Count == 0);
}

/// <summary>Lịch một tuần của rạp (UI A16).</summary>
public sealed record WeekView(int CinemaId, DateTime WeekStart, List<WeekStaffRow> Staff, List<ShiftSlot> Shifts, List<string> Warnings, List<CoverageDay> Coverage);

/// <summary>
/// Lịch làm việc (SPEC 3.17-01..05). Kiểm quy tắc trong transaction có khóa theo nhân viên, nên hai người cùng xếp ca cho một nhân viên
/// không cùng lọt qua kiểm trùng giờ. Ca đã bắt đầu hoặc đã có chấm công thì không sửa, không xóa.
/// </summary>
public class WorkShiftService
{
    /// <summary>Vị trí cần có người suốt khung giờ hoạt động (SPEC 3.17-04).</summary>
    public static readonly string[] CoveredPositions = { WorkPosition.Supervisor, WorkPosition.BoxOffice, WorkPosition.Gate };

    private readonly IClock _clock;
    private readonly CinemaRules _rules;

    public WorkShiftService(IClock clock, CinemaRules rules)
    {
        _clock = clock;
        _rules = rules;
    }

    public static StaffInfo Info(User u) => new(u.Id, u.FullName, u.Role, u.CinemaId, u.Active, u.BirthDate);

    private static ShiftSlot Slot(WorkShift s) => new(s.Id, s.CinemaId, s.UserId, s.Position, s.StartAt, s.EndAt);

    /// <summary>Nhân viên xếp được ở rạp: nhân viên đang làm của rạp và quản lý toàn chuỗi.</summary>
    public static List<User> StaffOf(int cinemaId) => UserDAL.GetAll()
        .Where(u => u.Active && u.Role != Roles.Customer && (u.CinemaId == cinemaId || (u.Role == Roles.Manager && u.CinemaId == null)))
        .OrderBy(u => Array.IndexOf(Roles.All, u.Role)).ThenBy(u => u.FullName).ToList();

    public WeekView Week(int cinemaId, DateTime anyDay, int? scopeCinemaId)
    {
        CinemaScopeRules.EnsureAccess(scopeCinemaId, cinemaId);
        var weekStart = WorkShiftRules.WeekStart(anyDay);
        DateTime from = BusinessDayRules.DayStart(weekStart), until = BusinessDayRules.DayStart(weekStart.AddDays(7));
        // Đủ rộng để tính làm thêm theo tháng và 7 ngày liền
        var monthFrom = BusinessDayRules.DayStart(new DateTime(weekStart.Year, weekStart.Month, 1).AddDays(-7));
        var monthUntil = BusinessDayRules.DayStart(new DateTime(weekStart.AddDays(6).Year, weekStart.AddDays(6).Month, 1).AddMonths(1).AddDays(7));
        var around = WorkShiftDAL.StartingBetween(null, monthFrom, monthUntil).Select(Slot).ToList();
        var shifts = around.Where(s => s.CinemaId == cinemaId && s.StartAt >= from && s.StartAt < until).ToList();

        var users = UserDAL.GetAll().ToDictionary(u => u.Id);
        var staff = StaffOf(cinemaId);
        foreach (var id in shifts.Select(s => s.UserId).Distinct().Where(id => staff.All(u => u.Id != id))) staff.Add(users[id]);
        var rows = staff.Select(u => new WeekStaffRow(Info(u), around.Where(s => s.UserId == u.Id && s.StartAt >= from && s.StartAt < until).Sum(s => s.Hours))).ToList();
        var warnings = staff.SelectMany(u => WorkShiftRules.Warnings(Info(u), around.Where(s => s.UserId == u.Id).ToList(), weekStart, _rules)
            .Where(w => around.Any(s => s.UserId == u.Id && s.StartAt >= from && s.StartAt < until) || !w.Contains("ngày sinh"))).ToList();
        return new WeekView(cinemaId, weekStart, rows, shifts, warnings, Coverage(cinemaId, weekStart, shifts));
    }

    /// <summary>Khung giờ hoạt động mỗi ngày (30 phút trước suất đầu tới 30 phút sau suất cuối) thiếu người ở các vị trí cần có.</summary>
    private static List<CoverageDay> Coverage(int cinemaId, DateTime weekStart, List<ShiftSlot> shifts)
    {
        var result = new List<CoverageDay>();
        var times = ShowtimeDAL.TimesOfCinema(cinemaId, BusinessDayRules.DayStart(weekStart), BusinessDayRules.DayStart(weekStart.AddDays(7)));
        foreach (var day in times.GroupBy(t => PricingCalculator.OperatingDate(t.Start).Date).OrderBy(g => g.Key))
        {
            var open = day.Min(t => t.Start).AddMinutes(-30);
            var close = day.Max(t => t.End).AddMinutes(30);
            result.Add(new CoverageDay(day.Key, open, close, CoveredPositions.ToDictionary(p => p,
                p => WorkShiftRules.CoverageGaps(open, close, shifts.Where(s => s.Position == p).Select(s => (s.StartAt, s.EndAt))))));
        }
        return result;
    }

    /// <summary>Thêm hoặc sửa ca. Trả Id.</summary>
    public int Save(WorkShiftInput x, int by, int? scopeCinemaId)
    {
        CinemaScopeRules.EnsureAccess(scopeCinemaId, x.CinemaId);
        var now = _clock.Now;
        return DBUtil.InTransaction((conn, tx) =>
        {
            WorkShift? old = null;
            if (x.Id is int id)
            {
                old = WorkShiftDAL.GetById(id, conn, tx);
                if (old == null || !CinemaScopeRules.CanAccess(scopeCinemaId, old.CinemaId) || old.CinemaId != x.CinemaId) throw CategoryService.NotFound("Không tìm thấy ca.");
                EnsureEditable(old, now, conn, tx);
                UserDAL.LockForSchedule(old.UserId, conn, tx);
            }
            var staff = x.UserId is int uid ? UserDAL.GetById(uid, conn, tx) : null;
            if (staff != null) UserDAL.LockForSchedule(staff.Id, conn, tx);
            var others = staff == null || x.StartAt == null || x.EndAt == null ? new List<ShiftSlot>()
                : WorkShiftDAL.ByUserBetween(staff.Id, x.StartAt.Value.AddDays(-8), x.EndAt.Value.AddDays(8), conn, tx).Select(Slot).ToList();
            var check = WorkShiftRules.Validate(x, staff == null || staff.Role == Roles.Customer ? null : Info(staff), others, now, _rules);
            if (check.Fields.Count > 0) throw FieldErrors.Of(check.Fields);
            if (check.Conflicts.Count > 0)
                throw new BusinessRuleException(ErrorCodes.ScheduleConflict, "Không xếp được ca này: " + string.Join(" ", check.Conflicts), new { reasons = check.Conflicts });
            var s = old ?? new WorkShift { CreatedBy = by, CreatedAt = now, CinemaId = x.CinemaId };
            s.UserId = staff!.Id;
            s.Position = x.Position!;
            s.StartAt = x.StartAt!.Value;
            s.EndAt = x.EndAt!.Value;
            s.Note = string.IsNullOrWhiteSpace(x.Note) ? null : x.Note.Trim();
            if (old == null) WorkShiftDAL.Insert(s, conn, tx); else WorkShiftDAL.Update(s, conn, tx);
            AuditLogDAL.Insert(new AuditLog
            {
                UserId = by, Action = old == null ? AuditAction.WorkShiftCreated : AuditAction.WorkShiftUpdated, EntityType = "WorkShifts", EntityId = s.Id.ToString(),
                Detail = $"{staff.FullName}, {StatusDisplay.Of(StatusDisplay.Positions, s.Position).Label}: {Fmt.DateTime(s.StartAt)} – {Fmt.DateTime(s.EndAt)}", CreatedAt = now,
            }, conn, tx);
            return s.Id;
        });
    }

    public void Delete(int id, int by, int? scopeCinemaId)
    {
        var now = _clock.Now;
        DBUtil.InTransaction((conn, tx) =>
        {
            var s = WorkShiftDAL.GetById(id, conn, tx);
            if (s == null || !CinemaScopeRules.CanAccess(scopeCinemaId, s.CinemaId)) throw CategoryService.NotFound("Không tìm thấy ca.");
            EnsureEditable(s, now, conn, tx);
            WorkShiftDAL.Delete(id, conn, tx);
            AuditLogDAL.Insert(new AuditLog
            {
                UserId = by, Action = AuditAction.WorkShiftDeleted, EntityType = "WorkShifts", EntityId = id.ToString(),
                Detail = $"{UserDAL.GetById(s.UserId, conn, tx)?.FullName}, {StatusDisplay.Of(StatusDisplay.Positions, s.Position).Label}: {Fmt.DateTime(s.StartAt)} – {Fmt.DateTime(s.EndAt)}",
                CreatedAt = now,
            }, conn, tx);
        });
    }

    private static void EnsureEditable(WorkShift s, DateTime now, Microsoft.Data.SqlClient.SqlConnection conn, Microsoft.Data.SqlClient.SqlTransaction tx)
    {
        if (s.StartAt <= now) throw new BusinessRuleException(ErrorCodes.InvalidTransition, "Ca đã bắt đầu hoặc đã qua nên không sửa, không xóa được.");
        if (WorkShiftDAL.HasAttendance(s.Id, conn, tx)) throw new BusinessRuleException(ErrorCodes.InvalidTransition, "Ca đã có lượt chấm công nên không sửa, không xóa được.");
    }
}
