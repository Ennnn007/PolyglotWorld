using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class VipIndexViewModel
{
    public bool IsVip { get; set; }
    public DateTime? VipExpiry { get; set; }
    public int DaysLeft { get; set; }
    public List<VipPlan> Plans { get; set; } = new();
    public List<Subscription> History { get; set; } = new();
}

public class VipCheckoutViewModel
{
    public static readonly string[] Banks =
        { "Maybank2u", "CIMB Clicks", "Public Bank", "RHB Now", "Hong Leong Connect", "Bank Islam", "AmOnline" };

    public static readonly string[] EWallets =
        { "Touch 'n Go eWallet", "GrabPay", "Boost", "ShopeePay" };

    public VipPlan Plan { get; set; } = null!;
    public bool IsExtending { get; set; }
    public DateTime NewEnd { get; set; }

    /// <summary>What the learner typed (the card security code is never sent back to the page)</summary>
    public VipPaymentInput Input { get; set; } = new();

    /// <summary>Error text per field, e.g. Errors["CardNumber"]</summary>
    public Dictionary<string, string> Errors { get; set; } = new();

    public string? GeneralError { get; set; }
}

/// <summary>The payment form. Only the safe parts (brand + last 4 digits) are ever saved.</summary>
public class VipPaymentInput
{
    /// <summary>Card, Bank or Wallet</summary>
    public string Method { get; set; } = "Card";

    public string? CardName { get; set; }
    public string? CardNumber { get; set; }
    public string? Expiry { get; set; }
    public string? Cvv { get; set; }

    public string? Bank { get; set; }

    public string? EWallet { get; set; }
    public string? Phone { get; set; }
}

public class VipVerifyViewModel
{
    public VipPlan Plan { get; set; } = null!;
    public string PaymentDetail { get; set; } = "";
    public string MaskedEmail { get; set; } = "";
    public bool IsExtending { get; set; }
    public DateTime NewEnd { get; set; }
    public string? Error { get; set; }
}

public class VipReceiptViewModel
{
    public Subscription Sub { get; set; } = null!;
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string ReceiptNo => Sub.ReceiptNo ?? ("LS-" + Sub.Id.ToString("D5"));
}

public class VipPlanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the plan name.")]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    [Range(1, 36, ErrorMessage = "A plan can last 1 to 36 months.")]
    public int Months { get; set; } = 1;

    [Range(0.01, 100000, ErrorMessage = "Please enter a price above 0.")]
    [Display(Name = "Price (RM)")]
    public decimal Price { get; set; } = 9.90m;

    [Range(0, 999)]
    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Available to buy")]
    public bool IsActive { get; set; } = true;
}

public class VipAdminIndexViewModel
{
    public int ActiveMembers { get; set; }
    public int TotalSubscriptions { get; set; }
    public decimal Revenue { get; set; }
    public List<VipPlan> Plans { get; set; } = new();

    /// <summary>Plans the admin has hidden (learners cannot see or buy them)</summary>
    public List<VipPlan> HiddenPlans => Plans.Where(p => !p.IsActive).ToList();

    /// <summary>True when every plan is hidden, so learners have nothing to buy</summary>
    public bool AllPlansHidden => Plans.Count > 0 && Plans.All(p => !p.IsActive);

    public List<User> Members { get; set; } = new();
    public List<Subscription> Recent { get; set; } = new();

    // members whose VIP ended (expired or removed)
    public bool ShowInactive { get; set; }
    public int InactiveMembersCount { get; set; }
    public List<InactiveVipRow> InactiveMembers { get; set; } = new();
}

/// <summary>A learner who used to be VIP but is not any more</summary>
public class InactiveVipRow
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string PlanName { get; set; } = "";
    public int Months { get; set; }
    public DateTime EndDate { get; set; }
    /// <summary>Expired (time ran out) or Cancelled (removed by the admin)</summary>
    public SubscriptionStatus Status { get; set; }
}
