using FPolyCinema.Web.DAL;
using FPolyCinema.Web.Domain;
using FPolyCinema.Web.Domain.Constants;
using FPolyCinema.Web.Domain.Rules;
using FPolyCinema.Web.Entities;
using FPolyCinema.Web.Entities.ReadModels;
using FPolyCinema.Web.Infrastructure;
using FPolyCinema.Web.Utils;

namespace FPolyCinema.Web.Services;

/// <summary>
/// Quản lý voucher khuyến mãi (SPEC 3.15-01..04, UI A11). Quy tắc thuần ở VoucherAdminRules; mỗi lần tạo, sửa, bật tắt, xóa ghi AuditLogs.
/// </summary>
public class VoucherAdminService
{
    private readonly IClock _clock;

    public VoucherAdminService(IClock clock) => _clock = clock;

    public PagedResult<Voucher> Search(string? code, string? source, string? status, int page, int pageSize)
    {
        var src = source != null && VoucherSource.All.Contains(source) ? source : null;
        var st = status != null && VoucherAdminRules.Statuses.Contains(status) ? status : null;
        var items = VoucherDAL.Search(code, src, st, _clock.Now, Paging.Offset(page, pageSize), pageSize, out int total);
        return new PagedResult<Voucher>(items, page, pageSize, total);
    }

    public Voucher Get(int id) => VoucherDAL.GetById(id) ?? throw CategoryService.NotFound();

    public List<VoucherBillRow> Bills(int id) => VoucherDAL.Bills(id);

    /// <summary>Tạo voucher PROMO công khai (không gắn chủ).</summary>
    public Voucher Create(VoucherInputData input, int actorUserId)
    {
        var errors = VoucherAdminRules.Validate(input, null);
        var code = VoucherAdminRules.NormalizeCode(input.Code);
        if (!errors.ContainsKey("Code") && VoucherDAL.CodeExists(code)) errors["Code"] = $"Mã {code} đã có. Bạn chọn mã khác hoặc bấm Tạo mã ngẫu nhiên.";
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        return DBUtil.InTransaction((conn, tx) =>
        {
            var v = new Voucher
            {
                Code = code, Type = input.Type!, Value = input.Value!.Value, MinBillAmount = input.MinBillAmount ?? 0, ValidFrom = input.ValidFrom!.Value, ValidUntil = input.ValidUntil!.Value,
                UsageLimit = input.UsageLimit!.Value, UsedCount = 0, OwnerUserId = null, Source = VoucherSource.Promo, Active = true,
            };
            VoucherDAL.Insert(v, conn, tx);
            Audit(actorUserId, AuditAction.VoucherCreated, v.Id, $"Tạo voucher {v.Code}: {VoucherText.Title(v)}, {VoucherText.Condition(v)}, tối đa {v.UsageLimit} lượt", conn, tx);
            return v;
        });
    }

    /// <summary>Sửa voucher PROMO; đã có lượt dùng thì chỉ đổi ngày hết hạn và số lượt (SPEC 3.15-02).</summary>
    public Voucher Update(int id, VoucherInputData input, int actorUserId) => DBUtil.InTransaction((conn, tx) =>
    {
        var v = VoucherDAL.GetById(id, conn, tx) ?? throw CategoryService.NotFound();
        if (!VoucherAdminRules.Editable(v))
            throw new BusinessRuleException(ErrorCodes.ValidationFailed, "Voucher bồi thường và voucher doanh nghiệp được tạo tự động nên chỉ bật hoặc tắt được.");
        var errors = VoucherAdminRules.Validate(input, v);
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        var before = $"{VoucherText.Title(v)}, {VoucherText.Condition(v)}, {v.UsageLimit} lượt";
        v.Type = input.Type!;
        v.Value = input.Value!.Value;
        v.MinBillAmount = input.MinBillAmount ?? 0;
        v.ValidFrom = input.ValidFrom!.Value;
        v.ValidUntil = input.ValidUntil!.Value;
        v.UsageLimit = input.UsageLimit!.Value;
        VoucherDAL.Update(v, conn, tx);
        Audit(actorUserId, AuditAction.VoucherUpdated, v.Id, $"Sửa voucher {v.Code}: {before} → {VoucherText.Title(v)}, {VoucherText.Condition(v)}, {v.UsageLimit} lượt", conn, tx);
        return v;
    });

