using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

public enum TicketCategory { Enquiry = 0, Problem = 1, Feedback = 2 }
public enum TicketStatus { Open = 0, InProgress = 1, Resolved = 2, Closed = 3 }

/// <summary>A question, problem report or feedback sent to customer service.</summary>
public class SupportTicket
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public TicketCategory Category { get; set; }

    [Required, StringLength(120)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>1-5 stars. Only used when Category = Feedback.</summary>
    [Range(1, 5)]
    public int? Rating { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TicketReply> Replies { get; set; } = new List<TicketReply>();
}

public class TicketReply
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public SupportTicket? Ticket { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    /// <summary>true = written by the support team (an admin)</summary>
    public bool IsStaff { get; set; }

    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum ReportTargetType { Post = 0, Comment = 1, User = 2 }
public enum ReportReason { Spam = 0, Harassment = 1, Inappropriate = 2, Scam = 3, Other = 4 }
public enum ReportStatus { Pending = 0, Reviewed = 1, Dismissed = 2, ActionTaken = 3 }

/// <summary>A learner reports a post, a comment or another user.</summary>
public class Report
{
    public int Id { get; set; }

    public int ReporterId { get; set; }
    public User? Reporter { get; set; }

    public ReportTargetType Type { get; set; }

    /// <summary>Id of the post, comment or user that was reported</summary>
    public int TargetId { get; set; }

    /// <summary>The person who wrote the reported content (or the reported user)</summary>
    public int TargetUserId { get; set; }

    public ReportReason Reason { get; set; }

    [StringLength(500)]
    public string? Details { get; set; }

    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    [StringLength(500)]
    public string? AdminNote { get; set; }
}

/// <summary>Help center article (managed by the admin).</summary>
public class FaqArticle
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Category { get; set; } = "General";

    [Required, StringLength(200)]
    public string Question { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Answer { get; set; } = string.Empty;

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; } = true;
}