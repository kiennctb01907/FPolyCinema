using FPolyCinema.Web.Domain;
using FPolyCinema.Web.Domain.Constants;
using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Infrastructure;
using FPolyCinema.Web.Services;
using FPolyCinema.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FPolyCinema.Web.Controllers;

/// <summary>
/// Khách hàng thành viên (SPEC 3.15-05..07, 3.15-17, 3.15-18, UI A12), chỉ quản lý rạp. Danh sách che bớt email và số điện thoại; mở chi tiết thì ghi
/// CUSTOMER_VIEWED; thêm, sửa thông tin liên hệ, xóa khách chưa có giao dịch; khóa hoặc mở tài khoản cần lý do. Không sửa trực tiếp điểm và ví.
/// </summary>
[Authorize(Policy = Policies.ManagerOnly)]
[Route("admin/customers")]
public class CustomersController : AppControllerBase
{
    private readonly CustomerAdminService _service;
    private readonly IClock _clock;

    public CustomersController(CustomerAdminService service, IClock clock)
    {
        _service = service;
        _clock = clock;
    }

    [HttpGet("")]
    public IActionResult Index(string? q, string? tier, string? status, int? page)
    {
        var vm = new CustomerListVm
        {
            Query = q, Tier = tier, Status = status,
            Result = _service.Search(q, tier, status == "active" ? true : status == "inactive" ? false : null, Paging.ClampPage(page), Paging.DefaultPageSize),
        };
        return IsPartialRequest ? PartialView("_Table", vm) : View(vm);
    }

    [HttpGet("{id:int}")]
    public IActionResult Details(int id)
    {
        try
        {
            return View(new CustomerDetailsVm { Profile = _service.View(id, CurrentUserId), Now = _clock.Now, MinReasonLength = CustomerAdminService.MinReasonLength });
        }
        catch (BusinessRuleException ex) when (ex.Code == ErrorCodes.NotFound) { return NotFoundPage("Không tìm thấy khách hàng."); }
    }

    [HttpGet("create")]
    public IActionResult Create() => View("Form", new CustomerFormVm());

    [HttpPost("create")]
    public IActionResult Create(CustomerFormVm vm) => SaveForm(null, vm);

    [HttpGet("{id:int}/edit")]
    public IActionResult Edit(int id)
    {
        try
        {
            var u = _service.Get(id);
            return View("Form", Fill(new CustomerFormVm { Id = u.Id, FullName = u.FullName, Email = u.Email, Phone = u.Phone, BirthDate = u.BirthDate }));
        }
        catch (BusinessRuleException ex) when (ex.Code == ErrorCodes.NotFound) { return NotFoundPage("Không tìm thấy khách hàng."); }
    }

    [HttpPost("{id:int}/edit")]
    public IActionResult Edit(int id, CustomerFormVm vm) => SaveForm(id, vm);

    /// <summary>Thông tin chỉ đọc (mã thành viên, hạng, điểm, ví) luôn lấy từ CSDL, không nhận từ form.</summary>
    private CustomerFormVm Fill(CustomerFormVm vm)
    {
        if (vm.Id is int id)
        {
            var u = _service.Get(id);
            (vm.MemberCode, vm.Tier, vm.LoyaltyPoints, vm.WalletBalance) = (u.MemberCode, u.Tier, u.LoyaltyPoints, u.WalletBalance);
        }
        return vm;
    }

    private IActionResult SaveForm(int? id, CustomerFormVm vm)
    {
        vm.Id = id;
        try
        {
            Fill(vm);
            if (!ModelState.IsValid) return View("Form", vm);
            var input = new CustomerInput(vm.FullName, vm.Email, vm.Phone, vm.BirthDate);
            if (id == null)
            {
                var u = _service.Create(input, CurrentUserId);
                Toast("success", $"Đã thêm khách hàng {u.FullName}, mã thành viên {u.MemberCode}. Mật khẩu được cấp đã gửi tới {u.Email}.");
                return Redirect($"/admin/customers/{u.Id}");
            }
            _service.Update(id.Value, input, CurrentUserId);
            Toast("success", "Đã lưu thay đổi");
            return Redirect($"/admin/customers/{id}");
        }
        catch (BusinessRuleException ex) when (ex.Code == ErrorCodes.ValidationFailed)
        {
            AddErrors(ex);
            return View("Form", vm);
        }
        catch (BusinessRuleException ex) when (ex.Code == ErrorCodes.NotFound) { return NotFoundPage("Không tìm thấy khách hàng."); }
    }

    /// <summary>Hỏi trước khi xóa: được xóa không, lý do, hậu quả (hộp xác nhận theo mẫu A2).</summary>
    [HttpGet("{id:int}/delete-check")]
    public IActionResult DeleteCheck(int id)
    {
        var d = _service.CheckDelete(id);
        return ApiOk(new { allowed = d.Allowed, reason = d.Reason, canDeactivate = d.CanDeactivate, consequences = d.Consequences });
    }

    [HttpPost("{id:int}/delete")]
    public IActionResult Delete(int id)
    {
        _service.Delete(id, CurrentUserId);
        return ApiOk(new { id });
    }

    /// <summary>Khóa (active = false) hoặc mở tài khoản khách kèm lý do; ghi AuditLogs.</summary>
    [HttpPost("{id:int}/set-active")]
    public IActionResult SetActive(int id, bool active, string? reason)
    {
        _service.SetActive(id, active, reason, CurrentUserId);
        return ApiOk(new { id, active });
    }
}
