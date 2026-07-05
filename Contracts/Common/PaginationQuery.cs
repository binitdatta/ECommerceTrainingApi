using System.ComponentModel.DataAnnotations;

namespace ECommerceTrainingApi.Contracts.Common;

public abstract class PaginationQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
