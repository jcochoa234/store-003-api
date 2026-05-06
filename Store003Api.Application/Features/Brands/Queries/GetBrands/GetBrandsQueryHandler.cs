using Store003Api.Application.Features.Brands.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Brands.Queries.GetBrands;

public class GetBrandsQueryHandler : IRequestHandler<GetBrandsQuery, Result<PagedResponse<BrandDto>>>
{
    private readonly IBrandRepository _brandRepository;

    public GetBrandsQueryHandler(IBrandRepository brandRepository)
    {
        _brandRepository = brandRepository;
    }

    public async Task<Result<PagedResponse<BrandDto>>> Handle(GetBrandsQuery request, CancellationToken cancellationToken)
    {
        var search = request.Search;
        var descending = string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        var statusFilters = string.IsNullOrWhiteSpace(request.Status)
            ? null
            : request.Status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<StatusDataPolicy>(s, ignoreCase: true, out var v) ? v : (StatusDataPolicy?)null)
                .Where(v => v.HasValue).Select(v => v!.Value).ToList();

        var predicate = (System.Linq.Expressions.Expression<Func<Brand, bool>>)(b =>
            (string.IsNullOrWhiteSpace(search) || b.Name.ToLower().Contains(search.ToLower()) || b.Slug.ToLower().Contains(search.ToLower())) &&
            (statusFilters == null || statusFilters.Contains(b.Status)));

        Func<IQueryable<Brand>, IOrderedQueryable<Brand>>? orderBy =
            request.SortField?.ToLower() switch
            {
                "slug" => descending ? q => q.OrderByDescending(b => b.Slug) : q => q.OrderBy(b => b.Slug),
                _      => descending ? q => q.OrderByDescending(b => b.Name) : q => q.OrderBy(b => b.Name),
            };

        var (items, totalCount) = await _brandRepository.GetPagedAsync(request.Page, request.PageSize, predicate, orderBy, cancellationToken);
        var dtos = items.Select(b => b.ToDto());
        var response = new PagedResponse<BrandDto>(dtos, request.Page, request.PageSize, totalCount);

        return Result.Success(response);
    }
}
