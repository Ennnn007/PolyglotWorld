using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Models;
using PolyglotWorld.Services;

namespace PolyglotWorld.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        // ---------- Languages ----------
        if (!db.Languages.Any())
        {
            db.Languages.AddRange(
                new Language { Name = "English", NativeName = "English", Code = "en", FlagEmoji = "🇬🇧" },
                new Language { Name = "Chinese", NativeName = "中文", Code = "zh", FlagEmoji = "🇨🇳" },
                new Language { Name = "Malay", NativeName = "Bahasa Melayu", Code = "ms", FlagEmoji = "🇲🇾" },
                new Language { Name = "Japanese", NativeName = "日本語", Code = "ja", FlagEmoji = "🇯🇵" },
                new Language { Name = "Korean", NativeName = "한국어", Code = "ko", FlagEmoji = "🇰🇷" },
                new Language { Name = "Spanish", NativeName = "Español", Code = "es", FlagEmoji = "🇪🇸" },
                new Language { Name = "French", NativeName = "Français", Code = "fr", FlagEmoji = "🇫🇷" });
        }

        // ---------- Main test accounts ----------
        if (!db.Users.Any())
        {
            db.Users.AddRange(
                new User
                {
                    Username = "admin",
                    Email = "admin@polyglot.com",
                    PasswordHash = PasswordHasher.Hash("Admin@123"),
                    Role = UserRole.Admin,
                    IsEmailVerified = true,
                    Gems = 999
                },
                new User
                {
                    Username = "educator",
                    Email = "educator@polyglot.com",
                    PasswordHash = PasswordHasher.Hash("Educator@123"),
                    Role = UserRole.Educator,
                    IsEmailVerified = true
                },
                new User
                {
                    Username = "learner",
                    Email = "learner@polyglot.com",
                    PasswordHash = PasswordHasher.Hash("Learner@123"),
                    Role = UserRole.Learner,
                    IsEmailVerified = true,
                    Xp = 120,
                    StreakDays = 3,
                    Country = "Malaysia"
                });
        }

        // ---------- Shop ----------
        if (!db.ShopItems.Any())
        {
            db.ShopItems.AddRange(
                new ShopItem { Name = "Streak Freeze", Description = "Protects your streak when you miss a day. Used automatically. You can hold up to 2.", ItemType = ShopItemType.StreakFreeze, GemPrice = 50 },
                new ShopItem { Name = "Extra Heart", Description = "Refills 1 heart right away.", ItemType = ShopItemType.ExtraHeart, GemPrice = 20 },
                new ShopItem { Name = "XP Booster", Description = "Doubles the XP of your next quiz. Used automatically. You can hold up to 3.", ItemType = ShopItemType.XpBooster, GemPrice = 80 },
                new ShopItem { Name = "Gold Learner Badge", Description = "Show off a special badge on your profile.", ItemType = ShopItemType.Badge, GemPrice = 150 },
                new ShopItem { Name = "Galaxy Profile Frame", Description = "A premium profile decoration.", ItemType = ShopItemType.ProfileDecoration, GemPrice = 200 });
        }

        // refresh the descriptions of the starter items (only if the admin has not edited them)
        foreach (var item in db.ShopItems.ToList())
        {
            if (item.Description == "Protects your streak for one missed day.")
                item.Description = "Protects your streak when you miss a day. Used automatically. You can hold up to 2.";
            else if (item.Description == "Get 1 more heart for practice.")
                item.Description = "Refills 1 heart right away.";
            else if (item.Description == "Double XP for 30 minutes.")
                item.Description = "Doubles the XP of your next quiz. Used automatically. You can hold up to 3.";
        }
        db.SaveChanges();

        // ---------- Extra demo learners (so the leaderboard looks real) ----------
        if (!db.Users.Any(u => u.Email == "mia@polyglot.com"))
        {
            var pw = PasswordHasher.Hash("Learner@123");
            db.Users.AddRange(
                new User { Username = "mia", Email = "mia@polyglot.com", PasswordHash = pw, Role = UserRole.Learner, IsEmailVerified = true, Xp = 640, StreakDays = 12, Gems = 210, Country = "Singapore", IsVip = true },
                new User { Username = "kenji", Email = "kenji@polyglot.com", PasswordHash = pw, Role = UserRole.Learner, IsEmailVerified = true, Xp = 410, StreakDays = 7, Gems = 130, Country = "Japan" },
                new User { Username = "sofia", Email = "sofia@polyglot.com", PasswordHash = pw, Role = UserRole.Learner, IsEmailVerified = true, Xp = 260, StreakDays = 4, Gems = 90, Country = "Spain" });
            db.SaveChanges();
        }

        var educator = db.Users.FirstOrDefault(u => u.Email == "educator@polyglot.com");
        var learner = db.Users.FirstOrDefault(u => u.Email == "learner@polyglot.com");
        var english = db.Languages.FirstOrDefault(l => l.Code == "en");
        var chinese = db.Languages.FirstOrDefault(l => l.Code == "zh");
        var malay = db.Languages.FirstOrDefault(l => l.Code == "ms");

        // ---------- Demo courses, lessons and questions ----------
        if (!db.Courses.Any() && educator != null && english != null && chinese != null && malay != null)
        {
            db.Courses.AddRange(
                new Course
                {
                    Language = english,
                    Title = "English for Beginners",
                    Description = "Greetings, introductions and everyday phrases.",
                    Level = CourseLevel.Beginner,
                    IsPublished = true,
                    CreatedByUserId = educator.Id,
                    Lessons = new List<Lesson>
                    {
                        new Lesson
                        {
                            Title = "Greetings", OrderNo = 1,
                            Content = "Learn how to say hello and goodbye in different situations.",
                            Questions = new List<Question>
                            {
                                new Question { Type = QuestionType.MultipleChoice, Text = "How do you greet someone in the morning?",
                                    OptionA = "Good morning", OptionB = "Good night", OptionC = "Goodbye", OptionD = "Thank you", CorrectAnswer = "Good morning" },
                                new Question { Type = QuestionType.MultipleChoice, Text = "Choose the best reply to \"How are you?\"",
                                    OptionA = "I am fine, thank you.", OptionB = "My name is Tom.", OptionC = "See you later.", OptionD = "Sorry.", CorrectAnswer = "I am fine, thank you." },
                                new Question { Type = QuestionType.MultipleChoice, Text = "Which word means \"goodbye\"?",
                                    OptionA = "Hello", OptionB = "Bye", OptionC = "Please", OptionD = "Sorry", CorrectAnswer = "Bye" }
                            }
                        }
                    }
                },
                new Course
                {
                    Language = chinese,
                    Title = "Chinese Basics: Hello 你好",
                    Description = "Your first Mandarin words and greetings.",
                    Level = CourseLevel.Beginner,
                    IsPublished = true,
                    CreatedByUserId = educator.Id,
                    Lessons = new List<Lesson>
                    {
                        new Lesson
                        {
                            Title = "Greetings 问候", OrderNo = 1,
                            Content = "你好 (nǐ hǎo) means hello. 谢谢 (xièxie) means thank you.",
                            Questions = new List<Question>
                            {
                                new Question { Type = QuestionType.MultipleChoice, Text = "What does 你好 mean?",
                                    OptionA = "Hello", OptionB = "Goodbye", OptionC = "Thanks", OptionD = "Sorry", CorrectAnswer = "Hello" },
                                new Question { Type = QuestionType.MultipleChoice, Text = "What does 谢谢 mean?",
                                    OptionA = "Thank you", OptionB = "Sorry", OptionC = "Hello", OptionD = "Goodbye", CorrectAnswer = "Thank you" }
                            }
                        }
                    }
                },
                new Course
                {
                    Language = malay,
                    Title = "Malay Starter (Draft)",
                    Description = "Still being prepared by the educator.",
                    Level = CourseLevel.Beginner,
                    IsPublished = false,
                    CreatedByUserId = educator.Id
                });
            db.SaveChanges();
        }

        // ---------- Demo languages for the learner ----------
        if (learner != null && english != null && chinese != null && !db.UserLanguages.Any(x => x.UserId == learner.Id))
        {
            db.UserLanguages.AddRange(
                new UserLanguage { UserId = learner.Id, LanguageId = english.Id, IsLearning = false },
                new UserLanguage { UserId = learner.Id, LanguageId = chinese.Id, IsLearning = true, Level = CourseLevel.Beginner });
            db.SaveChanges();
        }

        // ---------- Demo quiz history (so the weekly / monthly rankings are not empty) ----------
        var demoNames = new[] { "mia", "kenji", "sofia" };
        var demoUsers = db.Users.Where(u => demoNames.Contains(u.Username)).ToList();
        var demoIds = demoUsers.Select(u => u.Id).ToList();
        var seedLessons = db.Lessons.Include(l => l.Questions).OrderBy(l => l.Id).ToList();

        if (demoUsers.Any() && seedLessons.Any() && !db.QuizAttempts.Any(a => demoIds.Contains(a.UserId)))
        {
            void Attempt(string name, int lessonIndex, int xp, double daysAgo)
            {
                var user = demoUsers.FirstOrDefault(u => u.Username == name);
                var lesson = seedLessons[lessonIndex % seedLessons.Count];
                if (user == null || lesson.Questions.Count == 0) return;

                db.QuizAttempts.Add(new QuizAttempt
                {
                    UserId = user.Id,
                    LessonId = lesson.Id,
                    Score = lesson.Questions.Count,
                    TotalQuestions = lesson.Questions.Count,
                    XpEarned = xp,
                    AttemptedAt = DateTime.UtcNow.AddDays(-daysAgo)
                });
            }

            Attempt("mia", 0, 30, 0.5); Attempt("mia", 1, 20, 2); Attempt("mia", 0, 45, 12);
            Attempt("kenji", 1, 25, 0.2); Attempt("kenji", 1, 35, 5);
            Attempt("sofia", 0, 15, 1); Attempt("sofia", 0, 30, 25);
            db.SaveChanges();
        }

        // ---------- Demo community posts ----------
        if (!db.Posts.Any() && learner != null && chinese != null)
        {
            db.Posts.AddRange(
                new Post { UserId = learner.Id, LanguageId = chinese.Id, Title = "My 3-day streak!", Content = "Finished my third day in a row. Small steps every day really work." },
                new Post { UserId = learner.Id, LanguageId = chinese.Id, Title = "How do you remember Chinese tones?", Content = "I keep mixing up the second and third tone. Any tips from other learners?" });
            db.SaveChanges();
        }

        // ---------- Demo community interaction (comments and likes) ----------
        var mia = db.Users.FirstOrDefault(u => u.Username == "mia");
        var kenji = db.Users.FirstOrDefault(u => u.Username == "kenji");
        var sofia = db.Users.FirstOrDefault(u => u.Username == "sofia");

        if (mia != null && english != null && !db.Posts.Any(x => x.UserId == mia.Id))
        {
            db.Posts.Add(new Post
            {
                UserId = mia.Id,
                LanguageId = english.Id,
                Title = "Tip: 10 minutes every day beats 1 hour on Sunday",
                Content = "I used to cram on weekends and forget everything by Wednesday. Now I do one short quiz every morning and my streak is growing.",
                CreatedAt = DateTime.UtcNow.AddHours(-5)
            });
            db.SaveChanges();
        }

        var starterPosts = db.Posts.OrderBy(x => x.Id).Take(3).ToList();
        if (starterPosts.Count >= 2 && mia != null && kenji != null && sofia != null && !db.Comments.Any())
        {
            db.Comments.AddRange(
                new Comment { PostId = starterPosts[0].Id, UserId = kenji.Id, Content = "Great job! Keep it up 🔥", CreatedAt = DateTime.UtcNow.AddHours(-20) },
                new Comment { PostId = starterPosts[1].Id, UserId = mia.Id, Content = "I say the tone words out loud while I write the pinyin. It really helps!", CreatedAt = DateTime.UtcNow.AddHours(-8) },
                new Comment { PostId = starterPosts[1].Id, UserId = sofia.Id, Content = "Try the Speaking practice in the Learn menu too.", CreatedAt = DateTime.UtcNow.AddHours(-3) });

            db.PostLikes.AddRange(
                new PostLike { PostId = starterPosts[0].Id, UserId = mia.Id },
                new PostLike { PostId = starterPosts[0].Id, UserId = kenji.Id },
                new PostLike { PostId = starterPosts[1].Id, UserId = sofia.Id });
            db.SaveChanges();
        }

        // ---------- Demo languages and friendships (so "Find partners" and "Requests" have content) ----------
        var japanese = db.Languages.FirstOrDefault(l => l.Code == "ja");
        var spanish = db.Languages.FirstOrDefault(l => l.Code == "es");

        if (mia != null && kenji != null && sofia != null && english != null && chinese != null && japanese != null && spanish != null
            && !db.UserLanguages.Any(x => x.UserId == mia.Id || x.UserId == kenji.Id || x.UserId == sofia.Id))
        {
            db.UserLanguages.AddRange(
                // mia speaks Chinese and learns English = a perfect exchange partner for "learner"
                new UserLanguage { UserId = mia.Id, LanguageId = chinese.Id, IsLearning = false },
                new UserLanguage { UserId = mia.Id, LanguageId = english.Id, IsLearning = true, Level = CourseLevel.Intermediate },
                // kenji speaks Japanese and learns English
                new UserLanguage { UserId = kenji.Id, LanguageId = japanese.Id, IsLearning = false },
                new UserLanguage { UserId = kenji.Id, LanguageId = english.Id, IsLearning = true, Level = CourseLevel.Beginner },
                // sofia speaks Spanish and learns Japanese
                new UserLanguage { UserId = sofia.Id, LanguageId = spanish.Id, IsLearning = false },
                new UserLanguage { UserId = sofia.Id, LanguageId = japanese.Id, IsLearning = true, Level = CourseLevel.Beginner });
            db.SaveChanges();
        }

        if (learner != null && kenji != null && sofia != null && !db.Friendships.Any())
        {
            db.Friendships.AddRange(
                new Friendship { RequesterId = sofia.Id, ReceiverId = learner.Id, Status = FriendStatus.Accepted, CreatedAt = DateTime.UtcNow.AddDays(-6) },
                new Friendship { RequesterId = kenji.Id, ReceiverId = learner.Id, Status = FriendStatus.Pending, CreatedAt = DateTime.UtcNow.AddHours(-2) });
            db.SaveChanges();
        }

        // ---------- Demo chat between "learner" and "sofia" (they are friends) ----------
        if (learner != null && sofia != null && !db.Messages.Any())
        {
            db.Messages.AddRange(
                new Message { SenderId = sofia.Id, ReceiverId = learner.Id, Content = "Hola! 👋 Want to practise together?", SentAt = DateTime.UtcNow.AddHours(-26), IsRead = true },
                new Message { SenderId = learner.Id, ReceiverId = sofia.Id, Content = "Hi Sofia! Yes, I would love that.", SentAt = DateTime.UtcNow.AddHours(-25), IsRead = true },
                new Message { SenderId = sofia.Id, ReceiverId = learner.Id, Content = "Great! Let's start with greetings in Japanese.", SentAt = DateTime.UtcNow.AddMinutes(-40), IsRead = false });
            db.SaveChanges();
        }

        // ---------- Help center articles ----------
        if (!db.FaqArticles.Any())
        {
            db.FaqArticles.AddRange(
                new FaqArticle { Category = "Account", SortOrder = 1, Question = "How do I change my username or profile picture?", Answer = "Open your profile (click your name in the top menu) and choose Edit profile. You can also take a photo with your camera there." },
                new FaqArticle { Category = "Account", SortOrder = 2, Question = "How do I change my password?", Answer = "Open your profile and choose Change password. You need your current password. If you cannot log in at all, contact support." },
                new FaqArticle { Category = "Learning", SortOrder = 1, Question = "How do XP, levels and the ranking work?", Answer = "You earn XP for every correct answer in a quiz. Every 100 XP is a new level. The ranking compares the XP of all learners this week, this month or all time." },
                new FaqArticle { Category = "Learning", SortOrder = 2, Question = "What happens when I run out of hearts?", Answer = "Every wrong answer costs 1 heart. Hearts refill on a new day, or you can buy an Extra Heart in the shop with gems. VIP members never lose hearts." },
                new FaqArticle { Category = "Learning", SortOrder = 3, Question = "How does my streak work?", Answer = "Finish at least one quiz every day to grow your streak. If you miss a day, a Streak Freeze from the shop can protect it." },
                new FaqArticle { Category = "Shop", SortOrder = 1, Question = "How do I earn gems and what can I buy?", Answer = "You get 1 gem for every correct answer and a bonus for a perfect first try. Spend them on Streak Freezes, Extra Hearts, XP Boosters, badges and profile decorations." },
                new FaqArticle { Category = "Friends", SortOrder = 1, Question = "How do I find a language partner?", Answer = "Open Friends and choose Find partners. People who speak the language you learn and learn the language you speak are shown first." },
                new FaqArticle { Category = "Safety", SortOrder = 1, Question = "How do I report a post, a comment or a user?", Answer = "Use the Report button on a post, the flag icon on a comment, or Report this user on a profile. Our team reviews every report." },
                new FaqArticle { Category = "Safety", SortOrder = 2, Question = "Who can see my private details?", Answer = "Only you can see your email, birthday and gender. Other learners see your username, picture, country, bio and languages." });
            db.SaveChanges();
        }

        // ---------- A demo support ticket and a demo report ----------
        var adminUser = db.Users.FirstOrDefault(u => u.Email == "admin@polyglot.com");

        if (learner != null && adminUser != null && !db.SupportTickets.Any())
        {
            var ticket = new SupportTicket
            {
                UserId = learner.Id,
                Category = TicketCategory.Problem,
                Subject = "I cannot hear the audio in a listening question",
                Message = "When I start the listening quiz the audio player stays silent. Could you check it?",
                Status = TicketStatus.Open,
                CreatedAt = DateTime.UtcNow.AddHours(-30),
                UpdatedAt = DateTime.UtcNow.AddHours(-2)
            };
            db.SupportTickets.Add(ticket);
            db.SaveChanges();

            db.TicketReplies.AddRange(
                new TicketReply { TicketId = ticket.Id, UserId = adminUser.Id, IsStaff = true, Content = "Thanks for telling us! Please try another browser and check that your volume is on.", CreatedAt = DateTime.UtcNow.AddHours(-24) },
                new TicketReply { TicketId = ticket.Id, UserId = learner.Id, IsStaff = false, Content = "I tried Chrome and it is still silent for the first question.", CreatedAt = DateTime.UtcNow.AddHours(-2) });
            db.SaveChanges();
        }

        if (kenji != null && starterPosts.Count > 0 && !db.Reports.Any())
        {
            var reportedPost = starterPosts[starterPosts.Count - 1];
            db.Reports.Add(new Report
            {
                ReporterId = kenji.Id,
                Type = ReportTargetType.Post,
                TargetId = reportedPost.Id,
                TargetUserId = reportedPost.UserId,
                Reason = ReportReason.Other,
                Details = "Demo report: the admin can dismiss it or review the post.",
                CreatedAt = DateTime.UtcNow.AddHours(-3)
            });
            db.SaveChanges();
        }

        // ---------- VIP plans, a demo VIP member and a VIP-only course ----------
        if (!db.VipPlans.Any())
        {
            db.VipPlans.AddRange(
                new VipPlan { Name = "Monthly", Months = 1, Price = 9.90m, SortOrder = 1, Description = "Try VIP for one month." },
                new VipPlan { Name = "3 Months", Months = 3, Price = 24.90m, SortOrder = 2, Description = "Save about 16% compared with monthly." },
                new VipPlan { Name = "Yearly", Months = 12, Price = 79.90m, SortOrder = 3, Description = "Best value: save about 33%." });
            db.SaveChanges();
        }

        if (mia != null && mia.IsVip && !db.Subscriptions.Any())
        {
            var vipStart = DateTime.UtcNow.AddMonths(-2);
            var vipEnd = vipStart.AddMonths(12);
            db.Subscriptions.Add(new Subscription
            {
                UserId = mia.Id,
                PlanName = "Yearly",
                Months = 12,
                AmountPaid = 79.90m,
                StartDate = vipStart,
                EndDate = vipEnd,
                Status = SubscriptionStatus.Active,
                Source = "Purchase",
                CreatedAt = vipStart
            });
            mia.VipExpiry = vipEnd;
            db.SaveChanges();
        }

        if (educator != null && chinese != null && !db.Courses.Any(c => c.IsVipOnly))
        {
            db.Courses.Add(new Course
            {
                Language = chinese,
                Title = "Chinese Conversation (VIP)",
                Description = "Everyday conversations for restaurants and shops. VIP members only.",
                Level = CourseLevel.Intermediate,
                IsPublished = true,
                IsVipOnly = true,
                CreatedByUserId = educator.Id,
                Lessons = new List<Lesson>
                {
                    new Lesson
                    {
                        Title = "Ordering food 点菜", OrderNo = 1,
                        Content = "我要一碗面 (wǒ yào yì wǎn miàn) means: I would like a bowl of noodles.",
                        Questions = new List<Question>
                        {
                            new Question { Type = QuestionType.MultipleChoice, Text = "What does 我要一碗面 mean?",
                                OptionA = "I would like a bowl of noodles", OptionB = "Where is the toilet?", OptionC = "How much is it?", OptionD = "Thank you", CorrectAnswer = "I would like a bowl of noodles" },
                            new Question { Type = QuestionType.MultipleChoice, Text = "Which phrase asks for the price?",
                                OptionA = "多少钱", OptionB = "谢谢", OptionC = "你好", OptionD = "再见", CorrectAnswer = "多少钱" }
                        }
                    }
                }
            });
            db.SaveChanges();
        }

        // ---------- Beginner / Intermediate / Advanced courses for all 7 languages ----------
        ContentSeeder.Seed(db);
    }
}
