namespace PolyglotWorld.Data;

/// <summary>All starter courses. Each language has its own file: ContentData.English.cs, ContentData.Chinese.cs ...</summary>
public static partial class ContentData
{
    public static IEnumerable<CourseDef> All() =>
        English().Concat(Chinese()).Concat(Malay()).Concat(Japanese())
                 .Concat(Korean()).Concat(Spanish()).Concat(French());
}
