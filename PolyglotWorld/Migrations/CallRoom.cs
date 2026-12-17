using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

public enum CallKind { Voice = 0, Video = 1 }

/// <summary>A meeting room for a group voice or video call. The people inside are tracked live by the CallHub.</summary>
public class CallRoom
{
    public int Id { get; set; }

    /// <summary>Short code used in the link, for example abc-defg-hjk</summary>
    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Title { get; set; } = string.Empty;

    public CallKind Type { get; set; } = CallKind.Video;

    public int HostId { get; set; }
    public User? Host { get; set; }

    public int MaxParticipants { get; set; } = 4;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
}
