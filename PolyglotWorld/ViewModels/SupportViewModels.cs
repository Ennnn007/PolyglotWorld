using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class SupportIndexViewModel
{
    public string? Search { get; set; }
    public List<FaqArticle> Articles { get; set; } = new();
}

public class TicketFormViewModel
{
    [Display(Name = "What is this about?")]
    public TicketCategory Category { get; set; } = TicketCategory.Enquiry;

    [Required(ErrorMessage = "Please enter a subject.")]
    [StringLength(120, ErrorMessage = "The subject can be up to 120 characters.")]
    public string Subject { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Please choose 1 to 5 stars.")]
    [Display(Name = "Your rating")]
    public int? Rating { get; set; }

    [Required(ErrorMessage = "Please describe your question or problem.")]
    [StringLength(2000, ErrorMessage = "The message can be up to 2000 characters.")]
    public string Message { get; set; } = string.Empty;
}

public class TicketDetailsViewModel
{
    public SupportTicket Ticket { get; set; } = null!;
    public List<TicketReply> Replies { get; set; } = new();
    public bool IsAdminView { get; set; }
}

public class SupportAdminIndexViewModel
{
    public List<SupportTicket> Tickets { get; set; } = new();
    public string? Status { get; set; }
    public string? Category { get; set; }
    public Dictionary<TicketStatus, int> Counts { get; set; } = new();
}

public class FaqFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please choose or type a category.")]
    [StringLength(40)]
    public string Category { get; set; } = "General";

    [Required(ErrorMessage = "Please enter the question.")]
    [StringLength(200)]
    public string Question { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the answer.")]
    [StringLength(2000)]
    public string Answer { get; set; } = string.Empty;

    [Range(0, 999)]
    [Display(Name = "Sort order")]
    public int SortOrder { get; set; }

    [Display(Name = "Visible in the help center")]
    public bool IsPublished { get; set; } = true;
}

public class ReportFormViewModel
{
    public ReportTargetType Type { get; set; }
    public int TargetId { get; set; }

    [Display(Name = "Why are you reporting this?")]
    public ReportReason Reason { get; set; } = ReportReason.Inappropriate;

    [StringLength(500, ErrorMessage = "Details can be up to 500 characters.")]
    [Display(Name = "More details (optional)")]
    public string? Details { get; set; }

    // shown on the page only
    public string? TargetSummary { get; set; }

    /// <summary>Page to go back to after sending (for example the chat)</summary>
    public string? ReturnUrl { get; set; }
}

public class ReportsAdminIndexViewModel
{
    public List<Report> Reports { get; set; } = new();
    public Dictionary<int, User> Users { get; set; } = new();
    public string Status { get; set; } = "pending";
    public Dictionary<ReportStatus, int> Counts { get; set; } = new();
}

public class ReportDetailsViewModel
{
    public Report Report { get; set; } = null!;
    public User? TargetUser { get; set; }
    public Post? Post { get; set; }
    public Comment? Comment { get; set; }
    public bool ContentMissing { get; set; }
}