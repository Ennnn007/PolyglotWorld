using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Services;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>
/// VIP membership for learners.
/// The payment is a DEMO that looks like a real checkout: choose a method, fill in the details,
/// confirm with a 6-digit code sent by email, then get a receipt.
/// No real money moves and card numbers / security codes are never saved (only brand + last 4 digits).
/// </summary>
[Authorize(Roles = "Learner")]
public class VipController : Controller
{
    private const string PendingKey = "vip.pending";

    private readonly AppDbContext _db;
    private readonly INotifier _notifier;
    private readonly EmailCodeService _codes;

    public VipController(AppDbContext db, INotifier notifier, EmailCodeService codes)
    {
        _db = db;
        _notifier = notifier;
        _codes = codes;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index()
    {
        var me = CurrentUserId;
        var user = await _db.Users.FindAsync(me);
        if (user == null) return Forbid();

        return View(new VipIndexViewModel
        {
            IsVip = user.IsVip,
            VipExpiry = user.VipExpiry,
            DaysLeft = user.VipExpiry.HasValue ? Math.Max(0, (int)Math.Ceiling((user.VipExpiry.Value - DateTime.UtcNow).TotalDays)) : 0,
            Plans = await _db.VipPlans.Where(p => p.IsActive).OrderBy(p => p.SortOrder).ThenBy(p => p.Months).ToListAsync(),
            History = await _db.Subscriptions.Where(s => s.UserId == me).OrderByDescending(s => s.CreatedAt).Take(20).ToListAsync()
        });
    }

    // ---------------- step 1: order summary + payment details ----------------

    [HttpGet]
    public async Task<IActionResult> Checkout(int id)
    {
        var plan = await _db.VipPlans.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (plan == null) return NotFound();

        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();

        ClearPending();   // opening checkout again cancels an unfinished payment
        return View(BuildCheckout(plan, user));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id, VipPaymentInput input)
    {
        var plan = await _db.VipPlans.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (plan == null) return NotFound();

        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();

        var vm = BuildCheckout(plan, user);
        vm.Input = input;

        var detail = ValidatePayment(input, vm.Errors);
        vm.Input.Cvv = null;   // the security code is never sent back to the page
        if (detail == null) return View("Checkout", vm);

        // "bank" step: a 6-digit confirmation code is sent to the learner's email (Gmail)
        var price = plan.Price.ToString("0.00", CultureInfo.InvariantCulture);
        var issue = await _codes.IssueAsync(user.Email, EmailCodePurpose.Payment,
            "Your LinguaSphere payment code",
            $"Hi {user.Username}, please confirm your VIP payment of RM {price} for {plan.Name} ({detail}).");
        if (!issue.Ok)
        {
            vm.GeneralError = issue.Error;
            return View("Checkout", vm);
        }

        SavePending(new PendingPayment
        {
            PlanId = plan.Id,
            Method = input.Method switch { "Bank" => "Online banking", "Wallet" => "E-wallet", _ => "Card" },
            Detail = detail,
            ExpiresUtc = DateTime.UtcNow.AddMinutes(EmailCodeService.ExpiryMinutes)
        });
        return RedirectToAction(nameof(Verify), new { id = plan.Id });
    }

    // ---------------- step 2: confirm with the email code ----------------

    [HttpGet]
    public async Task<IActionResult> Verify(int id)
    {
        var pending = LoadPending();
        if (pending == null || pending.PlanId != id || pending.ExpiresUtc < DateTime.UtcNow)
        {
            ClearPending();
            TempData["Error"] = "Your payment session ended. You were not charged. Please start again.";
            return RedirectToAction(nameof(Checkout), new { id });
        }

        var plan = await _db.VipPlans.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (plan == null || user == null) return NotFound();

        return View(BuildVerify(plan, user, pending));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int id, string? code)
    {
        var pending = LoadPending();
        if (pending == null || pending.PlanId != id || pending.ExpiresUtc < DateTime.UtcNow)
        {
            ClearPending();
            TempData["Error"] = "Your payment session ended. You were not charged. Please start again.";
            return RedirectToAction(nameof(Checkout), new { id });
        }

        var plan = await _db.VipPlans.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (plan == null || user == null) return NotFound();

        var check = await _codes.CheckAsync(user.Email, EmailCodePurpose.Payment, code);
        if (!check.Ok)
        {
            var vm = BuildVerify(plan, user, pending);
            vm.Error = check.Error;
            return View(vm);
        }

        ClearPending();   // the code works only once

        // ---- payment accepted: create the subscription and the receipt ----
        var now = DateTime.UtcNow;
        var checkout = BuildCheckout(plan, user);
        var start = checkout.IsExtending ? user.VipExpiry!.Value : now;

        var subscription = new Subscription
        {
            UserId = user.Id,
            PlanId = plan.Id,
            PlanName = plan.Name,
            Months = plan.Months,
            AmountPaid = plan.Price,
            StartDate = start,
            EndDate = checkout.NewEnd,
            Status = SubscriptionStatus.Active,
            Source = "Purchase",
            PaymentMethod = pending.Method,
            PaymentDetail = pending.Detail,
            TransactionId = "TXN" + Convert.ToHexString(RandomNumberGenerator.GetBytes(5)),
            PaidAt = now
        };
        _db.Subscriptions.Add(subscription);

        user.IsVip = true;
        user.VipExpiry = checkout.NewEnd;
        await _db.SaveChangesAsync();

        // the receipt number uses the subscription id, so it is set after the first save
        subscription.ReceiptNo = $"LS-{now:yyyyMMdd}-{subscription.Id:D5}";
        await _db.SaveChangesAsync();

        _notifier.VipPurchased(user, subscription);   // receipt by email

        TempData["Success"] = "Payment successful! Welcome to VIP.";
        return RedirectToAction(nameof(Receipt), new { id = subscription.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resend(int id)
    {
        var pending = LoadPending();
        if (pending == null || pending.PlanId != id)
            return RedirectToAction(nameof(Checkout), new { id });

        var plan = await _db.VipPlans.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (plan == null || user == null) return NotFound();

        var price = plan.Price.ToString("0.00", CultureInfo.InvariantCulture);
        var issue = await _codes.IssueAsync(user.Email, EmailCodePurpose.Payment,
            "Your LinguaSphere payment code",
            $"Hi {user.Username}, please confirm your VIP payment of RM {price} for {plan.Name} ({pending.Detail}).");

        if (issue.Ok)
        {
            pending.ExpiresUtc = DateTime.UtcNow.AddMinutes(EmailCodeService.ExpiryMinutes);
            SavePending(pending);
            TempData["Success"] = "We sent a new code to your email.";
        }
        else TempData["Error"] = issue.Error;

        return RedirectToAction(nameof(Verify), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CancelPayment()
    {
        ClearPending();
        TempData["Error"] = "Payment cancelled. You were not charged.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- step 3: receipt ----------------

    [HttpGet]
    public async Task<IActionResult> Receipt(int id)
    {
        var me = CurrentUserId;
        var sub = await _db.Subscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == me && s.Source == "Purchase");
        if (sub == null) return NotFound();

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == me);
        if (user == null) return Forbid();

        return View(new VipReceiptViewModel { Sub = sub, Username = user.Username, Email = user.Email });
    }

    // ---------------- helpers ----------------

    // when the learner is still VIP, the new months are added after the current end date
    private static VipCheckoutViewModel BuildCheckout(VipPlan plan, Models.User user)
    {
        var extending = user.IsVip && user.VipExpiry.HasValue && user.VipExpiry.Value > DateTime.UtcNow;
        var start = extending ? user.VipExpiry!.Value : DateTime.UtcNow;
        return new VipCheckoutViewModel { Plan = plan, IsExtending = extending, NewEnd = start.AddMonths(plan.Months) };
    }

    private static VipVerifyViewModel BuildVerify(VipPlan plan, Models.User user, PendingPayment pending)
    {
        var c = BuildCheckout(plan, user);
        return new VipVerifyViewModel
        {
            Plan = plan,
            PaymentDetail = pending.Detail,
            MaskedEmail = MaskEmail(user.Email),
            IsExtending = c.IsExtending,
            NewEnd = c.NewEnd
        };
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[..Math.Min(2, at)] + new string('*', Math.Max(1, at - 2)) + email[at..];
    }

    /// <summary>Checks the form. Returns the safe payment text, or null (and fills errors) when something is wrong.</summary>
    private static string? ValidatePayment(VipPaymentInput i, Dictionary<string, string> err)
    {
        switch (i.Method)
        {
            case "Card":
            {
                var name = (i.CardName ?? "").Trim();
                if (name.Length < 2 || name.Length > 60) err["CardName"] = "Please enter the name on the card.";

                var digits = new string((i.CardNumber ?? "").Where(char.IsDigit).ToArray());
                if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
                    err["CardNumber"] = "This card number is not valid.";

                if (!TryParseExpiry(i.Expiry, out var endOfMonth)) err["Expiry"] = "Enter the expiry date as MM/YY.";
                else if (endOfMonth <= DateTime.UtcNow) err["Expiry"] = "This card has expired.";

                var cvv = (i.Cvv ?? "").Trim();
                if (cvv.Length < 3 || cvv.Length > 4 || !cvv.All(char.IsDigit)) err["Cvv"] = "Enter the 3-digit security code.";

                if (err.Count > 0) return null;

                // demo rule so the "payment failed" case can be tested
                if (digits.EndsWith("0002"))
                {
                    err["CardNumber"] = "The bank declined this card. Please use another card. (Demo: cards ending 0002 are always declined.)";
                    return null;
                }
                return $"{CardBrand(digits)} ending {digits[^4..]}";
            }

            case "Bank":
            {
                if (string.IsNullOrWhiteSpace(i.Bank) || !VipCheckoutViewModel.Banks.Contains(i.Bank))
                {
                    err["Bank"] = "Please choose your bank.";
                    return null;
                }
                return $"Online banking - {i.Bank}";
            }

            case "Wallet":
            {
                if (string.IsNullOrWhiteSpace(i.EWallet) || !VipCheckoutViewModel.EWallets.Contains(i.EWallet))
                    err["EWallet"] = "Please choose your e-wallet.";

                var phone = new string((i.Phone ?? "").Where(char.IsDigit).ToArray());
                if (!phone.StartsWith("01") || phone.Length < 10 || phone.Length > 11)
                    err["Phone"] = "Enter your mobile number, e.g. 012 345 6789.";

                if (err.Count > 0) return null;
                return $"{i.EWallet} ({phone[..3]}****{phone[^3..]})";
            }

            default:
                err["Method"] = "Please choose a payment method.";
                return null;
        }
    }

    private static bool PassesLuhn(string digits)
    {
        var sum = 0;
        var alt = false;
        for (var k = digits.Length - 1; k >= 0; k--)
        {
            var n = digits[k] - '0';
            if (alt)
            {
                n *= 2;
                if (n > 9) n -= 9;
            }
            sum += n;
            alt = !alt;
        }
        return sum % 10 == 0;
    }

    private static string CardBrand(string d)
    {
        if (d.StartsWith('4')) return "Visa";
        if (d.Length >= 2 && int.TryParse(d[..2], out var p) && p >= 51 && p <= 55) return "Mastercard";
        if (d.StartsWith("34") || d.StartsWith("37")) return "Amex";
        return "Card";
    }

    /// <summary>MM/YY to the first moment AFTER that month (a card is valid until the end of its expiry month)</summary>
    private static bool TryParseExpiry(string? text, out DateTime endOfMonth)
    {
        endOfMonth = default;
        var parts = (text ?? "").Replace(" ", "").Split('/');
        if (parts.Length != 2 || parts[0].Length is < 1 or > 2 || parts[1].Length != 2) return false;
        if (!int.TryParse(parts[0], out var mm) || !int.TryParse(parts[1], out var yy)) return false;
        if (mm < 1 || mm > 12) return false;
        endOfMonth = new DateTime(2000 + yy, mm, 1).AddMonths(1);
        return true;
    }

    // ---- the unfinished payment is kept in the session (never the card number or security code) ----

    private class PendingPayment
    {
        public int PlanId { get; set; }
        public string Method { get; set; } = "";
        public string Detail { get; set; } = "";
        public DateTime ExpiresUtc { get; set; }
    }

    private PendingPayment? LoadPending()
    {
        var json = HttpContext.Session.GetString(PendingKey);
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonSerializer.Deserialize<PendingPayment>(json); }
        catch (JsonException) { return null; }
    }

    private void SavePending(PendingPayment p) =>
        HttpContext.Session.SetString(PendingKey, JsonSerializer.Serialize(p));

    private void ClearPending() => HttpContext.Session.Remove(PendingKey);
}