    public void SetActive(int id, bool active, int actorUserId) => DBUtil.InTransaction((conn, tx) =>
    {
        var v = VoucherDAL.GetById(id, conn, tx) ?? throw CategoryService.NotFound();
        if (v.Active == active) return;
        VoucherDAL.SetActive(id, active, conn, tx);
        Audit(actorUserId, AuditAction.VoucherUpdated, id, $"{(active ? "Bật" : "Tắt")} voucher {v.Code}", conn, tx);
    });

    public DeleteDecision CheckDelete(int id)
    {
        var v = Get(id);
        return DeleteRules.Voucher(VoucherDAL.CountBills(id), v.CorporateBookingId != null, v.Active);
    }

    public void Delete(int id, int actorUserId) => DBUtil.InTransaction((conn, tx) =>
    {
        var v = VoucherDAL.GetById(id, conn, tx) ?? throw CategoryService.NotFound();
        var d = DeleteRules.Voucher(VoucherDAL.CountBills(id, conn, tx), v.CorporateBookingId != null, v.Active);
        if (!d.Allowed) throw CategoryService.Blocked(d);
        VoucherDAL.Delete(id, conn, tx);
        Audit(actorUserId, AuditAction.VoucherDeleted, id, $"Xóa voucher {v.Code} ({VoucherText.Title(v)})", conn, tx);
    });

    private void Audit(int actor, string action, int id, string detail, Microsoft.Data.SqlClient.SqlConnection conn, Microsoft.Data.SqlClient.SqlTransaction tx) =>
        AuditLogDAL.Insert(new AuditLog { UserId = actor, Action = action, EntityType = "Vouchers", EntityId = id.ToString(), Detail = detail, CreatedAt = _clock.Now }, conn, tx);
}

/// <summary>Hồ sơ khách hàng cho trang chi tiết (UI A12-02).</summary>
public sealed record CustomerProfile(User User, TierProgress Progress, long Spend12Months, List<CustomerBillRow> Bills, List<WalletTransaction> Wallet,
    List<PointTransaction> Points, List<Voucher> Vouchers);

/// <summary>
/// Quản lý khách hàng thành viên (SPEC 3.15-05..07, UI A12). Danh sách che bớt email và số điện thoại; mở chi tiết thì ghi CUSTOMER_VIEWED;
/// khóa hoặc mở cần lý do và ghi CUSTOMER_LOCKED, CUSTOMER_UNLOCKED. Không sửa trực tiếp điểm và ví.
/// </summary>
public class CustomerAdminService
{
    public const int MinReasonLength = 5;
    private readonly IClock _clock;
    private readonly CinemaRules _rules;
    private readonly AuthOptions _auth;
    private readonly IEmailSender _email;

    public CustomerAdminService(IClock clock, CinemaRules rules, Microsoft.Extensions.Options.IOptions<AuthOptions> auth, IEmailSender email)
    {
        _clock = clock;
        _rules = rules;
        _auth = auth.Value;
        _email = email;
    }

    /// <summary>Khách theo Id cho form sửa (không ghi nhật ký xem).</summary>
    public User Get(int id) => GetCustomer(id);

    private Dictionary<string, string> Validate(CustomerInput input, int? exceptId)
    {
        var errors = new Dictionary<string, string>();
        var email = (input.Email ?? string.Empty).Trim();
        if (email.Length == 0) errors["Email"] = "Bạn chưa nhập email.";
        else if (email.Length > 256 || !email.Contains('@') || email.StartsWith('@') || email.EndsWith('@')) errors["Email"] = "Email chưa đúng định dạng, ví dụ ten@gmail.com.";
        else if (UserDAL.EmailExists(email, exceptId)) errors["Email"] = "Email này đã có tài khoản khác dùng.";
        if (string.IsNullOrWhiteSpace(input.FullName)) errors["FullName"] = "Bạn chưa nhập họ tên.";
        else if (input.FullName.Trim().Length > 150) errors["FullName"] = "Họ tên tối đa 150 ký tự.";
        if (!string.IsNullOrWhiteSpace(input.Phone) && !AuthService.IsPhone(input.Phone)) errors["Phone"] = "Số điện thoại gồm 9–11 chữ số, ví dụ 0901234567.";
        if (input.BirthDate is DateTime bd && bd.Date > _clock.Today) errors["BirthDate"] = "Ngày sinh không được sau hôm nay.";
        return errors;
    }

