using System.Text.RegularExpressions;
using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

/// <summary>
/// Bad-word filter + mute rules. Used by community posts, comments and private messages.
///  - a bad word is shown as ****
///  - the user is muted: they can still read, but cannot post, comment or send messages
///  - every new offence gives a longer mute (see Steps)
/// To add a word, just add it to one of the two lists below.
/// </summary>
public static class Moderation
{
    // Letters (English / Malay): matched at the START of a word, so "Scunthorpe" or "classic" are safe,
    // but "fucking", "shithead" or "bitches" are caught.
    private static readonly string[] LatinWords =
    {
        "fuck", "shit", "bitch", "bastard", "asshole", "cunt", "slut", "whore", "faggot", "nigger", "nigga",
        "pukimak", "puki", "cibai", "lancau", "kimak", "bangsat", "keparat"
    };

    // Chinese words: matched anywhere in the text (there are no spaces between Chinese words)
    private static readonly string[] ChineseWords =
    {
        "傻逼", "傻屄", "沙币", "操你妈", "草你妈", "他妈的", "他媽的", "妈的", "媽的", "草泥马", "王八蛋", "狗娘养", "贱人", "婊子", "去死"
    };

    private static readonly Regex Latin = new(
        @"\b(?:" + string.Join("|", LatinWords) + @")\w*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex Chinese = new(
        string.Join("|", ChineseWords.Select(Regex.Escape)),
        RegexOptions.Compiled);

    /// <summary>1st offence = 1 day, then 3 days, 7 days, 1 month, 3 months, 6 months, and 1 year from the 7th offence on.</summary>
    private static readonly (int Days, string Label)[] Steps =
    {
        (1, "1 day"), (3, "3 days"), (7, "7 days"), (30, "1 month"), (90, "3 months"), (180, "6 months"), (365, "1 year")
    };

    /// <summary>Replaces every bad word with ****</summary>
    public static string Clean(string? text, out bool hadBadWord)
    {
        var found = false;
        var result = Latin.Replace(text ?? "", _ => { found = true; return "****"; });
        result = Chinese.Replace(result, _ => { found = true; return "****"; });
        hadBadWord = found;
        return result;
    }

    public static bool IsMuted(User user) => user.MutedUntil.HasValue && user.MutedUntil.Value > DateTime.UtcNow;

    public static string MutedText(User user) =>
        $"You are muted until {user.MutedUntil!.Value.ToLocalTime():dd MMM yyyy HH:mm} because of inappropriate language. " +
        "You can still read, but you cannot post, comment or send messages.";

    /// <summary>Adds one strike and mutes the user. Returns the length of the mute, for example "3 days".</summary>
    public static string Punish(User user)
    {
        user.BadWordStrikes++;
        var step = Steps[Math.Min(user.BadWordStrikes, Steps.Length) - 1];

        var until = DateTime.UtcNow.AddDays(step.Days);
        if (!user.MutedUntil.HasValue || user.MutedUntil.Value < until) user.MutedUntil = until;
        return step.Label;
    }
}
