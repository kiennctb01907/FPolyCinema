using System.Globalization;
using FPolyCinema.Web.DAL;
using FPolyCinema.Web.Domain;
using FPolyCinema.Web.Domain.Constants;
using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Infrastructure;
using FPolyCinema.Web.Services;
using FPolyCinema.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FPolyCinema.Web.Controllers;

/// <summary>Chọn rạp cho các trang nhân sự: tài khoản gắn rạp chỉ có rạp mình; rạp khác coi như không tìm thấy (SPEC 3.17-18).</summary>
public abstract class CinemaScopedController : AppControllerBase
{
    protected readonly CinemaContextService Cinemas;

    protected CinemaScopedController(CinemaContextService cinemas) => Cinemas = cinemas;

    protected Cinema? Pick(int? cinemaId)
    {
        var list = Cinemas.AccessibleCinemas;
        int id = cinemaId ?? Cinemas.CurrentCinemaId ?? list[0].Id;
        return list.FirstOrDefault(c => c.Id == id);
    }

    protected int? Scope => Cinemas.BoundCinemaId;
}

/// <summary>Chấm công của chính nhân viên (UI P9, SPEC 3.17-06..08).</summary>
[Authorize(Policy = Policies.EmployeeOrManager)]
[Route("pos/attendance")]
public class AttendanceController : CinemaScopedController
{
    private readonly AttendanceService _attendance;
    private readonly IClock _clock;

    public AttendanceController(AttendanceService attendance, CinemaContextService cinemas, IClock clock) : base(cinemas)
    {
        _attendance = attendance;
        _clock = clock;
    }

    /// <summary>Rạp chấm công: rạp của nhân viên; quản lý toàn chuỗi dùng rạp đang chọn.</summary>
    private int CinemaId => Pick(null)!.Id;

    [HttpGet("")]
    public IActionResult Index() => View(new MyAttendanceVm { Data = _attendance.Me(CurrentUserId, CinemaId), Now = _clock.Now });

    [HttpPost("clock-in")]
    public IActionResult ClockIn()
    {
        var a = _attendance.ClockIn(CurrentUserId, CinemaId);
        Toast("success", $"Đã vào ca lúc {Fmt.Time(a.ClockInAt)}." + (a.WorkShiftId == null ? " Bạn không có ca được phân lúc này nên lượt chấm công ghi là ngoài lịch." : null));
        return ApiOk(new { url = "/pos/attendance" });
    }

    [HttpPost("clock-out")]
    public IActionResult ClockOut()
    {
        var a = _attendance.ClockOut(CurrentUserId);
        Toast("success", $"Đã ra ca lúc {Fmt.Time(a.ClockOutAt!.Value)}.");
        return ApiOk(new { url = "/pos/attendance" });
    }
}

/// <summary>Lịch làm việc (UI A16, SPEC 3.17-01..05): quản lý ca xem, quản lý rạp thêm, sửa, xóa.</summary>
[Authorize(Policy = Policies.SupervisorOrManager)]
[Route("admin/work-shifts")]
public class WorkShiftsController : CinemaScopedController
{
    private readonly WorkShiftService _shifts;
    private readonly IClock _clock;

    public WorkShiftsController(WorkShiftService shifts, CinemaContextService cinemas, IClock clock) : base(cinemas)
    {
        _shifts = shifts;
        _clock = clock;
    }

    [HttpGet("")]
    public IActionResult Index(int? cinemaId, DateTime? week)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        var data = _shifts.Week(cinema.Id, week ?? PricingCalculator.OperatingDate(_clock.Now).Date, Scope);
        return View(new WorkShiftWeekVm
        {
            Cinemas = Cinemas.AccessibleCinemas.ToList(), Cinema = cinema, Data = data, Now = _clock.Now, CanEdit = CurrentRole == Roles.Manager,
            Users = data.Staff.Select(s => s.Staff).ToList(),
        });
    }

    /// <summary>Thêm hoặc sửa ca: date, startTime, endTime theo giờ địa phương; giờ kết thúc không sau giờ bắt đầu là qua nửa đêm.</summary>
    [HttpPost("")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public IActionResult Save(int? id, int cinemaId, int? userId, string? position, DateTime? date, TimeSpan? startTime, TimeSpan? endTime, string? note)
    {
        DateTime? start = date?.Date + startTime, end = date?.Date + endTime;
        if (start != null && end != null && end <= start) end = end.Value.AddDays(1);
        int saved = _shifts.Save(new WorkShiftInput(id, cinemaId, userId, position, start, end, note), CurrentUserId, Scope);
        Toast("success", id == null ? "Đã thêm ca." : "Đã lưu ca.");
        return ApiOk(new { id = saved, url = $"/admin/work-shifts?cinemaId={cinemaId}&week={WorkShiftRules.WeekStart(start!.Value):yyyy-MM-dd}" });
    }

    [HttpPost("{id:int}/delete")]
    [Authorize(Policy = Policies.ManagerOnly)]
    public IActionResult Delete(int id)
    {
        var s = WorkShiftDAL.GetById(id);
        _shifts.Delete(id, CurrentUserId, Scope);
        Toast("success", "Đã xóa ca.");
        return ApiOk(new { url = $"/admin/work-shifts?cinemaId={s!.CinemaId}&week={WorkShiftRules.WeekStart(s.StartAt):yyyy-MM-dd}" });
    }
}

