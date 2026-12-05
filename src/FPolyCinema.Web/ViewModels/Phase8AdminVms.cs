using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Entities.ReadModels;
using FPolyCinema.Web.Services;

namespace FPolyCinema.Web.ViewModels;

/// <summary>Danh sách voucher (UI A11-01).</summary>
public class VoucherListVm
{
    public PagedResult<Voucher> Result { get; set; } = new(Array.Empty<Voucher>(), 1, Paging.DefaultPageSize, 0);
    public string? Query { get; set; }
    public string? Source { get; set; }
    public string? Status { get; set; }
    public DateTime Now { get; set; }
    public bool HasFilter => !string.IsNullOrWhiteSpace(Query) || !string.IsNullOrEmpty(Source) || !string.IsNullOrEmpty(Status);
}

/// <summary>Form tạo, sửa voucher (UI A11-02). Ràng buộc kiểm ở VoucherAdminRules (server).</summary>
public class VoucherFormVm
{
    public int? Id { get; set; }
    public string? Code { get; set; }
    public string? Type { get; set; }
    public long? Value { get; set; }
    public long? MinBillAmount { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public int? UsageLimit { get; set; }

    // Chỉ để hiển thị
    public int UsedCount { get; set; }
    public bool TermsLocked { get; set; }
}

/// <summary>Chi tiết voucher (UI A11-03).</summary>
public class VoucherDetailsVm
{
    public Voucher Voucher { get; set; } = new();
    public string? OwnerName { get; set; }
    public List<VoucherBillRow> Bills { get; set; } = new();
    public DateTime Now { get; set; }
}

/// <summary>Danh sách khách hàng (UI A12-01).</summary>
public class CustomerListVm
{
    public PagedResult<User> Result { get; set; } = new(Array.Empty<User>(), 1, Paging.DefaultPageSize, 0);
    public string? Query { get; set; }
    public string? Tier { get; set; }
    public string? Status { get; set; }
    public bool HasFilter => !string.IsNullOrWhiteSpace(Query) || !string.IsNullOrEmpty(Tier) || !string.IsNullOrEmpty(Status);
}

/// <summary>Form thêm, sửa khách hàng (UI A12-04). Mã thành viên, hạng, điểm, ví chỉ để hiển thị khi sửa.</summary>
public class CustomerFormVm
{
    public int? Id { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Bạn chưa nhập họ tên.")]
    [System.ComponentModel.DataAnnotations.StringLength(150, ErrorMessage = "Họ tên tối đa 150 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Bạn chưa nhập email.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Email chưa đúng định dạng, ví dụ ten@gmail.com.")]
    [System.ComponentModel.DataAnnotations.StringLength(256, ErrorMessage = "Email tối đa 256 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.RegularExpression(@"^\+?\d{9,11}$", ErrorMessage = "Số điện thoại gồm 9–11 chữ số, ví dụ 0901234567.")]
    public string? Phone { get; set; }

    public DateTime? BirthDate { get; set; }

    // Chỉ đọc khi sửa
    public string? MemberCode { get; set; }
    public string? Tier { get; set; }
    public int LoyaltyPoints { get; set; }
    public long WalletBalance { get; set; }
}

/// <summary>Chi tiết khách hàng (UI A12-02).</summary>
public class CustomerDetailsVm
{
    public CustomerProfile Profile { get; set; } = null!;
    public DateTime Now { get; set; }
    public int MinReasonLength { get; set; }
}

/// <summary>Nhật ký thao tác (UI A13).</summary>
public class AuditLogVm
{
    public PagedResult<AuditLogRow> Result { get; set; } = new(Array.Empty<AuditLogRow>(), 1, Paging.DefaultPageSize, 0);
    public DateRange Range { get; set; } = null!;
    public string? Query { get; set; }
    public string? Action { get; set; }
    public int? UserId { get; set; }
    public string? EntityType { get; set; }
    public List<(int Id, string Name)> Actors { get; set; } = new();
    public List<string> EntityTypes { get; set; } = new();
    public string ExportUrl { get; set; } = string.Empty;
    public bool HasFilter => !string.IsNullOrWhiteSpace(Query) || !string.IsNullOrEmpty(Action) || UserId.HasValue || !string.IsNullOrEmpty(EntityType);
}