    private static string? CleanPhone(string? phone) => string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    /// <summary>
    /// Thêm khách hàng (SPEC 3.15-17): mã thành viên kế tiếp, hạng MEMBER, mật khẩu ngẫu nhiên gửi qua email, phải đổi ở lần đăng nhập đầu;
    /// ghi CUSTOMER_CREATED trong cùng transaction.
    /// </summary>
    public User Create(CustomerInput input, int actorUserId)
    {
        var errors = Validate(input, null);
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        var password = PasswordRules.Generate(_auth.NewPasswordLength);
        var user = DBUtil.InTransaction((conn, tx) =>
        {
            var u = new User
            {
                Email = input.Email!.Trim(), PasswordHash = PasswordUtil.Hash(password), FullName = input.FullName!.Trim(), Phone = CleanPhone(input.Phone),
                BirthDate = input.BirthDate?.Date, Role = Roles.Customer, CinemaId = null, Active = true, MustChangePassword = true,
                MemberCode = CodeGenerator.MemberCode(UserDAL.MaxMemberSequence(conn, tx) + 1), LoyaltyPoints = 0, Tier = LoyaltyTier.Member, WalletBalance = 0,
                CreatedAt = _clock.Now,
            };
            UserDAL.Insert(u, conn, tx);
            AuditLogDAL.Insert(new AuditLog { UserId = actorUserId, Action = AuditAction.CustomerCreated, EntityType = "Users", EntityId = u.Id.ToString(), Detail = $"Thêm khách hàng {u.MemberCode} ({u.FullName})", CreatedAt = _clock.Now }, conn, tx);
            return u;
        });
        _email.Send(user.Email, "Tài khoản thành viên FPoly Cinema",
            $"Xin chào {user.FullName},\n\nFPoly Cinema đã tạo tài khoản thành viên cho bạn. Mã thành viên: {user.MemberCode}.\n" +
            $"Email đăng nhập: {user.Email}\nMật khẩu được cấp: {password}\n\nLần đăng nhập đầu tiên, bạn sẽ được yêu cầu đặt mật khẩu của riêng mình.\n\nFPoly Cinema");
        return user;
    }

    /// <summary>Sửa thông tin liên hệ của khách (SPEC 3.15-18), ghi CUSTOMER_UPDATED kèm các ô đã đổi.</summary>
    public User Update(int id, CustomerInput input, int actorUserId)
    {
        var errors = Validate(input, id);
        if (errors.Count > 0) throw FieldErrors.Of(errors);
        DBUtil.InTransaction((conn, tx) =>
        {
            var u = GetCustomer(id, conn, tx);
            var changed = new List<string>();
            if (!string.Equals(u.FullName, input.FullName!.Trim(), StringComparison.Ordinal)) changed.Add("họ tên");
            if (!string.Equals(u.Email, input.Email!.Trim(), StringComparison.OrdinalIgnoreCase)) changed.Add("email");
            if (u.Phone != CleanPhone(input.Phone)) changed.Add("số điện thoại");
            if (u.BirthDate?.Date != input.BirthDate?.Date) changed.Add("ngày sinh");
            UserDAL.UpdateCustomer(id, input.Email!, input.FullName!.Trim(), CleanPhone(input.Phone), input.BirthDate?.Date, conn, tx);
            AuditLogDAL.Insert(new AuditLog
            {
                UserId = actorUserId, Action = AuditAction.CustomerUpdated, EntityType = "Users", EntityId = id.ToString(),
                Detail = $"Sửa thông tin khách {u.MemberCode ?? u.Email}: " + (changed.Count == 0 ? "không đổi ô nào" : string.Join(", ", changed)), CreatedAt = _clock.Now,
            }, conn, tx);
            return 0;
        });
        return GetCustomer(id);
    }

    private static DeleteDecision Decide(User u, Microsoft.Data.SqlClient.SqlConnection? conn = null, Microsoft.Data.SqlClient.SqlTransaction? tx = null)
    {
        var r = UserDAL.CustomerReferences(u.Id, conn, tx);
        return DeleteRules.Customer(r.Bills, r.WalletTransactions, r.PointTransactions, r.Vouchers, u.WalletBalance, u.LoyaltyPoints, u.Active);
    }

    public DeleteDecision CheckDelete(int id) => Decide(GetCustomer(id));

    /// <summary>Xóa khách chưa có giao dịch (SPEC 3.14-08); bị chặn thì DELETE_BLOCKED, gợi ý khóa tài khoản.</summary>
    public void Delete(int id, int actorUserId)
    {
        DBUtil.InTransaction((conn, tx) =>
        {
            var u = GetCustomer(id, conn, tx);
            var decision = Decide(u, conn, tx);
            if (!decision.Allowed) throw CategoryService.Blocked(decision);
            UserDAL.DeleteCustomerDependents(id, conn, tx);
            UserDAL.Delete(id, conn, tx);
            AuditLogDAL.Insert(new AuditLog { UserId = actorUserId, Action = AuditAction.CustomerDeleted, EntityType = "Users", EntityId = id.ToString(), Detail = $"Xóa khách hàng {u.MemberCode ?? u.Email} ({u.FullName})", CreatedAt = _clock.Now }, conn, tx);
            return 0;
        });
    }

