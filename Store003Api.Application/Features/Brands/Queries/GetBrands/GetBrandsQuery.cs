using Store003Api.Application.Features.Brands.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Brands.Queries.GetBrands;

public record GetBrandsQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? SortField = null,
    string? SortOrder = null,
    string? Status = null
) : IRequest<Result<PagedResponse<BrandDto>>>;
