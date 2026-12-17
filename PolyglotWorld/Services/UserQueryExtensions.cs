using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

public static class UserQueryExtensions
{
    /// <summary>A deleted account is anonymised: its email becomes deleted_{id}@deleted.local.</summary>
    public const string DeletedDomain = "@deleted.local";

    /// <summary>Leaves out deleted (anonymised) accounts, so they count and show as if they were gone.</summary>
    public static IQueryable<User> NotDeleted(this IQueryable<User> users) =>
        users.Where(u => !u.Email.EndsWith(DeletedDomain));
}
