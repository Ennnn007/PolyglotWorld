using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class PostCardViewModel
{
    public Post Post { get; set; } = null!;
    public int Likes { get; set; }
    public int Comments { get; set; }
    public bool LikedByMe { get; set; }
}

public class CommunityIndexViewModel
{
    public List<PostCardViewModel> Posts { get; set; } = new();
    public string? Search { get; set; }
    public int? LanguageId { get; set; }
    public string Sort { get; set; } = "new";
    public List<Language> Languages { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalPosts { get; set; }
}

public class PostFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(150, ErrorMessage = "The title can be up to 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please write something.")]
    [StringLength(2000, ErrorMessage = "The post can be up to 2000 characters.")]
    public string Content { get; set; } = string.Empty;

    [Display(Name = "Language (optional)")]
    public int? LanguageId { get; set; }

    [Display(Name = "Picture (optional)")]
    public IFormFile? Image { get; set; }

    [Display(Name = "Remove the current picture")]
    public bool RemoveImage { get; set; }

    // shown on the page only
    public string? CurrentImagePath { get; set; }

    [ValidateNever]
    public List<SelectListItem> Languages { get; set; } = new();
}

public class PostDetailsViewModel
{
    public Post Post { get; set; } = null!;
    public List<Comment> Comments { get; set; } = new();
    public int Likes { get; set; }
    public bool LikedByMe { get; set; }
    public int CurrentUserId { get; set; }
    public bool IsAdmin { get; set; }

    public bool CanEdit => Post.UserId == CurrentUserId;
    public bool CanDelete => Post.UserId == CurrentUserId || IsAdmin;
}
