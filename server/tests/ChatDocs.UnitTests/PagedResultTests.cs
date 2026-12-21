using ChatDocs.Api.Common.Pagination;

namespace ChatDocs.UnitTests;

public class PagedResultTests
{
    [Theory]
    [InlineData(0, 10, 1, 0, false, false)]
    [InlineData(10, 10, 1, 1, false, false)]
    [InlineData(11, 10, 1, 2, true, false)]
    [InlineData(25, 10, 2, 3, true, true)]
    [InlineData(25, 10, 3, 3, false, true)]
    public void PaginationMetadata_IsCalculatedCorrectly(
        int totalCount,
        int pageSize,
        int page,
        int expectedTotalPages,
        bool expectedHasNext,
        bool expectedHasPrevious)
    {
        var result = new PagedResult<string>
        {
            Items = [],
            TotalCount = totalCount,
            PageSize = pageSize,
            Page = page
        };

        Assert.Equal(expectedTotalPages, result.TotalPages);
        Assert.Equal(expectedHasNext, result.HasNextPage);
        Assert.Equal(expectedHasPrevious, result.HasPreviousPage);
    }
}
