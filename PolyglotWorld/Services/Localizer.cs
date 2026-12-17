namespace PolyglotWorld.Services;

/// <summary>Gives the texts of the page in the language chosen in the top menu (saved in a cookie).</summary>
public class Localizer
{
    public const string CookieName = "pw-lang";
    public static readonly string[] Supported = { "en", "zh", "ms", "fr", "ja", "ko", "es" };

    private readonly IHttpContextAccessor _http;

    public Localizer(IHttpContextAccessor http) => _http = http;

    /// <summary>en, zh, ms, fr, ja, ko or es (the same 7 languages that can be learned)</summary>
    public string Lang
    {
        get
        {
            var value = _http.HttpContext?.Request.Cookies[CookieName];
            return value != null && Supported.Contains(value) ? value : "en";
        }
    }

    public string LangLabel => Lang switch
    {
        "zh" => "中文",
        "ms" => "BM",
        "fr" => "FR",
        "ja" => "日本語",
        "ko" => "한국어",
        "es" => "ES",
        _ => "EN"
    };

    public string this[string key]
    {
        get
        {
            if (!Translations.Texts.TryGetValue(key, out var texts)) return key;
            var index = Array.IndexOf(Supported, Lang);
            var text = index >= 0 && index < texts.Length ? texts[index] : texts[0];
            return string.IsNullOrEmpty(text) ? texts[0] : text;
        }
    }

    public string Format(string key, params object[] args) => string.Format(this[key], args);
}
