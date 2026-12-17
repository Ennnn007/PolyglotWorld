using System.Net;
using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

/// <summary>Website notifications (VIP, payment, friends, support, account) are all sent by email.</summary>
public interface INotifier
{
    void VipPurchased(User user, Subscription sub);
    void VipGranted(User user, int months, DateTime end);
    void VipRevoked(User user);
    void VipExpired(User user);
    void FriendRequestReceived(User receiver, string fromUsername);
    void FriendRequestAccepted(User requester, string byUsername);
    void SupportReplied(User user, SupportTicket ticket, string reply);
    void AccountBlockedChanged(User user, bool blocked);
    bool TemporaryPassword(User user, string password, bool newAccount);
}

public class EmailNotifier : INotifier
{
    private readonly IEmailQueue _queue;
    private readonly IConfiguration _config;

    public EmailNotifier(IEmailQueue queue, IConfiguration config)
    {
        _queue = queue;
        _config = config;
    }

    private static string E(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
    private static string Date(DateTime utc) => utc.ToString("dd MMM yyyy") + " (UTC)";

    // ---------------- VIP and payment ----------------
    public void VipPurchased(User user, Subscription sub) => Send(user, "Your LinguaSphere VIP receipt",
        "Thank you for joining VIP!",
        $@"<p>Hi {E(user.Username)}, your payment was received and your VIP membership is active.</p>
           <table style=""border-collapse:collapse"">
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Receipt no.</td><td><b>{E(sub.ReceiptNo ?? ("LS-" + sub.Id.ToString("D5")))}</b></td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Transaction ID</td><td>{E(sub.TransactionId ?? "-")}</td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Plan</td><td>{E(sub.PlanName)} ({sub.Months} month(s))</td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Payment method</td><td>{E(sub.PaymentDetail ?? sub.PaymentMethod ?? "-")}</td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Amount paid</td><td><b>RM {sub.AmountPaid:0.00}</b></td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Valid from</td><td>{Date(sub.StartDate)}</td></tr>
             <tr><td style=""padding:4px 16px 4px 0;color:#666"">Valid until</td><td><b>{Date(sub.EndDate)}</b></td></tr>
           </table>
           <p style=""color:#888;font-size:12px"">Demo payment for a university project - no real money was charged.</p>",
        "View my receipt", $"/Vip/Receipt/{sub.Id}");

    public void VipGranted(User user, int months, DateTime end) => Send(user, "You are now a LinguaSphere VIP",
        "VIP membership added",
        $"<p>Hi {E(user.Username)}, an administrator gave you <b>{months} month(s)</b> of VIP. Your VIP lasts until <b>{Date(end)}</b>.</p>",
        "Open LinguaSphere", "/Vip");

    public void VipRevoked(User user) => Send(user, "Your LinguaSphere VIP was removed",
        "VIP membership removed",
        $"<p>Hi {E(user.Username)}, your VIP membership was removed by an administrator. If you think this is a mistake, please contact support.</p>",
        "Contact support", "/Support");

    public void VipExpired(User user) => Send(user, "Your LinguaSphere VIP has ended",
        "Your VIP has ended",
        $"<p>Hi {E(user.Username)}, your VIP period has ended and your account is back to a normal learner account. You can renew at any time.</p>",
        "Renew VIP", "/Vip");

    // ---------------- friends ----------------
    public void FriendRequestReceived(User receiver, string fromUsername) => Send(receiver,
        $"{fromUsername} sent you a friend request",
        "New friend request",
        $"<p>Hi {E(receiver.Username)}, <b>{E(fromUsername)}</b> would like to be your language partner.</p>",
        "See the request", "/Friends?tab=requests");

    public void FriendRequestAccepted(User requester, string byUsername) => Send(requester,
        $"{byUsername} accepted your friend request",
        "You have a new friend",
        $"<p>Hi {E(requester.Username)}, <b>{E(byUsername)}</b> accepted your friend request. You can chat and practise together now.</p>",
        "Open my friends", "/Friends");

    // ---------------- support ----------------
    public void SupportReplied(User user, SupportTicket ticket, string reply) => Send(user,
        $"Support replied: {ticket.Subject}",
        "Our team replied to your ticket",
        $@"<p>Hi {E(user.Username)}, there is a new reply on your ticket <b>{E(ticket.Subject)}</b> (status: {ticket.Status}).</p>
           <blockquote style=""margin:12px 0;padding:8px 14px;border-left:3px solid #ccc;color:#333"">{E(reply).Replace("\n", "<br>")}</blockquote>",
        "Open the ticket", $"/Support/Ticket/{ticket.Id}");

    // ---------------- account ----------------
    public void AccountBlockedChanged(User user, bool blocked) => Send(user,
        blocked ? "Your LinguaSphere account was blocked" : "Your LinguaSphere account is active again",
        blocked ? "Account blocked" : "Account unblocked",
        blocked
            ? $"<p>Hi {E(user.Username)}, your account was blocked by an administrator and you are logged out. Please contact support if you have questions.</p>"
            : $"<p>Hi {E(user.Username)}, your account was unblocked. You can log in again.</p>",
        "Open LinguaSphere", "/Account/Login");

    public bool TemporaryPassword(User user, string password, bool newAccount)
    {
        var subject = newAccount ? "Your LinguaSphere account is ready" : "Your LinguaSphere temporary password";
        var title = newAccount ? "Your account was created" : "Your password was reset";
        var what = newAccount ? "created an account for you" : "reset your password";

        return Send(user, subject, title,
            $@"<p>Hi {E(user.Username)}, an administrator {what}.</p>
               <p>Your temporary password is:</p>
               <p style=""font-size:20px;font-weight:bold;letter-spacing:1px;background:#f3f4f6;padding:10px 14px;border-radius:6px;display:inline-block"">{E(password)}</p>
               <p>Please log in and change it in <b>Settings</b> as soon as possible.</p>",
            "Log in", "/Account/Login");
    }

    // ---------------- helpers ----------------
    private bool Send(User user, string subject, string title, string contentHtml, string buttonText, string path)
    {
        if (string.IsNullOrWhiteSpace(user.Email) || !user.IsEmailVerified) return false;   // only to confirmed addresses

        // demo accounts (for example mia@polyglot.com) must never get real mail
        var skip = _config.GetSection("Email:SkipDomains").Get<string[]>() ?? Array.Empty<string>();
        if (skip.Any(d => user.Email.EndsWith("@" + d.TrimStart('@'), StringComparison.OrdinalIgnoreCase))) return false;

        var site = (_config["Email:SiteUrl"] ?? string.Empty).TrimEnd('/');
        var button = string.IsNullOrEmpty(site) ? "" :
            $@"<p style=""margin:24px 0""><a href=""{site}{path}"" style=""background:#2e7d32;color:#fff;text-decoration:none;padding:10px 18px;border-radius:6px;display:inline-block"">{E(buttonText)}</a></p>";

        var html = $@"<div style=""font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;color:#222"">
  <h2 style=""color:#2e7d32;margin-bottom:4px"">LinguaSphere</h2>
  <h3 style=""margin-top:0"">{E(title)}</h3>
  {contentHtml}
  {button}
  <hr style=""border:none;border-top:1px solid #eee"">
  <p style=""font-size:12px;color:#888"">You get this email because you have an account on LinguaSphere.</p>
</div>";

        _queue.Enqueue(user.Email, subject, html, isHtml: true);
        return true;
    }
}