/// <summary>Xem và sửa chấm công, bảng công (UI A17, SPEC 3.17-09..11).</summary>
[Authorize(Policy = Policies.SupervisorOrManager)]
[Route("ops/attendance")]
public class AttendanceReviewController : CinemaScopedController
{
    private readonly AttendanceService _attendance;
    private readonly IClock _clock;

    public AttendanceReviewController(AttendanceService attendance, CinemaContextService cinemas, IClock clock) : base(cinemas)
    {
        _attendance = attendance;
        _clock = clock;
    }

    [HttpGet("")]
    public IActionResult Index(int? cinemaId, DateTime? date)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        var day = (date ?? PricingCalculator.OperatingDate(_clock.Now)).Date;
        return View(new AttendanceDayVm
        {
            Cinemas = Cinemas.AccessibleCinemas.ToList(), Cinema = cinema, Date = day, Lines = _attendance.Day(cinema.Id, day, Scope),
            Staff = WorkShiftService.StaffOf(cinema.Id).Where(u => u.Id != CurrentUserId).ToList(), Now = _clock.Now,
        });
    }

    [HttpPost("{id:int}/adjust")]
    public IActionResult Adjust(int id, DateTime? clockInAt, DateTime? clockOutAt, string? reason)
    {
        _attendance.Adjust(id, clockInAt, clockOutAt, reason, CurrentUserId, Scope);
        Toast("success", "Đã sửa lượt chấm công. Giờ bấm gốc vẫn được giữ.");
        return ApiOk(new { url = "reload" });
    }

    [HttpPost("add")]
    public IActionResult Add(int cinemaId, int? userId, DateTime? clockInAt, DateTime? clockOutAt, string? reason)
    {
        _attendance.AddManual(cinemaId, userId, clockInAt, clockOutAt, reason, CurrentUserId, Scope);
        Toast("success", "Đã thêm lượt chấm công.");
        return ApiOk(new { url = "reload" });
    }

    [HttpGet("summary")]
    public IActionResult Summary(int? cinemaId, string? month)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        var m = ParseMonth(month);
        return View(new AttendanceSummaryVm { Cinemas = Cinemas.AccessibleCinemas.ToList(), Cinema = cinema, Month = m, Rows = _attendance.Summary(cinema.Id, m, Scope) });
    }

    [HttpGet("summary/export")]
    public IActionResult Export(int? cinemaId, string? month)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        var m = ParseMonth(month);
        var csv = StatisticsService.Csv(new[] { "Nhân viên", "Vai trò", "Số ca được phân", "Giờ theo lịch", "Giờ thực tế", "Giờ đêm", "Đi muộn", "Về sớm", "Vắng", "Quên ra ca", "Ngoài lịch" },
            _attendance.Summary(cinema.Id, m, Scope).Select(r => new object?[]
            {
                r.UserName, StatusDisplay.RoleLabel(r.Role), r.Shifts, AttendanceRules.HoursText(r.ScheduledMinutes), AttendanceRules.HoursText(r.WorkedMinutes),
                AttendanceRules.HoursText(r.NightMinutes), r.Late, r.LeftEarly, r.Absent, r.ForgotOut, r.Unscheduled,
            }));
        return File(csv, "text/csv; charset=utf-8", $"bang-cong-{m:yyyy-MM}.csv");
    }

    private DateTime ParseMonth(string? month) =>
        DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m) ? m : new DateTime(_clock.Now.Year, _clock.Now.Month, 1);
}

/// <summary>Kiểm tra mở rạp và đóng rạp (UI A18, SPEC 3.17-13..16).</summary>
[Authorize(Policy = Policies.SupervisorOrManager)]
[Route("ops/checklist")]
public class ChecklistController : CinemaScopedController
{
    private readonly ChecklistService _checklists;

    public ChecklistController(ChecklistService checklists, CinemaContextService cinemas) : base(cinemas) => _checklists = checklists;

