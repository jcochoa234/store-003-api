using Store003Api.Application.Mediator;
using Store003Api.Application.Features.Categories.DTOs;
using Store003Api.Domain.Enums;
using Store003Api.Domain.Repositories;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Primitives;

namespace Store003Api.Application.Features.Categories.Queries.GetAllCategories;

public class GetAllCategoriesQueryHandler : IRequestHandler<GetAllCategoriesQuery, Result<PagedResponse<CategoryDto>>>
{
    private readonly IRepository<Category> _categoryRepository;

    public GetAllCategoriesQueryHandler(IRepository<Category> categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<Result<PagedResponse<CategoryDto>>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var search = request.Search;
        var descending = string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        var statusFilters = string.IsNullOrWhiteSpace(request.Status)
            ? null
            : request.Status.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<StatusDataPolicy>(s, ignoreCase: true, out var v) ? v : (StatusDataPolicy?)null)
                .Where(v => v.HasValue).Select(v => v!.Value).ToList();

        var predicate = (System.Linq.Expressions.Expression<Func<Category, bool>>)(c =>
            (string.IsNullOrWhiteSpace(search) || c.Name.ToLower().Contains(search.ToLower()) || c.Description.ToLower().Contains(search.ToLower())) &&
            (statusFilters == null || statusFilters.Contains(c.Status)));

        Func<IQueryable<Category>, IOrderedQueryable<Category>>? orderBy =
            request.SortField?.ToLower() switch
            {
                "description" => descending ? q => q.OrderByDescending(c => c.Description) : q => q.OrderBy(c => c.Description),
                _             => descending ? q => q.OrderByDescending(c => c.Name)        : q => q.OrderBy(c => c.Name),
            };

        var (items, totalCount) = await _categoryRepository.GetPagedAsync(request.Page, request.PageSize, predicate, orderBy, cancellationToken);
        var dtos = items.Select(c => c.ToDto());
        var response = new PagedResponse<CategoryDto>(dtos, request.Page, request.PageSize, totalCount);
        return Result.Success(response);
    }
}
