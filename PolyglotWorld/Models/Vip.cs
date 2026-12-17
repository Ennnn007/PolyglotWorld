using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PolyglotWorld.Models;

/// <summary>A VIP plan that learners can buy (managed by the admin).</summary>
public class VipPlan
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    /// <summary>How many months of VIP the plan gives</summary>
    public int Months { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum SubscriptionStatus { Active = 0, Expired = 1, Cancelled = 2 }

/// <summary>One VIP purchase (or an admin grant). The plan details are copied so the history stays correct if the plan changes.</summary>
public class Subscription
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int? PlanId { get; set; }
    public VipPlan? Plan { get; set; }

    [Required, StringLength(60)]
    public string PlanName { get; set; } = string.Empty;

    public int Months { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountPaid { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

    /// <summary>Purchase or Admin grant</summary>
    [StringLength(30)]
    public string Source { get; set; } = "Purchase";

    // ---- payment details (filled when the learner pays; card numbers and CVV are NEVER stored) ----

    /// <summary>Receipt number shown on the receipt, e.g. LS-20261130-00012</summary>
    [StringLength(30)]
    public string? ReceiptNo { get; set; }

    /// <summary>Card, Online banking or E-wallet</summary>
    [StringLength(30)]
    public string? PaymentMethod { get; set; }

    /// <summary>Safe description only, e.g. "Visa ending 4242" or "Maybank2u"</summary>
    [StringLength(80)]
    public string? PaymentDetail { get; set; }

    /// <summary>Reference number of the (demo) payment gateway</summary>
    [StringLength(30)]
    public string? TransactionId { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
