using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Models;

namespace PolyglotWorld.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<UserLanguage> UserLanguages => Set<UserLanguage>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<ShopItem> ShopItems => Set<ShopItem>();
    public DbSet<UserItem> UserItems => Set<UserItem>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketReply> TicketReplies => Set<TicketReply>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<FaqArticle> FaqArticles => Set<FaqArticle>();
    public DbSet<VipPlan> VipPlans => Set<VipPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<EmailCode> EmailCodes => Set<EmailCode>();
    public DbSet<CallRoom> CallRooms => Set<CallRoom>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // SQL Server does not allow multiple cascade paths, so default every relationship to Restrict
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        // Children that should disappear together with their parent
        modelBuilder.Entity<Lesson>().HasOne(l => l.Course).WithMany(c => c.Lessons)
            .HasForeignKey(l => l.CourseId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Question>().HasOne(q => q.Lesson).WithMany(l => l.Questions)
            .HasForeignKey(q => q.LessonId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Comment>().HasOne(c => c.Post).WithMany(p => p.Comments)
            .HasForeignKey(c => c.PostId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PostLike>().HasOne(l => l.Post).WithMany(p => p.Likes)
            .HasForeignKey(l => l.PostId).OnDelete(DeleteBehavior.Cascade);

        // Two foreign keys from Friendship to User
        modelBuilder.Entity<Friendship>().HasOne(f => f.Requester).WithMany(u => u.SentRequests)
            .HasForeignKey(f => f.RequesterId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Friendship>().HasOne(f => f.Receiver).WithMany(u => u.ReceivedRequests)
            .HasForeignKey(f => f.ReceiverId).OnDelete(DeleteBehavior.Restrict);

        // Messages: two foreign keys to User
        modelBuilder.Entity<Message>().HasOne(m => m.Sender).WithMany()
            .HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Message>().HasOne(m => m.Receiver).WithMany()
            .HasForeignKey(m => m.ReceiverId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Message>().HasIndex(m => new { m.ReceiverId, m.IsRead });
        modelBuilder.Entity<Message>().HasIndex(m => new { m.SenderId, m.ReceiverId, m.SentAt });

        // Support tickets: replies disappear together with their ticket
        modelBuilder.Entity<TicketReply>().HasOne(r => r.Ticket).WithMany(tk => tk.Replies)
            .HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TicketReply>().HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SupportTicket>().HasOne(tk => tk.User).WithMany()
            .HasForeignKey(tk => tk.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SupportTicket>().HasIndex(tk => new { tk.UserId, tk.Status });

        // Reports: two foreign keys to User (the reporter and the admin who reviewed it)
        modelBuilder.Entity<Report>().HasOne(r => r.Reporter).WithMany()
            .HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Report>().HasOne(r => r.ReviewedBy).WithMany()
            .HasForeignKey(r => r.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Report>().HasIndex(r => r.Status);

        // VIP subscriptions
        modelBuilder.Entity<Subscription>().HasOne(s => s.User).WithMany()
            .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Subscription>().HasOne(s => s.Plan).WithMany()
            .HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Subscription>().HasIndex(s => new { s.UserId, s.Status });

        // Email codes are looked up by email + purpose
        modelBuilder.Entity<EmailCode>().HasIndex(c => new { c.Email, c.Purpose });

        // Group calls: every room has a unique code
        modelBuilder.Entity<CallRoom>().HasIndex(r => r.Code).IsUnique();
        modelBuilder.Entity<CallRoom>().HasOne(r => r.Host).WithMany()
            .HasForeignKey(r => r.HostId).OnDelete(DeleteBehavior.Restrict);

        // Unique rules
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.PublicId).IsUnique();
        modelBuilder.Entity<Language>().HasIndex(l => l.Code).IsUnique();
        modelBuilder.Entity<PostLike>().HasIndex(l => new { l.PostId, l.UserId }).IsUnique();
        modelBuilder.Entity<Friendship>().HasIndex(f => new { f.RequesterId, f.ReceiverId }).IsUnique();

        // Blocking: two foreign keys to User, and one person can block another person only once
        modelBuilder.Entity<UserBlock>().HasOne(b => b.Blocker).WithMany()
            .HasForeignKey(b => b.BlockerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserBlock>().HasOne(b => b.Blocked).WithMany()
            .HasForeignKey(b => b.BlockedId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserBlock>().HasIndex(b => new { b.BlockerId, b.BlockedId }).IsUnique();
    }

    // ---------------- random public ID for every user ----------------

    /// <summary>Every new user automatically gets a random, unique 8-digit ID when saved.</summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AssignPublicIds();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AssignPublicIds();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void AssignPublicIds()
    {
        var fresh = ChangeTracker.Entries<User>()
            .Where(e => e.State == EntityState.Added && string.IsNullOrEmpty(e.Entity.PublicId))
            .Select(e => e.Entity).ToList();
        if (fresh.Count == 0) return;

        var taken = Users.Where(u => u.PublicId != null).Select(u => u.PublicId!).ToHashSet();
        foreach (var user in fresh) user.PublicId = NewPublicId(taken);
    }

    /// <summary>Gives an ID to users created before this feature existed (run once at start-up).</summary>
    public void BackfillPublicIds()
    {
        var missing = Users.Where(u => u.PublicId == null || u.PublicId == "").ToList();
        if (missing.Count == 0) return;

        var taken = Users.Where(u => u.PublicId != null).Select(u => u.PublicId!).ToHashSet();
        foreach (var user in missing) user.PublicId = NewPublicId(taken);
        SaveChanges();
    }

    private static string NewPublicId(HashSet<string> taken)
    {
        string id;
        do { id = RandomNumberGenerator.GetInt32(10_000_000, 100_000_000).ToString(); }
        while (!taken.Add(id));
        return id;
    }
}
