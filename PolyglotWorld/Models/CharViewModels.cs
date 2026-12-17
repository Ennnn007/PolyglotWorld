using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class ConversationRowViewModel
{
    public User Friend { get; set; } = null!;
    public Message? Last { get; set; }
    public int Unread { get; set; }
}

public class ChatIndexViewModel
{
    public List<ConversationRowViewModel> Conversations { get; set; } = new();
}

public class ChatViewModel
{
    public User Friend { get; set; } = null!;
    public List<Message> Messages { get; set; } = new();
    public int CurrentUserId { get; set; }
    public int LastId => Messages.Any() ? Messages.Max(m => m.Id) : 0;
}
