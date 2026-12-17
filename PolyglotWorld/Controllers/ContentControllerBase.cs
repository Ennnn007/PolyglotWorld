using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyglotWorld.Models;

namespace PolyglotWorld.Controllers;

/// <summary>Shared rules for Courses, Lessons and Questions: Admin can manage everything, an Educator only their own courses.</summary>
[Authorize(Roles = "Admin,Educator")]
public abstract class ContentControllerBase : Controller
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    protected bool IsAdmin => User.IsInRole("Admin");

    protected bool CanManage(Course course) => IsAdmin || course.CreatedByUserId == CurrentUserId;
}
