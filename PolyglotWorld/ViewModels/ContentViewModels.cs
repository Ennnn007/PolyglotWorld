using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using PolyglotWorld.Models;
using PolyglotWorld.Services;

namespace PolyglotWorld.ViewModels;

public class LanguageFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the language name.")]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [StringLength(60)]
    [Display(Name = "Native name")]
    public string? NativeName { get; set; }

    [Required(ErrorMessage = "Please enter a language code, e.g. en, zh, ms.")]
    [StringLength(10)]
    [RegularExpression(@"^[A-Za-z]{2,3}(-[A-Za-z]{2,4})?$", ErrorMessage = "Use a short code such as en, zh, ms or pt-BR.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(10)]
    [Display(Name = "Flag emoji")]
    public string? FlagEmoji { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class CourseFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a language.")]
    [Display(Name = "Language")]
    public int LanguageId { get; set; }

    [Required(ErrorMessage = "Please enter the course title.")]
    [StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public CourseLevel Level { get; set; } = CourseLevel.Beginner;

    [Display(Name = "VIP members only")]
    public bool IsVipOnly { get; set; }

    [ValidateNever]
    public List<SelectListItem> Languages { get; set; } = new();
}

public class CourseIndexViewModel
{
    public List<Course> Courses { get; set; } = new();
    public string? Search { get; set; }
    public int? LanguageId { get; set; }
    public List<SelectListItem> Languages { get; set; } = new();
}

public class LessonFormViewModel
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string? CourseTitle { get; set; }

    [Required(ErrorMessage = "Please enter the lesson title.")]
    [StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Lesson content")]
    public string? Content { get; set; }

    [Range(1, 999, ErrorMessage = "Order must be between 1 and 999.")]
    [Display(Name = "Order")]
    public int OrderNo { get; set; } = 1;
}

public class QuestionFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public int CourseId { get; set; }
    public string? LessonTitle { get; set; }

    [Display(Name = "Question type")]
    public QuestionType Type { get; set; } = QuestionType.MultipleChoice;

    [Required(ErrorMessage = "Please enter the question.")]
    [StringLength(500)]
    [Display(Name = "Question")]
    public string Text { get; set; } = string.Empty;

    [StringLength(200)][Display(Name = "Option A")] public string? OptionA { get; set; }
    [StringLength(200)][Display(Name = "Option B")] public string? OptionB { get; set; }
    [StringLength(200)][Display(Name = "Option C")] public string? OptionC { get; set; }
    [StringLength(200)][Display(Name = "Option D")] public string? OptionD { get; set; }

    [Display(Name = "Correct option")]
    public string? CorrectOption { get; set; }

    [StringLength(200)]
    [Display(Name = "Expected answer")]
    public string? ExpectedAnswer { get; set; }

    [Range(1, 100, ErrorMessage = "XP reward must be between 1 and 100.")]
    [Display(Name = "XP reward")]
    public int XpReward { get; set; } = 10;

    public string? ExistingMediaPath { get; set; }

    [StringLength(300)]
    [Display(Name = "Text to read aloud")]
    public string? SpokenText { get; set; }

    [Display(Name = "Audio file")]
    public IFormFile? AudioFile { get; set; }

    public bool HasOptions => Type == QuestionType.MultipleChoice || Type == QuestionType.Listening;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HasOptions)
        {
            var options = new[] { OptionA, OptionB, OptionC, OptionD }.Select(o => o?.Trim()).ToArray();

            if (string.IsNullOrEmpty(options[0]))
                yield return new ValidationResult("Option A is required.", new[] { nameof(OptionA) });
            if (string.IsNullOrEmpty(options[1]))
                yield return new ValidationResult("Option B is required.", new[] { nameof(OptionB) });

            var filled = options.Where(o => !string.IsNullOrEmpty(o)).ToList();
            if (filled.Count != filled.Distinct(StringComparer.OrdinalIgnoreCase).Count())
                yield return new ValidationResult("Each option must be different.", new[] { nameof(OptionA) });

            var index = CorrectOption switch { "A" => 0, "B" => 1, "C" => 2, "D" => 3, _ => -1 };
            if (index < 0)
                yield return new ValidationResult("Please choose the correct option.", new[] { nameof(CorrectOption) });
            else if (string.IsNullOrEmpty(options[index]))
                yield return new ValidationResult("The correct option cannot be empty.", new[] { nameof(CorrectOption) });
        }
        else if (string.IsNullOrWhiteSpace(ExpectedAnswer))
        {
            yield return new ValidationResult("Please enter the expected answer.", new[] { nameof(ExpectedAnswer) });
        }

        if (Type == QuestionType.Listening && AudioFile == null && string.IsNullOrEmpty(ExistingMediaPath) && string.IsNullOrWhiteSpace(SpokenText))
            yield return new ValidationResult("Upload an audio file, or type the text that the browser should read aloud.", new[] { nameof(SpokenText) });

        if (AudioFile != null)
        {
            if (AudioFile.Length > AudioStorage.MaxBytes)
                yield return new ValidationResult("Audio file must be 5 MB or smaller.", new[] { nameof(AudioFile) });
            if (!AudioStorage.IsAllowed(AudioFile))
                yield return new ValidationResult("Audio must be .mp3, .wav, .m4a or .ogg.", new[] { nameof(AudioFile) });
        }
    }
}
