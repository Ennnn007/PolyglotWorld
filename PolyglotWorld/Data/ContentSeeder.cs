using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Models;

namespace PolyglotWorld.Data;

// ---- Simple descriptions of the content (turned into database rows by ContentSeeder) ----
public record QDef(QuestionType Type, string Text, string? Spoken, string[] Options, string Answer);
public record LessonDef(string Title, string Content, QDef[] Questions);
public record CourseDef(string LangCode, CourseLevel Level, string Title, string Description, LessonDef[] Lessons);

/// <summary>Short helpers so the content files stay easy to read and edit.</summary>
public static class Qb
{
    private static int _counter;
    public static void Reset() => _counter = 0;

    // puts the correct answer at a different position (A, B, C, D) each time
    private static string[] Mix(string correct, string[] wrong)
    {
        var list = new List<string>(wrong);
        list.Insert(_counter++ % (wrong.Length + 1), correct);
        return list.ToArray();
    }

    /// <summary>Multiple choice: the first answer you give is the correct one.</summary>
    public static QDef MC(string text, string correct, params string[] wrong) =>
        new(QuestionType.MultipleChoice, text, null, Mix(correct, wrong), correct);

    /// <summary>Listening: the browser reads "spoken" aloud (no audio file needed), the learner chooses an option.</summary>
    public static QDef Li(string spoken, string text, string correct, params string[] wrong) =>
        new(QuestionType.Listening, text, spoken, Mix(correct, wrong), correct);

    /// <summary>Writing: the learner types the answer. Use | between several accepted answers.</summary>
    public static QDef Wr(string text, string answer) =>
        new(QuestionType.Writing, text, null, Array.Empty<string>(), answer);

    /// <summary>Speaking: the learner says the answer (speech recognition fills the box). Use | between accepted answers.</summary>
    public static QDef Sp(string text, string answer) =>
        new(QuestionType.Speaking, text, null, Array.Empty<string>(), answer);

    public static LessonDef Les(string title, string content, params QDef[] questions) =>
        new(title, content, questions);

    public static CourseDef Crs(string lang, CourseLevel level, string title, string description, params LessonDef[] lessons) =>
        new(lang, level, title, description, lessons);
}

/// <summary>
/// Adds Beginner / Intermediate / Advanced courses (with lessons and Multiple choice, Listening, Writing and
/// Speaking questions) for the 7 languages. It is safe to run on every start: courses and lessons that already
/// exist (same title) are skipped, so nothing is duplicated and nothing the educator edited is changed.
/// </summary>
public static class ContentSeeder
{
    public static void Seed(AppDbContext db)
    {
        var educator = db.Users.FirstOrDefault(u => u.Role == UserRole.Educator);
        if (educator == null) return;

        var languages = db.Languages.ToDictionary(l => l.Code);
        Qb.Reset();

        foreach (var def in ContentData.All())
        {
            if (!languages.TryGetValue(def.LangCode, out var language)) continue;

            var course = db.Courses.Include(c => c.Lessons)
                .FirstOrDefault(c => c.LanguageId == language.Id && c.Title == def.Title);

            if (course == null)
            {
                course = new Course
                {
                    LanguageId = language.Id,
                    Title = def.Title,
                    Description = def.Description,
                    Level = def.Level,
                    IsPublished = true,
                    CreatedByUserId = educator.Id
                };
                db.Courses.Add(course);
            }

            foreach (var lessonDef in def.Lessons)
            {
                if (course.Lessons.Any(l => l.Title == lessonDef.Title)) continue;

                var order = course.Lessons.Count == 0 ? 1 : course.Lessons.Max(l => l.OrderNo) + 1;
                var lesson = new Lesson { Title = lessonDef.Title, Content = lessonDef.Content, OrderNo = order };

                foreach (var q in lessonDef.Questions)
                {
                    var question = new Question
                    {
                        Type = q.Type,
                        Text = q.Text,
                        SpokenText = q.Spoken,
                        CorrectAnswer = q.Answer,
                        XpReward = 10
                    };

                    if (q.Options.Length > 0)
                    {
                        question.OptionA = q.Options.ElementAtOrDefault(0);
                        question.OptionB = q.Options.ElementAtOrDefault(1);
                        question.OptionC = q.Options.ElementAtOrDefault(2);
                        question.OptionD = q.Options.ElementAtOrDefault(3);
                    }
                    lesson.Questions.Add(question);
                }
                course.Lessons.Add(lesson);
            }
        }

        db.SaveChanges();
    }
}
