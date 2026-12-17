using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

/// <summary>A private text message between two friends.</summary>
public class Message
{
    public int Id { get; set; }

    public int SenderId { get; set; }
    public User? Sender { get; set; }

    public int ReceiverId { get; set; }
    public User? Receiver { get; set; }

    [Required, StringLength(1000)]
    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }

    /// <summary>Set when the sender edits the message, and also when it is deleted (= "last changed at")</summary>
    public DateTime? EditedAt { get; set; }

    /// <summary>"Delete for everyone": the text is wiped and both people see "This message was deleted"</summary>
    public bool IsDeleted { get; set; }

    /// <summary>"Delete chat" / "Delete for me": the sender no longer sees this message</summary>
    public bool HiddenForSender { get; set; }

    /// <summary>"Delete chat" / "Delete for me": the receiver no longer sees this message</summary>
    public bool HiddenForReceiver { get; set; }
}
