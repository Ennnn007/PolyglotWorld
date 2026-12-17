using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;
using System.Security.Claims;

namespace PolyglotWorld.Controllers;

[Authorize]
public class CommunityController : Controller
{
    private const int PageSize = 10;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CommunityController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private bool IsAdmin => User.IsInRole("Admin");

    // ---------------- feed ----------------
    public async Task<IActionResult> Index(string? q, int? languageId, string? sort, int page = 1)
    {
        sort = sort == "popular" ? "popular" : "new";

        var query = _db.Posts.Include(p => p.User).Include(p => p.Language).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Content.Contains(term));
        }
        if (languageId.HasValue)
            query = query.Where(p => p.LanguageId == languageId.Value);

        query = sort == "popular"
            ? query.OrderByDescending(p => p.Likes.Count).ThenByDescending(p => p.CreatedAt)
            : query.OrderByDescending(p => p.CreatedAt);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Min(Math.Max(page, 1), totalPages);

        var posts = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

        // likes and comments for the posts on this page
        var ids = posts.Select(p => p.Id).ToList();
        var me = CurrentUserId;
        var likeCounts = await _db.PostLikes.Where(l => ids.Contains(l.PostId))
            .GroupBy(l => l.PostId).Select(g => new { PostId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PostId, x => x.Count);
        var commentCounts = await _db.Comments.Where(c => ids.Contains(c.PostId))
            .GroupBy(c => c.PostId).Select(g => new { PostId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PostId, x => x.Count);
        var likedByMe = await _db.PostLikes.Where(l => ids.Contains(l.PostId) && l.UserId == me)
            .Select(l => l.PostId).ToListAsync();

        var vm = new CommunityIndexViewModel
        {
            Search = q,
            LanguageId = languageId,
            Sort = sort,
            Page = page,
            TotalPages = totalPages,
            TotalPosts = total,
            Languages = await _db.Languages.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync(),
            Posts = posts.Select(p => new PostCardViewModel
            {
                Post = p,
                Likes = likeCounts.GetValueOrDefault(p.Id),
                Comments = commentCounts.GetValueOrDefault(p.Id),
                LikedByMe = likedByMe.Contains(p.Id)
            }).ToList()
        };
        return View(vm);
    }

    // ---------------- one post + comments ----------------
    public async Task<IActionResult> Details(int id)
    {
        var post = await _db.Posts.Include(p => p.User).Include(p => p.Language)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return NotFound();

        var me = CurrentUserId;
        return View(new PostDetailsViewModel
        {
            Post = post,
            CurrentUserId = me,
            IsAdmin = IsAdmin,
            Comments = await _db.Comments.Include(c => c.User).Where(c => c.PostId == id)
                                .OrderBy(c => c.CreatedAt).ToListAsync(),
            Likes = await _db.PostLikes.CountAsync(l => l.PostId == id),
            LikedByMe = await _db.PostLikes.AnyAsync(l => l.PostId == id && l.UserId == me)
        });
    }

    // ---------------- new post ----------------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new PostFormViewModel { Languages = await LanguageOptionsAsync() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PostFormViewModel vm)
    {
        var me = await CurrentUserAsync();
        if (me != null && !IsAdmin && Moderation.IsMuted(me))
            ModelState.AddModelError(string.Empty, Moderation.MutedText(me));

        await ValidateFormAsync(vm);
        if (!ModelState.IsValid)
        {
            vm.Languages = await LanguageOptionsAsync();
            return View(vm);
        }

        // bad words become ****
        var title = Moderation.Clean(vm.Title.Trim(), out var badTitle);
        var content = Moderation.Clean(vm.Content.Trim(), out var badContent);

        var post = new Post
        {
            UserId = CurrentUserId,
            LanguageId = vm.LanguageId,
            Title = title,
            Content = content
        };
        if (vm.Image != null)
            post.ImagePath = await PostImageStorage.SaveAsync(vm.Image, _env.WebRootPath);

        _db.Posts.Add(post);

        var warning = me != null && !IsAdmin && (badTitle || badContent) ? Moderation.Punish(me) : null;
        await _db.SaveChangesAsync();

        if (warning != null) TempData["Error"] = BadWordMessage(warning);
        else TempData["Success"] = "Your post is published.";
        return RedirectToAction(nameof(Details), new { id = post.Id });
    }

    // ---------------- edit my post ----------------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();
        if (post.UserId != CurrentUserId) return Forbid();

        return View(new PostFormViewModel
        {
            Id = post.Id,
            Title = post.Title,
            Content = post.Content,
            LanguageId = post.LanguageId,
            CurrentImagePath = post.ImagePath,
            Languages = await LanguageOptionsAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PostFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();
        if (post.UserId != CurrentUserId) return Forbid();

        var me = await CurrentUserAsync();
        if (me != null && !IsAdmin && Moderation.IsMuted(me))
            ModelState.AddModelError(string.Empty, Moderation.MutedText(me));

        await ValidateFormAsync(vm);
        if (!ModelState.IsValid)
        {
            vm.CurrentImagePath = post.ImagePath;
            vm.Languages = await LanguageOptionsAsync();
            return View(vm);
        }

        post.Title = Moderation.Clean(vm.Title.Trim(), out var badTitle);
        post.Content = Moderation.Clean(vm.Content.Trim(), out var badContent);
        post.LanguageId = vm.LanguageId;
        var warning = me != null && !IsAdmin && (badTitle || badContent) ? Moderation.Punish(me) : null;

        if (vm.Image != null)
        {
            PostImageStorage.Delete(post.ImagePath, _env.WebRootPath);
            post.ImagePath = await PostImageStorage.SaveAsync(vm.Image, _env.WebRootPath);
        }
        else if (vm.RemoveImage)
        {
            PostImageStorage.Delete(post.ImagePath, _env.WebRootPath);
            post.ImagePath = null;
        }

        await _db.SaveChangesAsync();

        if (warning != null) TempData["Error"] = BadWordMessage(warning);
        else TempData["Success"] = "Your post was updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- delete (owner or admin) ----------------
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var post = await _db.Posts.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return NotFound();
        if (post.UserId != CurrentUserId && !IsAdmin) return Forbid();
        return View(post);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return NotFound();
        if (post.UserId != CurrentUserId && !IsAdmin) return Forbid();

        var image = post.ImagePath;
        _db.Posts.Remove(post);          // its comments and likes are removed with it
        await _db.SaveChangesAsync();
        PostImageStorage.Delete(image, _env.WebRootPath);

        TempData["Success"] = "The post was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- like / unlike ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLike(int id, string? returnUrl)
    {
        if (!await _db.Posts.AnyAsync(p => p.Id == id)) return NotFound();

        var me = CurrentUserId;
        var like = await _db.PostLikes.FirstOrDefaultAsync(l => l.PostId == id && l.UserId == me);

        if (like == null) _db.PostLikes.Add(new PostLike { PostId = id, UserId = me });
        else _db.PostLikes.Remove(like);

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { /* a double click already saved it */ }

        return BackTo(returnUrl, id);
    }

    // ---------------- comments ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int postId, string? content)
    {
        if (!await _db.Posts.AnyAsync(p => p.Id == postId)) return NotFound();

        var me = await CurrentUserAsync();
        if (me != null && !IsAdmin && Moderation.IsMuted(me))
        {
            TempData["Error"] = Moderation.MutedText(me);
            return Redirect(Url.Action(nameof(Details), new { id = postId }) + "#comments");
        }

        content = content?.Trim();
        if (string.IsNullOrEmpty(content))
        {
            TempData["Error"] = "Please write a comment first.";
        }
        else if (content.Length > 500)
        {
            TempData["Error"] = "A comment can be up to 500 characters.";
        }
        else
        {
            // bad words become ****
            var clean = Moderation.Clean(content, out var bad);
            _db.Comments.Add(new Comment { PostId = postId, UserId = CurrentUserId, Content = clean });

            var warning = bad && me != null && !IsAdmin ? Moderation.Punish(me) : null;
            await _db.SaveChangesAsync();

            if (warning != null) TempData["Error"] = BadWordMessage(warning);
            else TempData["Success"] = "Comment added.";
        }
        return Redirect(Url.Action(nameof(Details), new { id = postId }) + "#comments");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int id)
    {
        var comment = await _db.Comments.Include(c => c.Post).FirstOrDefaultAsync(c => c.Id == id);
        if (comment == null) return NotFound();

        // the author, the owner of the post, or an admin can delete a comment
        var me = CurrentUserId;
        if (comment.UserId != me && comment.Post!.UserId != me && !IsAdmin) return Forbid();

        var postId = comment.PostId;
        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Comment deleted.";
        return Redirect(Url.Action(nameof(Details), new { id = postId }) + "#comments");
    }

    // ---------------- helpers ----------------
    private Task<Models.User?> CurrentUserAsync() => _db.Users.FirstOrDefaultAsync(u => u.Id == CurrentUserId);

    private static string BadWordMessage(string muteLength) =>
        $"Inappropriate words were hidden as ****. You are now muted for {muteLength}: you cannot post, comment or send messages until then.";

    private async Task ValidateFormAsync(PostFormViewModel vm)
    {
        if (!ModelState.IsValid) return;

        if (vm.LanguageId.HasValue && !await _db.Languages.AnyAsync(l => l.Id == vm.LanguageId.Value))
            ModelState.AddModelError(nameof(vm.LanguageId), "Please choose a real language.");

        if (vm.Image != null)
        {
            var problem = await PostImageStorage.ValidateAsync(vm.Image);
            if (problem != null) ModelState.AddModelError(nameof(vm.Image), problem);
        }
    }

    private async Task<List<SelectListItem>> LanguageOptionsAsync()
    {
        var languages = await _db.Languages.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync();
        return languages.Select(l => new SelectListItem { Value = l.Id.ToString(), Text = $"{l.FlagEmoji} {l.Name}".Trim() }).ToList();
    }

    private IActionResult BackTo(string? returnUrl, int postId) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id = postId });
}
