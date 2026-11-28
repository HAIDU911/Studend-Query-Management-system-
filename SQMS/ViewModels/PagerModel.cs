using SQMS.Services;

namespace SQMS.ViewModels;

/// <summary>Everything the shared _Pager partial needs, independent of the list type.</summary>
public class PagerModel
{
    public int Page { get; }
    public int TotalPages { get; }
    public int TotalCount { get; }
    public int FirstItem { get; }
    public int LastItem { get; }
    public string NounPlural { get; }
    public Func<int, string> PageUrl { get; }

    public PagerModel(int page, int totalPages, int totalCount, int firstItem, int lastItem, string nounPlural, Func<int, string> pageUrl)
    {
        Page = page;
        TotalPages = totalPages;
        TotalCount = totalCount;
        FirstItem = firstItem;
        LastItem = lastItem;
        NounPlural = nounPlural;
        PageUrl = pageUrl;
    }

    public static PagerModel From<T>(PagedResult<T> result, string nounPlural, Func<int, string> pageUrl) =>
        new(result.Page, result.TotalPages, result.TotalCount, result.FirstItem, result.LastItem, nounPlural, pageUrl);
}