    public PagedResult<User> Search(string? query, string? tier, bool? active, int page, int pageSize)
    {
        var t = tier != null && LoyaltyTier.All.Contains(tier) ? tier : null;
        var items = UserDAL.SearchCustomers(query, t, active, Paging.Offset(page, pageSize), pageSize, out int total);
        return new PagedResult<User>(items, page, pageSize, total);
    }

    private static User GetCustomer(int id, Microsoft.Data.SqlClient.SqlConnection? conn = null, Microsoft.Data.SqlClient.SqlTransaction? tx = null)
    {
        var u = UserDAL.GetById(id, conn, tx);
        if (u == null || u.Role != Roles.Customer) throw CategoryService.NotFound("Không tìm thấy khách hàng.");
        return u;
    }

    /// <summary>Hồ sơ đầy đủ; ghi nhật ký người xem (SPEC 3.15-05).</summary>
    public CustomerProfile View(int id, int viewerUserId)
    {
        var u = GetCustomer(id);
        var now = _clock.Now;
        AuditLogDAL.Insert(new AuditLog { UserId = viewerUserId, Action = AuditAction.CustomerViewed, EntityType = "Users", EntityId = id.ToString(), Detail = $"Xem hồ sơ khách {u.MemberCode ?? u.Email}", CreatedAt = now });
        var spend = BillDAL.CustomerSpend(id, now.AddMonths(-12), now);
        return new CustomerProfile(u, TierProgressCalculator.Of(spend, _rules.TierVipSpend12Months, _rules.TierVvipSpend12Months), spend,
            BillDAL.ForCustomer(id).Take(20).ToList(), WalletTransactionDAL.ForUser(id).Take(20).ToList(), PointTransactionDAL.ForUser(id).Take(20).ToList(), VoucherDAL.ForOwner(id));
    }

    /// <summary>Khóa hoặc mở tài khoản khách kèm lý do (SPEC 3.15-07).</summary>
    public void SetActive(int id, bool active, string? reason, int actorUserId)
    {
        var why = (reason ?? string.Empty).Trim();
        if (why.Length < MinReasonLength) throw FieldErrors.Of("reason", $"Bạn ghi lý do (ít nhất {MinReasonLength} ký tự) để lưu vào nhật ký.");
        DBUtil.InTransaction((conn, tx) =>
        {
            var u = GetCustomer(id, conn, tx);
            if (u.Active == active) return;
            UserDAL.SetActive(id, active, conn, tx);
            AuditLogDAL.Insert(new AuditLog
            {
                UserId = actorUserId, Action = active ? AuditAction.CustomerUnlocked : AuditAction.CustomerLocked, EntityType = "Users", EntityId = id.ToString(),
                Detail = $"{(active ? "Mở" : "Khóa")} tài khoản khách {u.MemberCode ?? u.Email}. Lý do: {why}", CreatedAt = _clock.Now,
            }, conn, tx);
        });
    }
}

/// <summary>Dữ liệu form thêm, sửa khách hàng (SPEC 3.15-17, 3.15-18).</summary>
public sealed record CustomerInput(string? FullName, string? Email, string? Phone, DateTime? BirthDate);

/// <summary>Xem nhật ký thao tác (SPEC 3.15-08, UI A13), chỉ đọc.</summary>
public class AuditLogService
{
    public PagedResult<AuditLogRow> Search(DateRange range, string? action, int? userId, string? entityType, string? text, int page, int pageSize)
    {
        var a = action != null && AuditAction.All.Contains(action) ? action : null;
        var items = AuditLogDAL.Search(range.From, range.ToExclusive, a, userId, string.IsNullOrWhiteSpace(entityType) ? null : entityType, text, Paging.Offset(page, pageSize), pageSize, out int total);
        return new PagedResult<AuditLogRow>(items, page, pageSize, total);
    }

    public List<AuditLogRow> All(DateRange range, string? action, int? userId, string? entityType, string? text) =>
        AuditLogDAL.Search(range.From, range.ToExclusive, action != null && AuditAction.All.Contains(action) ? action : null, userId, string.IsNullOrWhiteSpace(entityType) ? null : entityType, text, 0, 0, out _);

    public List<(int Id, string Name)> Actors() => AuditLogDAL.Actors();

    public List<string> EntityTypes() => AuditLogDAL.EntityTypes();
}
