using Store003Api.Application.Features.Products.DTOs;
using Store003Api.Application.Mediator;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Primitives;
using Store003Api.Domain.Repositories;

namespace Store003Api.Application.Features.Products.Queries.GetProducts;

public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, Result<PagedResponse<ProductDto>>>
{
    private readonly IProductRepository _productRepository;

    public GetProductsQueryHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<Result<PagedResponse<ProductDto>>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        var search = request.Search;
        var descending = string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        var statusFilters = string.IsNullOrWhiteSpace(request.Status)
            ? null
            : request.Status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<StatusDataPolicy>(s, ignoreCase: true, out var v) ? v : (StatusDataPolicy?)null)
                .Where(v => v.HasValue).Select(v => v!.Value).ToList();

        var categoryFilters = string.IsNullOrWhiteSpace(request.CategoryId)
            ? null
            : request.CategoryId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Guid.TryParse(s, out var id) ? id : (Guid?)null)
                .Where(id => id.HasValue).Select(id => id!.Value).ToList();

        var brandFilters = string.IsNullOrWhiteSpace(request.BrandId)
            ? null
            : request.BrandId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Guid.TryParse(s, out var id) ? id : (Guid?)null)
                .Where(id => id.HasValue).Select(id => id!.Value).ToList();

        var predicate = (System.Linq.Expressions.Expression<Func<Product, bool>>)(p =>
            (string.IsNullOrWhiteSpace(search) || p.Name.ToLower().Contains(search.ToLower())) &&
            (statusFilters == null || statusFilters.Contains(p.Status)) &&
            (categoryFilters == null || categoryFilters.Contains(p.CategoryId)) &&
            (brandFilters == null || (p.BrandId.HasValue && brandFilters.Contains(p.BrandId.Value))) &&
            (request.MinPrice == null || p.Price >= request.MinPrice.Value) &&
            (request.MaxPrice == null || p.Price <= request.MaxPrice.Value));

        Func<IQueryable<Product>, IOrderedQueryable<Product>>? orderBy =
            request.SortField?.ToLower() switch
            {
                "price" => descending ? q => q.OrderByDescending(p => p.Price) : q => q.OrderBy(p => p.Price),
                _       => descending ? q => q.OrderByDescending(p => p.Name)  : q => q.OrderBy(p => p.Name),
            };

        var (items, totalCount) = await _productRepository.GetPagedWithBrandAsync(request.Page, request.PageSize, predicate, orderBy, cancellationToken);
        var dtos = items.Select(p => p.ToDto());
        var response = new PagedResponse<ProductDto>(dtos, request.Page, request.PageSize, totalCount);

        return Result.Success(response);
    }
}