    [HttpGet("")]
    public IActionResult Index(int? cinemaId, string? kind, DateTime? date)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        return View(new ChecklistVm { Cinemas = Cinemas.AccessibleCinemas.ToList(), Cinema = cinema, Data = _checklists.View(cinema.Id, kind, date, Scope, CurrentUserId), IsManager = CurrentRole == Roles.Manager });
    }

    [HttpPost("results")]
    public IActionResult Results(int cinemaId, string? kind, [FromForm] List<ChecklistResultForm>? results)
    {
        int n = _checklists.SaveResults(cinemaId, kind, (results ?? new()).Select(r => new ChecklistResultInput(r.ItemId, r.AuditoriumId, r.Passed, r.Value, r.Note)).ToList(), CurrentUserId, Scope);
        Toast("success", $"Đã ghi {n} kết quả.");
        return ApiOk(new { url = "reload" });
    }

    [HttpPost("complete")]
    public IActionResult Complete(int cinemaId, string? kind)
    {
        _checklists.Complete(cinemaId, kind, CurrentUserId, Scope);
        Toast("success", "Đã hoàn tất kiểm tra.");
        return ApiOk(new { url = "reload" });
    }
}

/// <summary>Danh mục kiểm tra (UI A19, SPEC 3.17-12).</summary>
[Authorize(Policy = Policies.ManagerOnly)]
[Route("admin/checklist-items")]
public class ChecklistItemsController : CinemaScopedController
{
    private readonly ChecklistService _checklists;

    public ChecklistItemsController(ChecklistService checklists, CinemaContextService cinemas) : base(cinemas) => _checklists = checklists;

    [HttpGet("")]
    public IActionResult Index(int? cinemaId, string? kind)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        var k = ChecklistKind.All.Contains(kind) ? kind : null;
        var items = ChecklistItemDAL.ByCinema(cinema.Id, null);
        return View(new ChecklistItemsVm { Cinemas = Cinemas.AccessibleCinemas.ToList(), Cinema = cinema, Kind = k, Items = items.Where(i => k == null || i.Kind == k).ToList(), HasAny = items.Count > 0 });
    }

    [HttpGet("create")]
    public IActionResult Create(int? cinemaId)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        return View("Form", new ChecklistItemFormVm { CinemaId = cinema.Id, CinemaName = cinema.Name, Kind = ChecklistKind.Opening, Area = ChecklistArea.Safety, Scope = ChecklistScope.Cinema, Required = true });
    }

    [HttpPost("create")]
    public IActionResult Create(ChecklistItemFormVm vm) => SaveForm(null, vm);

    [HttpGet("{id:int}/edit")]
    public IActionResult Edit(int id)
    {
        var i = ChecklistItemDAL.GetById(id);
        var cinema = i == null ? null : Pick(i.CinemaId);
        if (i == null || cinema == null) return NotFoundPage("Không tìm thấy mục kiểm tra.");
        return View("Form", new ChecklistItemFormVm
        {
            Id = i.Id, CinemaId = i.CinemaId, CinemaName = cinema.Name, Kind = i.Kind, Area = i.Area, Name = i.Name, Scope = i.Scope, Required = i.Required,
            MinValue = i.MinValue, MaxValue = i.MaxValue, Unit = i.Unit, SortOrder = i.SortOrder, Used = ChecklistItemDAL.HasResults(i.Id),
        });
    }

    [HttpPost("{id:int}/edit")]
    public IActionResult Edit(int id, ChecklistItemFormVm vm) => SaveForm(id, vm);

    private IActionResult SaveForm(int? id, ChecklistItemFormVm vm)
    {
        var cinema = Pick(vm.CinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        try
        {
            _checklists.SaveItem(id, cinema.Id, new ChecklistItemInput(vm.Kind, vm.Area, vm.Name, vm.Scope, vm.Required, vm.MinValue, vm.MaxValue, vm.Unit, vm.SortOrder), Scope);
            Toast("success", id == null ? "Đã thêm mục kiểm tra." : "Đã lưu mục kiểm tra.");
            return Redirect($"/admin/checklist-items?cinemaId={cinema.Id}");
        }
        catch (BusinessRuleException ex) when (ex.Code == ErrorCodes.ValidationFailed)
        {
            AddErrors(ex);
            vm.Id = id;
            vm.CinemaName = cinema.Name;
            vm.Used = id is int i && ChecklistItemDAL.HasResults(i);
            return View("Form", vm);
        }
    }

    [HttpPost("{id:int}/set-active")]
    public IActionResult SetActive(int id, bool active)
    {
        _checklists.SetActive(id, active, Scope);
        return ApiOk();
    }

    [HttpPost("seed")]
    public IActionResult Seed(int cinemaId)
    {
        var cinema = Pick(cinemaId);
        if (cinema == null) return NotFoundPage("Không tìm thấy rạp.");
        int n = ChecklistService.SeedDefaults(cinema.Id);
        Toast(n > 0 ? "success" : "info", n > 0 ? $"Đã nạp {n} mục mẫu. Bạn xem lại và sửa cho đúng rạp mình." : "Rạp đã có danh mục nên không nạp thêm.");
        return Redirect($"/admin/checklist-items?cinemaId={cinema.Id}");
    }
}
